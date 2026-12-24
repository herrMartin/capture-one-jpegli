// SPDX-License-Identifier: GPL-3.0-only
import Foundation

struct CaptureOneMenu {
    let home:URL
    let bundledScript:URL
    let preferences:UserDefaults
    private let manager=FileManager.default
    private let ownershipKey="captureOneMenuScript"
    private var directory:URL {
        home.appendingPathComponent("Library/Scripts/Capture One Scripts",isDirectory:true)
    }
    private var target:URL {directory.appendingPathComponent("JPEGli Export Settings.scpt")}

    var installed:Bool {
        guard let owned=preferences.data(forKey:ownershipKey),
              let info=try? target.resourceValues(forKeys:[.isRegularFileKey,.isSymbolicLinkKey,.fileSizeKey]),
              info.isRegularFile==true,info.isSymbolicLink != true,info.fileSize==owned.count
        else {return false}
        return (try? Data(contentsOf:target))==owned
    }
    var updateAvailable:Bool {
        guard installed,let script=try? Data(contentsOf:bundledScript) else {return false}
        return script != preferences.data(forKey:ownershipKey)
    }
    func add() throws {
        let script=try Data(contentsOf:bundledScript)
        try manager.createDirectory(at:directory,withIntermediateDirectories:true)
        try script.write(to:target,options:.withoutOverwriting)
        preferences.set(script,forKey:ownershipKey)
        preferences.synchronize()
    }
    func update() throws {
        guard installed else {throw CocoaError(.fileNoSuchFile)}
        let script=try Data(contentsOf:bundledScript)
        try script.write(to:target,options:.atomic)
        preferences.set(script,forKey:ownershipKey)
        preferences.synchronize()
    }
    func remove() throws {
        guard installed else {throw CocoaError(.fileNoSuchFile)}
        try manager.trashItem(at:target,resultingItemURL:nil)
        preferences.removeObject(forKey:ownershipKey)
        preferences.synchronize()
    }
}
