import SwiftUI

struct SplashView: View {
    let splash: Splash
    let act: (SplashAction) -> Void
    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var hasAppeared = false

    var body: some View {
        VStack(alignment: .leading, spacing: 48) {
            if splash.meetings.count == 1 {
                VStack(alignment: .leading, spacing: 14) {
                    title(splash.meetings[0], size: 72)
                    time(size: 28)
                }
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
        .buttonStyle(PillButtonStyle(isProminent: false))
        .offset(y: hasAppeared || reduceMotion ? 0 : 16)
        .onAppear { withAnimation(.smooth(duration: 0.45)) { hasAppeared = true } }
        .padding(120)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .leading)
        .background((colorScheme == .dark ? Color.black : .white).opacity(0.85))
        .foregroundStyle(colorScheme == .dark ? Color.white : .black)
        .ignoresSafeArea()
    }

    private func title(_ meeting: Meeting, size: CGFloat) -> some View {
        Text(meeting.title)
            .font(.system(size: size))
            .tracking(-size / 60)
            .lineLimit(2)
            .minimumScaleFactor(0.5)
    }

    private func time(size: CGFloat) -> some View {
        TimelineView(.periodic(from: splash.start, by: 1)) { context in
            let start = Text("\(splash.start.formatted(date: .omitted, time: .shortened)) · ")
                .foregroundStyle((colorScheme == .dark ? Color.white : .black).opacity(0.6))
            let countdown = Text(splash.countdown(at: context.date)).foregroundStyle(Color.accent)
            Text("\(start)\(countdown)")
                .font(.system(size: size))
                .monospacedDigit()
        }
    }

    @ViewBuilder private func joinButton(_ meeting: Meeting) -> some View {
        if let link = meeting.link {
            Button { act(.join(link)) } label: {
                HStack(spacing: 10) {
                    if let icon = MeetingService.icon(for: link) {
                        Image(nsImage: icon).resizable().scaledToFit().frame(width: 32, height: 32)
                            .padding(.vertical, -4)  // as tall a button as the ones beside it
                    }
                    Text("Join \(MeetingService(link).rawValue)")
                }
            }
            .buttonStyle(PillButtonStyle(isProminent: true))
        }
    }
}

private extension Color {
    /// #f00, the splash's only color.
    static let accent = Color(red: 1, green: 0, blue: 0)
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
struct PillButtonStyle: ButtonStyle {
    let isProminent: Bool
    var textSize: CGFloat = 20
    @Environment(\.colorScheme) private var colorScheme

    func makeBody(configuration: Configuration) -> some View {
        let ink = colorScheme == .dark ? Color.white : .black
        let paper = colorScheme == .dark ? Color.black : .white
        configuration.label
            .font(.system(size: textSize))
            .foregroundStyle(isProminent ? paper : ink)
            .padding(.horizontal, textSize * 1.3)
            .padding(.vertical, textSize * 0.55)
            .background(ink.opacity(isProminent ? 1 : 0.14), in: .capsule)
            .opacity(configuration.isPressed ? 0.6 : 1)
    }
}
