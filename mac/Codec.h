// SPDX-License-Identifier: GPL-3.0-only
#include <stdint.h>
#include <stddef.h>
size_t makeWebP(const uint8_t *rgba, int width, int height, int quality,
                int lossless, uint8_t **out);
void releaseWebP(void *ptr);
// mode 0 measures CPU vs Metal, 1 prefers verified Metal, 2 always uses CPU.
int resizeRGBA(const uint8_t *src, int w, int h, uint8_t *dst, int dw, int dh, int gamma, int mode);
void flattenWhite(const uint8_t *src, uint8_t *rgb, size_t count);
int fullWebP(const uint8_t *data, size_t size, int w, int h);
int resizeRGBA16(const uint8_t *input,int w,int h,uint8_t *output,int dw,int dh,int gamma,int mode);
void flattenWhite16(const uint8_t *input,uint8_t *out,size_t count);
void webPixels8(const uint8_t *input,uint8_t *out,size_t count);
// Borrowed UTF-8 string valid for process lifetime, or NULL if unsupported.
const char *metalDeviceName(void);
uint64_t metalResizeCount(void);

#ifdef JPEGLI_CODEC_INTERNAL
enum Transfer { Linear8, Normalize16, Linear16, TransferCount };
void prepareCPU(const uint8_t *src, size_t count, enum Transfer kind, float *output);
// On success the shared buffer owns *output until releaseMetal().
void *prepareMetal(const uint8_t *src, size_t count, enum Transfer kind, int mode, float **output);
void releaseMetal(void *owner);
#endif
