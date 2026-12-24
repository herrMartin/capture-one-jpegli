// SPDX-License-Identifier: GPL-3.0-only
import SwiftUI
import AppKit
import UniformTypeIdentifiers
import Darwin

let project=URL(string:"https://github.com/herrMartin/capture-one-jpegli")!
let version=(Bundle.main.object(forInfoDictionaryKey:"CFBundleShortVersionString") as? String ?? "1.5.0")+" Beta 1"
let accent=Color(red:1,green:0.06,blue:0.45)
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
    @Published var mode=0 {
        didSet {if mode==2 {options.formatFolders=false}}
    }
    @Published private(set) var zoom=100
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
    static let zoomLevels=[85,100,110,125,150,175]

    init(){
        let saved=defaults.integer(forKey:"interfaceZoom")
        if Self.zoomLevels.contains(saved) {zoom=saved}
    }
    func setZoom(_ amount:Int){
        zoom=amount
        defaults.set(amount,forKey:"interfaceZoom")
    }
    func openExportSettings() {
        let workspace=NSWorkspace.shared
        let sibling=Bundle.main.bundleURL.deletingLastPathComponent().appendingPathComponent("JPEGli.app")
        let url=Bundle(url:sibling)?.bundleIdentifier=="local.c1jpegli.app" ? sibling:
            workspace.urlForApplication(withBundleIdentifier:"local.c1jpegli.app")
        guard let app=url else {
            status=tr("JPEGli zum Bearbeiten der Exportvorgabe öffnen.","Open JPEGli to edit the export preset.")
            return
        }
        workspace.openApplication(at:app,configuration:NSWorkspace.OpenConfiguration()) {_,error in
            if let error {DispatchQueue.main.async {self.status=error.localizedDescription}}
        }
    }
    var destinationTitle:String {
        switch mode {
        case 1:return folder?.lastPathComponent ?? tr("Zielordner auswählen","Choose output folder")
        case 2:return tr("Originale ersetzen","Replace originals")
        default:return tr("Neben den Originalen","Next to originals")
        }
    }
    func preview(_ format:String)->String {
        let stem=selection.first?.deletingPathExtension().lastPathComponent ?? tr("Foto","Photo")
        return stem+suffix+"."+format
    }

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
        p.prompt=tr("Hinzufügen","Add")
        if p.runModal() == .OK {receive(p.urls)}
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
        // A batch can use multiple resize passes per file at different depths.
        let metalStart=metalResizeCount()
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
            let passes=metalResizeCount()-metalStart
            let usage=job.settings.resize ? tr("  ·  GPU-Durchläufe \(passes)","  ·  GPU passes \(passes)"):""
            let sizes=bytes.string(fromByteCount:current.bytesIn)+" → "+bytes.string(fromByteCount:current.bytesOut)
            let summary=(current.cancelled ? tr("Gestoppt  ·  ","Stopped  ·  "):"")+tr("\(n) / \(files.count) fertig  ·  \(t) s  ·  ","\(n) / \(files.count) complete  ·  \(t) s  ·  ")+sizes+usage
            Log.append(job.settings.title+"   "+summary+"\n"+current.errors.joined(separator:"\n"))
            DispatchQueue.main.async {
                self.status=summary+(current.errors.isEmpty ? "":tr("\n\(current.errors.count) Fehler  ·  ","\n\(current.errors.count) errors  ·  ")+current.errors[0])
                self.last=current.last;self.batch=nil;self.busy=false;self.stopping=false
                if bridge {self.flush()}
            }
        }
    }
}

final class Delegate:NSObject,NSApplicationDelegate,NSWindowDelegate {
    let model=Model()
    var window:NSWindow!
    func applicationWillFinishLaunching(_ notification:Notification){
        if !bridge {NSApp.servicesProvider=self}
        refreshMenus();createWindow()
    }
    func refreshMenus(){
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
        w.appearance=NSAppearance(named:.darkAqua)
        if !bridge {w.titleVisibility = .hidden}
        w.isReleasedWhenClosed=false
        w.contentMinSize=bridge ? NSSize(width:480,height:305):NSSize(width:600,height:530)
        let available=NSScreen.main?.visibleFrame.size ?? NSSize(width:1180,height:890)
        let size=NSSize(width:min(1180,available.width-28),height:min(840,available.height-54))
        w.setContentSize(bridge ? NSSize(width:540,height:320):size)
        w.center();w.setFrameAutosaveName(bridge ? "JPEGliExport14":"JPEGliMain14")
        w.delegate=self
        window=w
    }
    @objc func openFiles(){model.pick()}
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
        if let status=PresetCommand.run(Array(CommandLine.arguments.dropFirst())) {exit(status)}
        signal(SIGPIPE,SIG_IGN)
        let app=NSApplication.shared
        let delegate=Delegate()
        app.setActivationPolicy(.regular)
        app.delegate=delegate
        withExtendedLifetime(delegate){app.run()}
    }
}

#endif
