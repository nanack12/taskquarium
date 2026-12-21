import SwiftUI
import AppKit

/// Same pet motion model as the Windows tank: smoothed CPU drives speed and size.
final class Motion {
    private(set) var phase = 0.0
    private(set) var age = 0.0
    private(set) var cpu = 0.0   // smoothed, 0...100
    private var last = 0.0
    func advance(_ t: Double, cpu target: Double) {
        if last == 0 { last = t }
        let dt = min(0.15, max(0, t - last))
        last = t
        cpu += (min(100, max(0, target)) - cpu) * (1 - exp(-dt / 1.25))
        phase += (0.5 + cpu * 0.0045) * dt
        age += dt
    }
}

struct SceneView: View {
    @ObservedObject var model: MonitorModel

    var body: some View {
        TimelineView(.animation(minimumInterval: 1.0 / 30.0)) { timeline in
            GeometryReader { geo in
                let t = timeline.date.timeIntervalSinceReferenceDate
                scene(size: geo.size, t: t, step: model.motion.advance(t, cpu: model.sample.cpu))
            }
        }
    }

    private func scene(size: CGSize, t: Double, step: Void) -> some View {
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
            pet(s: s)
        }
        .frame(width: size.width, height: size.height)
        .clipped()
    }

    // MARK: pet

    private static let ground = 127.0

    private func petRect(_ m: Motion, _ kind: PetKind) -> CGRect {
        let bh = 30 + m.cpu * 0.20
        let turn = min(1, abs(cos(m.phase)) * 5.5)
        let bw = bh * 32 / 28 * (0.76 + 0.24 * turn)
        let bx = 78 + sin(m.phase) * 29 - bw / 2
        let by = 76 + sin(m.age * 1.25) * 9 - bh / 2
        if kind.isDinosaur {
            let h = bh * 1.26, w = h * 1.25
            let ground = SceneView.ground
            switch kind {
            case .Allosaurus:
                let shifted = m.phase + Double.pi / 2
                let progress = shifted.truncatingRemainder(dividingBy: Double.pi) / Double.pi
                let leg = (shifted / Double.pi).rounded(.down)
                let angle = (leg + progress * progress) * Double.pi
                let center = 78 - cos(angle) * 35
                let bounce = progress > 0.65 ? abs(sin(m.age * 15)) * sin((progress - 0.65) / 0.35 * Double.pi) * 2 : 0
                return CGRect(x: center - w / 2, y: ground - h - bounce, width: w, height: h)
            case .Pachycephalosaurus:
                let contact = 139.0 - 1 - w * 0.45
                let center = min(bx + bw / 2, contact - 6)
                let phase = m.phase.truncatingRemainder(dividingBy: 2 * Double.pi)
                let charge = max(0, min(1, min((phase - 0.74) / 0.44, (1.53 - phase) / 0.29)))
                return CGRect(x: center + (contact - center) * charge - w / 2, y: ground - h, width: w, height: h)
            default:
                return CGRect(x: bx + bw / 2 - w / 2, y: ground - h, width: w, height: h)
            }
        }
        var w = bw, h = bh
        switch kind {
        case .Axolotl, .Shrimp: w *= 1.1; h *= 0.8
        case .Octopus, .Jellyfish: w = h * 0.9
        case .OceanSunfish: w = h * 1.25
        default: break
        }
        return CGRect(x: bx + (bw - w) / 2, y: by + (bh - h) / 2, width: w, height: h)
    }

    private func tailPose(_ m: Motion, _ kind: PetKind) -> Int {
        let wave = sin(m.age * 7)
        let pose = wave > 0.35 ? 1 : (wave < -0.35 ? -1 : 0)
        if kind == .Pachycephalosaurus {
            let ph = m.phase.truncatingRemainder(dividingBy: 2 * Double.pi)
            return (ph >= 0.95 && ph <= 1.33) ? 1 : min(0, pose)
        }
        return pose
    }

    @ViewBuilder
    private func pet(s: CGFloat) -> some View {
        let m = model.motion
        let kind = model.pet
        let r = petRect(m, kind)
        let fixed = kind == .Octopus || kind == .Jellyfish
        let flip = cos(m.phase) < 0 && !fixed
        let pose = tailPose(m, kind)
        if let img = ArtStore.shared.frame(kind, pose + 1) {
            Image(nsImage: img).interpolation(.none).resizable()
                .frame(width: r.width * s, height: r.height * s)
                .scaleEffect(x: flip ? -1 : 1, y: 1)
                .position(x: r.midX * s, y: r.midY * s)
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
