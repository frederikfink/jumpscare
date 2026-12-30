import AppKit
import SwiftUI

enum SplashAction: Sendable { case join(URL), snooze, dismiss }

/// Owns the windows: every display, above full-screen apps, keyboard, first-second guard.
@MainActor final class SplashPresenter {
    private let onAction: (SplashAction, Splash) -> Void
    private var splash: Splash?
    private var panels: [SplashPanel] = []
    private var appearedAt: TimeInterval = 0

    init(onAction: @escaping (SplashAction, Splash) -> Void) {
        self.onAction = onAction
        Task {
            let changes = NotificationCenter.default
                .notifications(named: NSApplication.didChangeScreenParametersNotification).map { _ in }
            for await _ in changes { rebuild() }
        }
    }

    /// Safe to call every second. nil takes the splash down.
    func present(_ splash: Splash?) {
        guard splash != self.splash else { return }
        // An edited title keeps the running guard. A new splash starts its own.
        if splash?.start != self.splash?.start {
            appearedAt = ProcessInfo.processInfo.systemUptime
        }
        let wasShowing = self.splash != nil
        self.splash = splash
        if splash == nil {
            panels.forEach { $0.fadeOut() }
            panels = []
        } else {
            rebuild()
            if !wasShowing { panels.forEach { $0.fadeIn() } }
        }
    }

    private func rebuild() {
        panels.forEach { $0.close() }
        panels = []
        guard let splash else { return }

        panels = NSScreen.screens.map { screen in
            let view = SplashView(splash: splash) { [onAction] in onAction($0, splash) }
            return SplashPanel(on: screen, view: view) { [weak self] in self?.keyDown($0) }
        }
        panels.forEach { $0.orderFrontRegardless() }
        let underPointer = panels.first { $0.frame.contains(NSEvent.mouseLocation) }
        (underPointer ?? panels.first)?.makeKey()
    }

    private func keyDown(_ event: NSEvent) {
        // Someone typing when the splash appears must not join or dismiss by accident.
        guard let splash, !event.isARepeat, event.timestamp - appearedAt >= 1 else { return }
        switch event.keyCode {
        case 36, 76:  // Return, Enter
            if let link = splash.meetings.compactMap(\.link).first { onAction(.join(link), splash) }
        case 53:  // Esc
            onAction(.dismiss, splash)
        default:
            break
        }
    }
}

/// Takes the keyboard without activating the app, so a full-screen app stays where it is.
private final class SplashPanel: NSPanel {
    private let onKeyDown: (NSEvent) -> Void

    init(on screen: NSScreen, view: SplashView, onKeyDown: @escaping (NSEvent) -> Void) {
        self.onKeyDown = onKeyDown
        super.init(
            contentRect: screen.frame, styleMask: [.borderless, .nonactivatingPanel],
            backing: .buffered, defer: false)
        level = .screenSaver
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        hidesOnDeactivate = false
        isReleasedWhenClosed = false
        animationBehavior = .none
        isOpaque = false
        backgroundColor = .clear
        let blur = NSVisualEffectView()
        blur.material = .fullScreenUI
        blur.state = .active
        contentView = blur
        let content = FirstClickHostingView(rootView: view)
        content.frame = blur.bounds
        content.autoresizingMask = [.width, .height]
        blur.addSubview(content)
        setFrame(screen.frame, display: true)
    }

    func fadeIn() {
        alphaValue = 0
        fade(to: 1)
    }

    func fadeOut() {
        ignoresMouseEvents = true
        fade(to: 0) { [self] in close() }
    }

    private func fade(to alpha: CGFloat, then completion: @escaping @MainActor @Sendable () -> Void = {}) {
        NSAnimationContext.runAnimationGroup { context in
            context.duration = 0.25
            animator().alphaValue = alpha
        } completionHandler: {
            MainActor.assumeIsolated { completion() }
        }
    }

    override var canBecomeKey: Bool { true }

    override func sendEvent(_ event: NSEvent) {
        switch event.type {
        case .keyDown: onKeyDown(event)
        case .keyUp: break
        default: super.sendEvent(event)
        }
    }

    /// Shortcuts such as ⌘Q were meant for the app behind the splash.
    override func performKeyEquivalent(with event: NSEvent) -> Bool { true }
}

/// Lets the first click press a button on a display that doesn't have the keyboard.
private final class FirstClickHostingView: NSHostingView<SplashView> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}
