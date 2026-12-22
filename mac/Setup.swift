import AppKit
import CoreServices
let app = NSApplication.shared
app.setActivationPolicy(.regular)
app.activate(ignoringOtherApps:true)
let choice=NSAlert()
choice.messageText="JPEGli 1.2.0 Beta installieren"
choice.informativeText="Beide Varianten enthalten die App und den Finder-Dienst „Mit JPEGli exportieren“. Installation in deinem Programme-Ordner. Die Integration ergänzt JPEGli Export für „Öffnen mit“ in Capture One."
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

        }
    }
    let staging=dir.appendingPathComponent(".jpegli-install-"+UUID().uuidString)
    try fm.createDirectory(at:staging,withIntermediateDirectories:false)
    defer {try? fm.removeItem(at:staging)}
    for name in names {
        try fm.copyItem(at:Bundle.main.resourceURL!.appendingPathComponent(name),to:staging.appendingPathComponent(name))
    }
    for name in names {
        let copy=staging.appendingPathComponent(name), dst=dir.appendingPathComponent(name)
        if fm.fileExists(atPath:dst.path){
            _=try fm.replaceItemAt(dst,withItemAt:copy,options:.usingNewMetadataOnly)
        } else {try fm.moveItem(at:copy,to:dst)}
        LSRegisterURL(dst as CFURL,true)
    }
    NSUpdateDynamicServices()
    let report=NSAlert()
    report.messageText="JPEGli ist installiert."
    report.informativeText=both ? "Einmal in Capture One ein Rezept mit TIFF (8 Bit, sRGB), Unterordner _C1-JPEGli-TIFF und „Öffnen mit → JPEGli Export“ anlegen. Nur temporäre TIFFs in diesem Ordner ablegen." : "Wähle im Finder „Dienste → Mit JPEGli exportieren“ oder „Öffnen mit → JPEGli“."
    report.runModal()
    NSWorkspace.shared.activateFileViewerSelecting([dir.appendingPathComponent("JPEGli.app")])
} catch {NSAlert(error:error).runModal();exit(1)}

