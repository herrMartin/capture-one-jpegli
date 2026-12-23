// SPDX-License-Identifier: GPL-3.0-only
import Foundation

enum Language {
    private static let store=UserDefaults(suiteName:"local.c1jpegli.shared")!
    static var english=read()
    static func read()->Bool {
        store.synchronize()
        if let code=store.string(forKey:"language") {return code=="en"}
        return !(Locale.preferredLanguages.first ?? "en").lowercased().hasPrefix("de")
    }
    static func save(){
        store.set(english ? "en":"de",forKey:"language")
        store.synchronize()
    }
}
func tr(_ de:String,_ en:String)->String {Language.english ? en:de}
