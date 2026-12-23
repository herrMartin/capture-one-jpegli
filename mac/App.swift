// SPDX-License-Identifier: GPL-3.0-only
import SwiftUI
import AppKit
import UniformTypeIdentifiers
import Darwin

let project=URL(string:"https://github.com/herrMartin/capture-one-jpegli")!
let version=(Bundle.main.object(forInfoDictionaryKey:"CFBundleShortVersionString") as? String ?? "1.3.0")+" Beta 1"
let accent=Color(red:0.14,green:0.72,blue:0.68)
let types:[UTType]=[.jpeg,.tiff,.png,.webP]

enum Log {
    static let path=fm.homeDirectoryForCurrentUser.appendingPathComponent("Library/Logs/JPEGli\(bridge ? "-Export":"").log")
    static func append(_ message:String){
        do {
            try fm.createDirectory(at:path.deletingLastPathComponent(),withIntermediateDirectories:true)
            let data=Data((Date().formatted()+"   "+message+"\n").utf8)
            if let n=try? path.resourceValues(forKeys:[.fileSizeKey]).fileSize,n<4_000_000 {
                let handle=try FileHandle(forWritingTo:path)
                defer {try? handle.close()}
                try handle.seekToEnd(); try handle.write(contentsOf:data)
            } else {try data.write(to:path,options:.atomic)}
        } catch {NSLog("JPEGli log error: %@",error.localizedDescription)}
    }
    static func open(){
        if !fm.fileExists(atPath:path.path){append("JPEGli "+version)}
        NSWorkspace.shared.open(path)
    }
}

final class Model: ObservableObject {
    @Published var english=Language.english
    func setLanguage(_ useEnglish:Bool) {
        Language.english=useEnglish
        Language.save()
        english=useEnglish
        status=tr("Sprache gespeichert.","Language saved.")
        (NSApp.delegate as? Delegate)?.refreshMenus()
    }
    @Published var options=Settings.load()
    @Published var mode=0
    @Published var tail="-JPEGli"
    @Published var add=true
    @Published var folder:URL?
    @Published var status=bridge ? tr("Warte auf TIFFs aus Capture One …","Waiting for TIFFs from Capture One …"):tr("Bereit für TIFF, JPG, PNG und WebP.","Ready for TIFF, JPG, PNG and WebP.")
    @Published var busy=false
    @Published var progress=0.0
    @Published var selection=[URL]()
    @Published var last:URL?
    @Published var stopping=false
    private var batch:Batch?
    private var incoming=[URL]()
    private var scheduled:DispatchWorkItem?
    var suffix:String {add ? tail : ""}
    var enabled:Bool {options.jpg || options.web || options.avif}

    func save(){
        do {try options.save();status=tr("Gespeichert. In Capture One gilt die Bittiefe des TIFF-Rezepts.","Settings saved. Capture One uses the TIFF recipe depth.")}
        catch {status=error.localizedDescription}
    }
    func choose(){
        let p=NSOpenPanel()
        p.canChooseDirectories=true;p.canChooseFiles=false;p.directoryURL=folder
        if p.runModal() == .OK {folder=p.url;mode=1}
    }
    func pick(){
        guard !busy,!bridge else {return}
        let p=NSOpenPanel()
        p.allowedContentTypes=types;p.allowsMultipleSelection=true
        p.prompt=tr("Exportieren","Export")
        if p.runModal() == .OK {start(p.urls)}
    }
    func receive(_ urls:[URL]){
        let inputs=urls.filter{$0.isFileURL && allowed.contains($0.pathExtension.lowercased())}
        guard !inputs.isEmpty else {status=tr("Keine unterstützten Bilder ausgewählt.","No supported images selected.");return}
        if bridge {
            incoming+=inputs
            scheduled?.cancel()
            let work=DispatchWorkItem{[weak self] in self?.flush()}
            scheduled=work
            DispatchQueue.main.asyncAfter(deadline:.now()+0.18,execute:work)
        } else {
            var known=Set(selection.map{$0.path})
            selection+=inputs.filter{known.insert($0.path).inserted}
            if !busy {status=tr("Auswahl prüfen und Export starten. ","Review the selection and start the export. ")+(selection.first?.lastPathComponent ?? "")}
        }
    }
    private func flush(){
        guard !busy,!incoming.isEmpty else {return}
        let files=incoming;incoming=[]
        Language.english=Language.read()
        english=Language.english
        options=Settings.load()
        start(files)
    }
    func stop(){
        batch?.stop();stopping=true;status=tr("Laufende Bilder werden noch abgeschlossen …","Finishing images already in progress …")
    }
    func start(_ urls:[URL]){
        if busy {receive(urls);return}
        var seen=Set<String>()
        let files=urls.filter{$0.isFileURL && allowed.contains($0.pathExtension.lowercased()) && seen.insert($0.path).inserted}
        guard !files.isEmpty else {status=tr("Keine unterstützten Bilder ausgewählt.","No supported images selected.");return}
        let dir = !bridge && mode==1 ? folder:nil
        if !bridge && mode==1 && dir==nil {status=tr("Bitte einen Zielordner wählen.","Select an output folder.");return}
        let job=Job(settings:options,folder:dir,suffix:bridge ? "":suffix,replace:!bridge && mode==2,export:bridge)
        do {try job.preflight(files)} catch {status=error.localizedDescription;return}
        if job.replace {
            let alert=NSAlert()
            alert.alertStyle = .warning
            alert.messageText=tr("\(files.count) Original(e) durch \(options.title) ersetzen?","Replace \(files.count) original(s) with \(options.title)?")
            alert.informativeText="\(files[0].lastPathComponent) → "+job.targets(files[0]).map{$0.lastPathComponent}.joined(separator:" + ")+tr("\n\nErst nach Prüfung aller Ausgaben pro Bild wandert das Original in den Papierkorb. Bittiefe, Transparenz, Ebenen und Details können verloren gehen. JPG hinterlegt Transparenz weiß.","\n\nEach original moves to the Trash only after all of its outputs have been verified. Bit depth, transparency, layers and detail can be lost. JPEG flattens transparency onto white.")
            alert.addButton(withTitle:tr("Abbrechen","Cancel"))
            alert.addButton(withTitle:tr("Ersetzen","Replace"))
            guard alert.runModal() == .alertSecondButtonReturn else {return}
        }
        let current=Batch()
        selection=[];batch=current;busy=true;stopping=false;progress=0;last=nil
        status=tr("Starte \(files.count) Bilder …","Starting \(files.count) images …")
        let start=ProcessInfo.processInfo.systemUptime
        DispatchQueue.global(qos:.userInitiated).async {
            current.run(files,job){count,name in
                let seconds=max(0.01,ProcessInfo.processInfo.systemUptime-start)
                let speed=String(format:"%.1f",Double(count)/seconds)
                DispatchQueue.main.async {
                    guard !self.stopping else {return}
                    self.progress=Double(count)/Double(files.count)
                    self.status=tr("\(count) / \(files.count)  ·  \(speed) Bilder/s  ·  \(name)","\(count) / \(files.count)  ·  \(speed) images/s  ·  \(name)")
                }
            }
            let t=String(format:"%.1f",ProcessInfo.processInfo.systemUptime-start)
            let bytes=ByteCountFormatter()
            let n=current.count-current.errors.count
            let summary=(current.cancelled ? tr("Gestoppt  ·  ","Stopped  ·  "):"")+tr("\(n) / \(files.count) fertig  ·  \(t) s  ·  ","\(n) / \(files.count) complete  ·  \(t) s  ·  ")+bytes.string(fromByteCount:current.bytesIn)+" → "+bytes.string(fromByteCount:current.bytesOut)
            Log.append(job.settings.title+"   "+summary+"\n"+current.errors.joined(separator:"\n"))
            DispatchQueue.main.async {
                self.status=summary+(current.errors.isEmpty ? "":tr("\n\(current.errors.count) Fehler  ·  ","\n\(current.errors.count) errors  ·  ")+current.errors[0])
                self.last=current.last;self.batch=nil;self.busy=false;self.stopping=false
                if bridge {self.flush()}
            }
        }
    }
}

struct FormatCard:View {
    let title:String, web:Bool
    @Binding var on:Bool
    @Binding var value:Int
    @Binding var lossless:Bool
    private var range:ClosedRange<Int> {(web ? 0:1)...100}
    var body:some View {
        GroupBox {
            VStack(spacing:8) {
                HStack {
                    Toggle(title,isOn:$on).toggleStyle(.checkbox).font(.headline)
                    Spacer()
                    if web {Toggle(tr("Verlustfrei","Lossless"),isOn:$lossless).toggleStyle(.checkbox).disabled(!on)}
                    else {Button(tr("Standard 90","Default 90")){value=90}.controlSize(.small).disabled(!on)}
                }
                HStack(spacing:8) {
                    Slider(value:Binding(get:{Double(value)},set:{value=Int($0.rounded())}),in:Double(range.lowerBound)...100,step:1)
                        .accessibilityLabel(title+tr(" Qualität"," quality"))
                    TextField(tr("Qualität","Quality"),value:$value,format:.number.grouping(.never))
                        .monospacedDigit().multilineTextAlignment(.trailing).frame(width:46)
                    Stepper(tr("Qualität","Quality"),value:$value,in:range).labelsHidden()
                }.disabled(!on || (web && lossless))
                HStack {
                    Text(tr("Kleinere Datei","Smaller file"));Spacer()
                    Text(web && lossless ? tr("Verlustfrei aktiv","Lossless enabled"):tr("Mehr Details","More detail"))
                }.font(.caption).foregroundStyle(.secondary)
            }.padding(9)
        }
    }
}

struct MainView:View {
    @ObservedObject var model:Model
    @State private var hovering=false
    var precision:some View {
        GroupBox {
            HStack(spacing:12){
                Picker(tr("Verarbeitung","Processing"),selection:$model.options.bits){
                    Text(tr("8 Bit/Kanal","8 bits/channel")).tag(8)
                    Text(tr("16 Bit/Kanal","16 bits/channel")).tag(16)
                }.fixedSize()
                Divider().frame(height:20)
                Toggle(tr("AVIF · 10 Bit","AVIF · 10-bit"),isOn:$model.options.avif).toggleStyle(.checkbox).font(.headline)
                HStack {
                    Slider(value:Binding(get:{Double(model.options.avifQuality)},set:{model.options.avifQuality=Int($0.rounded())}),in:0...100,step:1)
                        .accessibilityLabel(tr("AVIF-Qualität","AVIF quality"))
                    Stepper(String(model.options.avifQuality),value:$model.options.avifQuality,in:0...100).monospacedDigit().fixedSize()
                }.disabled(!model.options.avif)
            }.padding(7)
        }
    }
    var sizing:some View {
        GroupBox {
            VStack(alignment:.leading,spacing:10) {
                HStack {
                    Toggle(tr("Größe ändern","Resize"),isOn:$model.options.resize).toggleStyle(.checkbox).font(.headline)
                    Text("Lanczos-3").foregroundStyle(.secondary)
                    Spacer()
                    Toggle(tr("Gammakorrektur","Gamma correction"),isOn:$model.options.gamma).toggleStyle(.checkbox).disabled(!model.options.resize)
                }
                HStack(spacing:9) {
                    Picker(tr("Vorgabe","Dimension"),selection:$model.options.axis){
                        Text(tr("Breite","Width")).tag(0);Text(tr("Höhe","Height")).tag(1)
                    }.labelsHidden().pickerStyle(.segmented).frame(width:154)
                    TextField(tr("Pixel","Pixels"),value:$model.options.size,format:.number.grouping(.never))
                        .multilineTextAlignment(.trailing).monospacedDigit().frame(width:80)
                    Stepper(tr("Pixel","Pixels"),value:$model.options.size,in:1...65535).labelsHidden()
                    Text("px").foregroundStyle(.secondary)
                    Spacer()
                    Picker(tr("Skalierung","Scaling"),selection:$model.options.direction){
                        Text(tr("Nur verkleinern","Reduce only")).tag(0);Text(tr("Nur vergrößern","Enlarge only")).tag(1);Text(tr("Vergrößern und verkleinern","Enlarge and reduce")).tag(2)
                    }.labelsHidden().frame(width:226)
                }.disabled(!model.options.resize)
                Text(model.options.resize ? (model.options.axis==0 ? tr("Die Höhe","Height"):tr("Die Breite","Width"))+tr(" wird proportional berechnet."," adjusts proportionally."):tr("Originalgröße beibehalten.","Keep original size."))
                    .font(.caption).foregroundStyle(.secondary)
            }.padding(9)
        }
    }
    var location:some View {
        GroupBox {
            VStack(alignment:.leading,spacing:10) {
                HStack {
                    Text(tr("Speicherort","Destination")).font(.headline)
                    Spacer()
                    Picker(tr("Speicherort","Destination"),selection:$model.mode){
                        Text(tr("Neben Original","Next to original")).tag(0);Text(tr("Eigener Ordner","Custom folder")).tag(1);Text(tr("Original ersetzen","Replace original")).tag(2)
                    }.labelsHidden().pickerStyle(.segmented).frame(maxWidth:510)
                }
                if model.mode==1 {
                    HStack {Text(model.folder?.path ?? tr("Kein Ziel gewählt","No folder selected")).lineLimit(1).truncationMode(.middle);Spacer();Button(tr("Ordner wählen …","Choose folder …")){model.choose()}}
                }
                if model.mode==2 {Text(tr("Originale erst nach Rückfrage und Prüfung ersetzen.","Replace originals only after confirmation and verification.")).foregroundStyle(.orange)}
                HStack {
                    Toggle(tr("Namenszusatz","Filename suffix"),isOn:$model.add).toggleStyle(.checkbox)
                    TextField("-JPEGli",text:$model.tail).disabled(!model.add).frame(width:150)
                    Spacer()
                    Text(model.options.formats.map{tr("Foto","Photo")+model.suffix+"."+$0}.joined(separator:"  +  ")).foregroundStyle(.secondary).lineLimit(1).truncationMode(.middle)
                }
            }.padding(9)
        }
    }
    var dropArea:some View {
        Button(action:{
            if model.selection.isEmpty {model.pick()} else {model.start(model.selection)}
        }) {
            VStack(spacing:6){
                Image(systemName:model.selection.isEmpty ? "square.and.arrow.down":"photo.stack").font(.title2)
                Text(model.selection.isEmpty ? tr("Bilder ablegen oder auswählen","Drop images here or choose files"):tr("\(model.selection.count) Bilder exportieren","Export \(model.selection.count) images"))
                    .font(.headline)
                Text(model.selection.isEmpty ? tr("TIFF, JPG, PNG und WebP","TIFF, JPG, PNG and WebP"):model.options.title)
                    .font(.caption).foregroundStyle(.secondary)
            }
            .foregroundStyle(accent).frame(maxWidth:.infinity,minHeight:88,maxHeight:.infinity)
            .background(accent.opacity(hovering ? 0.21:0.07),in:RoundedRectangle(cornerRadius:13))
            .overlay(RoundedRectangle(cornerRadius:13).strokeBorder(accent.opacity(hovering ? 1:0.6),style:StrokeStyle(lineWidth:1.5,dash:[6,5])))
            .contentShape(Rectangle())
        }.buttonStyle(.plain)
        .disabled(!model.enabled)
        .dropDestination(for:URL.self) {urls,_ in
            guard !model.busy, !urls.isEmpty else {return false}
            if model.selection.isEmpty {model.start(urls)} else {model.receive(urls)}
            return true
        } isTargeted: {hovering=$0}
    }
    var body:some View {
        VStack(alignment:.leading,spacing:14) {
            HStack(spacing:12) {
                Image(nsImage:NSApp.applicationIconImage).resizable().frame(width:52,height:52)
                VStack(alignment:.leading,spacing:2) {
                    Text(bridge ? "JPEGli Export":"JPEGli").font(.title2.bold())
                    Text("Version "+version).font(.subheadline).foregroundStyle(.secondary)
                }
                Spacer()
                if !bridge {
                    Picker("Language / Sprache", selection:Binding(get:{model.english},set:model.setLanguage)){
                        Text("Deutsch").tag(false);Text("English").tag(true)
                    }.labelsHidden().frame(width:114).disabled(model.busy)
                }
                Link(destination:project){Label("GitHub",systemImage:"arrow.up.right.square")}
                Button(tr("Protokoll","Log")){Log.open()}
            }
            if !bridge {
                VStack(spacing:12) {
                    HStack(spacing:12) {
                        FormatCard(title:"JPG · JPEGli",web:false,on:$model.options.jpg,value:$model.options.jpegQuality,lossless:.constant(false))
                        FormatCard(title:"WebP",web:true,on:$model.options.web,value:$model.options.webQuality,lossless:$model.options.lossless)
                    }
                    precision
                    sizing
                    location
                    dropArea
                }.disabled(model.busy)
            } else {
                Text("Capture One   ·   "+model.options.title).font(.headline)
                Text(tr("Temporäre TIFFs aus ","Temporary TIFFs from ")+stage).foregroundStyle(.secondary)
            }
            ProgressView(value:model.progress).progressViewStyle(.linear)
            Text(model.enabled ? model.status:tr("Bitte JPG, WebP oder AVIF auswählen.","Select JPG, WebP or AVIF.")).lineLimit(2).truncationMode(.middle).font(.callout)
            HStack {
                Button(tr("Ziel im Finder zeigen","Show in Finder")){if let dir=model.last {NSWorkspace.shared.open(dir)}}.disabled(model.last==nil)
                Spacer()
                if model.busy {
                    Button(tr("Anhalten","Stop")){model.stop()}.disabled(model.stopping)
                } else if !bridge {
                    if !model.selection.isEmpty {Button(tr("Auswahl leeren","Clear selection")){model.selection=[];model.status=tr("Bereit.","Ready.")}}
                    Button(tr("Einstellungen speichern","Save settings")){model.save()}.keyboardShortcut("s").buttonStyle(.borderedProminent).disabled(!model.enabled)
                }
            }
        }.padding(20).environment(\.locale,Locale(identifier:model.english ? "en":"de")).tint(accent).frame(maxWidth:.infinity,maxHeight:.infinity,alignment:.topLeading)
    }
}

final class Delegate:NSObject,NSApplicationDelegate,NSWindowDelegate,NSToolbarDelegate {
    let model=Model()
    var window:NSWindow!
    func applicationWillFinishLaunching(_ notification:Notification){
        if !bridge {NSApp.servicesProvider=self}
        refreshMenus();createWindow()
    }
    func refreshMenus(){
        for item in window?.toolbar?.items ?? [] {
            if item.itemIdentifier.rawValue=="photos" {item.label=tr("Bilder öffnen","Open images")}
            if item.itemIdentifier.rawValue=="folder" {item.label=tr("Zielordner","Destination")}
        }
        let menu=NSMenu()
        let main=NSMenu()
        let app=NSMenuItem()
        menu.addItem(app);app.submenu=main
        main.addItem(withTitle:tr("Über JPEGli","About JPEGli"),action:#selector(NSApplication.orderFrontStandardAboutPanel(_:)),keyEquivalent:"")
        main.addItem(.separator())
        main.addItem(withTitle:tr("JPEGli ausblenden","Hide JPEGli"),action:#selector(NSApplication.hide(_:)),keyEquivalent:"h")
        main.addItem(withTitle:tr("JPEGli beenden","Quit JPEGli"),action:#selector(NSApplication.terminate(_:)),keyEquivalent:"q")
        let file=NSMenu(title:tr("Ablage","File")), item=NSMenuItem()
        menu.addItem(item);item.submenu=file
        if !bridge {file.addItem(withTitle:tr("Bilder öffnen …","Open images …"),action:#selector(openFiles),keyEquivalent:"o").target=self}
        file.addItem(withTitle:tr("Fenster schließen","Close window"),action:#selector(NSWindow.performClose(_:)),keyEquivalent:"w")
        let edits=NSMenu(title:tr("Bearbeiten","Edit")),edit=NSMenuItem()
        menu.addItem(edit);edit.submenu=edits
        for (s,key,action) in [(tr("Ausschneiden","Cut"),"x","cut:"),(tr("Kopieren","Copy"),"c","copy:"),(tr("Einsetzen","Paste"),"v","paste:"),(tr("Alles auswählen","Select all"),"a","selectAll:")] {
            edits.addItem(withTitle:s,action:NSSelectorFromString(action),keyEquivalent:key)
        }
        NSApp.mainMenu=menu
    }
    func createWindow(){
        let hosting=NSHostingController(rootView:MainView(model:model))
        let w=NSWindow(contentViewController:hosting)
        w.styleMask=[.titled,.resizable,.closable,.miniaturizable]
        w.title=bridge ? "JPEGli Export":"JPEGli"
        w.isReleasedWhenClosed=false
        w.contentMinSize=bridge ? NSSize(width:480,height:275):NSSize(width:710,height:720)
        w.setContentSize(bridge ? NSSize(width:540,height:290):NSSize(width:800,height:765))
        w.center();w.setFrameAutosaveName(bridge ? "JPEGliExport12":"JPEGliMain12")
        w.delegate=self
        if !bridge {
            let toolbar=NSToolbar(identifier:"JPEGliToolbar")
            toolbar.delegate=self;toolbar.displayMode = .iconAndLabel
            w.toolbar=toolbar;w.toolbarStyle = .unified
        }
        window=w
    }
    @objc func openFiles(){model.pick()}
    @objc func chooseFolder(){if !model.busy {model.choose()}}
    func toolbarAllowedItemIdentifiers(_ toolbar:NSToolbar)->[NSToolbarItem.Identifier] {
        [.flexibleSpace,.init("photos"),.init("folder")]
    }
    func toolbarDefaultItemIdentifiers(_ toolbar:NSToolbar)->[NSToolbarItem.Identifier] {toolbarAllowedItemIdentifiers(toolbar)}
    func toolbar(_ toolbar:NSToolbar,itemForItemIdentifier id:NSToolbarItem.Identifier,willBeInsertedIntoToolbar flag:Bool)->NSToolbarItem? {
        let photo=id.rawValue=="photos"
        let item=NSToolbarItem(itemIdentifier:id)
        item.label=photo ? tr("Bilder öffnen","Open images"):tr("Zielordner","Destination")
        item.image=NSImage(systemSymbolName:photo ? "photo.on.rectangle":"folder",accessibilityDescription:item.label)
        item.target=self;item.action=photo ? #selector(openFiles):#selector(chooseFolder)
        return item
    }
    func show(){window?.makeKeyAndOrderFront(nil);NSApp.activate(ignoringOtherApps:true)}
    func applicationDidFinishLaunching(_ notification:Notification){show()}
    func application(_ application:NSApplication, open urls:[URL]){model.receive(urls);show()}
    func applicationShouldHandleReopen(_ sender:NSApplication,hasVisibleWindows flag:Bool)->Bool{show();return true}
    func applicationShouldTerminateAfterLastWindowClosed(_ sender:NSApplication)->Bool {true}
    func applicationShouldTerminate(_ sender:NSApplication)->NSApplication.TerminateReply{
        if model.busy {NSSound.beep();return .terminateCancel}
        return .terminateNow
    }
    func windowShouldClose(_ sender:NSWindow)->Bool {if model.busy {NSSound.beep();return false};return true}
    @objc func exportImages(_ board:NSPasteboard,userData:String?,error:AutoreleasingUnsafeMutablePointer<NSString?>) {
        let urls=board.readObjects(forClasses:[NSURL.self],options:[.urlReadingFileURLsOnly:true]) as? [URL] ?? []
        let paths=board.propertyList(forType:NSPasteboard.PasteboardType("NSFilenamesPboardType")) as? [String] ?? []
        let files=urls.isEmpty ? paths.map{URL(fileURLWithPath:$0)}:urls
        guard files.contains(where:{allowed.contains($0.pathExtension.lowercased())}) else {
            error.pointee=tr("Keine unterstützten Bilder ausgewählt.","No supported images selected.") as NSString;return
        }
        model.receive(files);show()
    }
}
#if !TESTS
@main struct JPEGliApp {
    static func main(){
        signal(SIGPIPE,SIG_IGN)
        let app=NSApplication.shared
        let delegate=Delegate()
        app.setActivationPolicy(.regular)
        app.delegate=delegate
        withExtendedLifetime(delegate){app.run()}
    }
}

#endif
