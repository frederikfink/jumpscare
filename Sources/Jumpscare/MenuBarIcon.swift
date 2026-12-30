/// The SF Symbols to choose from for the menu bar.
enum MenuBarIcon: String, CaseIterable {
    case calendar, bell, alarm, video
    case coffee = "cup.and.saucer"
    case bolt, eye
    case masks = "theatermasks"

    func symbol(isFilled: Bool) -> String {
        guard isFilled else { return rawValue }
        // Apple has no calendar.fill.
        return self == .calendar ? "calendar.circle.fill" : rawValue + ".fill"
    }
}
