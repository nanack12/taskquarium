import SwiftUI

extension Color {
    init(hex: String) {
        var s = hex
        if s.hasPrefix("#") { s.removeFirst() }
        let v = UInt32(s, radix: 16) ?? 0
        self.init(red: Double((v >> 16) & 255) / 255, green: Double((v >> 8) & 255) / 255, blue: Double(v & 255) / 255)
    }
}

enum Format {
    static func rate(_ bytes: Double) -> String {
        if bytes < 1000 { return String(format: "%.0f B/s", bytes) }
        if bytes < 1_000_000 { return String(format: "%.0f KB/s", bytes / 1000) }
        return String(format: "%.1f MB/s", bytes / 1_000_000)
    }
    static func compactRate(_ bytes: Double) -> String { rate(bytes).replacingOccurrences(of: " ", with: "") }
    static func pad(_ s: String, _ width: Int) -> String { String(repeating: " ", count: max(0, width - s.count)) + s }
}

/// Draws in the 256x160 logical pixel space of the Windows renderer, scaled by `s`.
struct Painter {
    let ctx: GraphicsContext
    let s: CGFloat

    func rect(_ x: Double, _ y: Double, _ w: Double, _ h: Double, _ c: Color) {
        let x1 = (CGFloat(x) * s).rounded(), x2 = (CGFloat(x + w) * s).rounded()
        let y1 = (CGFloat(y) * s).rounded(), y2 = (CGFloat(y + h) * s).rounded()
        ctx.fill(Path(CGRect(x: x1, y: y1, width: max(1, x2 - x1), height: max(1, y2 - y1))), with: .color(c))
    }
    func oval(_ x: Double, _ y: Double, _ w: Double, _ h: Double, _ c: Color) {
        ctx.fill(Path(ellipseIn: CGRect(x: CGFloat(x) * s, y: CGFloat(y) * s, width: CGFloat(w) * s, height: CGFloat(h) * s)), with: .color(c))
    }
    func polygon(_ points: [(Double, Double)], _ c: Color) {
        var path = Path()
        for (i, p) in points.enumerated() {
            let pt = CGPoint(x: CGFloat(p.0) * s, y: CGFloat(p.1) * s)
            if i == 0 { path.move(to: pt) } else { path.addLine(to: pt) }
        }
        path.closeSubpath()
        ctx.fill(path, with: .color(c))
    }
    /// Polygon from a flat x,y,x,y,... list (matches the Windows renderer's call style).
    func poly(_ c: Color, _ v: Double...) {
        var points: [(Double, Double)] = []
        var i = 0
        while i + 1 < v.count { points.append((v[i], v[i + 1])); i += 2 }
        polygon(points, c)
    }
    func sprite(_ rows: [String], _ palette: [Character: Color], x: Double, y: Double, size: Double, flip: Bool) {
        let width = rows[0].count
        for (j, row) in rows.enumerated() {
            for (i, ch) in row.enumerated() {
                guard let color = palette[ch] else { continue }
                let a = flip ? width - 1 - i : i
                let x1 = (x + Double(a) * size).rounded(), x2 = (x + Double(a + 1) * size).rounded()
                let y1 = (y + Double(j) * size).rounded(), y2 = (y + Double(j + 1) * size).rounded()
                rect(x1, y1, max(1, x2 - x1), max(1, y2 - y1), color)
            }
        }
    }
}

enum Pixels {
    static let fish = ["..............o...", "...s...s....oo....", "...sbbbbbbbbo.....", ".sbbwwaaaaaaoo....", "sbbwKwwwwwaao.....", ".sbbbbbbbaaaao....", "...saaaass...oo...", "......s..........."]
    static let crab = ["oo.............oo", "oyo...w...w...oyo", ".oys..K...K..syo.", "..ss..ooooo..ss..", "...soooooooos....", "..sooyooooyoos...", ".s.ooooooooo.s...", "s..s.........s..s", "..s...........s.."]
    static let jelly = [".......sbbbs.......", ".....sbbbbbbbs.....", "....sbbwwbbbbbs....", "...sbbwwbbbbbbbs...", "..sbbbbbbbbbbbbbbs..", "..sbbwbwwbwwbbbbbs..", "..aaaaaaaaaaaaaaaa..", "...s.s..s..s..s....", "....s.s..s..s.s....", "...s...s..s..s.....", "....s.s....s..s....", ".....s.s..s.........", "......s.....s......."]
    static let fishPalette: [Character: Color] = ["s": Color(hex: "#244B66"), "b": Color(hex: "#77AAB5"), "w": Color(hex: "#D9D8C8"), "K": Color(hex: "#152F40"), "a": Color(hex: "#D49C8D"), "o": Color(hex: "#E58477")]
    static let appFishPalettes: [[Character: Color]] = [
        ("#77B9C8", "#C9EDF0"), ("#D79C80", "#FFE2C6"), ("#A997BF", "#E7DCF2"),
        ("#92B188", "#D3E9BD"), ("#C9B87D", "#F5EAC2"),
    ].map { pair in
        let body = Color(hex: pair.0)
        return ["s": Color(hex: "#254653"), "b": body, "w": Color(hex: pair.1),
                "K": Color(hex: "#152F40"), "a": body, "o": Color(hex: "#DF967E")]
    }
    static let jellyPalette: [Character: Color] = ["s": Color(hex: "#8F82AE"), "b": Color(hex: "#B7A5D0"), "a": Color(hex: "#D1B4D7"), "w": Color(hex: "#E7C9E2")]
    static let crabPalette: [Character: Color] = ["o": Color(hex: "#E19A83"), "y": Color(hex: "#F7BA95"), "s": Color(hex: "#AA6C65"), "w": Color(hex: "#FCE2CB"), "K": Color(hex: "#2B3340")]
}
