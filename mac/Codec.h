#include <stdint.h>
#include <stddef.h>
size_t makeWebP(const uint8_t *rgba, int width, int height, int quality,
                int lossless, uint8_t **out);
void releaseWebP(void *ptr);
int resizeRGBA(const uint8_t *src, int w, int h, uint8_t *dst, int dw, int dh, int gamma);
void flattenWhite(const uint8_t *src, uint8_t *rgb, size_t count);
int fullWebP(const uint8_t *data, size_t size, int w, int h);
