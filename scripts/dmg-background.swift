// Draws the DMG window's background: swift scripts/dmg-background.swift <folder>
// Light, since Finder always writes black names on a custom background.
import AppKit

let size = CGSize(width: 640, height: 400)
let folder = URL(filePath: CommandLine.arguments[1])

for scale in [1, 2] {
    let bitmap = NSBitmapImageRep(
        bitmapDataPlanes: nil, pixelsWide: Int(size.width) * scale, pixelsHigh: Int(size.height) * scale,
        bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
        colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    bitmap.size = size
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
    NSColor(white: 0.96, alpha: 1).setFill()
    CGRect(origin: .zero, size: size).fill()

    // Level with the icons, which scripts/dmg.py puts 170 points from the top.
    let arrow = NSBezierPath()
    arrow.move(to: CGPoint(x: 275, y: 230))
    arrow.line(to: CGPoint(x: 365, y: 230))
    arrow.move(to: CGPoint(x: 341, y: 254))
    arrow.line(to: CGPoint(x: 365, y: 230))
    arrow.line(to: CGPoint(x: 341, y: 206))
    arrow.lineWidth = 7
    arrow.lineCapStyle = .round
    arrow.lineJoinStyle = .round
    NSColor(srgbRed: 1, green: 0, blue: 0, alpha: 1).setStroke()
    arrow.stroke()

    let text = NSAttributedString(
        string: "Drag Jumpscare to Applications",
        attributes: [.font: NSFont.systemFont(ofSize: 17), .foregroundColor: NSColor(white: 0.35, alpha: 1)])
    text.draw(at: CGPoint(x: (size.width - text.size().width) / 2, y: 62))

    let png = bitmap.representation(using: .png, properties: [:])!
    try png.write(to: folder.appending(path: scale == 2 ? "background@2x.png" : "background.png"))
}
