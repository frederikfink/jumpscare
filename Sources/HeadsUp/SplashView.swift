import SwiftUI

struct SplashView: View {
    let splash: Splash
    let act: (SplashAction) -> Void
    @Environment(\.colorScheme) private var colorScheme

    var body: some View {
        VStack(spacing: 56) {
            if splash.meetings.count == 1 {
                VStack(spacing: 14) {
                    title(splash.meetings[0], size: 72)
                    time(size: 28)
                }
                .multilineTextAlignment(.center)
            } else {
                VStack(alignment: .leading, spacing: 32) {
                    ForEach(splash.meetings) { meeting in
                        HStack(spacing: 48) {
                            VStack(alignment: .leading, spacing: 6) {
                                title(meeting, size: 40)
                                time(size: 22)
                            }
                            Spacer()
                            joinButton(meeting)
                        }
                    }
                }
                .frame(maxWidth: 760)
            }
            HStack(spacing: 14) {
                if splash.meetings.count == 1 { joinButton(splash.meetings[0]) }
                Button("Snooze") { act(.snooze) }
                Button("Dismiss") { act(.dismiss) }
            }
        }
        .buttonStyle(SplashButtonStyle(isProminent: false))
        .padding(80)
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(colorScheme == .dark ? Color.black : .white)
        .foregroundStyle(colorScheme == .dark ? Color.white : .black)
        .ignoresSafeArea()
    }

    private func title(_ meeting: Meeting, size: CGFloat) -> some View {
        Text(meeting.title)
            .font(.system(size: size, weight: .semibold))
            .lineLimit(2)
            .minimumScaleFactor(0.5)
    }

    private func time(size: CGFloat) -> some View {
        TimelineView(.periodic(from: splash.start, by: 1)) { context in
            Text("\(splash.start.formatted(date: .omitted, time: .shortened)) · \(splash.countdown(at: context.date))")
                .font(.system(size: size))
                .monospacedDigit()
                .opacity(0.6)
        }
    }

    @ViewBuilder private func joinButton(_ meeting: Meeting) -> some View {
        if let link = meeting.link {
            Button("Join") { act(.join(link)) }
                .buttonStyle(SplashButtonStyle(isProminent: true))
        }
    }
}

extension Splash {
    func countdown(at now: Date) -> String {
        let seconds = Int(start.timeIntervalSince(now).rounded(.up))
        if seconds > 0 { return String(format: "in %d:%02d", seconds / 60, seconds % 60) }
        let minutes = -seconds / 60
        return minutes == 0 ? "now" : "started \(minutes) min ago"
    }
}

/// The system's button styles bring in the accent color.
private struct SplashButtonStyle: ButtonStyle {
    let isProminent: Bool
    @Environment(\.colorScheme) private var colorScheme

    func makeBody(configuration: Configuration) -> some View {
        let ink = colorScheme == .dark ? Color.white : .black
        let paper = colorScheme == .dark ? Color.black : .white
        configuration.label
            .font(.system(size: 20, weight: .medium))
            .foregroundStyle(isProminent ? paper : ink)
            .padding(.horizontal, 26)
            .padding(.vertical, 11)
            .background(ink.opacity(isProminent ? 1 : 0.14), in: .rect(cornerRadius: 10))
            .opacity(configuration.isPressed ? 0.6 : 1)
    }
}
