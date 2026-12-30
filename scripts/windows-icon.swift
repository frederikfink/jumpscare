// Draws the Windows app icon: swift scripts/windows-icon.swift windows/App/Jumpscare.ico
// The same flinch as scripts/icon.swift, filling its square, since Windows has no icon grid.
import AppKit

func png(_ pixels: Int) -> Data {
    let context = CGContext(
        data: nil, width: pixels, height: pixels, bitsPerComponent: 8, bytesPerRow: 0,
        space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    func fill(_ rect: CGRect, radius: CGFloat, _ color: CGColor) {
        context.addPath(CGPath(roundedRect: rect, cornerWidth: radius, cornerHeight: radius, transform: nil))
        context.setFillColor(color)
        context.fillPath()
    }
    // The tile is 824 points wide in scripts/icon.swift.
    context.scaleBy(x: CGFloat(pixels) / 824, y: CGFloat(pixels) / 824)
    fill(CGRect(x: 0, y: 0, width: 824, height: 824), radius: 150, CGColor(gray: 0, alpha: 1))
    context.translateBy(x: 412, y: 412)

    // Fewer and thicker lines when small, where twelve blur together.
    let isSmall = pixels <= 32
    let lineEnds: [CGFloat] = isSmall
        ? [345, 250, 310, 235, 335, 260, 320, 235]
        : [330, 215, 285, 200, 320, 225, 300, 205, 335, 215, 280, 230]
    let width: CGFloat = isSmall ? 74 : 50
    let dot: CGFloat = isSmall ? 90 : 60
    fill(CGRect(x: -dot, y: -dot, width: dot * 2, height: dot * 2), radius: dot, CGColor(srgbRed: 1, green: 0, blue: 0, alpha: 1))
    for lineEnd in lineEnds {
        let start: CGFloat = isSmall ? 155 : 130
        fill(CGRect(x: -width / 2, y: start, width: width, height: lineEnd - start), radius: min(width, lineEnd - start) / 2, CGColor(gray: 1, alpha: 1))
        context.rotate(by: -2 * .pi / CGFloat(lineEnds.count))
    }
    return NSBitmapImageRep(cgImage: context.makeImage()!).representation(using: .png, properties: [:])!
}

func bytes<Number: FixedWidthInteger>(_ number: Number) -> Data { withUnsafeBytes(of: number.littleEndian) { Data($0) } }

// An .ico file is a list of images, then the images.
let sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
let images = sizes.map(png)
var icon = bytes(UInt16(0)) + bytes(UInt16(1)) + bytes(UInt16(sizes.count))
var offset = 6 + 16 * sizes.count
for (size, image) in zip(sizes, images) {
    icon += Data([UInt8(size % 256), UInt8(size % 256), 0, 0]) + bytes(UInt16(1)) + bytes(UInt16(32))
    icon += bytes(UInt32(image.count)) + bytes(UInt32(offset))
    offset += image.count
}
for image in images { icon += image }
try icon.write(to: URL(filePath: CommandLine.arguments[1]))
