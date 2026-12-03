import AppKit

guard CommandLine.arguments.count == 5 else { fatalError("output, label, headline, code required") }
let b = NSBitmapImageRep(bitmapDataPlanes:nil, pixelsWide:720, pixelsHigh:1280,
    bitsPerSample:8, samplesPerPixel:4, hasAlpha:true, isPlanar:false,
    colorSpaceName:.deviceRGB, bytesPerRow:0, bitsPerPixel:0)!
NSGraphicsContext.saveGraphicsState()
NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep:b)
NSColor.clear.setFill()
NSRect(x:0,y:0,width:720,height:1280).fill(using:.copy)
NSColor(srgbRed:0.035,green:0.075,blue:0.10,alpha:1).setFill()
NSRect(x:0,y:1120,width:720,height:160).fill()
NSRect(x:0,y:0,width:720,height:250).fill()
func text(_ v:String, _ top:CGFloat, _ size:CGFloat, _ c:NSColor, _ bold:Bool = false) {
    let font=NSFont.systemFont(ofSize:size,weight:bold ? .bold : .regular)
    let a:[NSAttributedString.Key:Any]=[.font:font,.foregroundColor:c]
    precondition((v as NSString).size(withAttributes:a).width<=620)
    (v as NSString).draw(at:NSPoint(x:32,y:1280-top-font.ascender+font.descender),withAttributes:a)
}
let mint=NSColor(srgbRed:0.37,green:0.90,blue:0.74,alpha:1)
text("고철 수호대 · "+CommandLine.arguments[2],24,22,mint,true)
text(CommandLine.arguments[3],73,35,.white,true)
text("쿠폰  "+CommandLine.arguments[4],1044,43,mint,true)
text("리벳 영구 해금 + 골드 500 + 부품 5",1100,27,.white,true)
text("설정 → 쿠폰 등록 · 서버 계정당 1회",1144,25,.white)
text("0.44.0 이상 · 채널 쿠폰 중복 수령 불가",1187,21,NSColor(white:0.7,alpha:1))
NSGraphicsContext.restoreGraphicsState()
try b.representation(using:.png,properties:[:])!.write(to:URL(fileURLWithPath:CommandLine.arguments[1]))
