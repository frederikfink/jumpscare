import AppKit
import Sparkle

/// Keeps the app up to date. Sparkle downloads a new version and checks it was signed with
/// our key, and this swaps it in at a quiet moment, since the app is hardly ever quit.
@MainActor final class Updater: NSObject, SPUUpdaterDelegate {
    private let isQuiet: () -> Bool
    private var install: (() -> Void)?
    private lazy var controller = SPUStandardUpdaterController(
        startingUpdater: false, updaterDelegate: self, userDriverDelegate: nil)

    init(isQuiet: @escaping () -> Bool) {
        self.isQuiet = isQuiet
        super.init()
        controller.startUpdater()
        Task {
            while true {
                installIfQuiet()
                try? await Task.sleep(for: .seconds(10))
            }
        }
    }

    /// When off, Sparkle still looks for updates but asks before installing one.
    var isAutomatic: Bool {
        get { controller.updater.automaticallyDownloadsUpdates }
        set { controller.updater.automaticallyDownloadsUpdates = newValue }
    }

    func check() {
        NSApp.activate()
        controller.checkForUpdates(nil)
    }

    func updater(
        _ updater: SPUUpdater, willInstallUpdateOnQuit item: SUAppcastItem,
        immediateInstallationBlock immediateInstallHandler: @escaping () -> Void
    ) -> Bool {
        install = immediateInstallHandler
        return true
    }

    private func installIfQuiet() {
        let isWindowOpen = NSApp.windows.contains { $0.isVisible && $0.styleMask.contains(.titled) }
        guard let install, !isWindowOpen, isQuiet() else { return }
        self.install = nil
        install()
    }
}
