import SwiftUI
import AppKit

/// Integrates pet phase over time so speed can change smoothly with CPU.
final class Motion {
    private(set) var phase = 0.0
    private var last = 0.0
    func advance(_ t: Double, speed: Double) -> Double {
        if last == 0 { last = t }
        let dt = min(0.1, max(0, t - last))
        last = t
        phase += dt * speed
        return phase
    }
}

struct SceneView: View {
    @ObservedObject var model: MonitorModel

    var body: some View {
        TimelineView(.animation(minimumInterval: 1.0 / 30.0)) { timeline in
            GeometryReader { geo in
                let t = timeline.date.timeIntervalSinceReferenceDate
                let cpu = model.sample.cpu / 100
                let phase = model.motion.advance(t, speed: 0.5 + 1.5 * cpu)
                scene(size: geo.size, t: t, phase: phase, cpu: cpu)
            }
        }
    }

    private func scene(size: CGSize, t: Double, phase: Double, cpu: Double) -> some View {
        let s = size.width / 256.0
        let jurassic = model.habitat == .jurassic
        return ZStack(alignment: .topLeading) {
            if let bg = ArtStore.shared.background(model.habitat) {
                Image(nsImage: bg).interpolation(.none).resizable().frame(width: size.width, height: size.height)
            }
            Canvas { context, _ in
                let p = Painter(ctx: context, s: s)
                if jurassic { drawJurassic(p, t: t) } else { drawAquarium(p, t: t) }
            }
            if jurassic { raptors(t: t, s: s) }
            pet(t: t, phase: phase, cpu: cpu, s: s, jurassic: jurassic)
        }
        .frame(width: size.width, height: size.height)
        .clipped()
    }

    // MARK: pet

    @ViewBuilder
    private func pet(t: Double, phase: Double, cpu: Double, s: CGFloat, jurassic: Bool) -> some View {
        let k = (jurassic ? 1.2 : 1.4) + 1.2 * cpu
        let w = 40 * k, h = 32 * k
        let cx = 128 + sin(phase) * max(0, 128 - w / 2 - 6)
        let cy: Double = jurassic
            ? 129 - h / 2 - abs(sin(phase * 4)) * 2
            : max(28 + h / 2, min(130 - h / 2, 66 + sin(phase * 0.7 + 1) * 16))
        let fixed = model.pet == .Octopus || model.pet == .Jellyfish
        let flip = cos(phase) < 0 && !fixed
        let poses = [0, 1, 2, 1]
        let index = poses[Int(t * (4 + 6 * cpu)) % 4]
        if let img = ArtStore.shared.frame(model.pet, index) {
            Image(nsImage: img).interpolation(.none).resizable()
                .frame(width: w * s, height: h * s)
                .scaleEffect(x: flip ? -1 : 1, y: 1)
                .position(x: cx * s, y: cy * s)
        }
    }

    // MARK: Jurassic

    private func packSize() -> Int { max(0, min(6, Int((model.sample.ram * 0.06).rounded(.up)))) }

    private func raptorBounds(_ i: Int, t: Double) -> (rect: CGRect, phase: Double, ground: Double) {
        let phase = t * (1.42 + Double(i) * 0.045) + Double(i) * 1.1
        let x = 143 + Double(i * 12) + (sin(phase) * 13).rounded()
        let ground = 129 + Double(i * 4)
        let width = Double(17 + i % 3), height = Double(11 + i % 3)
        let lift = (abs(sin(t * 8 + Double(i) * 2)) * 2).rounded()
        return (CGRect(x: x, y: ground - height - lift, width: width, height: height), phase, ground)
    }

    @ViewBuilder
    private func raptors(t: Double, s: CGFloat) -> some View {
        ForEach(0..<packSize(), id: \.self) { i in
            let b = raptorBounds(i, t: t)
            if let img = ArtStore.shared.raptor((Int(t * 10) + i) % 3) {
                Image(nsImage: img).interpolation(.none).resizable()
                    .frame(width: b.rect.width * s, height: b.rect.height * s)
                    .scaleEffect(x: cos(b.phase) < 0 ? -1 : 1, y: 1)
                    .position(x: b.rect.midX * s, y: b.rect.midY * s)
            }
        }
    }

    private func drawJurassic(_ p: Painter, t: Double) {
        let c = Color(hex:)
        p.rect(84 + (sin(t * 0.85) * 4).rounded(), 119, 7, 1, c("#C0C5A0"))
        p.rect(195 + (sin(t * 0.77 + 1) * 4).rounded(), 119, 6, 1, c("#B6C4A6"))
        p.rect(21 + (sin(t * 0.8 + 2) * 3).rounded(), 118, 6, 1, c("#9BA98B"))
        // Flyer
        let fx = 46 + (sin(t * 0.21) * 20).rounded(), fy = 37 + (sin(t * 0.67) * 3).rounded(), wing = (sin(t * 2.6) * 2).rounded()
        p.polygon([(fx - 9, fy + wing), (fx - 4, fy - 3), (fx, fy - 1), (fx + 4, fy - 3), (fx + 9, fy + wing), (fx + 4, fy - 1), (fx, fy + 1), (fx - 4, fy - 1)], c("#805D63"))
        // Volcano smoke follows network activity.
        let net = model.sample.netDown + model.sample.netUp
        let smoke = 3 + Int(min(10, log10(1 + net / 1400) * 3))
        for i in 0..<smoke {
            let age = (t * 0.55 + Double(i) / Double(smoke)).truncatingRemainder(dividingBy: 1)
            let x = 166 + Double(Int(age * 31)) + Double(Int(sin(Double(i) * 3) * age * 5))
            let y = 56 - Double(Int(age * 35))
            let size = 3 + Double(Int(age * 5))
            p.oval(x, y, size + 2, size, c(i % 2 == 0 ? "#B28375" : "#D19E84"))
        }
        // Raptor shadows
        for i in 0..<packSize() {
            let b = raptorBounds(i, t: t)
            p.oval(b.rect.minX + 4, b.ground - 1, b.rect.width - 5, 3, c("#84704F"))
        }
    }

    // MARK: Aquarium

    private func drawAquarium(_ p: Painter, t: Double) {
        let c = Color(hex:)
        for i in 0..<16 {
            let x = Double(6 + i * 15), y = 27 + (sin(t * 1.2 + Double(i) * 0.8) * 2).rounded(.towardZero)
            p.rect(x, y, Double(7 + i % 5), 1, c(i % 4 == 0 ? "#9DD7D5" : "#327E8B"))
            if i % 3 == 0 { p.rect(x + 3, y + 2, 5, 1, c("#74B7C0")) }
        }
        // Network activity controls bubble density.
        let net = model.sample.netDown + model.sample.netUp
        let bubbles = 8 + Int(min(25, log10(1 + net / 1400) * 8))
        for i in 0..<bubbles {
            let tt = (t * Double(9 + i % 3 * 2) + Double(i) * 14.1).truncatingRemainder(dividingBy: 105)
            let x = Double(8 + (i * 37) % 239) + Double(Int(sin(t + Double(i)) * 1.5))
            let y = 137 - Double(Int(tt))
            let size: Double = i % 5 == 0 ? 4 : 2
            p.rect(x, y, size, 1, c("#4D91A1")); p.rect(x - 1, y + 1, 1, size, c("#4D91A1"))
            p.rect(x + size, y + 1, 1, size, c("#75BDC5")); p.rect(x, y + size + 1, size, 1, c("#75BDC5"))
            if size > 2 { p.rect(x, y + 1, 1, 1, c("#C2E4E2")) }
        }
        // School: one fish per 10% RAM.
        let count = max(1, min(10, Int((model.sample.ram / 10).rounded(.up))))
        for i in 0..<count {
            let ph = t * (0.55 + Double(i) * 0.015) + Double(i) * 0.33
            let x = 130 + sin(ph) * 48 + Double(i % 3) * 13
            let y = 66 + Double(i % 4) * 10 + sin(t * 1.8 + Double(i)) * 3
            let size = 0.82 + Double(i % 2) * 0.15
            p.sprite(Pixels.fish, Pixels.fishPalette, x: x, y: y, size: size, flip: cos(ph) > 0)
        }
        // Jellyfish and crab.
        let jx = 203 + sin(t * 0.55) * 7, jy = 46 + sin(t * 1.2) * 6, js = 1.35 + sin(t * 3) * 0.08
        p.sprite(Pixels.jelly, Pixels.jellyPalette, x: jx, y: jy, size: js, flip: false)
        let cx = 157 + sin(t * 0.4) * 17
        p.sprite(Pixels.crab, Pixels.crabPalette, x: cx, y: 129, size: 1.25, flip: cos(t * 0.4) < 0)
    }
}
