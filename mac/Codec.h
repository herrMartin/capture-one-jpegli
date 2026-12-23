// SPDX-License-Identifier: GPL-3.0-only
#include <stdint.h>
#include <stddef.h>
size_t makeWebP(const uint8_t *rgba, int width, int height, int quality,
                int lossless, uint8_t **out);
void releaseWebP(void *ptr);
int resizeRGBA(const uint8_t *src, int w, int h, uint8_t *dst, int dw, int dh, int gamma);
void flattenWhite(const uint8_t *src, uint8_t *rgb, size_t count);
int fullWebP(const uint8_t *data, size_t size, int w, int h);
int resizeRGBA16(const uint8_t *input,int w,int h,uint8_t *output,int dw,int dh,int gamma);
void flattenWhite16(const uint8_t *input,uint8_t *out,size_t count);
void webPixels8(const uint8_t *input,uint8_t *out,size_t count);
