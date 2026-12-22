// Pack the original card layer and the sky layer into an opaque Apple icon.
import AppKit
let folder = URL(fileURLWithPath: #filePath).deletingLastPathComponent()
func layer(_ name: String) -> CGImage {
    let url = folder.appendingPathComponent(name + ".png")
    return CGImageSourceCreateImageAtIndex(CGImageSourceCreateWithURL(url as CFURL, nil)!, 0, nil)!
}
let card = layer("Card")
let sky = layer("Sky")
let canvas = CGContext(data: nil, width: 1024, height: 1024, bitsPerComponent: 8, bytesPerRow: 0,
                       space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
canvas.interpolationQuality = .high
canvas.draw(sky, in: CGRect(x: 0, y: 0, width: 1024, height: 1024))
let width = 800.0
let height = width * Double(card.height) / Double(card.width)
canvas.setShadow(offset: CGSize(width: 0, height: -16), blur: 38, color: NSColor.black.cgColor)
canvas.draw(card, in: CGRect(x: (1024-width)/2, y: (1024-height)/2, width: width, height: height))
let image = NSBitmapImageRep(cgImage: canvas.makeImage()!)
try image.representation(using: .png, properties: [:])!.write(to: folder.appendingPathComponent("AppIcon.png"))
