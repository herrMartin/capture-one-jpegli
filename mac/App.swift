import SwiftUI
import AppKit
import UniformTypeIdentifiers
import Darwin

let project=URL(string:"https://github.com/herrMartin/capture-one-jpegli")!
let version=(Bundle.main.object(forInfoDictionaryKey:"CFBundleShortVersionString") as? String ?? "1.2.0")+" Beta 1"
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
    @Published var options=Settings.load()
    @Published var mode=0
    @Published var tail="-JPEGli"
    @Published var add=true
    @Published var folder:URL?
    @Published var status=bridge ? "Warte auf TIFFs aus Capture One …":"Bereit für TIFF, JPG, PNG und WebP."
    @Published var busy=false
    @Published var progress=0.0
    @Published var selection=[URL]()
    @Published var last:URL?
    @Published var stopping=false
    private var batch:Batch?
    private var incoming=[URL]()
    private var scheduled:DispatchWorkItem?
    var suffix:String {add ? tail : ""}
    var enabled:Bool {options.jpg || options.web}

    func save(){
        do {try options.save();status="Formate, Qualität und Bildgröße für App und Capture One gespeichert."}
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
        p.prompt="Exportieren"
        if p.runModal() == .OK {start(p.urls)}
    }
    func receive(_ urls:[URL]){
        let inputs=urls.filter{$0.isFileURL && allowed.contains($0.pathExtension.lowercased())}
        guard !inputs.isEmpty else {status="Keine unterstützten Bilder ausgewählt.";return}
        if bridge {
            incoming+=inputs
            scheduled?.cancel()
            let work=DispatchWorkItem{[weak self] in self?.flush()}
            scheduled=work
            DispatchQueue.main.asyncAfter(deadline:.now()+0.18,execute:work)
        } else {
            var known=Set(selection.map{$0.path})
            selection+=inputs.filter{known.insert($0.path).inserted}
            if !busy {status="Auswahl prüfen und Export starten. \(selection.first?.lastPathComponent ?? "")"}
        }
    }
    private func flush(){
        guard !busy,!incoming.isEmpty else {return}
        let files=incoming;incoming=[]
        options=Settings.load()
        start(files)
    }
    func stop(){
        batch?.stop();stopping=true;status="Laufende Bilder werden noch abgeschlossen …"
    }
    func start(_ urls:[URL]){
        if busy {receive(urls);return}
        var seen=Set<String>()
        let files=urls.filter{$0.isFileURL && allowed.contains($0.pathExtension.lowercased()) && seen.insert($0.path).inserted}
        guard !files.isEmpty else {status="Keine unterstützten Bilder ausgewählt.";return}
        let dir = !bridge && mode==1 ? folder:nil
        if !bridge && mode==1 && dir==nil {status="Bitte einen Zielordner wählen.";return}
        let job=Job(settings:options,folder:dir,suffix:bridge ? "":suffix,replace:!bridge && mode==2,export:bridge)
        do {try job.preflight(files)} catch {status=error.localizedDescription;return}
        if job.replace {
            let alert=NSAlert()
            alert.alertStyle = .warning
            alert.messageText="\(files.count) Original(e) durch \(options.title) ersetzen?"
            alert.informativeText="\(files[0].lastPathComponent) → "+job.targets(files[0]).map{$0.lastPathComponent}.joined(separator:" + ")+"\n\nErst nach Prüfung aller Ausgaben pro Bild wandert das Original in den Papierkorb. Bittiefe, Transparenz, Ebenen und Details können verloren gehen. JPG hinterlegt Transparenz weiß."
            alert.addButton(withTitle:"Abbrechen")
            alert.addButton(withTitle:"Ersetzen")
            guard alert.runModal() == .alertSecondButtonReturn else {return}
        }
        let current=Batch()
        selection=[];batch=current;busy=true;stopping=false;progress=0;last=nil
        status="Starte \(files.count) Bilder …"
        let start=ProcessInfo.processInfo.systemUptime
        DispatchQueue.global(qos:.userInitiated).async {
            current.run(files,job){count,name in
                let seconds=max(0.01,ProcessInfo.processInfo.systemUptime-start)
                let speed=String(format:"%.1f",Double(count)/seconds)
                DispatchQueue.main.async {
                    guard !self.stopping else {return}
                    self.progress=Double(count)/Double(files.count)
                    self.status="\(count) / \(files.count)  ·  \(speed) Bilder/s  ·  \(name)"
                }
            }
            let t=String(format:"%.1f",ProcessInfo.processInfo.systemUptime-start)
            let bytes=ByteCountFormatter()
            let n=current.count-current.errors.count
            let summary=(current.cancelled ? "Gestoppt  ·  ":"")+"\(n) / \(files.count) fertig  ·  \(t) s  ·  "+bytes.string(fromByteCount:current.bytesIn)+" → "+bytes.string(fromByteCount:current.bytesOut)
            Log.append(job.settings.title+"   "+summary+"\n"+current.errors.joined(separator:"\n"))
            DispatchQueue.main.async {
                self.status=summary+(current.errors.isEmpty ? "":"\n\(current.errors.count) Fehler  ·  "+current.errors[0])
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
                    if web {Toggle("Verlustfrei",isOn:$lossless).toggleStyle(.checkbox).disabled(!on)}
                    else {Button("Standard 90"){value=90}.controlSize(.small).disabled(!on)}
                }
                HStack(spacing:8) {
                    Slider(value:Binding(get:{Double(value)},set:{value=Int($0.rounded())}),in:Double(range.lowerBound)...100,step:1)
                        .accessibilityLabel(title+" Qualität")
                    TextField("Qualität",value:$value,format:.number.grouping(.never))
                        .monospacedDigit().multilineTextAlignment(.trailing).frame(width:46)
                    Stepper("Qualität",value:$value,in:range).labelsHidden()
                }.disabled(!on || (web && lossless))
                HStack {
                    Text("Kleinere Datei");Spacer()
                    Text(web && lossless ? "Verlustfrei aktiv":"Mehr Details")
                }.font(.caption).foregroundStyle(.secondary)
            }.padding(9)
        }
    }
}

struct MainView:View {
    @ObservedObject var model:Model
    @State private var hovering=false
    var sizing:some View {
        GroupBox {
            VStack(alignment:.leading,spacing:10) {
                HStack {
                    Toggle("Größe ändern",isOn:$model.options.resize).toggleStyle(.checkbox).font(.headline)
                    Text("Lanczos-3").foregroundStyle(.secondary)
                    Spacer()
                    Toggle("Gammakorrektur",isOn:$model.options.gamma).toggleStyle(.checkbox).disabled(!model.options.resize)
                }
                HStack(spacing:9) {
                    Picker("Vorgabe",selection:$model.options.axis){
                        Text("Breite").tag(0);Text("Höhe").tag(1)
                    }.labelsHidden().pickerStyle(.segmented).frame(width:154)
                    TextField("Pixel",value:$model.options.size,format:.number.grouping(.never))
                        .multilineTextAlignment(.trailing).monospacedDigit().frame(width:80)
                    Stepper("Pixel",value:$model.options.size,in:1...65535).labelsHidden()
                    Text("px").foregroundStyle(.secondary)
                    Spacer()
                    Picker("Skalierung",selection:$model.options.direction){
                        Text("Nur verkleinern").tag(0);Text("Nur vergrößern").tag(1);Text("Vergrößern und verkleinern").tag(2)
                    }.labelsHidden().frame(width:226)
                }.disabled(!model.options.resize)
                Text(model.options.resize ? (model.options.axis==0 ? "Die Höhe":"Die Breite")+" wird proportional berechnet.":"Originalgröße beibehalten.")
                    .font(.caption).foregroundStyle(.secondary)
            }.padding(9)
        }
    }
    var location:some View {
        GroupBox {
            VStack(alignment:.leading,spacing:10) {
                HStack {
                    Text("Speicherort").font(.headline)
                    Spacer()
                    Picker("Speicherort",selection:$model.mode){
                        Text("Neben Original").tag(0);Text("Eigener Ordner").tag(1);Text("Original ersetzen").tag(2)
                    }.labelsHidden().pickerStyle(.segmented).frame(maxWidth:510)
                }
                if model.mode==1 {
                    HStack {Text(model.folder?.path ?? "Kein Ziel gewählt").lineLimit(1).truncationMode(.middle);Spacer();Button("Ordner wählen …"){model.choose()}}
                }
                if model.mode==2 {Text("Originale erst nach Rückfrage und Prüfung ersetzen.").foregroundStyle(.orange)}
                HStack {
                    Toggle("Namenszusatz",isOn:$model.add).toggleStyle(.checkbox)
                    TextField("-JPEGli",text:$model.tail).disabled(!model.add).frame(width:150)
                    Spacer()
                    Text(model.options.formats.map{"Foto"+model.suffix+"."+$0}.joined(separator:"  +  ")).foregroundStyle(.secondary).lineLimit(1).truncationMode(.middle)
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
                Text(model.selection.isEmpty ? "Bilder ablegen oder auswählen":"\(model.selection.count) Bilder exportieren")
                    .font(.headline)
                Text(model.selection.isEmpty ? "TIFF, JPG, PNG und WebP":model.options.title)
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
                Link(destination:project){Label("GitHub",systemImage:"arrow.up.right.square")}
                Button("Protokoll"){Log.open()}
            }
            if !bridge {
                VStack(spacing:12) {
                    HStack(spacing:12) {
                        FormatCard(title:"JPG · JPEGli",web:false,on:$model.options.jpg,value:$model.options.jpegQuality,lossless:.constant(false))
                        FormatCard(title:"WebP",web:true,on:$model.options.web,value:$model.options.webQuality,lossless:$model.options.lossless)
                    }
                    sizing
                    location
                    dropArea
                }.disabled(model.busy)
            } else {
                Text("Capture One   ·   "+model.options.title).font(.headline)
                Text("Temporäre TIFFs aus "+stage).foregroundStyle(.secondary)
            }
            ProgressView(value:model.progress).progressViewStyle(.linear)
            Text(model.enabled ? model.status:"Bitte JPG oder WebP auswählen.").lineLimit(2).truncationMode(.middle).font(.callout)
            HStack {
                Button("Ziel im Finder zeigen"){if let dir=model.last {NSWorkspace.shared.open(dir)}}.disabled(model.last==nil)
                Spacer()
                if model.busy {
                    Button("Anhalten"){model.stop()}.disabled(model.stopping)
                } else if !bridge {
                    if !model.selection.isEmpty {Button("Auswahl leeren"){model.selection=[];model.status="Bereit."}}
                    Button("Einstellungen speichern"){model.save()}.keyboardShortcut("s").buttonStyle(.borderedProminent).disabled(!model.enabled)
                }
            }
        }.padding(20).tint(accent).frame(maxWidth:.infinity,maxHeight:.infinity,alignment:.topLeading)
    }
}

final class Delegate:NSObject,NSApplicationDelegate,NSWindowDelegate,NSToolbarDelegate {
    let model=Model()
    var window:NSWindow!
    func applicationWillFinishLaunching(_ notification:Notification){
        if !bridge {NSApp.servicesProvider=self}
        let menu=NSMenu()
        let main=NSMenu()
        let app=NSMenuItem()
        menu.addItem(app);app.submenu=main
        main.addItem(withTitle:"Über JPEGli",action:#selector(NSApplication.orderFrontStandardAboutPanel(_:)),keyEquivalent:"")
        main.addItem(.separator())
        main.addItem(withTitle:"JPEGli ausblenden",action:#selector(NSApplication.hide(_:)),keyEquivalent:"h")
        main.addItem(withTitle:"JPEGli beenden",action:#selector(NSApplication.terminate(_:)),keyEquivalent:"q")
        let file=NSMenu(title:"Ablage"), item=NSMenuItem()
        menu.addItem(item);item.submenu=file
        if !bridge {file.addItem(withTitle:"Bilder öffnen …",action:#selector(openFiles),keyEquivalent:"o").target=self}
        file.addItem(withTitle:"Fenster schließen",action:#selector(NSWindow.performClose(_:)),keyEquivalent:"w")
        let edits=NSMenu(title:"Bearbeiten"),edit=NSMenuItem()
        menu.addItem(edit);edit.submenu=edits
        for (s,key,action) in [("Ausschneiden","x","cut:"),("Kopieren","c","copy:"),("Einsetzen","v","paste:"),("Alles auswählen","a","selectAll:")] {
            edits.addItem(withTitle:s,action:NSSelectorFromString(action),keyEquivalent:key)
        }
        NSApp.mainMenu=menu
        let hosting=NSHostingController(rootView:MainView(model:model))
        let w=NSWindow(contentViewController:hosting)
        w.styleMask=[.titled,.resizable,.closable,.miniaturizable]
        w.title=bridge ? "JPEGli Export":"JPEGli"
        w.isReleasedWhenClosed=false
        w.contentMinSize=bridge ? NSSize(width:480,height:275):NSSize(width:690,height:680)
        w.setContentSize(bridge ? NSSize(width:540,height:290):NSSize(width:800,height:710))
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
        item.label=photo ? "Bilder öffnen":"Zielordner"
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
            error.pointee="Keine unterstützten Bilder ausgewählt.";return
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
