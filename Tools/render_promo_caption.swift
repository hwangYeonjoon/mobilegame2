// macOS AppKit renderer for video caption cards; never modifies gameplay pixels.
import AppKit

guard CommandLine.arguments.count == 4 else {
    fatalError("usage: swift render_promo_caption.swift output.png headline subline")
}
let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: 720, pixelsHigh: 1280,
    bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
    colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
NSColor.clear.setFill()
NSRect(x: 0, y: 0, width: 720, height: 1280).fill(using: .copy)
NSColor(srgbRed: 10/255, green: 24/255, blue: 34/255, alpha: 1).setFill()
NSRect(x: 0, y: 1152, width: 720, height: 128).fill()
NSRect(x: 0, y: 0, width: 720, height: 222).fill()
func text(_ value: String, _ top: CGFloat, _ size: CGFloat, _ color: NSColor, bold: Bool = false) {
    let font = NSFont.systemFont(ofSize: size, weight: bold ? .bold : .regular)
    let attributes: [NSAttributedString.Key: Any] = [.font: font, .foregroundColor: color]
    precondition((value as NSString).size(withAttributes: attributes).width <= 648,
                 "Caption exceeds safe horizontal area: \(value)")
    (value as NSString).draw(at: NSPoint(x: 36, y: 1280 - top - font.ascender + font.descender), withAttributes: attributes)
}
text("SCRAP GUARD · REAL GAMEPLAY", 28, 22, NSColor(srgbRed: 99/255, green: 239/255, blue: 200/255, alpha: 1), bold: true)
text(CommandLine.arguments[2], 65, 39, .white, bold: true)
text(CommandLine.arguments[3], 1077, 28, NSColor(srgbRed: 1, green: 219/255, blue: 126/255, alpha: 1), bold: true)
text("Get it on Google Play · Link in profile", 1128, 24, .white)
text("English is available in the current release.", 1172, 20, NSColor(white: 0.73, alpha: 1))
NSGraphicsContext.restoreGraphicsState()
try bitmap.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: CommandLine.arguments[1]))
