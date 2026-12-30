import Foundation
import Observation

@MainActor @Observable final class Preferences {
    var leadMinutes = 1
    /// Excluded rather than included, so a new calendar starts ticked.
    var excludedCalendars: Set<String> = []
    var opensAtLogin: Bool {
        get { fatalError("not implemented") }
        set { fatalError("not implemented") }
    }
}
