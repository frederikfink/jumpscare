import SwiftUI

struct SettingsView: View {
    @Bindable var preferences: Preferences
    let calendar: CalendarStore
    @State private var isCustom: Bool

    private static let presets = [1, 5]

    init(preferences: Preferences, calendar: CalendarStore) {
        self.preferences = preferences
        self.calendar = calendar
        _isCustom = State(initialValue: !Self.presets.contains(preferences.leadMinutes))
    }

    var body: some View {
        Form {
            Section {
                Picker("Show before", selection: preset) {
                    ForEach(Self.presets, id: \.self) { Text("\($0) min").tag(Int?.some($0)) }
                    Text("Custom").tag(Int?.none)
                }
                .pickerStyle(.segmented)
                if isCustom {
                    LabeledContent("Minutes before") {
                        TextField("Minutes before", value: minutes, format: .number)
                            .labelsHidden()
                            .frame(width: 48)
                        Stepper("Minutes before", value: minutes, in: 1...60).labelsHidden()
                    }
                }
            }
            Section("Calendars") {
                if calendar.hasAccess {
                    ForEach(calendar.calendars) { Toggle($0.title, isOn: isIncluded($0.id)) }
                } else {
                    CalendarAccessButton()
                }
            }
            Section {
                Picker("Menu bar icon", selection: $preferences.menuBarIcon) {
                    ForEach(MenuBarIcon.allCases, id: \.self) { icon in
                        Image(systemName: icon.symbol(isFilled: preferences.isMenuBarIconFilled))
                            .accessibilityLabel(String(describing: icon))
                    }
                }
                .pickerStyle(.segmented)
                Picker("Icon style", selection: $preferences.isMenuBarIconFilled) {
                    Text("Default").tag(false)
                    Text("Filled").tag(true)
                }
                .pickerStyle(.segmented)
                Toggle("Open at login", isOn: $preferences.opensAtLogin)
            }
        }
        .formStyle(.grouped)
        .frame(width: 440)
        .frame(minHeight: 320)
    }

    /// nil is Custom.
    private var preset: Binding<Int?> {
        Binding {
            isCustom ? nil : preferences.leadMinutes
        } set: {
            isCustom = $0 == nil
            if let minutes = $0 { preferences.leadMinutes = minutes }
        }
    }

    private var minutes: Binding<Int> {
        Binding {
            preferences.leadMinutes
        } set: {
            preferences.leadMinutes = min(max($0, 1), 60)
        }
    }

    private func isIncluded(_ id: String) -> Binding<Bool> {
        Binding {
            !preferences.excludedCalendars.contains(id)
        } set: { isIncluded in
            if isIncluded {
                preferences.excludedCalendars.remove(id)
            } else {
                preferences.excludedCalendars.insert(id)
            }
        }
    }
}

struct CalendarAccessButton: View {
    @Environment(\.openURL) private var openURL

    var body: some View {
        Button("Allow calendar access…") {
            openURL(URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Calendars")!)
        }
    }
}
