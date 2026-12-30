import AppKit

enum SplashAction: Sendable { case join(URL), snooze, dismiss }

/// Owns the windows: every display, above full-screen apps, keyboard, first-second guard.
@MainActor final class SplashPresenter {
    init(onAction: @escaping (SplashAction, Splash) -> Void) { fatalError("not implemented") }
    /// Safe to call every second. nil takes the splash down.
    func present(_ splash: Splash?) { fatalError("not implemented") }
}
