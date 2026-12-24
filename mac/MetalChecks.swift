// SPDX-License-Identifier: GPL-3.0-only
#if TESTS
import Foundation

// Use odd dimensions and a non-page-aligned start to exercise both CPU
// edge regions as well as the shared portion. Compare final RGBA bytes.
func checkMetal() throws {
    let device=metalDeviceName().map {String(cString:$0)}
    for (wide,gamma) in [(false,false),(false,true),(true,false),(true,true)] {
        let large=device != nil && wide && gamma
        let w=large ? 2903:1031,h=large ? 1451:515,dw=381,dh=193
        let stride=wide ? 8:4
        let allocation=UnsafeMutablePointer<UInt8>.allocate(capacity:w*h*stride+16)
        defer {allocation.deallocate()}
        let src=allocation.advanced(by:16)
        for i in 0..<(w*h) {
            let p=src.advanced(by:i*stride)
            for c in 0..<3 {
                let v=i*(2*c+1)+73*c
                p[wide ? c*2:c]=UInt8(truncatingIfNeeded:v)
                if wide {p[c*2+1]=UInt8(truncatingIfNeeded:v>>8)}
            }
            p[stride-1]=255
            if wide {p[stride-2]=255}
        }
        func render(_ mode:Int32) throws -> Data {
            var result=Data(count:dw*dh*stride)
            let status=result.withUnsafeMutableBytes { (bytes:UnsafeMutableRawBufferPointer) -> Int32 in
                let out=bytes.bindMemory(to:UInt8.self).baseAddress!
                if wide {
                    return resizeRGBA16(src,Int32(w),Int32(h),out,Int32(dw),Int32(dh),gamma ? 1:0,mode)
                }
                return resizeRGBA(src,Int32(w),Int32(h),out,Int32(dw),Int32(dh),gamma ? 1:0,mode)
            }
            try expect(status==0,"Metal resize status")
            return result
        }
        let label="\(wide ? 16:8)-bit gamma=\(gamma)"
        let before=metalResizeCount()
        let reference=try render(2)
        try expect(metalResizeCount()==before,"CPU only")
        try expect(try render(1)==reference,"preferred GPU parity "+label)
        let eligible=device != nil && (wide || gamma)
        try expect(metalResizeCount()==before+(eligible ? 1:0),"preferred GPU routing "+label)
        let autoStart=metalResizeCount()
        try expect(try render(0)==reference,"automatic GPU parity "+label)
        let autoGPU=metalResizeCount()>autoStart
        // A single transparent pixel, even in the final partial page, must
        // force CPU processing of the whole frame.
        let tail=src.advanced(by:(w*h-1)*stride)
        for j in 0..<stride {tail[j]=0}
        let transparentStart=metalResizeCount()
        let transparent=try render(2)
        try expect(try render(1)==transparent && metalResizeCount()==transparentStart,"alpha fallback "+label)
        print("QA Metal \(device ?? "unavailable") \(label) byte parity OK, Auto GPU=\(autoGPU)")
    }
}
#endif
