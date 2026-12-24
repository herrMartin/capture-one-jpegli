// SPDX-License-Identifier: GPL-3.0-only
import Foundation
import CoreGraphics
import ImageIO
import UniformTypeIdentifiers
import Darwin

struct Problem: LocalizedError {
    let detail: String
    init(_ detail: String) { self.detail = detail }
    var errorDescription: String? { detail }
}
let fm = FileManager.default
let defaults = UserDefaults(suiteName: "local.c1jpegli.shared")!
let bridge = Bundle.main.bundleIdentifier == "local.c1jpegli.export"
let allowed = ["jpg","jpeg","tiff","tif","png","webp"]
let stage = "_C1-JPEGli-TIFF"
let resources = Bundle.main.resourceURL!

enum ResizeScale {
    static let presets = [1080,1440,1920,2048,2560,2880,3840,5120,6144,7680,8192]
    static let maximum = 65535
    static let defaultLimit = 8192

    static func stops(_ limit:Int) -> [Int] {
        Array(Set(presets.filter{$0<=limit} + [1,limit])).sorted()
    }
}

struct Settings: Codable {
    // Optional backing fields keep previously saved options2 records decodable.
    private var depth:Int?, avifEnabled:Bool?, qualityAVIF:Int?
    private var outputDepthAVIF:Int?, useFormatFolders:Bool?, resizeSliderLimit:Int?, resizeGPU:Int?
    var bits:Int {get{depth ?? 16} set{depth=newValue}}
    var avif:Bool {get{avifEnabled ?? false} set{avifEnabled=newValue}}
    var avifQuality:Int {get{qualityAVIF ?? 80} set{qualityAVIF=newValue}}
    var avifDepth:Int {get{outputDepthAVIF ?? 10} set{outputDepthAVIF=newValue}}
    var formatFolders:Bool {get{useFormatFolders ?? false} set{useFormatFolders=newValue}}
    var sliderLimit:Int {get{resizeSliderLimit ?? ResizeScale.defaultLimit} set{resizeSliderLimit=newValue}}
    // Keep these values in sync with Codec.h and the Capture One menu.
    // Older presets default to automatic selection.
    var gpuMode:Int {get{resizeGPU ?? 0} set{resizeGPU=newValue}}
    var sliderUpper:Int {max(sliderLimit,size)}
    var jpg=true, web=false, lossless=false, resize=false, gamma=false
    var jpegQuality=90, webQuality=72, size=1080, axis=0, direction=0
    var formats:[String] { (jpg ? ["jpg"] : []) + (web ? ["webp"] : []) + (avif ? ["avif"] : []) }
    static func formatLabel(_ ext:String)->String {ext=="webp" ? "WebP":ext.uppercased()}
    var title:String { formats.map(Self.formatLabel).joined(separator:" + ") }
    static func load(from store:UserDefaults=defaults) -> Settings {
        store.synchronize()
        if let d=store.data(forKey:"options2"), var s=try? JSONDecoder().decode(Self.self,from:d) {
            if !(0...2).contains(s.gpuMode) {s.gpuMode=0}
            return s
        }
        var s=Settings()
        let old=store.integer(forKey:"quality")
        if (1...100).contains(old){s.jpegQuality=old}
        return s
    }
    func validate() throws {
        guard jpg || web || avif else { throw Problem(tr("Wähle mindestens ein Ausgabeformat.","Select at least one output format.")) }
        guard (0...2).contains(gpuMode) else {throw Problem(tr("Ungültiger GPU-Modus.","Invalid GPU mode."))}
        guard (bits==8 || bits==16), (avifDepth==8 || avifDepth==10), (0...100).contains(avifQuality),
              (1...100).contains(jpegQuality), (0...100).contains(webQuality),
              (1...ResizeScale.maximum).contains(size), (1...ResizeScale.maximum).contains(sliderLimit),
              (0...3).contains(axis), (0...2).contains(direction)
        else {throw Problem(tr("Bitte Qualität und Zielgröße prüfen.","Check quality and target dimensions."))}
    }
    func save(to store:UserDefaults=defaults) throws {
        try validate()
        store.set(try JSONEncoder().encode(self),forKey:"options2")
        store.set(jpegQuality,forKey:"quality")
        store.synchronize()
    }
    func dimensions(_ w:Int,_ h:Int,_ orientation:Int) throws -> (Int,Int) {
        try validate()
        guard w>0,h>0,w<=160000000/h else {throw Problem(tr("Eingabe über 160 MP oder ungültig.","Input exceeds 160 MP or is invalid."))}
        let (width,height) = (5...8).contains(orientation) ? (h,w):(w,h)
        let basis=[width,height,max(width,height),min(width,height)][axis]
        var scale=resize ? Double(size)/Double(basis) : 1
        if direction==0 {scale=min(1,scale)}
        if direction==1 {scale=max(1,scale)}
        let x=max(1,Int((Double(w)*scale).rounded())), y=max(1,Int((Double(h)*scale).rounded()))
        let limit=(web || avif) ? 16383:65535
        guard x<=limit,y<=limit,x*y<=160000000 else {throw Problem(tr("Ausgabe zu groß. Maximal \(limit) px je Seite und 160 MP.","Output too large. Maximum \(limit) px per side and 160 MP."))}
        return (x,y)
    }
}
final class MemoryGate {
    static let shared=MemoryGate()
    private let cv=NSCondition()
    private var used=0
    let budget=Int(ProcessInfo.processInfo.physicalMemory/3)
    func withSpace<T>(_ bytes:Int, _ work:() throws -> T) throws -> T {
        guard bytes<=budget*2 else {throw Problem(tr("Zu wenig Speicher für diese Bildgröße.","Insufficient memory for this image size."))}
        cv.lock()
        while used>0 && used+bytes>budget {cv.wait()}
        used+=bytes
        cv.unlock()
        defer {cv.lock();used-=bytes;cv.broadcast();cv.unlock()}
        return try work()
    }
}
final class Pixels {
    let w:Int,h:Int,raw:UnsafeMutablePointer<UInt8>
    let wide:Bool
    let sourceBits:Int
    let colorSpace:CGColorSpace
    var strideBytes:Int {w*(wide ? 8:4)}
    var bitmapFlags:UInt32 {
        CGImageAlphaInfo.premultipliedLast.rawValue | (wide ? CGBitmapInfo.byteOrder16Little.rawValue:CGBitmapInfo.byteOrder32Big.rawValue)
    }
    init(_ width:Int,_ height:Int,_ use16:Bool,_ space:CGColorSpace,sourceBits:Int=8) throws {
        wide=use16;colorSpace=space
        self.sourceBits=sourceBits
        w=width; h=height
        guard let ptr=calloc(w*h,use16 ? 8:4) else {throw Problem(tr("Nicht genug Arbeitsspeicher.","Insufficient memory."))}
        raw=ptr.assumingMemoryBound(to:UInt8.self)
    }
    deinit {free(raw)}
    static func read(_ source:CGImageSource,_ w:Int,_ h:Int,_ tw:Int,_ th:Int,_ gamma:Bool,_ allow16:Bool=true,gpuMode:Int=0) throws -> Pixels {
        guard let image=CGImageSourceCreateImageAtIndex(source,0,[kCGImageSourceShouldCache:false] as CFDictionary),
              let space=image.colorSpace, image.width==w,image.height==h,
              space.model == .rgb || space.model == .indexed || space.model == .monochrome
        else {throw Problem(tr("Ein einzelnes RGB-Bild wählen.","Select a single RGB image."))}
        let wide=allow16 && image.bitsPerComponent>8
        let rgb=space.model == .rgb ? space : CGColorSpace(name:CGColorSpace.sRGB)!
        let rgba=try Pixels(w,h,wide,rgb,sourceBits:image.bitsPerComponent)
        guard let ctx=CGContext(data:rgba.raw,width:w,height:h,bitsPerComponent:wide ? 16:8,bytesPerRow:rgba.strideBytes,space:rgb,
                                bitmapInfo:rgba.bitmapFlags)
        else {throw Problem(tr("Farbraum konnte nicht verarbeitet werden.","Unable to process the color space."))}
        ctx.setBlendMode(.copy)
        ctx.draw(image,in:CGRect(x:0,y:0,width:w,height:h))
        guard CGImageSourceGetStatusAtIndex(source,0) == .statusComplete else {throw Problem(tr("Bild ist unvollständig.","Incomplete image."))}
        if w==tw && h==th {return rgba}
        let result=try Pixels(tw,th,wide,rgb,sourceBits:image.bitsPerComponent)
        let status = wide
            ? resizeRGBA16(rgba.raw,Int32(w),Int32(h),result.raw,Int32(tw),Int32(th),gamma ? 1:0,Int32(gpuMode))
            : resizeRGBA(rgba.raw,Int32(w),Int32(h),result.raw,Int32(tw),Int32(th),gamma ? 1:0,Int32(gpuMode))
        guard status==0
        else {throw Problem(tr("Skalierung fehlgeschlagen.","Resizing failed."))}
        return result
    }
    func writeWeb(_ url:URL,_ s:Settings) throws {
        if wide {
            let bytes=try Pixels(w,h,false,colorSpace)
            webPixels8(raw,bytes.raw,w*h)
            try bytes.writeWeb(url,s)
            return
        }
        var encoded:UnsafeMutablePointer<UInt8>?
        let n=makeWebP(raw,Int32(w),Int32(h),Int32(s.webQuality),s.lossless ? 1:0,&encoded)
        guard n>0,let p=encoded else {throw Problem(tr("WebP konnte nicht erstellt werden.","Could not create WebP."))}
        defer {releaseWebP(p)}
        try Data(bytesNoCopy:p,count:n,deallocator:.none).write(to:url,options:.withoutOverwriting)
    }
    func writeAvif(_ url:URL,_ quality:Int,_ depth:Int) throws {
        let png=url.appendingPathExtension("png")
        defer{try? fm.removeItem(at:png)}
        guard let ctx=CGContext(data:raw,width:w,height:h,bitsPerComponent:wide ? 16:8,bytesPerRow:strideBytes,space:colorSpace,bitmapInfo:bitmapFlags),
              let image=ctx.makeImage(),
              let dest=CGImageDestinationCreateWithURL(png as CFURL,UTType.png.identifier as CFString,1,nil)
        else {throw Problem(tr("PNG-Erstellung fehlgeschlagen.","PNG creation failed."))}
        CGImageDestinationAddImage(dest,image,nil)
        guard CGImageDestinationFinalize(dest) else {throw Problem(tr("PNG unvollständig.","Incomplete PNG."))}
        let handle=try FileHandle(forReadingFrom:png)
        defer {try? handle.close()}
        try handle.seek(toOffset:24)
        let header=try handle.read(upToCount:1)
        guard header?.first == (wide ? 16:8) else {throw Problem(tr("Ungültige PNG-Bittiefe.","Invalid PNG bit depth."))}
        _=try runAvif("avifenc",["--codec","aom","-d",String(depth),"-y","444","--qalpha","100","-q",String(quality),"-s","6","--no-overwrite",png.path,url.path])
    }
    func writeRGB(_ stream:FileHandle) throws {
        let maximum=wide ? 65535:255
        let components=wide ? 6:3
        try stream.write(contentsOf:Data("P6\n\(w) \(h)\n\(maximum)\n".utf8))
        let lines=min(64,h)
        let rgb=UnsafeMutablePointer<UInt8>.allocate(capacity:w*lines*components)
        defer {rgb.deallocate()}
        for y in stride(from:0,to:h,by:lines) {
            let count=w*min(lines,h-y)
            if wide {flattenWhite16(raw+strideBytes*y,rgb,count)}
            else {flattenWhite(raw+strideBytes*y,rgb,count)}
            try stream.write(contentsOf:Data(bytesNoCopy:rgb,count:components*count,deallocator:.none))
        }
    }
}
func runAvif(_ name:String,_ args:[String]) throws -> String {
    let p=Process(), pipe=Pipe()
    p.executableURL=resources.appendingPathComponent(name)
    p.arguments=["-j","2"]+args
    p.standardOutput=pipe;p.standardError=pipe
    try p.run()
    let timeout=watchdog(p,240)
    defer {timeout.cancel()}
    let report=String(decoding:pipe.fileHandleForReading.readDataToEndOfFile(),as:UTF8.self)
    p.waitUntilExit()
    guard p.terminationStatus==0 else {throw Problem(name+" "+report)}
    return report
}
func jpeg(_ input:URL,_ output:URL,_ pixels:Pixels?,_ quality:Int) throws {
    let p=Process(), pipe=Pipe()
    p.executableURL=resources.appendingPathComponent("cjpegli")
    p.arguments=[pixels==nil ? input.path:"-",output.path,"-q",String(quality),"-p","2","--chroma_subsampling=444","--quiet"]
    p.standardOutput=FileHandle.nullDevice
    p.standardError=FileHandle.nullDevice
    if pixels != nil {p.standardInput=pipe}
    try p.run()
    let timeout=watchdog(p,240)
    defer {timeout.cancel()}
    do {if let image=pixels {try image.writeRGB(pipe.fileHandleForWriting)}}
    catch {try? pipe.fileHandleForWriting.close();p.waitUntilExit();throw error}
    try? pipe.fileHandleForWriting.close()
    p.waitUntilExit()
    guard p.terminationStatus==0 else {throw Problem(tr("JPEGli konnte die Datei nicht kodieren.","JPEGli could not encode the file."))}
}

// Keep at most two ExifTool sessions alive per batch. A complete status
// marker is required before either output is allowed to leave staging.
private final class MetadataWorker {
    let process=Process(), input=Pipe(), output=Pipe()
    var sequence=0
    init() throws {
        process.executableURL=URL(fileURLWithPath:"/usr/bin/perl")
        process.arguments=[resources.appendingPathComponent("exiftool").path,"-config","","-stay_open","True","-@","-"]
        process.standardInput=input;process.standardOutput=output;process.standardError=FileHandle.nullDevice
        try process.run()
    }
    func copy(_ source:URL,_ dest:URL) throws {
        sequence+=1
        let key="jpegli\(sequence)="
        let args=["-overwrite_original","-TagsFromFile",source.path,"-all:all","-ICC_Profile","-XMP","-IPTC",
                  "-TagsFromFile","@","-EXIF:ExifImageWidth<ImageWidth","-EXIF:ExifImageHeight<ImageHeight",
                  dest.path,"-echo3",key+"$"+"{status}","-execute\(sequence)",""]
        let p=process
        let timeout=watchdog(p,90)
        defer {timeout.cancel()}
        try input.fileHandleForWriting.write(contentsOf:Data(args.joined(separator:"\n").utf8))
        var bytes=Data()
        let end=Data("{ready\(sequence)}\n".utf8)
        while bytes.range(of:end)==nil {
            let block=output.fileHandleForReading.availableData
            guard !block.isEmpty,bytes.count<1048576 else {throw Problem(tr("ExifTool wurde unterbrochen.","ExifTool stopped unexpectedly."))}
            bytes.append(block)
        }
        guard String(decoding:bytes,as:UTF8.self).split(separator:"\n").contains(Substring(key+"0")) else {
            throw Problem(tr("Metadaten konnten nicht übertragen werden.","Could not transfer metadata."))
        }
    }
    deinit {
        try? input.fileHandleForWriting.write(contentsOf:Data("-stay_open\nFalse\n".utf8))
        try? input.fileHandleForWriting.close()
    }
}
func watchdog(_ p:Process,_ seconds:Int)->DispatchSourceTimer {
    let timer=DispatchSource.makeTimerSource(queue:.global())
    timer.schedule(deadline:.now()+Double(seconds))
    timer.setEventHandler{if p.isRunning {p.terminate()}}
    timer.resume()
    return timer
}
final class MetadataPool {
    private let slots=DispatchSemaphore(value:2), lock=NSLock()
    private var idle=[MetadataWorker]()
    func copy(_ source:URL,_ dest:URL) throws {
        guard ![source,dest].contains(where:{$0.path.rangeOfCharacter(from:.newlines) != nil}) else {
            throw Problem(tr("Zeilenumbrüche im Dateipfad werden nicht unterstützt.","File paths cannot contain line breaks."))
        }
        slots.wait();defer{slots.signal()}
        lock.lock();let existing=idle.popLast();lock.unlock()
        let worker=try existing ?? MetadataWorker()
        try worker.copy(source,dest)
        lock.lock();idle.append(worker);lock.unlock()
    }
}

func dimensions(_ source:CGImageSource) throws -> (Int,Int,Int) {
    guard CGImageSourceGetCount(source)==1,
          let info=CGImageSourceCopyPropertiesAtIndex(source,0,nil) as? [String:Any],
          let w=info[kCGImagePropertyPixelWidth as String] as? Int,
          let h=info[kCGImagePropertyPixelHeight as String] as? Int,
          info[kCGImagePropertyColorModel as String] as? String != "CMYK"
    else {throw Problem(tr("Bitte ein einzelnes lesbares RGB-Bild wählen.","Select a single readable RGB image."))}
    return (w,h,info[kCGImagePropertyOrientation as String] as? Int ?? 1)
}

func verify(_ file:URL,_ w:Int,_ h:Int,_ full:Bool,avifDepth:Int?=nil) throws {
    if file.pathExtension=="avif" {
        let fields=try runAvif("avifdec",["--info",file.path]).split(separator:"\n").map {
            String($0).replacingOccurrences(of:" ",with:"").replacingOccurrences(of:"*",with:"")
        }
        let expectedDepths=avifDepth.map{["BitDepth:\($0)"]} ?? ["BitDepth:8","BitDepth:10"]
        guard fields.contains("Resolution:\(w)x\(h)"),expectedDepths.contains(where:fields.contains),fields.contains("Format:YUV444")
        else {throw Problem(tr("AVIF-Prüfung fehlgeschlagen.","AVIF verification failed."))}
        return
    }
    guard let src=CGImageSourceCreateWithURL(file as CFURL,nil) else {throw Problem(tr("Ausgabe nicht lesbar.","Cannot read output."))}
    let (x,y,_)=try dimensions(src)
    guard x==w,y==h,CGImageSourceGetStatus(src) == .statusComplete else {throw Problem(tr("Bildmaße oder Dateistatus fehlerhaft.","Invalid dimensions or file status."))}
    let web=file.pathExtension=="webp"
    let bytes=try Data(contentsOf:file,options:.mappedIfSafe)
    guard bytes.count>12 else {throw Problem(tr("Ausgabe unvollständig.","Output incomplete."))}
    if web {
        let n=bytes[4..<8].enumerated().reduce(0){$0+(Int($1.element) << (8*$1.offset))}
        guard bytes.starts(with:Data("RIFF".utf8)),n+8==bytes.count,bytes[8..<12]==Data("WEBP".utf8) else {throw Problem(tr("WebP unvollständig.","Incomplete WebP."))}
        if full {
            let ok=bytes.withUnsafeBytes {buf in fullWebP(buf.bindMemory(to:UInt8.self).baseAddress,buf.count,Int32(x),Int32(y))}
            guard ok==1 else {throw Problem(tr("WebP-Prüfung fehlgeschlagen.","WebP verification failed."))}
        }
    } else {
        guard bytes.suffix(2).elementsEqual([255,217]) else {throw Problem(tr("JPEG unvollständig.","Incomplete JPEG."))}
        if full {
            guard let img=CGImageSourceCreateImageAtIndex(src,0,[kCGImageSourceShouldCacheImmediately:true] as CFDictionary),
                  img.width==w,img.height==h,CGImageSourceGetStatusAtIndex(src,0) == .statusComplete
            else {throw Problem(tr("JPEG-Prüfung fehlgeschlagen.","JPEG verification failed."))}
        }
    }
}

struct Job {
    let settings:Settings
    var folder:URL?=nil
    var suffix=""
    var replace=false
    var export=false
    let metadata=MetadataPool()
    static let publish=NSLock()
    func destination(_ file:URL) -> URL {
        let parent=file.deletingLastPathComponent()
        return export ? parent.deletingLastPathComponent() : (folder ?? parent)
    }
    func targets(_ file:URL,_ number:Int=0) -> [URL] {
        let dir=destination(file)
        let stem=file.deletingPathExtension().lastPathComponent+suffix+(number==0 ? "" : " (\(number))")
        return settings.formats.map { format in
            let ext=file.pathExtension.lowercased()
            if replace && suffix.isEmpty && (format==ext || (format=="jpg" && ext=="jpeg")) {return file}
            let targetDir=settings.formatFolders ? dir.appendingPathComponent(Settings.formatLabel(format),isDirectory:true):dir
            return targetDir.appendingPathComponent(stem+"."+format)
        }
    }
    func preflight(_ files:[URL]) throws {
        try settings.validate()
        guard !suffix.contains("/"),!suffix.contains(":"),suffix.rangeOfCharacter(from:.newlines)==nil else {throw Problem(tr("Ungültiger Namenszusatz.","Invalid filename suffix."))}
        if !replace {return}
        guard folder==nil,!export,!settings.formatFolders else {throw Problem(tr("Ersetzen ist nur direkt im Quellordner möglich.","Replacement requires saving directly in the source folder."))}
        var names=Set<String>()
        for file in files {
            for target in targets(file) {
                guard names.insert(target.path.lowercased()).inserted,
                      target.path==file.path || !Self.exists(target)
                else {throw Problem(tr("Zielname belegt. Bitte Zusatz ändern oder Kopien erstellen.","Output name taken. Change the suffix or create copies."))}
            }
        }
    }
    private static func exists(_ url:URL) -> Bool {
        var attributes=stat()
        return lstat(url.path,&attributes)==0
    }
    private func checkFormatFolders(_ targets:[URL],create:Bool) throws {
        guard settings.formatFolders else {return}
        for dir in targets.map({$0.deletingLastPathComponent()}) {
            if create && !Self.exists(dir) {
                do {try fm.createDirectory(at:dir,withIntermediateDirectories:false)}
                catch {if !Self.exists(dir) {throw error}}
            }
            let info=try URL(fileURLWithPath:dir.path).resourceValues(forKeys:[.isDirectoryKey,.isSymbolicLinkKey])
            guard info.isDirectory==true,info.isSymbolicLink != true else {
                throw Problem(tr("Ungültiger Formatordner: \(dir.lastPathComponent)","Invalid format folder: \(dir.lastPathComponent)"))
            }
        }
    }
    func convert(_ file:URL) throws -> [URL] {
        try preflight([file])
        let sourceDir=file.deletingLastPathComponent()
        let ext=file.pathExtension.lowercased()
        guard allowed.contains(ext),file.isFileURL else {throw Problem(tr("Unbekannter Dateityp.","Unknown file type."))}
        if export {
            let dirInfo=try sourceDir.resourceValues(forKeys:[.isSymbolicLinkKey])
            guard sourceDir.lastPathComponent==stage,["tif","tiff"].contains(ext),dirInfo.isSymbolicLink != true
            else {throw Problem(tr("Nur temporäre TIFFs im Unterordner ","Only use temporary TIFFs in the ")+stage+tr(" verwenden."," subfolder."))}
        }
        let keys:Set<URLResourceKey>=[.contentModificationDateKey,.fileSizeKey,.isRegularFileKey,.isSymbolicLinkKey,.fileResourceIdentifierKey]
        let old=try file.resourceValues(forKeys:keys)
        guard old.isRegularFile==true,old.isSymbolicLink != true,
              let source=CGImageSourceCreateWithURL(file as CFURL,nil),
              let uti=CGImageSourceGetType(source) as String?,
              !export || uti==UTType.tiff.identifier else {throw Problem(tr("Bild nicht lesbar oder verknüpft.","Unreadable or linked image."))}
        let (w,h,orientation)=try dimensions(source)
        let (tw,th)=try settings.dimensions(w,h,orientation)
        let scaled=w != tw || h != th
        let gamma=settings.gamma && scaled
        let allow16=export || settings.bits==16
        let wideAVIF=settings.avif && settings.avifDepth==10
        let allow16Main=allow16 || (wideAVIF && !settings.jpg && !settings.web)
        let properties=CGImageSourceCopyPropertiesAtIndex(source,0,nil) as? [String:Any]
        let wide=(allow16Main || wideAVIF) && ((properties?[kCGImagePropertyDepth as String] as? Int) ?? 16)>8
        let sourceCost=wide ? (scaled ? 34:18):(gamma ? 26:10)
        let targetCost=(wide ? (scaled ? 46:31):(gamma ? 38:23))+(settings.avif ? 80:0)+(wide && !allow16Main ? 4:0)
        let reserve=w*h*sourceCost+tw*th*targetCost+32*1024*1024
        let base=targets(file)
        try checkFormatFolders(base,create:true)
        let temp=zip(base,settings.formats).map{u,ext in u.deletingLastPathComponent().appendingPathComponent(".jpegli-"+UUID().uuidString+"."+ext)}
        defer {for f in temp {try? fm.removeItem(at:f)}}
        try MemoryGate.shared.withSpace(reserve) {
            try autoreleasepool {
                let direct = !scaled && !settings.web && !settings.avif && uti==UTType.jpeg.identifier
                let pixels = direct ? nil : try Pixels.read(source,w,h,tw,th,gamma,allow16Main,gpuMode:settings.gpuMode)
                if settings.jpg {try jpeg(file,temp[0],pixels,settings.jpegQuality)}
                if settings.web {try pixels!.writeWeb(temp[settings.jpg ? 1:0],settings)}
                let avifDepth=settings.avif ? (pixels!.sourceBits<=8 ? 8:settings.avifDepth):nil
                if let depth=avifDepth {
                    // A 10-bit AVIF keeps the original precision, even if JPG and
                    // WebP use the independent standalone working-depth setting.
                    let avifPixels=depth==10 && !pixels!.wide ? try Pixels.read(source,w,h,tw,th,gamma,gpuMode:settings.gpuMode):pixels!
                    try avifPixels.writeAvif(temp.last!,settings.avifQuality,depth)
                }
                for f in temp {
                    try metadata.copy(file,f)
                    try verify(f,tw,th,replace || export,avifDepth:avifDepth)
                    if let date=old.contentModificationDate {try fm.setAttributes([.modificationDate:date],ofItemAtPath:f.path)}
                }
            }
        }
        Self.publish.lock();defer{Self.publish.unlock()}
        try checkFormatFolders(base,create:false)
        var result=base,n=0
        while !replace && result.contains(where:Self.exists) {
            n+=1
            guard n<=9999 else {throw Problem(tr("Kein freier Name im Zielordner.","No available output name."))}
            result=targets(file,n)
        }
        // Check a fresh URL so Foundation cannot return cached file attributes.
        let now=try URL(fileURLWithPath:file.path).resourceValues(forKeys:keys)
        guard old.contentModificationDate==now.contentModificationDate,old.fileSize==now.fileSize,
              now.isSymbolicLink != true,now.isRegularFile==true,
              old.fileResourceIdentifier?.isEqual(now.fileResourceIdentifier)==true
        else {throw Problem(tr("Quelldatei geändert. Original bleibt erhalten.","Source changed. Original preserved."))}
        var published=[URL]()
        do {
            for (f,dest) in zip(temp,result) where dest.path != file.path {
                try fm.moveItem(at:f,to:dest)
                published.append(dest)
            }
        } catch {
            for dest in published {try? fm.removeItem(at:dest)}
            throw error
        }
        if replace || export {
            guard result.allSatisfy({fm.fileExists(atPath:$0.path)}) else {throw Problem(tr("Ausgabe fehlt. Original bleibt erhalten.","Output missing. Original preserved."))}
            if let i=result.firstIndex(where:{$0.path==file.path}) {
                let backup="JPEGli-Original-"+UUID().uuidString+"."+file.pathExtension
                _=try fm.replaceItemAt(file,withItemAt:temp[i],backupItemName:backup,options:[.withoutDeletingBackupItem,.usingNewMetadataOnly])
                try fm.trashItem(at:sourceDir.appendingPathComponent(backup),resultingItemURL:nil)
            } else {try fm.trashItem(at:file,resultingItemURL:nil)}
        }
        return result
    }
}
final class Batch {
    static let workers=max(1,min(10,(ProcessInfo.processInfo.activeProcessorCount*2+2)/3))
    private let queue=OperationQueue()
    private let lock=NSLock()
    private(set) var count=0,bytesIn:Int64=0,bytesOut:Int64=0
    private(set) var errors=[String]()
    private(set) var last:URL?
    private var stopped=false
    var cancelled:Bool {lock.lock();defer{lock.unlock()};return stopped}
    func stop(){lock.lock();stopped=true;lock.unlock()}
    func run(_ files:[URL],_ job:Job,_ tick:@escaping (Int,String)->Void) {
        queue.maxConcurrentOperationCount=job.settings.avif ? min(2,Self.workers):Self.workers
        queue.qualityOfService = .userInitiated
        for file in files {
            queue.addOperation {
                if self.cancelled {return}
                autoreleasepool {
                    let before=(try? file.resourceValues(forKeys:[.fileSizeKey]).fileSize) ?? 0
                    do {
                        let paths=try job.convert(file)
                        let after=paths.reduce(Int64(0)){$0+Int64((try? $1.resourceValues(forKeys:[.fileSizeKey]).fileSize) ?? 0)}
                        self.lock.lock()
                        self.bytesIn+=Int64(before);self.bytesOut+=after
                        self.last=job.destination(file)
                    } catch {
                        self.lock.lock()
                        self.errors.append(file.lastPathComponent+" – "+error.localizedDescription)
                    }
                    self.count+=1
                    tick(self.count,file.lastPathComponent)
                    self.lock.unlock()
                }
            }
        }
        queue.waitUntilAllOperationsAreFinished()
    }
}
