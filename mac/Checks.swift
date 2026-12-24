// SPDX-License-Identifier: GPL-3.0-only
// CI only. No user photographs, persistent options or production output folders.
import AppKit
import SwiftUI
import UniformTypeIdentifiers
import ImageIO

func expect(_ ok:Bool,_ what:String) throws {
    if !ok {throw Problem("QA failure: "+what)}
}
func makeImage(_ path:URL,_ w:Int,_ h:Int,_ type:UTType) throws {
    let png=type == .png
    let ctx=CGContext(data:nil,width:w,height:h,bitsPerComponent:8,bytesPerRow:4*w,
                      space:CGColorSpace(name:CGColorSpace.sRGB)!,
                      bitmapInfo:png ? CGImageAlphaInfo.premultipliedLast.rawValue:CGImageAlphaInfo.noneSkipLast.rawValue)!
    let p=ctx.data!.assumingMemoryBound(to:UInt8.self)
    for y in 0..<h {
        for x in 0..<w {
            let i=(y*w+x)*4
            if png && x<w/2 {continue}
            p[i]=UInt8(x*215/w+((x*y)%37))
            p[i+1]=UInt8(y*225/h)
            p[i+2]=UInt8((x+y)%247)
            p[i+3]=255
        }
    }
    let dest=CGImageDestinationCreateWithURL(path as CFURL,type.identifier as CFString,1,nil)!
    let props=[kCGImagePropertyTIFFDictionary:[kCGImagePropertyTIFFArtist:"JPEGli CI"]] as CFDictionary
    CGImageDestinationAddImage(dest,ctx.makeImage()!,props)
    try expect(CGImageDestinationFinalize(dest),"test fixture")
}

@main struct Checks {
    @MainActor static func main() {
        signal(SIGPIPE,SIG_IGN)
        do {try run()} catch {
            print("QA ERROR",error.localizedDescription,error)
            exit(1)
        }
    }
    @MainActor static func run() throws {
        try checkMetal()
        let testSuite="local.c1jpegli.qa."+UUID().uuidString
        let testStore=UserDefaults(suiteName:testSuite)!
        defer {testStore.removePersistentDomain(forName:testSuite)}
        testStore.set("de",forKey:"language")
        var savedPreset=Settings()
        savedPreset.bits=8;savedPreset.avifQuality=71
        try savedPreset.save(to:testStore)
        // Simulate 1.4 with a real options2 record that lacks the new key.
        let migrated=Settings.load(from:testStore)
        try expect(migrated.gpuMode==0 && migrated.bits==8 && migrated.avifQuality==71,"legacy GPU default")
        for mode in [1,2,0] {
            savedPreset.gpuMode=mode
            try savedPreset.save(to:testStore)
            try expect(Settings.load(from:testStore).gpuMode==mode,"GPU mode persistence")
        }
        savedPreset.gpuMode=3
        var invalidMode=false
        do {try savedPreset.save(to:testStore)} catch {invalidMode=true}
        try expect(invalidMode && Settings.load(from:testStore).gpuMode==0,"reject invalid GPU mode on save")
        testStore.set(try JSONEncoder().encode(savedPreset),forKey:"options2")
        let recovered=Settings.load(from:testStore)
        try expect(recovered.gpuMode==0 && recovered.bits==8 && recovered.avifQuality==71,"invalid stored GPU mode recovery")
        for (key,value) in [("formats","7"),("avifDepth","8"),("webQuality","67"),("axis","2"),
                            ("size","933"),("resize","1"),("direction","2"),("gamma","1"),("formatFolders","1"),
                            ("lossless","1"),("sliderLimit","500"),("gpuMode","1"),("jpegQuality","96")] {
            try expect(PresetCommand.run(["--preset-set",key,value],store:testStore)==0,"write script setting "+key)
        }
        let scriptPreset=Settings.load(from:testStore)
        let readBack=PresetCommand.report(scriptPreset,english:false)
        try expect(readBack=="de\n7\n96\n67\n1\n71\n8\n1\n2\n933\n2\n1\n1\n500\n1","script preset round trip")
        try expect(scriptPreset.bits==8 && testStore.string(forKey:"language")=="de","script preserves unrelated settings")
        try expect(PresetCommand.run(["/tmp/--preset-set","size","5"],store:testStore)==nil,"file paths are not preset commands")
        for (key,value) in [("formats","0"),("gamma","2"),("size","0"),("jpegQuality","101"),("precision","8"),("avifDepth","10; open"),
                            ("gpuMode","-1"),("gpuMode","3"),("gpuMode","1.5"),("gpuMode","GPU")] {
            var rejected=false
            do {_=try PresetCommand.updated(scriptPreset,key,value)} catch {rejected=true}
            try expect(rejected,"script rejects invalid "+key)
        }
        print("QA Capture One Scripts menu preset validation and isolated round trip OK")
        let root=fm.temporaryDirectory.appendingPathComponent("JPEGli-QA-"+UUID().uuidString)
        try fm.createDirectory(at:root,withIntermediateDirectories:false)
        defer {try? fm.removeItem(at:root)}
        let png=root.appendingPathComponent("München ä.png")
        let jpg=root.appendingPathComponent("Landscape.jpg")
        let tif=root.appendingPathComponent("Portrait.tif")
        try makeImage(png,600,800,.png)
        try makeImage(jpg,1600,1000,.jpeg)
        try makeImage(tif,1000,1600,.tiff)
        let wideFile=root.appendingPathComponent("Ramp.tif")
        let wideSpace=CGColorSpace(name:CGColorSpace.sRGB)!
        let ctx=CGContext(data:nil,width:256,height:256,bitsPerComponent:16,bytesPerRow:2048,space:wideSpace,
                          bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder16Little.rawValue)!
        let ptr=ctx.data!.assumingMemoryBound(to:UInt16.self)
        for i in 0..<65536 {
            ptr[4*i]=UInt16(i);ptr[4*i+1]=UInt16(65535-i);ptr[4*i+2]=12345;ptr[4*i+3]=65535
        }
        let dest=CGImageDestinationCreateWithURL(wideFile as CFURL,UTType.tiff.identifier as CFString,1,nil)!
        CGImageDestinationAddImage(dest,ctx.makeImage()!,nil)
        try expect(CGImageDestinationFinalize(dest),"16-bit TIFF fixture")
        let wideSource=CGImageSourceCreateWithURL(wideFile as CFURL,nil)!
        let wide=try Pixels.read(wideSource,256,256,256,256,false)
        try expect(wide.wide,"lost TIFF depth")
        var rgb=[UInt8](repeating:0,count:65536*6)
        flattenWhite16(wide.raw,&rgb,65536)
        for i in 0..<65536 {
            try expect(Int(rgb[i*6])*256+Int(rgb[i*6+1])==i,"16-bit PPM samples")
        }
        let narrow=try Pixels.read(wideSource,256,256,256,256,false,false)
        try expect(!narrow.wide,"8-bit processing")
        var high=Settings()
        high.web=true;high.avif=true;high.gamma=true;high.resize=true;high.size=129
        #if CROSS_HOST
        var grouped=high
        grouped.formatFolders=true
        print("QA Intel host only, 65536 TIFF levels and 8-bit switch OK. arm64 encoder tests not run.")
        #else
        high.gpuMode=2
        let cpuStart=metalResizeCount()
        let triple=try Job(settings:high).convert(wideFile)
        try expect(metalResizeCount()==cpuStart,"CPU-only export used Metal")
        try expect(triple.count==3,"three formats")
        for file in triple {try verify(file,129,129,true,avifDepth:10)}
        print("QA 65536 TIFF levels, 8-bit switch, 16-bit gamma resize and 10-bit AVIF 4:4:4 with JPG and WebP OK")
        var only=Settings()
        only.jpg=false;only.avif=true;only.bits=8;only.avifQuality=75;only.avifDepth=10
        let saved=try JSONDecoder().decode(Settings.self,from:JSONEncoder().encode(only))
        try expect(saved.bits==8 && saved.avifQuality==75 && saved.avifDepth==10 && saved.formats==["avif"],"AVIF settings round trip")
        let single=try Job(settings:saved,suffix:"-single").convert(png)
        try expect(single.count==1 && single[0].pathExtension=="avif","AVIF only")
        try verify(single[0],600,800,true,avifDepth:8)
        let keptDepth=try Job(settings:saved,suffix:"-deep").convert(wideFile)
        try verify(keptDepth[0],256,256,true,avifDepth:10)
        only.bits=16;only.avifDepth=8
        let reducedDepth=try Job(settings:only,suffix:"-8").convert(wideFile)
        try verify(reducedDepth[0],256,256,true,avifDepth:8)
        var separate=high
        separate.bits=8;separate.gpuMode=1
        let reducedWorking=try Job(settings:separate,suffix:"-separate").convert(wideFile)
        try verify(reducedWorking.last!,129,129,true,avifDepth:10)
        let avifReference=try Data(contentsOf:triple.last!)
        try expect(try Data(contentsOf:reducedWorking.last!)==avifReference,"10-bit AVIF retains deep working path")
        var s=Settings()
        s.web=true;s.resize=true;s.size=360;s.jpegQuality=85
        let formats=Job(settings:s)
        let pair=try formats.convert(png)
        try expect(pair.count==2,"two outputs")
        try verify(pair[0],360,480,true)
        try verify(pair[1],360,480,true)
        let alpha=try Pixels.read(CGImageSourceCreateWithURL(pair[1] as CFURL,nil)!,360,480,360,480,false)
        try expect(alpha.raw[3]==0 && alpha.raw[4*350+3]==255,"WebP alpha")
        let white=try Pixels.read(CGImageSourceCreateWithURL(pair[0] as CFURL,nil)!,360,480,360,480,false)
        try expect(white.raw[0]>245 && white.raw[1]>245 && white.raw[2]>245,"white JPEG matte")
        let next=try formats.convert(png)
        try expect(next[0].lastPathComponent.hasSuffix("(1).jpg") && next[1].lastPathComponent.hasSuffix("(1).webp"),"shared numbering")
        s.axis=1;s.gamma=true;s.lossless=true;s.jpg=false;s.size=200
        let lossless=try Job(settings:s,suffix:"-lossless").convert(pair[1])
        try verify(lossless[0],150,200,true)
        let webData=try Data(contentsOf:lossless[0])
        try expect(webData.range(of:Data("VP8L".utf8)) != nil,"lossless bitstream")
        s.direction=1
        try expect(try s.dimensions(600,800,1)==(600,800),"enlarge only")
        s.direction=2
        try expect(try s.dimensions(600,800,6)==(200,267),"rotated input")
        s.axis=2;s.size=437
        try expect(try s.dimensions(600,800,1)==(328,437),"portrait long edge")
        try expect(try s.dimensions(800,600,6)==(437,328),"rotated long edge")
        s.axis=3
        try expect(try s.dimensions(600,800,1)==(437,583),"portrait short edge")
        try expect(try s.dimensions(800,600,6)==(583,437),"rotated short edge")
        try expect(try s.dimensions(600,600,1)==(437,437),"square short edge")
        s.sliderLimit=3840;s.size=9601
        try s.validate()
        try expect(s.sliderUpper==9601 && ResizeScale.stops(s.sliderUpper).last==9601,"custom target expands slider")
        let slider=try JSONDecoder().decode(Settings.self,from:JSONEncoder().encode(s))
        try expect(slider.sliderLimit==3840 && slider.size==9601,"slider limit and custom target round trip")
        try expect(ResizeScale.stops(3840)==[1,1080,1440,1920,2048,2560,2880,3840],"visible slider stops")
        try expect(ResizeScale.stops(500)==[1,500] && ResizeScale.stops(1)==[1],"pixel-range endpoints below first preset")
        let legacy=try JSONDecoder().decode(Settings.self,from:Data("""
            {"jpg":true,"web":false,"lossless":false,"resize":true,"gamma":false,"jpegQuality":90,"webQuality":72,"size":1440,"axis":1,"direction":0}
            """.utf8))
        try expect(legacy.avifDepth==10 && !legacy.formatFolders && legacy.sliderLimit==8192 && legacy.axis==1,"legacy options")
        print("QA dimensions, alpha, dual output, gamma, WebP input, lossless and collisions OK")
        let bad=root.appendingPathComponent("Broken.png")
        try Data("broken".utf8).write(to:bad)
        var rejected=false
        do {_=try Job(settings:s,replace:true).convert(bad)} catch {rejected=true}
        try expect(rejected && fm.fileExists(atPath:bad.path),"corrupt input preserved")
        let stageDir=root.appendingPathComponent(stage)
        try fm.createDirectory(at:stageDir,withIntermediateDirectories:false)
        let groupedRoot=root.appendingPathComponent("Grouped")
        try fm.createDirectory(at:groupedRoot,withIntermediateDirectories:false)
        var grouped=high;grouped.formatFolders=true;grouped.gpuMode=1
        let grouping=Job(settings:grouped,folder:groupedRoot)
        let groupResult=try grouping.convert(wideFile)
        for (cpu,preferred) in zip(triple,groupResult) {
            let baseline=try Data(contentsOf:cpu)
            try expect(try Data(contentsOf:preferred)==baseline,"CPU and GPU preference differ for "+cpu.pathExtension)
        }
        print("QA CPU-only vs GPU preference, byte-identical JPG, WebP and 10-bit AOM AVIF 4:4:4 OK")
        try expect(groupResult.map{$0.deletingLastPathComponent().lastPathComponent}==["JPG","WebP","AVIF"],"format directories")
        let groupNext=try grouping.convert(wideFile)
        try expect(groupNext.allSatisfy{$0.deletingPathExtension().lastPathComponent.hasSuffix(" (1)") && fm.fileExists(atPath:$0.path)},"grouped collisions")
        try expect(fm.fileExists(atPath:wideFile.path),"grouped standalone preserves original")
        let linked=root.appendingPathComponent("Linked")
        try fm.createDirectory(at:linked,withIntermediateDirectories:false)
        try fm.createSymbolicLink(at:linked.appendingPathComponent("JPG"),withDestinationURL:root)
        var blocked=false
        do {_=try Job(settings:grouped,folder:linked).convert(wideFile)} catch {blocked=true}
        try expect(blocked && fm.fileExists(atPath:wideFile.path),"linked format directory rejected")
        let stagedGrouped=stageDir.appendingPathComponent("Grouped.tif")
        try fm.copyItem(at:wideFile,to:stagedGrouped)
        let deliveredGrouped=try Job(settings:grouped,export:true).convert(stagedGrouped)
        try expect(deliveredGrouped.allSatisfy{$0.deletingLastPathComponent().deletingLastPathComponent().path==root.path}
                   && !fm.fileExists(atPath:stagedGrouped.path),"Capture One creates format folders beside staging")
        let wideTemp=stageDir.appendingPathComponent("CaptureOne16.tif")
        try fm.copyItem(at:wideFile,to:wideTemp)
        high.bits=8;high.gpuMode=scriptPreset.gpuMode
        let automatic=try Job(settings:high,export:true).convert(wideTemp)
        let reference=try Data(contentsOf:triple[0])
        try expect(automatic.count==3 && !fm.fileExists(atPath:wideTemp.path),"16-bit Capture One triple output")
        let actual=try Data(contentsOf:automatic[0])
        try expect(actual==reference,"recipe depth must override standalone depth")
        try verify(automatic.last!,129,129,true,avifDepth:10)
        let badTemp=stageDir.appendingPathComponent("Unreadable.tif")
        try Data("invalid".utf8).write(to:badTemp)
        do {_=try Job(settings:high,export:true).convert(badTemp)} catch {}
        try expect(fm.fileExists(atPath:badTemp.path),"preserve broken staged TIFF")
        print("QA AVIF alone, settings, Capture One 16-bit recipe override and damaged TIFF protection OK")
        let temp=stageDir.appendingPathComponent("CaptureOne.tif")
        try fm.copyItem(at:tif,to:temp)
        let delivered=try Job(settings:formats.settings,export:true).convert(temp)
        for f in delivered {try verify(f,360,576,true)}
        try expect(!fm.fileExists(atPath:temp.path),"Capture One cleanup")
        let tool=Process(),response=Pipe()
        tool.executableURL=URL(fileURLWithPath:"/usr/bin/perl")
        tool.arguments=[resources.appendingPathComponent("exiftool").path,"-s3","-Artist","-ExifImageWidth","-ExifImageHeight"]+delivered.map{$0.path}
        tool.standardOutput=response
        try tool.run()
        let tags=String(decoding:response.fileHandleForReading.readDataToEndOfFile(),as:UTF8.self)
        tool.waitUntilExit()
        try expect(tags.components(separatedBy:"JPEGli CI").count==3 && tags.contains("360") && tags.contains("576"),"metadata "+tags)
        let replace=root.appendingPathComponent("Replace.jpg")
        try fm.copyItem(at:jpg,to:replace)
        let replaced=try Job(settings:formats.settings,replace:true).convert(replace)
        try expect(replaced[0].path==replace.path,"replace")
        for f in replaced {try verify(f,360,225,true)}
        print("QA protected input, dual replacement, metadata and Capture One temporary TIFF OK")
        #endif
        for useEnglish in [true,false] {
            Language.english=useEnglish
            var invalid=Settings()
            invalid.jpg=false
            do {try invalid.validate();throw Problem("Accepted empty settings")} catch {
                try expect(error.localizedDescription==(useEnglish ? "Select at least one output format.":"Wähle mindestens ein Ausgabeformat."),"language")
            }
        }
        print("QA localized validation OK")
        let urls=[png,jpg,tif]
        let app=NSApplication.shared
        app.setActivationPolicy(.accessory)
        let delegate=Delegate()
        let board=NSPasteboard.withUniqueName()
        board.writeObjects(urls as [NSURL])
        var message:NSString?
        delegate.exportImages(board,userData:nil,error:&message)
        try expect(message==nil && delegate.model.selection.count==3,"Finder selection")
        board.releaseGlobally()
        let selectors=(Bundle.main.object(forInfoDictionaryKey:"NSServices") as? [[String:Any]])?.first
        try expect(selectors?["NSMessage"] as? String=="exportImages" && delegate.responds(to:NSSelectorFromString("exportImages:userData:error:")),"service selector")
        delegate.model.options=grouped
        delegate.model.options.gpuMode=0
        delegate.model.options.bits=16
        delegate.model.options.size=2880
        delegate.model.options.axis=1
        delegate.model.options.jpegQuality=90
        delegate.model.options.webQuality=72
        Language.english=false
        delegate.model.english=false
        delegate.model.selection=(0..<24).map{root.appendingPathComponent(String(format:"Portrait_%02d.tif",$0+1))}
        delegate.model.folder=root.appendingPathComponent("Export")
        delegate.model.mode=1
        delegate.model.add=false
        delegate.model.status="Auswahl prüfen und Export starten."
        let view=NSHostingController(rootView:MainView(model:delegate.model))
        view.view.frame=NSRect(x:0,y:0,width:1180,height:800)
        view.view.layoutSubtreeIfNeeded()
        try expect(view.view.fittingSize.width<=1180,"window minimum width")
        let bounds=view.view.bounds
        guard let bitmap=view.view.bitmapImageRepForCachingDisplay(in:bounds) else {throw Problem("Unable to capture macOS view")}
        view.view.cacheDisplay(in:bounds,to:bitmap)
        guard let screenshot=bitmap.representation(using:.png,properties:[:]) else {throw Problem("Unable to encode macOS screenshot")}
        try screenshot.write(to:URL(fileURLWithPath:fm.currentDirectoryPath).appendingPathComponent("Mac.png"))
        print("QA service, multiple Finder URLs and native view layout OK")
        #if !CROSS_HOST
        let items=try (0..<16).map {i -> URL in
            let src=i%2==0 ? tif:jpg
            let url=root.appendingPathComponent("Fixture-\(i)."+src.pathExtension)
            try fm.copyItem(at:src,to:url)
            return url
        }
        let old=Process()
        old.executableURL=Bundle.main.executableURL!.deletingLastPathComponent().appendingPathComponent("Baseline")
        old.arguments=items.map{$0.path}
        try old.run();old.waitUntilExit()
        try expect(old.terminationStatus==0,"baseline")
        var opt=Settings();opt.jpegQuality=85
        for pass in 0...1 {
            if pass==1 {opt.web=true;opt.resize=true;opt.size=1080}
            let job=Job(settings:opt,suffix:"-test\(pass)")
            let batch=Batch(),start=ProcessInfo.processInfo.systemUptime
            batch.run(items,job){_,_ in}
            let elapsed=ProcessInfo.processInfo.systemUptime-start
            try expect(batch.count==items.count && batch.errors.isEmpty,"parallel \(batch.errors)")
            print("BENCH \(version) \(opt.title) 16 photos, \(Batch.workers) workers, \(elapsed) s")
        }
        let big=root.appendingPathComponent("Large.tif")
        try makeImage(big,6000,4000,.tiff)
        let bigOutput=try Job(settings:opt).convert(big)
        for f in bigOutput {try verify(f,1080,720,true)}
        print("QA 24 MP to 1080 x 720 OK")
        #endif
    }
}
