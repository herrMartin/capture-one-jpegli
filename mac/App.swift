import SwiftUI
import AppKit
import UniformTypeIdentifiers
import ImageIO

struct Problem: LocalizedError {
    let detail: String
    init(_ detail: String) { self.detail = detail }
    var errorDescription: String? { detail }
}
let fm = FileManager.default
let defaults = UserDefaults(suiteName: "local.c1jpegli.shared")!
let bridge = Bundle.main.bundleIdentifier == "local.c1jpegli.export"
let allowed = ["jpg","jpeg","tiff","tif"]
let stage = "_C1-JPEGli-TIFF"

func run(_ exec: URL, _ args: [String]) throws {
    let p = Process()
    p.executableURL = exec
    p.arguments = args
    p.currentDirectoryURL = Bundle.main.resourceURL
    p.standardOutput = FileHandle.nullDevice
    let errors = Pipe()
    p.standardError = errors
    try p.run()
    let message = errors.fileHandleForReading.readDataToEndOfFile()
    p.waitUntilExit()
    if p.terminationStatus != 0 {
        throw Problem(String(decoding: message,as: UTF8.self).prefix(400).description)
    }
}
func target(_ file: URL, _ dir: URL?, _ tail: String, _ replace: Bool) -> URL {
    if replace && tail.isEmpty && ["jpg","jpeg"].contains(file.pathExtension.lowercased()) { return file }
    return (dir ?? file.deletingLastPathComponent()).appendingPathComponent(file.deletingPathExtension().lastPathComponent+tail+".jpg")
}
func convert(_ file: URL, _ quality: Int, _ dir: URL?, _ tail: String, _ replace: Bool, _ export: Bool) throws -> URL {
    guard allowed.contains(file.pathExtension.lowercased()), !tail.contains("/"), !tail.contains(":") else { throw Problem("Dateityp oder Zusatz ungültig.") }
    let sourceDir = file.deletingLastPathComponent()
    if export && (sourceDir.lastPathComponent != stage || !["tif","tiff"].contains(file.pathExtension.lowercased())) {
        throw Problem("Für den automatischen Export bitte nur TIFFs im Unterordner "+stage+" verwenden.")
    }
    let old = try file.resourceValues(forKeys: [.contentModificationDateKey,.fileSizeKey,.isRegularFileKey,.isSymbolicLinkKey])
    guard old.isRegularFile == true, old.isSymbolicLink != true else { throw Problem("Bitte eine lokale Bilddatei wählen.") }
    let base = target(file,export ? sourceDir.deletingLastPathComponent() : dir,tail,replace)
    var output = base
    var i = 0
    while fm.fileExists(atPath:output.path) {
        if replace {
            if file == output { break }
            throw Problem("Die Zieldatei existiert bereits.")
        }
        i += 1
        output = base.deletingLastPathComponent().appendingPathComponent(base.deletingPathExtension().lastPathComponent+" (\(i)).jpg")
    }
    guard let src = CGImageSourceCreateWithURL(file as CFURL,nil), CGImageSourceGetCount(src)==1,
          let image = CGImageSourceCreateImageAtIndex(src,0,nil), image.colorSpace?.model == .rgb,
          [.none,.noneSkipFirst,.noneSkipLast].contains(image.alphaInfo) else { throw Problem("Ein einzelnes RGB-Bild ohne Transparenz wählen.") }
    let w=image.width, h=image.height
    let work = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    try fm.createDirectory(at:work,withIntermediateDirectories:false)
    defer { try? fm.removeItem(at:work) }
    let ppm = work.appendingPathComponent("image.ppm")
    let temp = output.deletingLastPathComponent().appendingPathComponent(".jpegli-"+UUID().uuidString+".jpg")
    defer { try? fm.removeItem(at:temp) }
    guard let context = CGContext(data:nil,width:w,height:h,bitsPerComponent:8,bytesPerRow:4*w,space:image.colorSpace!,bitmapInfo:CGImageAlphaInfo.noneSkipLast.rawValue),
          let raw = context.data else { throw Problem("Farbraum konnte nicht verarbeitet werden.") }
    context.draw(image,in:CGRect(x:0,y:0,width:w,height:h))
    let bytes = raw.assumingMemoryBound(to:UInt8.self)
    for n in 0..<(w*h) {
        bytes[n*3]=bytes[n*4]
        bytes[n*3+1]=bytes[n*4+1]
        bytes[n*3+2]=bytes[n*4+2]
    }
    try Data("P6\n\(w) \(h)\n255\n".utf8).write(to:ppm)
    let handle=try FileHandle(forWritingTo:ppm)
    try handle.seekToEnd()
    try handle.write(contentsOf:Data(bytesNoCopy:raw,count:3*w*h,deallocator:.none))
    try handle.close()
    withExtendedLifetime(context) {}
    let resources = Bundle.main.resourceURL!
    try run(resources.appendingPathComponent("cjpegli"),[ppm.path,temp.path,"-q",String(quality),"-p","2","--chroma_subsampling=444","--quiet"])
    try run(URL(fileURLWithPath:"/usr/bin/perl"),[resources.appendingPathComponent("exiftool").path,"-config","","-overwrite_original","-TagsFromFile",file.path,"-all:all","-ICC_Profile","-XMP","-IPTC",temp.path])
    guard let out = CGImageSourceCreateWithURL(temp as CFURL,nil), let decoded = CGImageSourceCreateImageAtIndex(out,0,[kCGImageSourceShouldCacheImmediately:true] as CFDictionary),
          decoded.width==w,decoded.height==h,CGImageSourceGetStatus(out) == .statusComplete else { throw Problem("JPG-Prüfung fehlgeschlagen.") }
    let now=try file.resourceValues(forKeys:[.contentModificationDateKey,.fileSizeKey])
    guard old.contentModificationDate==now.contentModificationDate,old.fileSize==now.fileSize else { throw Problem("Quelldatei geändert.") }
    if let date=old.contentModificationDate { try fm.setAttributes([.modificationDate:date],ofItemAtPath:temp.path) }
    if replace && file == output {
        let backup="JPEGli-Original-"+UUID().uuidString+"."+file.pathExtension
        _ = try fm.replaceItemAt(file,withItemAt:temp,backupItemName:backup,options:[.withoutDeletingBackupItem,.usingNewMetadataOnly])
        try fm.trashItem(at:sourceDir.appendingPathComponent(backup),resultingItemURL:nil)
    } else {
        try fm.moveItem(at:temp,to:output)
        if replace || export { try fm.trashItem(at:file,resultingItemURL:nil) }
    }
    return output
}

final class Model: ObservableObject {
    @Published var quality=Double(defaults.integer(forKey:"quality")==0 ? 90 : defaults.integer(forKey:"quality"))
    @Published var mode=0
    @Published var tail="-JPEGli"
    @Published var add=true
    @Published var folder:URL?
    @Published var status="Bereit für TIFF und JPEG"
    @Published var busy=false
    var pending=[URL]()
    func choose() {
        let panel=NSOpenPanel()
        panel.canChooseDirectories=true
        panel.canChooseFiles=false
        if panel.runModal() == .OK {folder=panel.url}
    }
    func start(_ files:[URL]){
        if busy {pending += files;return}
        let input=files.filter{allowed.contains($0.pathExtension.lowercased())}
        guard !input.isEmpty else {status="Keine gültigen Bilder.";return}
        let dir = !bridge && mode==1 ? folder : nil
        if !bridge && mode==1 && dir==nil {status="Bitte einen Zielordner wählen.";return}
        let suffix=(!bridge && add) ? tail : ""
        let replace = !bridge && mode==2
        if replace {
            var names=Set<String>()
            for f in input {
                let t=target(f,nil,suffix,true)
                if !names.insert(t.path.lowercased()).inserted || (t != f && fm.fileExists(atPath:t.path)) {status="Zielname belegt. Bitte Zusatz ändern.";return}
            }
            let alert=NSAlert()
            alert.messageText="\(input.count) Original(e) ersetzen?"
            alert.informativeText="Nach der JPEG-Kompression werden die Originale in den Papierkorb verschoben. Bittiefe und Ebenen können verloren gehen."
            alert.addButton(withTitle:"Abbrechen")
            alert.addButton(withTitle:"Ersetzen")
            if alert.runModal() != .alertSecondButtonReturn {return}
        }
        let q=Int(quality)
        busy=true
        DispatchQueue.global(qos:.userInitiated).async {
            var problems=[String]()
            for (i,f) in input.enumerated() {
                DispatchQueue.main.async {self.status="\(i+1) / \(input.count)   "+f.lastPathComponent}
                do { _ = try autoreleasepool {try convert(f,q,dir,suffix,replace,bridge)} }
                catch {problems.append(f.lastPathComponent+" – "+error.localizedDescription)}
            }
            let summary="\(input.count-problems.count) / \(input.count) fertig. "+(problems.first ?? "")
            DispatchQueue.main.async {
                self.status=summary; self.busy=false
                if !self.pending.isEmpty {let more=self.pending;self.pending=[];self.start(more)}
            }
        }
    }
}
struct MainView:View {
    @ObservedObject var model:Model
    let mint=Color(red:0.36,green:0.98,blue:0.79)
    var body:some View {
        VStack(alignment:.leading,spacing:18){
            HStack {
                Image(nsImage:NSApp.applicationIconImage).resizable().frame(width:58,height:58)
                Text(bridge ? "JPEGli Export" : "JPEGli").font(.largeTitle.bold())
                Spacer()
                Button("Qualität speichern"){defaults.set(Int(model.quality),forKey:"quality");model.status="Qualität gespeichert."}
            }
            VStack(alignment:.leading,spacing:10) {
                HStack {Text("JPEG-Qualität").bold();Spacer();Text("\(Int(model.quality))").foregroundColor(mint).font(.title2.monospacedDigit());Stepper("",value:$model.quality,in:1...100).labelsHidden()}
                Slider(value:$model.quality,in:1...100,step:1).tint(mint)
                HStack {Text("Kleinere Datei");Spacer();Text("Mehr Details")}.font(.caption).foregroundColor(.secondary)
            }.padding().background(Color.white.opacity(0.06),in:RoundedRectangle(cornerRadius:14))
            if !bridge {
                Picker("Ziel",selection:$model.mode){
                    Text("Neben Original").tag(0);Text("Eigener Ordner").tag(1);Text("Original ersetzen").tag(2)
                }.pickerStyle(.segmented)
                if model.mode==1 {Button(model.folder?.path ?? "Ordner auswählen"){model.choose()}}
                HStack {Toggle("Namenszusatz",isOn:$model.add);TextField("-JPEGli",text:$model.tail).disabled(!model.add)}
                Text("Foto.tif  →  Foto"+(model.add ? model.tail:"")+".jpg").foregroundColor(mint)
                Button(action:{
                    let panel=NSOpenPanel();panel.allowedContentTypes=[.jpeg,.tiff];panel.allowsMultipleSelection=true
                    if panel.runModal() == .OK {model.start(panel.urls)}
                }){Text("Bilder hier ablegen oder auswählen").font(.headline).frame(maxWidth:.infinity).padding(25).foregroundColor(mint).background(mint.opacity(0.1),in:RoundedRectangle(cornerRadius:14))}.buttonStyle(.plain)
            } else {Text("Capture One   /   TIFF aus "+stage)}
            Text(model.status).lineLimit(4)
        }.padding(24).frame(width:540).background(Color(red:0.025,green:0.04,blue:0.14)).preferredColorScheme(.dark)
        .disabled(model.busy)
        .onDrop(of:[UTType.fileURL],isTargeted:nil){ providers in
            if model.busy || bridge {return false}
            for p in providers {
                p.loadDataRepresentation(forTypeIdentifier:UTType.fileURL.identifier){data,_ in
                    if let data=data, let url=URL(dataRepresentation:data,relativeTo:nil) { DispatchQueue.main.async {model.start([url])} }
                }
            }
            return true
        }
        .onOpenURL { url in if url.isFileURL {model.start([url])} }
    }
}
@main struct JPEGliApp:App {
    @StateObject var model=Model()
    var body:some Scene { Window("JPEGli",id:"jpegli") {MainView(model:model)}.windowResizability(.contentSize) }
}
