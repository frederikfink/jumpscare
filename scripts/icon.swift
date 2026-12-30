// Draws the app icon into an .iconset folder: swift scripts/icon.swift <folder>
import AppKit

let black = CGColor(gray: 0, alpha: 1)
let white = CGColor(gray: 1, alpha: 1)
let red = CGColor(srgbRed: 1, green: 0, blue: 0, alpha: 1)

func fill(_ rect: CGRect, radius: CGFloat, _ color: CGColor, in context: CGContext) {
    context.addPath(CGPath(roundedRect: rect, cornerWidth: radius, cornerHeight: radius, transform: nil))
    context.setFillColor(color)
    context.fillPath()
}

/// Draws on Apple's 1024-point icon grid, where the tile is 824 points wide.
func drawIcon(in context: CGContext) {
    fill(CGRect(x: 100, y: 100, width: 824, height: 824), radius: 185, black, in: context)

    // A flinch: twelve uneven lines bursting from a red dot.
    context.translateBy(x: 512, y: 512)
    fill(CGRect(x: -60, y: -60, width: 120, height: 120), radius: 60, red, in: context)
    for lineEnd in [330, 215, 285, 200, 320, 225, 300, 205, 335, 215, 280, 230] {
        fill(CGRect(x: -25, y: 130, width: 50, height: lineEnd - 130), radius: 25, white, in: context)
        context.rotate(by: -.pi / 6)
    }
}

let folder = URL(filePath: CommandLine.arguments[1])
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)

// Without 16 and 32, which macOS would put on a gray tile. It scales these down instead.
for points in [128, 256, 512] {
    for scale in [1, 2] {
        let pixels = points * scale
        let context = CGContext(
            data: nil, width: pixels, height: pixels, bitsPerComponent: 8, bytesPerRow: 0,
            space: CGColorSpace(name: CGColorSpace.sRGB)!,
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        context.scaleBy(x: CGFloat(pixels) / 1024, y: CGFloat(pixels) / 1024)
        drawIcon(in: context)
        let png = NSBitmapImageRep(cgImage: context.makeImage()!).representation(using: .png, properties: [:])!
        let suffix = scale == 2 ? "@2x" : ""
        try png.write(to: folder.appending(path: "icon_\(points)x\(points)\(suffix).png"))
    }
}
