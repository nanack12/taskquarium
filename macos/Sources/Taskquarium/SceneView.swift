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
    @State private var hoveredRaptor: Int?
    @State private var pinnedRaptor: Int?
    @State private var press: RaptorPress?
    @State private var drop: RaptorDrop?

    private struct RaptorPress {
        let id = UUID()
        let index: Int
        let app: AppMemory?
        let frame: Int
        let facesLeft: Bool
        var pointer: CGPoint
        var held = false
    }

    private struct RaptorDrop {
        let press: RaptorPress
        let at = Date().timeIntervalSinceReferenceDate
    }

    var body: some View {
        TimelineView(.animation(minimumInterval: 1.0 / 30.0)) { timeline in
            GeometryReader { geo in
                let t = timeline.date.timeIntervalSinceReferenceDate
                scene(size: geo.size, t: t, step: model.motion.advance(t, cpu: model.sample.cpu))
            }
        }
        .onChange(of: model.habitat) { _ in
            hoveredRaptor = nil
            pinnedRaptor = nil
            press = nil
            drop = nil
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
            if jurassic {
                Canvas { context, _ in drawFeeding(Painter(ctx: context, s: s), t: t) }
                raptorInteraction(t: t, s: s, size: size)
            }
        }
        .frame(width: size.width, height: size.height)
        .coordinateSpace(name: "habitat")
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
        let count = max(packSize(), (press?.index ?? -1) + 1)
        ForEach(0..<count, id: \.self) { i in
            let b = raptorBounds(i, t: t)
            if let img = ArtStore.shared.raptor((Int(t * 10) + i) % 3) {
                Image(nsImage: img).interpolation(.none).resizable()
                    .frame(width: b.rect.width * s, height: b.rect.height * s)
                    .scaleEffect(x: cos(b.phase) < 0 ? -1 : 1, y: 1)
                    .opacity((press?.index == i && press?.held == true) || drop?.press.index == i ? 0.001 : 1)
                    .contentShape(Rectangle())
                    .onHover { inside in
                        if inside { hoveredRaptor = i }
                        else if hoveredRaptor == i { hoveredRaptor = nil }
                    }
                    .gesture(raptorGesture(i, frame: (Int(t * 10) + i) % 3, facesLeft: cos(b.phase) < 0))
                    .position(x: b.rect.midX * s, y: b.rect.midY * s)
            }
        }
    }

    private func appForRaptor(_ index: Int) -> AppMemory? {
        guard model.apps.slots.indices.contains(index) else { return nil }
        return model.apps.slots[index]
    }

    private func raptorGesture(_ index: Int, frame: Int, facesLeft: Bool) -> some Gesture {
        DragGesture(minimumDistance: 0, coordinateSpace: .named("habitat"))
            .onChanged { value in
                if press == nil {
                    drop = nil
                    let next = RaptorPress(index: index, app: appForRaptor(index), frame: frame,
                                           facesLeft: facesLeft, pointer: value.location)
                    press = next
                    DispatchQueue.main.asyncAfter(deadline: .now() + 0.32) {
                        guard press?.id == next.id else { return }
                        press?.held = true
                        pinnedRaptor = nil
                    }
                } else if press?.index == index {
                    press?.pointer = value.location
                }
            }
            .onEnded { value in
                guard var ending = press, ending.index == index else { return }
                press = nil
                if ending.held {
                    ending.pointer = value.location
                    drop = RaptorDrop(press: ending)
                    DispatchQueue.main.asyncAfter(deadline: .now() + 0.36) {
                        if drop?.press.id == ending.id { drop = nil }
                    }
                } else if abs(value.translation.width) <= 8 && abs(value.translation.height) <= 8 {
                    pinnedRaptor = pinnedRaptor == index ? nil : index
                }
            }
    }

    @ViewBuilder
    private func raptorInteraction(t: Double, s: CGFloat, size: CGSize) -> some View {
        if let held = press, held.held {
            let home = raptorBounds(held.index, t: t).rect
            let point = CGPoint(x: max(12, min(size.width - 12, held.pointer.x)),
                                y: max(12, min(size.height - 12, held.pointer.y + 8)))
            raptorPortrait(held, bounds: home, scale: s, zoom: 1.35, angle: 22 + sin(t * 8) * 5)
                .overlay(Rectangle().strokeBorder(Color(hex: "#E5BD85").opacity(0.8), lineWidth: 1).padding(-3))
                .position(point)
                .allowsHitTesting(false)
            raptorCard(app: held.app, followsHeldApp: true, point: point, size: size)
        } else if let drop = drop {
            let home = raptorBounds(drop.press.index, t: t).rect
            let progress = min(1, max(0, (t - drop.at) / 0.36))
            let x = drop.press.pointer.x + (home.midX * s - drop.press.pointer.x) * progress
            let y = drop.press.pointer.y + (home.midY * s - drop.press.pointer.y) * progress * progress
            raptorPortrait(drop.press, bounds: home, scale: s, zoom: 1 + (1 - progress) * 0.35, angle: 22 * (1 - progress))
                .position(x: x, y: y)
                .allowsHitTesting(false)
        } else if let index = pinnedRaptor ?? hoveredRaptor, index < packSize() {
            let bounds = raptorBounds(index, t: t).rect
            raptorCard(app: appForRaptor(index), followsHeldApp: false,
                       point: CGPoint(x: bounds.midX * s, y: bounds.midY * s), size: size)
        }
    }

    @ViewBuilder
    private func raptorPortrait(_ grip: RaptorPress, bounds: CGRect, scale: CGFloat, zoom: Double, angle: Double) -> some View {
        if let image = ArtStore.shared.raptor(grip.frame) {
            Image(nsImage: image).interpolation(.none).resizable()
                .frame(width: bounds.width * scale * CGFloat(zoom), height: bounds.height * scale * CGFloat(zoom))
                .scaleEffect(x: grip.facesLeft ? -1 : 1, y: 1)
                .rotationEffect(.degrees(grip.facesLeft ? -angle : angle))
        }
    }

    private func raptorCard(app: AppMemory?, followsHeldApp: Bool, point: CGPoint, size: CGSize) -> some View {
        let width: CGFloat = 142, height: CGFloat = 43
        let updated = app.flatMap { previous in model.apps.slots.compactMap { $0 }.first { $0.id == previous.id } }
        let value = followsHeldApp && app != nil ? (updated?.reading ?? "--") : (app?.reading ?? String(format: "%.0f%%", model.sample.ram))
        let right = point.x + width / 2 + 17
        let left = point.x - width / 2 - 17
        let x = right + width / 2 <= size.width - 5 ? right : max(width / 2 + 5, left)
        let y = max(height / 2 + 4, min(size.height - height / 2 - 4, point.y - 8))
        return VStack(alignment: .leading, spacing: 3) {
            Text(app?.name ?? "System RAM").font(.system(size: 11, weight: .bold)).lineLimit(1)
            HStack {
                Text("Memory").foregroundColor(Color(hex: "#DFC19B"))
                Spacer()
                Text(value).fontWeight(.semibold).monospacedDigit()
            }
            .font(.system(size: 10))
        }
        .padding(.horizontal, 8)
        .frame(width: width, height: height)
        .foregroundColor(Color(hex: "#F5E8CA"))
        .background(Color(hex: "#302720"))
        .overlay(Rectangle().strokeBorder(Color(hex: "#E5BD85"), lineWidth: 1))
        .position(x: x, y: y)
        .allowsHitTesting(false)
    }

    private func drawJurassic(_ p: Painter, t: Double) {
        let c = { (hex: String) in Color(hex: hex) }
        p.rect(84 + (sin(t * 0.85) * 4).rounded(), 119, 7, 1, c("#C0C5A0"))
        p.rect(195 + (sin(t * 0.77 + 1) * 4).rounded(), 119, 6, 1, c("#B6C4A6"))
        p.rect(21 + (sin(t * 0.8 + 2) * 3).rounded(), 118, 6, 1, c("#9BA98B"))
        if model.pet == .Pachycephalosaurus { drawStump(p) } else { drawBrowsePlant(p) }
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

    private func drawBrowsePlant(_ p: Painter) {
        let c = { (hex: String) in Color(hex: hex) }
        p.poly(c("#58523D"), 122,128, 125,104, 128,86, 130,68, 133,68, 131,94, 129,114, 128,127)
        for i in 0..<6 {
            let y = Double(73 + i * 8), stem = Double(131 - i)
            p.poly(c("#556B47"), stem,y+6, 120,y, 118,y-4, stem-3,y-1, stem+1,y+3)
            p.poly(c("#8E9C62"), stem,y+3, 119,y-4, 124,y-4, stem-2,y-1)
            p.poly(c("#637A4D"), stem,y+8, stem+8,y+1, stem+14,y-1, stem+12,y+5, stem+2,y+10)
            p.poly(c("#9CA76D"), stem+4,y+6, stem+8,y+1, stem+13,y-1, stem+10,y+3)
        }
    }

    private func drawStump(_ p: Painter) {
        let c = { (hex: String) in Color(hex: hex) }
        let m = model.motion
        let progress = (m.phase.truncatingRemainder(dividingBy: 2 * Double.pi) - 1.18) / 0.35
        let impact = progress >= 0 && progress < 1
        let shake = impact ? (sin(progress * 15) * 3 * (1 - progress)).rounded() : 0
        let x = 139 + shake
        p.poly(c("#4B3D35"), x,88, x+5,83, x+15,84, x+19,89, x+16,120, x+21,127, x+12,125, x+8,128, x+1,126, x-3,127, x+1,120)
        p.poly(c("#896445"), x+2,88, x+7,85, x+16,87, x+17,90, x+14,121, x+17,125, x+10,123, x+3,125, x+3,118)
        p.oval(x+2, 84, 15, 7, c("#C09565"))
        p.oval(x+6, 85, 8, 3, c("#9F754E"))
        p.rect(x+7, 93, 2, 21, c("#6E503C"))
        p.rect(x+11, 92, 2, 27, c("#AC8053"))
        if impact {
            let bh = 30 + m.cpu * 0.20
            let y = 127 - Double(Int(bh * 1.26 * 0.69))
            p.rect(x - 4 - Double(Int(progress * 9)), y - 4 - Double(Int(progress * 6)), 2, 2, c("#F8D88D"))
            p.rect(x + 3 + Double(Int(progress * 8)), y + 2 + Double(Int(progress * 5)), 3, 2, c("#D7AB75"))
            p.rect(x + 1 + Double(Int(progress * 4)), y - 9 - Double(Int(progress * 4)), 2, 1, c("#F8D88D"))
        }
    }

    /// Leaves being nibbled when a herbivore faces the plant (drawn above the dinosaur).
    private func drawFeeding(_ p: Painter, t: Double) {
        let kind = model.pet, m = model.motion
        guard kind == .Stegosaurus || kind == .Brachiosaurus, cos(m.phase) >= 0 else { return }
        let r = petRect(m, kind)
        let brach = kind == .Brachiosaurus
        let mouthX = r.minX + r.width * (brach ? 0.92 : 0.94)
        let mouthY = r.minY + r.height * (brach ? 0.20 : 0.70)
        guard abs(mouthX - 126) <= 7, mouthY >= 66, mouthY <= 122 else { return }
        let c = { (hex: String) in Color(hex: hex) }
        let phase = (m.age * 2.4).truncatingRemainder(dividingBy: 1)
        let x = mouthX.rounded(), y = mouthY.rounded()
        let tip = x + (4 * (1 - phase)).rounded()
        if phase < 0.72 {
            p.poly(c("#5F7842"), x-2,y+1, tip+4,y-5, tip+4,y-1, x+1,y+3)
            p.poly(c("#B4C47B"), x-1,y, tip+3,y-5, tip+3,y-2, x+1,y+1)
        }
        p.rect(x + 3 - Double(Int(phase * 5)), y + 2 + Double(Int(phase * 5)), 2, 1, c("#C1C980"))
    }

    // MARK: Aquarium

    private func drawAquarium(_ p: Painter, t: Double) {
        let c = { (hex: String) in Color(hex: hex) }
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
