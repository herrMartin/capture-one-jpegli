// SPDX-License-Identifier: GPL-3.0-only
#import <Foundation/Foundation.h>
#import <Metal/Metal.h>
#include <pthread.h>
#include <stdbool.h>
#include <stdatomic.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#include <unistd.h>
#define JPEGLI_CODEC_INTERNAL
#include "Codec.h"

// Each worker has its own output. Only preparation uses the queue, so vImage
// and the encoders can run independently while the next photo uses Metal.
static pthread_mutex_t gate=PTHREAD_MUTEX_INITIALIZER;
static id<MTLDevice> gpu;
static id<MTLCommandQueue> queue;
static id<MTLComputePipelineState> kernels[2];
static id<MTLBuffer> tables[TransferCount];
static bool tested[TransferCount], faster[TransferCount];
static atomic_uint_fast64_t uses;

const char *metalDeviceName(void) {
    static dispatch_once_t once;
    static const char *name;
    dispatch_once(&once,^{
        id<MTLDevice> device=MTLCreateSystemDefaultDevice();
        if(device.hasUnifiedMemory && [device supportsFamily:MTLGPUFamilyApple7]){
            const char *s=device.name.UTF8String;
            if(s && (name=strdup(s)))gpu=device;
        }
    });
    return name;
}

uint64_t metalResizeCount(void) {return atomic_load(&uses);}

// The GPU moves bit patterns, including the exact binary32 value of opaque
// alpha. No half floats, texture filtering, pow(), or GPU rounding decisions.
static id<MTLComputePipelineState> kernelFor(bool wide) {
    if(!kernels[wide]){
        NSString *source=[NSString stringWithFormat:
            @"#include <metal_stdlib>\n"
             "using namespace metal;\n"
             "kernel void prepare(device const %@ *src [[buffer(0)]],\n"
             "                    device const uint *lut [[buffer(1)]],\n"
             "                    device uint4 *dst [[buffer(2)]],\n"
             "                    uint i [[thread_position_in_grid]]) {\n"
             "    uint4 p=uint4(src[i]);\n"
             "    dst[i]=uint4(lut[p.x],lut[p.y],lut[p.z],0x3f800000u);\n"
             "}\n",wide?@"ushort4":@"uchar4"];
        id<MTLLibrary> lib=[gpu newLibraryWithSource:source options:nil error:NULL];
        id<MTLFunction> fn=[lib newFunctionWithName:@"prepare"];
        if(fn)kernels[wide]=[gpu newComputePipelineStateWithFunction:fn error:NULL];
    }
    return kernels[wide];
}

static bool opaque(const uint8_t *src,size_t n,bool wide) {
    // AND reduction lets Clang vectorize the complete alpha check.
    if(wide){
        const uint16_t *p=(const uint16_t *)src;
        uint16_t mask=UINT16_MAX;
        for(size_t i=0;i<n;i++)mask&=p[4*i+3];
        return mask==UINT16_MAX;
    }
    uint8_t mask=UINT8_MAX;
    for(size_t i=0;i<n;i++)mask&=src[4*i+3];
    return mask==UINT8_MAX;
}

static id<MTLBuffer> convert(const uint8_t *src,size_t n,enum Transfer kind) {
    bool wide=kind!=Linear8;
    size_t stride=wide?8:4, page=(size_t)getpagesize();
    if(!opaque(src,n,wide))return nil;
    // Only wrap complete VM pages belonging to this allocation. Handle at
    // most two partial pages with the reference code. No second photo copy.
    size_t head=(page-(uintptr_t)src%page)%page;
    size_t bytes=n*stride;
    id<MTLBuffer> input;
    if(bytes<2*page){
        head=0;
        input=[gpu newBufferWithBytes:src length:bytes options:MTLResourceStorageModeShared];
    }else{
        if(head%stride)return nil;
        bytes=(bytes-head)/page*page;
        input=[gpu newBufferWithBytesNoCopy:(void *)(src+head) length:bytes
                                    options:MTLResourceStorageModeShared deallocator:nil];
    }
    if(!input)return nil;
    id<MTLBuffer> output=[gpu newBufferWithLength:n*16 options:MTLResourceStorageModeShared];
    if(!output)return nil;
    id<MTLCommandBuffer> command=[queue commandBuffer];
    id<MTLComputeCommandEncoder> encoder=[command computeCommandEncoder];
    if(!encoder)return nil;
    id<MTLComputePipelineState> kernel=kernels[wide];
    [encoder setComputePipelineState:kernel];
    [encoder setBuffer:input offset:0 atIndex:0];
    [encoder setBuffer:tables[kind] offset:0 atIndex:1];
    [encoder setBuffer:output offset:head/stride*16 atIndex:2];
    NSUInteger threads=MIN(256u,kernel.maxTotalThreadsPerThreadgroup);
    [encoder dispatchThreads:MTLSizeMake(bytes/stride,1,1)
       threadsPerThreadgroup:MTLSizeMake(threads,1,1)];
    [encoder endEncoding];
    [command commit];
    [command waitUntilCompleted];
    if(command.status!=MTLCommandBufferStatusCompleted)return nil;
    float *result=output.contents;
    size_t end=(head+bytes)/stride;
    if(head)prepareCPU(src,head/stride,kind,result);
    if(end<n)prepareCPU(src+end*stride,n-end,kind,result+4*end);
    return output;
}

enum { probePixels=512*1024, largeProbe=4*1024*1024 };

// Enumerate every input value independently in each color channel. The
// original CPU conversion supplies the table and the separate RGBA oracle.
static bool verify(enum Transfer kind,uint8_t *src) {
    bool wide=kind!=Linear8;
    unsigned levels=wide?65536:256;
    for(unsigned i=0;i<probePixels;i++){
        unsigned v[4]={i,251*i+17,65535-i,65535};
        for(unsigned j=0;j<4;j++){
            if(wide)((uint16_t *)src)[4*i+j]=(uint16_t)v[j];
            else src[4*i+j]=(uint8_t)v[j];
        }
    }
    tables[kind]=[gpu newBufferWithLength:levels*sizeof(float) options:MTLResourceStorageModeShared];
    if(!tables[kind])return false;
    float *lut=tables[kind].contents;
    uint64_t cpuTime=UINT64_MAX, gpuTime=UINT64_MAX;
    // Warm up both paths. Measure allocations, alpha scan, submission and
    // synchronization. Require a margin over the fastest CPU measurement.
    for(int pass=0;pass<4;pass++) @autoreleasepool {
        uint64_t start=clock_gettime_nsec_np(CLOCK_UPTIME_RAW);
        float *reference=malloc(probePixels*16);
        if(!reference)return false;
        prepareCPU(src,probePixels,kind,reference);
        uint64_t cpuNS=clock_gettime_nsec_np(CLOCK_UPTIME_RAW)-start;
        if(pass==0)for(unsigned i=0;i<levels;i++)lut[i]=reference[4*i];
        start=clock_gettime_nsec_np(CLOCK_UPTIME_RAW);
        id<MTLBuffer> result=convert(src,probePixels,kind);
        uint64_t gpuNS=clock_gettime_nsec_np(CLOCK_UPTIME_RAW)-start;
        bool exact=result && !memcmp(reference,result.contents,probePixels*16);
        free(reference);
        if(!exact)return false;
        if(pass){
            cpuTime=MIN(cpuTime,cpuNS);
            gpuTime=MIN(gpuTime,gpuNS);
        }
    }
    faster[kind]=gpuTime*10<cpuTime*9;
    return true;
}

static void calibrate(enum Transfer kind) {
    tested[kind]=true;
    if(!queue)queue=[gpu newCommandQueue];
    if(!queue || !kernelFor(kind!=Linear8))return;
    void *sample=NULL;
    if(posix_memalign(&sample,(size_t)getpagesize(),probePixels*8))return;
    if(!verify(kind,sample))tables[kind]=nil;
    free(sample);
}

// Fixed dispatch costs can dominate the small probe. Time large photos
// separately on a slice of a real capture. The two temporary buffers never
// overlap and each fits within the existing full-frame float allocation.
static bool preferGPU(const uint8_t *src,size_t n,enum Transfer kind) {
    static bool measured[TransferCount], largeFaster[TransferCount];
    if(n<largeProbe)return faster[kind];
    if(!measured[kind]){
        if(!opaque(src,largeProbe,kind!=Linear8))return false;
        uint64_t cpuTime=UINT64_MAX, gpuTime=UINT64_MAX;
        for(int pass=0;pass<2;pass++) @autoreleasepool {
            uint64_t start=clock_gettime_nsec_np(CLOCK_UPTIME_RAW);
            float *scratch=malloc(largeProbe*16);
            if(!scratch)return false;
            prepareCPU(src,largeProbe,kind,scratch);
            uint64_t cpuNS=clock_gettime_nsec_np(CLOCK_UPTIME_RAW)-start;
            free(scratch);
            start=clock_gettime_nsec_np(CLOCK_UPTIME_RAW);
            id<MTLBuffer> result=convert(src,largeProbe,kind);
            if(!result)return false;
            uint64_t gpuNS=clock_gettime_nsec_np(CLOCK_UPTIME_RAW)-start;
            cpuTime=MIN(cpuTime,cpuNS);
            gpuTime=MIN(gpuTime,gpuNS);
        }
        largeFaster[kind]=gpuTime*10<cpuTime*9;
        measured[kind]=true;
    }
    return largeFaster[kind];
}

void *prepareMetal(const uint8_t *src,size_t n,enum Transfer kind,int mode,float **output) {
    if((mode!=0 && mode!=1) || !n || (mode==0 && n<probePixels))return NULL;
    if(!metalDeviceName() || n>gpu.maxBufferLength/16 || n>UINT32_MAX)return NULL;
    // In Auto a busy GPU sends other workers directly to the CPU.
    if(mode==0 ? pthread_mutex_trylock(&gate) : pthread_mutex_lock(&gate))return NULL;
    void *owner=NULL;
    @autoreleasepool {
        if(!tested[kind])calibrate(kind);
        if(tables[kind] && (mode==1 || preferGPU(src,n,kind))){
            id<MTLBuffer> result=convert(src,n,kind);
            if(result){
                *output=result.contents;
                owner=(__bridge_retained void *)result;
                atomic_fetch_add(&uses,1);
            }
        }
    }
    pthread_mutex_unlock(&gate);
    return owner;
}

void releaseMetal(void *owner) {CFRelease(owner);}
