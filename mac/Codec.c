// SPDX-License-Identifier: GPL-3.0-only
#define JPEGLI_CODEC_INTERNAL
#include "Codec.h"
#include <Accelerate/Accelerate.h>
#include <webp/encode.h>
#include <webp/decode.h>
#include <math.h>
#include <pthread.h>
#include <stdlib.h>

// Core Graphics supplies premultiplied RGBA. Keep it premultiplied throughout
// scaling, then unpremultiply for libwebp. The JPEG path uses a white matte.
size_t makeWebP(const uint8_t *rgba, int w, int h, int quality, int lossless, uint8_t **out) {
    size_t bytes = (size_t)w*h*4;
    uint8_t *straight = malloc(bytes);
    if (!straight) return 0;
    vImage_Buffer in = {(void *)rgba,h,w,4u*w}, dest = {straight,h,w,4u*w};
    if (vImageUnpremultiplyData_RGBA8888(&in,&dest,kvImageDoNotTile)) {
        free(straight); return 0;
    }
    size_t n = lossless ? WebPEncodeLosslessRGBA(straight,w,h,w*4,out) :
                          WebPEncodeRGBA(straight,w,h,w*4,quality,out);
    free(straight);
    return n;
}
void releaseWebP(void *ptr) { WebPFree(ptr); }
int fullWebP(const uint8_t *data, size_t size, int w, int h) {
    int width=0, height=0;
    uint8_t *p=WebPDecodeRGBA(data,size,&width,&height);
    int ok = p && width==w && height==h;
    WebPFree(p);
    return ok;
}
void flattenWhite(const uint8_t *src, uint8_t *rgb, size_t count) {
    for (size_t i=0; i<count; i++) {
        unsigned matte=255-src[4*i+3];
        for (int c=0; c<3; c++) {
            unsigned v=src[4*i+c]+matte;
            rgb[3*i+c]=v>255?255:v;
        }
    }
}
static inline float clamp(float x) {return fminf(1.f,fmaxf(0.f,x));}
static inline float linear(float x) {return x<=0.04045f?x/12.92f:powf((x+0.055f)/1.055f,2.4f);}
static inline float srgb(float x) {return x<=0.0031308f?x*12.92f:1.055f*powf(x,1.f/2.4f)-0.055f;}

enum { steps8=4096, steps16=65536 };
static float linear8[steps8+1],srgb8[steps8+1];
static float linear16[steps16+2],srgb16[steps16+2];
static pthread_once_t gamma8Once=PTHREAD_ONCE_INIT,gamma16Once=PTHREAD_ONCE_INIT;

static void initGamma8(void) {
    for (int i=0;i<=steps8;i++) {
        linear8[i]=linear(i/(float)steps8);
        srgb8[i]=srgb(i/(float)steps8);
    }
}
static void initGamma16(void) {
    for (int i=0;i<=steps16;i++) {
        linear16[i]=linear(i/(float)steps16);
        srgb16[i]=srgb(i/(float)steps16);
    }
    linear16[steps16+1]=linear16[steps16];
    srgb16[steps16+1]=srgb16[steps16];
}
// Linear interpolation at this resolution keeps the transfer function
// error below one 16-bit code value, including around the sRGB knee.
static inline float interpolate16(const float *table,float x) {
    float position=x*steps16;
    unsigned index=(unsigned)position;
    return table[index]+(position-index)*(table[index+1]-table[index]);
}

// The same reference conversion generates all opaque lookup entries, verifies
// the Metal result and handles arbitrary premultiplied pixels on the CPU.
static void prepare8(const uint8_t *src,size_t n,float *a) {
    for(size_t i=0;i<4*n;i+=4){
        float alpha=src[i+3]/255.f;
        float scale=src[i+3]?(float)steps8/src[i+3]:0;
        for(int j=0;j<3;j++)a[i+j]=linear8[(int)fminf(steps8,src[i+j]*scale+.5f)]*alpha;
        a[i+3]=alpha;
    }
}
void prepareCPU(const uint8_t *input,size_t n,enum Transfer kind,float *a) {
    if(kind==Linear8){prepare8(input,n,a);return;}
    const uint16_t *src=(const uint16_t *)input;
    for(size_t i=0;i<4*n;i+=4){
        float alpha=src[i+3]/65535.f;
        for(int c=0;c<3;c++){
            float v=src[i+c]/65535.f;
            a[i+c]=(kind==Linear16 && alpha>0)?interpolate16(linear16,clamp(v/alpha))*alpha:v;
        }
        a[i+3]=alpha;
    }
}

static int scaleFloat(const uint8_t *src,int w,int h,float *b,int dw,int dh,
                      enum Transfer kind,int mode) {
    size_t n=(size_t)w*h;
    float *a=NULL;
    void *owner=mode==2?NULL:prepareMetal(src,n,kind,mode,&a);
    if(!owner){
        a=malloc(n*4*sizeof(float));
        if(!a)return -1;
        prepareCPU(src,n,kind,a);
    }
    vImage_Buffer fin={a,h,w,16u*w},fout={b,dh,dw,16u*dw};
    int err=(int)vImageScale_ARGBFFFF(&fin,&fout,NULL,kvImageDoNotTile);
    if(owner)releaseMetal(owner);else free(a);
    return err;
}

// vImage's default kernel is Lanczos-3. The high quality flag would switch
// to Lanczos-5. We parallelize across photos instead of also tiling each one.
int resizeRGBA(const uint8_t *src,int w,int h,uint8_t *dst,int dw,int dh,int gamma,int mode) {
    vImage_Buffer in={(void *)src,h,w,4u*w},out={dst,dh,dw,4u*dw};
    if (!gamma) return (int)vImageScale_ARGB8888(&in,&out,NULL,kvImageDoNotTile);
    pthread_once(&gamma8Once,initGamma8);
    size_t m=(size_t)dw*dh;
    float *b=malloc(m*4*sizeof(float));
    if(!b)return -1;
    int err=scaleFloat(src,w,h,b,dw,dh,Linear8,mode);
    if(!err)for(size_t i=0;i<4*m;i+=4){
        float alpha=clamp(b[i+3])*255.f;
        float scale=b[i+3]>0?1.f/b[i+3]:0;
        for(int j=0;j<3;j++)dst[i+j]=(uint8_t)(srgb8[(int)(steps8*clamp(b[i+j]*scale)+.5f)]*alpha+.5f);
        dst[i+3]=(uint8_t)(alpha+.5f);
    }
    free(b);
    return err;
}

// RGBA16 is native-endian, premultiplied. P6 expects three big-endian
// unsigned words per pixel.
void webPixels8(const uint8_t *input,uint8_t *out,size_t count) {
    const uint16_t *src=(const uint16_t *)input;
    for(size_t i=0;i<4*count;i++)out[i]=(src[i]+128u)/257u;
}
void flattenWhite16(const uint8_t *input,uint8_t *out,size_t count) {
    const uint16_t *src=(const uint16_t *)input;
    for(size_t i=0;i<4*count;i+=4){
        unsigned matte=65535-src[i+3];
        for(int c=0;c<3;c++){
            unsigned v=matte+src[i+c];
            if(v>65535)v=65535;
            *out++=(uint8_t)(v>>8); *out++=(uint8_t)v;
        }
    }
}
int resizeRGBA16(const uint8_t *input,int w,int h,uint8_t *output,int dw,int dh,int gamma,int mode) {
    uint16_t *dst=(uint16_t *)output;
    size_t m=(size_t)dw*dh;
    float *b=malloc(m*4*sizeof(float));
    if(!b)return -1;
    if(gamma)pthread_once(&gamma16Once,initGamma16);
    int err=scaleFloat(input,w,h,b,dw,dh,gamma?Linear16:Normalize16,mode);
    if(!err)for(size_t i=0;i<4*m;i+=4){
        float alpha=clamp(b[i+3])*65535.f;
        for(int c=0;c<3;c++){
            float v=b[i+3]>0?clamp(b[i+c]/b[i+3]):0;
            dst[i+c]=(uint16_t)((gamma?interpolate16(srgb16,v):v)*alpha+.5f);
        }
        dst[i+3]=(uint16_t)(alpha+.5f);
    }
    free(b);
    return err;
}
