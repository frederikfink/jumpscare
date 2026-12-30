import AppKit
import SwiftUI

/// The icons to choose from for the menu bar: SF Symbols, and the app icon's burst.
enum MenuBarIcon: String, CaseIterable {
    case calendar, bell, alarm, video
    case coffee = "cup.and.saucer"
    case bolt, eye
    case masks = "theatermasks"
    case burst

    func image(isFilled: Bool) -> Image {
        if let symbol = symbol(isFilled: isFilled) { return Image(systemName: symbol) }
        return Image(nsImage: .burst(isBold: isFilled))
    }

    /// nil for the burst, which isn't an SF Symbol.
    func symbol(isFilled: Bool) -> String? {
        switch self {
        case .burst: nil
        // Apple has no calendar.fill.
        case .calendar where isFilled: "calendar.circle.fill"
        default: isFilled ? rawValue + ".fill" : rawValue
        }
    }
}

private extension NSImage {
    /// The app icon's burst with eight lines instead of twelve, which blur together at
    /// this size. A template, so macOS colors it to match the menu bar.
    static func burst(isBold: Bool) -> NSImage {
        let image = NSImage(size: NSSize(width: 18, height: 18), flipped: false) { bounds in
            guard let context = NSGraphicsContext.current?.cgContext else { return false }
            context.translateBy(x: bounds.midX, y: bounds.midY)

            let radius = isBold ? 2.2 : 1.5
            context.fillEllipse(in: CGRect(x: -radius, y: -radius, width: radius * 2, height: radius * 2))
            context.setLineWidth(isBold ? 2 : 1.5)
            context.setLineCap(.round)
            for lineEnd in [8, 5.6, 6.6, 5.2, 7.8, 5.8, 7, 5.2] {
                context.move(to: CGPoint(x: 0, y: isBold ? 4.4 : 4))
                context.addLine(to: CGPoint(x: 0, y: lineEnd))
                context.strokePath()
                context.rotate(by: -.pi / 4)
            }
            return true
        }
        image.isTemplate = true
        return image
    }
}
