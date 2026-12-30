import SwiftUI

/// Shown on the first launch, to get someone from nothing to their first splash.
struct WelcomeView: View {
    let calendar: CalendarStore
    let preferences: Preferences
    let showTestSplash: () -> Void
    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.dismiss) private var dismiss

    var body: some View {
        VStack(alignment: .leading, spacing: 32) {
            VStack(alignment: .leading, spacing: 8) {
                Image(nsImage: NSApp.applicationIconImage)
                    .resizable()
                    .frame(width: 72, height: 72)
                    .padding(.leading, -6)
                Text("Welcome to Jumpscare").font(.system(size: 32)).tracking(-0.5)
                Text("It fills your screen before a meeting starts, so you can't miss it.")
                    .foregroundStyle(.secondary)
            }
            VStack(alignment: .leading, spacing: 22) {
                step(
                    1, "Let it see your meetings", "They never leave your Mac.",
                    isDone: calendar.hasAccess
                ) {
                    if !calendar.hasAccess { CalendarAccessButton(calendar: calendar, title: "Allow") }
                }
                step(2, "Connect your calendar", accountsText, isDone: !calendar.accounts.isEmpty) {
                    AddAccountButton()
                }
                step(
                    3, "Open at login", "So it's there after a restart.",
                    isDone: preferences.opensAtLogin
                ) {
                    if !preferences.opensAtLogin { Button("Turn on") { preferences.opensAtLogin = true } }
                }
            }
            HStack(spacing: 10) {
                Button("Done") { dismiss() }.buttonStyle(PillButtonStyle(isProminent: true, textSize: 14))
                Button("Show a test splash", action: showTestSplash)
                Spacer()
                Text("Find it in the menu bar").foregroundStyle(.secondary)
            }
        }
        .font(.system(size: 14))
        .buttonStyle(PillButtonStyle(isProminent: false, textSize: 14))
        .padding(40)
        .frame(width: 560)
        .background(colorScheme == .dark ? Color.black : .white)
        // A Dock icon while it's open, to find the way back from System Settings.
        .onAppear {
            NSApp.setActivationPolicy(.regular)
            // A moment later, once macOS has the Dock icon. Until then it opens behind other windows.
            Task { NSApp.activate(ignoringOtherApps: true) }
        }
        .onDisappear { NSApp.setActivationPolicy(.accessory) }
    }

    private var accountsText: String {
        calendar.accounts.isEmpty
            ? "Sign in and turn on Calendars."
            : "Connected: \(calendar.accounts.formatted())"
    }

    private func step(
        _ number: Int, _ title: String, _ detail: String, isDone: Bool,
        @ViewBuilder button: () -> some View
    ) -> some View {
        HStack(spacing: 16) {
            Image(systemName: isDone ? "checkmark.circle.fill" : "\(number).circle")
                .font(.system(size: 24, weight: .light))
                .accessibilityLabel(isDone ? "Done" : "Step \(number)")
            VStack(alignment: .leading, spacing: 2) {
                Text(title).font(.system(size: 16))
                Text(detail).foregroundStyle(.secondary)
            }
            Spacer()
            button()
        }
        .frame(minHeight: 40)
    }
}

/// Asks the first time. macOS only asks once, so after that it opens System Settings.
struct CalendarAccessButton: View {
    let calendar: CalendarStore
    var title = "Allow calendar access…"
    @Environment(\.openURL) private var openURL

    var body: some View {
        Button(title) {
            if CalendarStore.hasNeverAsked {
                Task { await calendar.requestAccess() }
            } else {
                openURL(URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Calendars")!)
            }
        }
    }
}

/// macOS does the signing in, so Jumpscare never sees a password.
struct AddAccountButton: View {
    @Environment(\.openURL) private var openURL

    var body: some View {
        Button("Add Google account…") {
            openURL(URL(string: "x-apple.systempreferences:com.apple.Internet-Accounts-Settings.extension")!)
        }
    }
}
