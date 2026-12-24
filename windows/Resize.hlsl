// SPDX-License-Identifier: GPL-3.0-only
// Raw BGRA8 or RGBA16, in the same channel order as the CPU's pixel buffer.
// Keep the two passes separate and use strict FP32 throughout. Do not fuse
// multiply-adds or sample textures with a hardware interpolation filter.
cbuffer Parameters : register(b0) {
    uint srcWidth, srcHeight, width, height;
    uint xPitch, yPitch, wide, gamma;
};
StructuredBuffer<uint> source : register(t0);
StructuredBuffer<float> linearTable : register(t1);
StructuredBuffer<float> weightsX : register(t2);
StructuredBuffer<float> weightsY : register(t3);
StructuredBuffer<float4> intermediate : register(t4);
RWStructuredBuffer<float4> outputPixels : register(u0);

[numthreads(16, 16, 1)]
void horizontal(uint3 p : SV_DispatchThreadID) {
    if (p.x >= width || p.y >= srcHeight) return;
    uint offset = p.x * xPitch;
    uint first = p.y * srcWidth + (uint)weightsX[offset];
    uint count = (uint)weightsX[offset+1];
    precise float4 sum = 0;
    for (uint j = 0; j < count; ++j) {
        uint at = first + j;
        uint4 samples;
        if (wide) {
            uint a = source[2*at], b = source[2*at+1];
            samples = uint4(a & 65535, a >> 16, b & 65535, b >> 16);
        } else {
            uint v = source[at];
            samples = uint4(v & 255, (v >> 8) & 255, (v >> 16) & 255, v >> 24);
        }
        precise float3 rgb = float3(samples.xyz);
        if (gamma) rgb = float3(linearTable[samples.x], linearTable[samples.y], linearTable[samples.z]);
        precise float alpha = samples.w;
        precise float4 rgba = float4(rgb * alpha, alpha);
        sum += rgba * weightsX[offset+2+j];
    }
    outputPixels[p.y*width+p.x] = sum;
}

[numthreads(16, 16, 1)]
void vertical(uint3 p : SV_DispatchThreadID) {
    if (p.x >= width || p.y >= height) return;
    uint offset = p.y * yPitch;
    uint first = p.x + width * (uint)weightsY[offset];
    uint count = (uint)weightsY[offset+1];
    precise float4 sum = 0;
    for (uint j = 0; j < count; ++j)
        sum += intermediate[first+j*width] * weightsY[offset+2+j];
    outputPixels[p.y*width+p.x] = sum;
}
