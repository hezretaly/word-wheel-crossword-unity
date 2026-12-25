import AppKit
import CoreImage
// Draws the picture iPhones and iPads show while the game starts, Assets/Images/launch.png and launch_ipad.png: the star
// emblem cut out of the app icon (which has white corners painted in) on a full-screen background.
//
// Usage (macOS, from the project root):  swift Tools/Art/launch_screen.swift [A|B|C|D]
// A: emerald with a star pattern (the one in use), B: the Garden photo, C: the icon's painting, blurred,
// D: light cream. Then Tools > Build Game, which sets it as the launch screen.
let root = FileManager.default.currentDirectoryPath, out = root + "/Assets/Images"
// On iPhones iOS fits the picture to the screen's width and crops the top and bottom, so it is a little
// taller than the tallest iPhone. On iPads it fits the height and crops the sides, so that one is a
// little wider than the widest iPad.
var W = 1290.0, H = 2920.0
// Saved at 3/4 of that: the star has no more detail than this, and it halves the files.
let outputScale = 0.75
func page() -> CGContext { let c = canvas(W * outputScale, H * outputScale); c.scaleBy(x: outputScale, y: outputScale); return c }
let rgb = CGColorSpace(name: CGColorSpace.sRGB)!
func color(_ hex: Int, _ a: Double = 1) -> CGColor { CGColor(srgbRed: Double(hex >> 16 & 255) / 255, green: Double(hex >> 8 & 255) / 255, blue: Double(hex & 255) / 255, alpha: a) }
func load(_ p: String) -> CGImage { NSImage(contentsOfFile: root + "/" + p)!.cgImage(forProposedRect: nil, context: nil, hints: nil)! }
// A context with y pointing down, like the icon's pixel coordinates.
func canvas(_ w: Double, _ h: Double) -> CGContext {
    let c = CGContext(data: nil, width: Int(w), height: Int(h), bitsPerComponent: 8, bytesPerRow: 0, space: rgb, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
    c.interpolationQuality = .high; c.translateBy(x: 0, y: h); c.scaleBy(x: 1, y: -1); return c
}
func draw(_ i: CGImage, _ r: CGRect, _ c: CGContext) { c.saveGState(); c.translateBy(x: r.minX, y: r.maxY); c.scaleBy(x: 1, y: -1); c.draw(i, in: CGRect(origin: .zero, size: r.size)); c.restoreGState() }
func save(_ c: CGContext, _ name: String) { // without an alpha channel
    let o = CGContext(data: nil, width: c.width, height: c.height, bitsPerComponent: 8, bytesPerRow: 0, space: rgb, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
    o.draw(c.makeImage()!, in: CGRect(x: 0, y: 0, width: c.width, height: c.height)); try! NSBitmapImageRep(cgImage: o.makeImage()!).representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: out + "/" + name)) }
func blur(_ i: CGImage, _ r: Double) -> CGImage { let ci = CIImage(cgImage: i); return CIContext().createCGImage(ci.clampedToExtent().applyingGaussianBlur(sigma: r), from: ci.extent)! }
func fill(_ c: CGContext, _ stops: [(Double, CGColor)], vertical: Bool = true, h: Double = H) { c.drawLinearGradient(CGGradient(colorsSpace: rgb, colors: stops.map { $0.1 } as CFArray, locations: stops.map { CGFloat($0.0) })!, start: .zero, end: CGPoint(x: 0, y: h), options: [.drawsBeforeStartLocation, .drawsAfterEndLocation]) }
func glow(_ c: CGContext, _ hex: Int, _ a: Double, _ y: Double, _ r: Double) { c.drawRadialGradient(CGGradient(colorsSpace: rgb, colors: [color(hex, a), color(hex, a * 0.45), color(hex, 0)] as CFArray, locations: [0, 0.5, 1])!, startCenter: CGPoint(x: W / 2, y: y), startRadius: 0, endCenter: CGPoint(x: W / 2, y: y), endRadius: r, options: []) }

// ---------- The star emblem, cut out of the icon ----------
let icon = load("Assets/Images/icon.jpeg")
func starPath(_ inset: Double) -> CGPath {
    let p = CGMutablePath(), i = inset, d = inset * 1.414
    let l = 242 + i, r = 781.5 - i, t = 215 + i, b = 755 - i
    p.addLines(between: [(512, 105 + d), (624 - i * 0.4, t), (r, t), (r, 373 + i * 0.4), (887 - d, 485), (r, 597 - i * 0.4), (r, b), (624 - i * 0.4, b), (512, 866 - d), (400 + i * 0.4, b), (l, b), (l, 597 - i * 0.4), (137 + d, 485), (l, 373 + i * 0.4), (l, t), (400 + i * 0.4, t)].map { CGPoint(x: $0.0, y: $0.1) })
    p.closeSubpath(); return p
}
let heart = CGMutablePath()
heart.move(to: CGPoint(x: 322.8, y: 150.5))
for (a, b, e) in [((314.0, 142.0), (305.0, 138.8), (295.0, 138.8)), ((274, 138.8), (258.8, 153), (258.8, 175)), ((258.8, 208), (294, 237), (333, 250.5)), ((352, 237), (391.8, 205), (391.8, 171)), ((391.8, 148), (378, 131.5), (357, 131.5)), ((343, 131.5), (331, 139), (322.8, 150.5))] {
    heart.addCurve(to: CGPoint(x: e.0, y: e.1), control1: CGPoint(x: a.0, y: a.1), control2: CGPoint(x: b.0, y: b.1))
}
heart.closeSubpath()
let K = 1.5 // emblem pixels per icon pixel
let emblem: CGImage = {
    let c = canvas(1024 * K, 1024 * K); c.scaleBy(x: K, y: K)
    let all = CGRect(x: 0, y: 0, width: 1024, height: 1024)
    c.saveGState()
    c.addPath(starPath(1.5)); c.clip()
    draw(icon, all, c)
    // The bottom tip is behind the icon's title: continue its two straight gold edges.
    for side in [-1.0, 1.0] {
        c.saveGState(); c.clip(to: CGRect(x: side < 0 ? 400 : 512, y: 834, width: 112, height: 40))
        draw(icon, all.offsetBy(dx: -side * 33, dy: 33), c); c.restoreGState()
    }
    c.restoreGState()
    c.addPath(heart); c.clip(); draw(icon, all, c)
    return c.makeImage()!
}()
func putEmblem(_ c: CGContext, width: Double, centerY: Double, shadow: CGColor) {
    let s = width / 750 // the star is 750 icon pixels wide, centred on (512, 485)
    c.saveGState(); c.setShadow(offset: CGSize(width: 0, height: -26), blur: 60, color: shadow)
    draw(emblem, CGRect(x: W / 2 - 512 * s, y: centerY - 485 * s, width: 1024 * s, height: 1024 * s), c); c.restoreGState()
}

// ---------- The title ----------
let fontURL = URL(fileURLWithPath: root + "/Assets/Fonts/Montserrat-ExtraBold.ttf")
let font = (CTFontManagerCreateFontDescriptorsFromURL(fontURL as CFURL) as! [CTFontDescriptor])[0]
func title(_ c: CGContext, size: Double, baseline: Double, stops: [(Double, CGColor)], outline: CGColor?, width: Double = 0, shadow: CGColor? = nil) {
    let line = CTLineCreateWithAttributedString(NSAttributedString(string: "SÖZ BUL", attributes: [.font: CTFontCreateWithFontDescriptor(font, size, nil), .kern: size * 0.03]))
    let glyphs = CGMutablePath()
    for run in CTLineGetGlyphRuns(line) as! [CTRun] {
        let f = (CTRunGetAttributes(run) as NSDictionary)[kCTFontAttributeName] as! CTFont
        for i in 0..<CTRunGetGlyphCount(run) {
            var g = CGGlyph(), p = CGPoint.zero; CTRunGetGlyphs(run, CFRange(location: i, length: 1), &g); CTRunGetPositions(run, CFRange(location: i, length: 1), &p)
            if let q = CTFontCreatePathForGlyph(f, g, nil) { glyphs.addPath(q, transform: CGAffineTransform(a: 1, b: 0, c: 0, d: -1, tx: p.x, ty: 0)) }
        }
    }
    let box = glyphs.boundingBoxOfPath
    var move = CGAffineTransform(translationX: W / 2 - box.midX, y: baseline); let path = glyphs.copy(using: &move)!
    if let o = outline {
        c.saveGState(); if let s = shadow { c.setShadow(offset: CGSize(width: 0, height: -14), blur: 30, color: s) }
        c.setLineJoin(.round); c.setLineWidth(width); c.setStrokeColor(o); c.setFillColor(o); c.addPath(path); c.drawPath(using: .fillStroke); c.restoreGState()
    }
    c.saveGState(); c.addPath(path); c.clip(); let b = path.boundingBoxOfPath
    c.drawLinearGradient(CGGradient(colorsSpace: rgb, colors: stops.map { $0.1 } as CFArray, locations: stops.map { CGFloat($0.0) })!, start: CGPoint(x: 0, y: b.minY), end: CGPoint(x: 0, y: b.maxY), options: []); c.restoreGState()
}
let gold = [(0.0, color(0xFFF0A6)), (0.45, color(0xFFD75A)), (1.0, color(0xF0A52A))]
var EY: Double { H / 2 - 128 } // emblem centre
var TB: Double { H / 2 + 632 } // title baseline

func pattern(_ c: CGContext, _ stroke: CGColor, step: Double) { // the eight-pointed star, tiled
    c.setStrokeColor(stroke); c.setLineWidth(3); c.setLineJoin(.miter)
    var row = 0; var y = -step / 2
    while y < H + step { var x = W / 2 - step * 4 + (row % 2 == 0 ? 0 : step / 2)
        while x < W + step { for turn in [0.0, Double.pi / 4] { let s = step * 0.25; let p = CGMutablePath()
            for k in 0..<4 { let a = turn + Double.pi / 4 + Double(k) * .pi / 2; let q = CGPoint(x: x + cos(a) * s * 1.414, y: y + sin(a) * s * 1.414); if k == 0 { p.move(to: q) } else { p.addLine(to: q) } }
            p.closeSubpath(); c.addPath(p) }; x += step }
        y += step / 2; row += 1 }
    c.strokePath()
}
func cover(_ i: CGImage, _ c: CGContext) { let s = max(W / Double(i.width), H / Double(i.height)); let w = Double(i.width) * s, h = Double(i.height) * s; draw(i, CGRect(x: (W - w) / 2, y: (H - h) / 2, width: w, height: h), c) }

func optionA() -> CGContext { // emerald, with a carpet-like star pattern
    let c = page(); fill(c, [(0, color(0x0B5B46)), (0.45, color(0x0E7A5A)), (1, color(0x063B30))]); pattern(c, color(0xF4CF72, 0.13), step: 258); glow(c, 0xFFE9A8, 0.42, EY, 900)
    putEmblem(c, width: 1090, centerY: EY, shadow: color(0x00170F, 0.55)); title(c, size: 236, baseline: TB, stops: gold, outline: color(0x4A2410), width: 26, shadow: color(0x00170F, 0.5)); return c }
func optionB() -> CGContext { // the first world's photo, softened
    let c = page(); cover(blur(load("Assets/Art/Worlds/garden.jpg"), 9), c); fill(c, [(0, color(0x1F2A10, 0.45)), (0.4, color(0x1F2A10, 0.05)), (0.65, color(0x1F2A10, 0.15)), (1, color(0x10200A, 0.6))]); glow(c, 0xFFF3C4, 0.5, EY, 850)
    putEmblem(c, width: 1090, centerY: EY, shadow: color(0x1A1605, 0.55)); title(c, size: 236, baseline: TB, stops: [(0, color(0xFFFFFF)), (1, color(0xFFF3D0))], outline: color(0x5A3413), width: 24, shadow: color(0x1A1605, 0.5)); return c }
func optionC() -> CGContext { // the icon's own painting, softened to fill the screen
    let c = page(); cover(blur(icon.cropping(to: CGRect(x: 70, y: 60, width: 884, height: 880))!, 26), c); fill(c, [(0, color(0x2F86C4, 0.35)), (0.35, color(0xFFFFFF, 0)), (0.7, color(0x2E6B1F, 0)), (1, color(0x1E5A1C, 0.5))]); glow(c, 0xFFFBE0, 0.6, EY, 850)
    putEmblem(c, width: 1090, centerY: EY, shadow: color(0x173A2C, 0.5)); title(c, size: 236, baseline: TB, stops: gold, outline: color(0x7A2E1C), width: 28, shadow: color(0x173A2C, 0.5)); return c }
func optionD() -> CGContext { // light and quiet
    let c = page(); fill(c, [(0, color(0xFFF9EC)), (1, color(0xFBE6C4))]); pattern(c, color(0xD9A441, 0.13), step: 258); glow(c, 0xFFFFFF, 0.95, EY, 900)
    putEmblem(c, width: 1060, centerY: EY, shadow: color(0x8A5A1E, 0.35)); title(c, size: 224, baseline: TB, stops: [(0, color(0xE2683A)), (1, color(0xB93F22))], outline: nil); return c }

let options = ["A": optionA, "B": optionB, "C": optionC, "D": optionD]
let choice = CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "A"
guard let option = options[choice] else { fatalError("Choose A, B, C or D") }
save(option(), "launch.png")
W = 1640; H = 2160
save(option(), "launch_ipad.png")
print("Assets/Images/launch.png, launch_ipad.png: option \(choice)")
