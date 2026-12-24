// SPDX-License-Identifier: GPL-3.0-only
import Darwin
import Foundation

// This command accepts option keys and integers only. Files opened through
// Finder, drag-and-drop or Capture One are handled by the app delegate.
enum PresetCommand {
    static func report(_ settings:Settings,english:Bool)->String {
        let mask=(settings.jpg ? 1:0)+(settings.web ? 2:0)+(settings.avif ? 4:0)
        let values=[mask,settings.jpegQuality,settings.webQuality,settings.lossless ? 1:0,
                    settings.avifQuality,settings.avifDepth,settings.resize ? 1:0,settings.axis,
                    settings.size,settings.direction,settings.gamma ? 1:0,settings.formatFolders ? 1:0,
                    settings.sliderLimit,settings.gpuMode]
        return ([english ? "en":"de"] + values.map(String.init)).joined(separator:"\n")
    }

    static func updated(_ settings:Settings,_ key:String,_ raw:String) throws -> Settings {
        guard let value=Int(raw) else {throw invalidValue()}
        var next=settings
        switch key {
        case "formats" where (1...7).contains(value):
            next.jpg=value&1 != 0; next.web=value&2 != 0; next.avif=value&4 != 0
        case "jpegQuality":next.jpegQuality=value
        case "webQuality":next.webQuality=value
        case "avifQuality":next.avifQuality=value
        case "avifDepth":next.avifDepth=value
        case "size":next.size=value
        case "axis":next.axis=value
        case "direction":next.direction=value
        case "sliderLimit":next.sliderLimit=value
        case "gpuMode":next.gpuMode=value
        case "lossless" where (0...1).contains(value):next.lossless=value==1
        case "resize" where (0...1).contains(value):next.resize=value==1
        case "gamma" where (0...1).contains(value):next.gamma=value==1
        case "formatFolders" where (0...1).contains(value):next.formatFolders=value==1
        default:throw invalidValue()
        }
        try next.validate()
        return next
    }

    private static func invalidValue()->Problem {
        Problem(tr("Bitte eine gültige Einstellung eingeben.","Enter a valid setting."))
    }

    static func run(_ arguments:[String],store:UserDefaults=defaults)->Int32? {
        guard let command=arguments.first,["--preset-read","--preset-set"].contains(command) else {return nil}
        do {
            if command=="--preset-read" && arguments.count==1 {
                print(report(Settings.load(from:store),english:Language.english))
            } else if command=="--preset-set" && arguments.count==3 {
                let path=fm.temporaryDirectory.appendingPathComponent("local.c1jpegli.preset.lock").path
                let lock=open(path,O_CREAT|O_RDWR|O_NOFOLLOW,0o600)
                guard lock>=0 else {throw CocoaError(.fileWriteUnknown)}
                defer {close(lock)}
                guard flock(lock,LOCK_EX)==0 else {throw CocoaError(.fileWriteUnknown)}
                let current=Settings.load(from:store)
                try updated(current,arguments[1],arguments[2]).save(to:store)
            } else {throw invalidValue()}
            return 0
        } catch {
            FileHandle.standardError.write(Data(error.localizedDescription.utf8))
            return 1
        }
    }
}
