// SPDX-License-Identifier: GPL-3.0-only
import AppKit
import CoreServices
let app = NSApplication.shared
app.setActivationPolicy(.regular)
app.activate(ignoringOtherApps:true)
let language=NSAlert()
language.messageText="JPEGli · Sprache / Language"
language.addButton(withTitle:Language.english ? "English":"Deutsch")
language.addButton(withTitle:Language.english ? "Deutsch":"English")
language.addButton(withTitle:tr("Abbrechen","Cancel"))
let picked=language.runModal()
if picked == .alertThirdButtonReturn {exit(0)}
if picked == .alertSecondButtonReturn {Language.english.toggle()}
let choice=NSAlert()
choice.messageText=tr("JPEGli 1.4.0 Beta 1 installieren","Install JPEGli 1.4.0 Beta 1")
choice.informativeText=tr("Beide Varianten enthalten die App und den Finder-Dienst „Mit JPEGli exportieren“. Installation in deinem Programme-Ordner. Die Integration ergänzt JPEGli Export für „Öffnen mit“ in Capture One.","Both options install the app and the Export with JPEGli Finder service in your user Applications folder. The integration adds JPEGli Export for Open With in Capture One.")
choice.addButton(withTitle:tr("Nur App","App only"))
choice.addButton(withTitle:"App + Capture One")
choice.addButton(withTitle:tr("Abbrechen","Cancel"))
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
                let info=NSAlert();info.messageText=tr("Bitte zuerst ","Please quit ")+name+tr(" beenden."," first.");info.runModal();exit(1)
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
    Language.save()
    NSUpdateDynamicServices()
    let report=NSAlert()
    report.messageText=tr("JPEGli ist installiert.","JPEGli is installed.")
    report.informativeText=both ? tr("Einmal in Capture One ein Rezept mit TIFF (8 oder 16 Bit, sRGB), Unterordner _C1-JPEGli-TIFF und „Öffnen mit → JPEGli Export“ anlegen. Nur temporäre TIFFs in diesem Ordner ablegen.","In Capture One, create an 8-bit or 16-bit sRGB TIFF recipe using the _C1-JPEGli-TIFF subfolder and Open With → JPEGli Export. Only store temporary TIFFs in that folder.") : tr("Wähle im Finder „Dienste → Mit JPEGli exportieren“ oder „Öffnen mit → JPEGli“.","In Finder, choose Services → Export with JPEGli or Open With → JPEGli.")
    report.runModal()
    NSWorkspace.shared.activateFileViewerSelecting([dir.appendingPathComponent("JPEGli.app")])
} catch {NSAlert(error:error).runModal();exit(1)}

