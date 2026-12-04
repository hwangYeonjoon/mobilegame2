import AppKit

guard (4...5).contains(CommandLine.arguments.count) else { fatalError("output, headline, mode, optional language required") }
let english = CommandLine.arguments.count == 5 && CommandLine.arguments[4] == "en"
let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: 720, pixelsHigh: 1280,
    bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
    colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: bitmap)
NSColor.clear.setFill()
NSRect(x: 0, y: 0, width: 720, height: 1280).fill(using: .copy)
let dark = NSColor(srgbRed: 0.035, green: 0.075, blue: 0.10, alpha: 1)
let mint = NSColor(srgbRed: 0.38, green: 0.94, blue: 0.78, alpha: 1)
let gold = NSColor(srgbRed: 1, green: 0.84, blue: 0.45, alpha: 1)
func box(_ x: CGFloat, _ top: CGFloat, _ width: CGFloat, _ height: CGFloat, _ color: NSColor) {
    color.setFill()
    NSBezierPath(roundedRect: NSRect(x: x, y: 1280-top-height, width: width, height: height),
                 xRadius: 18, yRadius: 18).fill()
}
func text(_ value: String, _ top: CGFloat, _ size: CGFloat, _ color: NSColor, _ bold: Bool = true) {
    let font = NSFont.systemFont(ofSize: size, weight: bold ? .bold : .regular)
    let attributes: [NSAttributedString.Key: Any] = [.font: font, .foregroundColor: color]
    precondition((value as NSString).size(withAttributes: attributes).width <= 590, value)
    (value as NSString).draw(at: NSPoint(x: 42, y: 1280-top-font.ascender+font.descender), withAttributes: attributes)
}
dark.setFill()
NSRect(x: 0, y: 1030, width: 720, height: 250).fill()
NSRect(x: 0, y: 0, width: 720, height: 250).fill()
text(english ? "SCRAP GUARD" : "고철 수호대", 122, 27, mint)
text(CommandLine.arguments[2], 170, 40, .white)
text(CommandLine.arguments[3] == "end"
     ? (english ? "Coupon reward · v0.44.0+" : "쿠폰 안내 · 0.44.0 이상")
     : (english ? "Korean UI · Android gameplay v0.41" : "실제 Android 플레이 편집 · 0.41"),
     223, 20, NSColor(white: 0.7, alpha: 1), false)
if CommandLine.arguments[3] == "end" {
    dark.setFill()
    NSRect(x: 0, y: 0, width: 720, height: 1030).fill()
    box(22, 290, 620, 655, dark)
    text(english ? "Unlock Rivet for free" : "새 대원 리벳과 출격", 322, 37, .white)
    text(english ? "COUPON CODE" : "쿠폰 코드", 409, 28, gold)
    text("SGTT", 452, 94, mint)
    text(english ? "Rivet forever + 500 gold + 5 parts" : "리벳 영구 해금 + 골드 500 + 부품 5", 593, 28, .white)
    text(english ? "Settings → Redeem coupon" : "설정 → 쿠폰 등록 → SGTT", 654, 30, .white)
    text(english ? "Search ‘Scrap Guard’ on Google Play" : "Google Play에서 ‘고철 수호대’ 검색", 748, 26, gold)
    text(english ? "v0.44+ · Connect your server account" : "0.44.0 이상 · 서버 계정 연결 후 사용", 818, 22, .white, false)
    text(english ? "Once per server account across all codes" : "계정당 1회 · 다른 채널 쿠폰과 중복 불가", 857, 22, .white, false)
} else {
    box(24, 900, 606, 94, dark)
    text(english ? "Code SGTT · Unlock Rivet" : "쿠폰 SGTT · 리벳 영구 해금", 925, 31, mint)
}
NSGraphicsContext.restoreGraphicsState()
try bitmap.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: CommandLine.arguments[1]))
