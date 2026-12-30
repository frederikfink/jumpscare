import Foundation
import Observation
import ServiceManagement

@MainActor @Observable final class Preferences {
    var leadMinutes = UserDefaults.standard.object(forKey: "leadMinutes") as? Int ?? 1 {
        didSet { UserDefaults.standard.set(leadMinutes, forKey: "leadMinutes") }
    }

    /// Excluded rather than included, so a new calendar starts ticked.
    var excludedCalendars = Set(UserDefaults.standard.stringArray(forKey: "excludedCalendars") ?? []) {
        didSet { UserDefaults.standard.set(Array(excludedCalendars), forKey: "excludedCalendars") }
    }

    var menuBarIcon = UserDefaults.standard.string(forKey: "menuBarIcon").flatMap(MenuBarIcon.init) ?? .calendar {
        didSet { UserDefaults.standard.set(menuBarIcon.rawValue, forKey: "menuBarIcon") }
    }

    var isMenuBarIconFilled = UserDefaults.standard.bool(forKey: "isMenuBarIconFilled") {
        didSet { UserDefaults.standard.set(isMenuBarIconFilled, forKey: "isMenuBarIconFilled") }
    }

    /// Read from macOS each time, since it can also change in System Settings.
    var opensAtLogin: Bool {
        get {
            access(keyPath: \.opensAtLogin)
            return SMAppService.mainApp.status == .enabled
        }
        set {
            withMutation(keyPath: \.opensAtLogin) {
                do {
                    try newValue ? SMAppService.mainApp.register() : SMAppService.mainApp.unregister()
                } catch {
                    NSLog("Jumpscare couldn't change opening at login: \(error)")
                }
                // Someone who once turned it off in System Settings has to allow it there.
                if newValue, SMAppService.mainApp.status == .requiresApproval {
                    SMAppService.openSystemSettingsLoginItems()
                }
            }
        }
    }
}
