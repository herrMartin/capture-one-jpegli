import AppKit
let app = NSApplication.shared
app.setActivationPolicy(.regular)
app.activate(ignoringOtherApps:true)
let choice=NSAlert()
choice.messageText="JPEGli installieren"
choice.informativeText="Installation in deinem Programme-Ordner. Die Integration ergänzt JPEGli Export für „Öffnen mit“ in Capture One."
choice.addButton(withTitle:"Nur App")
choice.addButton(withTitle:"App + Capture One")
choice.addButton(withTitle:"Abbrechen")
let answer=choice.runModal()
if answer == .alertThirdButtonReturn {exit(0)}
let both=answer == .alertSecondButtonReturn
let fm=FileManager.default
let dir=fm.homeDirectoryForCurrentUser.appendingPathComponent("Applications")
do {
    try fm.createDirectory(at:dir,withIntermediateDirectories:true)
    let names = both ? ["JPEGli.app","JPEGli Export.app"] : ["JPEGli.app"]
    for name in names {
        let src=Bundle.main.resourceURL!.appendingPathComponent(name)
        let dst=dir.appendingPathComponent(name)
        if fm.fileExists(atPath:dst.path) {
            guard let existing=Bundle(url:dst)?.bundleIdentifier,existing == Bundle(url:src)?.bundleIdentifier else {throw CocoaError(.fileWriteFileExists)}
            if !NSRunningApplication.runningApplications(withBundleIdentifier:existing).isEmpty {
                let info=NSAlert();info.messageText="Bitte zuerst "+name+" beenden.";info.runModal();exit(1)
            }
            try fm.trashItem(at:dst,resultingItemURL:nil)
        }
        try fm.copyItem(at:src,to:dst)
    }
    let report=NSAlert()
    report.messageText="JPEGli ist installiert."
    report.informativeText=both ? "Einmal in Capture One ein Rezept mit TIFF (8 Bit, sRGB), Unterordner _C1-JPEGli-TIFF und „Öffnen mit → JPEGli Export“ anlegen. Nur temporäre TIFFs in diesem Ordner ablegen." : "Ziehe Bilder in JPEGli oder wähle sie dort aus."
    report.runModal()
    NSWorkspace.shared.activateFileViewerSelecting([dir.appendingPathComponent("JPEGli.app")])
} catch {NSAlert(error:error).runModal();exit(1)}

