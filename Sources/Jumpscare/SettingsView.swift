import SwiftUI

struct SettingsView: View {
    @Bindable var preferences: Preferences
    let calendar: CalendarStore
    let updater: Updater
    @State private var isCustom: Bool
    @State private var updatesAutomatically: Bool

    private static let presets = [1, 5]

    init(preferences: Preferences, calendar: CalendarStore, updater: Updater) {
        self.preferences = preferences
        self.calendar = calendar
        self.updater = updater
        _updatesAutomatically = State(initialValue: updater.isAutomatic)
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
                    AddAccountButton()
                } else {
                    CalendarAccessButton(calendar: calendar)
                }
            }
            Section {
                Picker("Menu bar icon", selection: $preferences.menuBarIcon) {
                    ForEach(MenuBarIcon.allCases, id: \.self) { icon in
                        icon.image(isFilled: preferences.isMenuBarIconFilled)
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
                Toggle(isOn: $updatesAutomatically) {
                    Text("Update automatically")
                    Text("Version \(Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "")")
                }
                .onChange(of: updatesAutomatically) { updater.isAutomatic = updatesAutomatically }
            }
        }
        .formStyle(.grouped)
        .frame(width: 480)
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
