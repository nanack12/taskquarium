import SwiftUI

struct HabitatCreature: Identifiable {
    enum ID: Hashable {
        case appFish(String)
        case raptor(Int, String?)
    }

    enum Sprite {
        case appFish(Int)
        case raptor(Int)
    }

    let id: ID
    let app: AppMemory?
    let sprite: Sprite
    let bounds: CGRect
    let facesRight: Bool

    var swims: Bool {
        if case .appFish = sprite { return true }
        return false
    }

    static func fish(_ app: AppMemory, slot: Int, time: Double) -> HabitatCreature {
        let i = Double(slot)
        let phase = time * (0.42 + i * 0.03) + i * 1.2
        let x = 127 + sin(phase) * 22 + Double(slot % 2) * 27
        let y = 65 + i * 12 + sin(time + i) * 3
        let size = 0.85 + min(0.4, log10(1 + Double(app.bytes) / 104_857_600) * 0.26)
        let rect = CGRect(x: x, y: y, width: Double(Pixels.fish[0].count) * size,
                          height: Double(Pixels.fish.count) * size)
        return HabitatCreature(id: .appFish(app.id), app: app, sprite: .appFish(slot),
                               bounds: rect, facesRight: cos(phase) > 0)
    }

    static func raptorCount(ram: Double) -> Int {
        max(0, min(6, Int((ram * 0.06).rounded(.up))))
    }

    static func raptorGround(_ index: Int) -> Double { 129 + Double(index * 4) }

    static func raptor(_ app: AppMemory?, slot: Int, time: Double) -> HabitatCreature {
        let phase = time * (1.42 + Double(slot) * 0.045) + Double(slot) * 1.1
        let x = 143 + Double(slot * 12) + (sin(phase) * 13).rounded()
        let width = Double(17 + slot % 3), height = Double(11 + slot % 3)
        let lift = (abs(sin(time * 8 + Double(slot) * 2)) * 2).rounded()
        return HabitatCreature(id: .raptor(slot, app?.id), app: app, sprite: .raptor((Int(time * 10) + slot) % 3),
                               bounds: CGRect(x: x, y: raptorGround(slot) - height - lift, width: width, height: height),
                               facesRight: cos(phase) >= 0)
    }
}

struct HabitatCreatures: View {
    let creatures: [HabitatCreature]
    let roster: AppRoster
    let habitat: Habitat
    let ram: Double
    let time: Double
    let size: CGSize

    @State private var hoverLocation: CGPoint?
    @State private var pinned: HabitatCreature.ID?
    @State private var pointerDown = false
    @State private var press: Press?
    @State private var drop: Drop?

    private struct Press {
        let token = UUID()
        let creature: HabitatCreature
        var pointer: CGPoint
        var held = false
    }

    private struct Drop {
        let creature: HabitatCreature
        let point: CGPoint
        let angle: Double
        let at: TimeInterval
    }

    private let holdDelay = 0.32
    private let fallDuration = 0.36
    private let landingDuration = 0.24
    private let zoom: CGFloat = 1.35
    private var scale: CGFloat { size.width / 256 }
    private var accent: Color { Color(hex: habitat == .aquarium ? "#8BE6C2" : "#E5BD85") }
    private var lifted: HabitatCreature.ID? { press?.held == true ? press?.creature.id : drop?.creature.id }

    var body: some View {
        ZStack(alignment: .topLeading) {
            Color.clear
                .frame(width: size.width, height: size.height)
                .contentShape(Rectangle())
                .onContinuousHover { phase in
                    switch phase {
                    case .active(let location): hoverLocation = location
                    case .ended: hoverLocation = nil
                    }
                }
                .gesture(pointerGesture)
            ForEach(creatures) { creature in
                if creature.id != lifted {
                    portrait(creature, zoom: 1)
                        .position(point(for: creature))
                        .allowsHitTesting(false)
                }
            }
            interaction
        }
        .frame(width: size.width, height: size.height)
        .coordinateSpace(name: "creature-habitat")
        .onDisappear {
            press = nil
            drop = nil
            hoverLocation = nil
            pinned = nil
            pointerDown = false
        }
        .onChange(of: creatures.map(\.id)) { ids in
            if let pinned = pinned, !ids.contains(pinned) { self.pinned = nil }
        }
    }

    private func creature(at location: CGPoint) -> HabitatCreature? {
        guard scale > 0 else { return nil }
        let point = CGPoint(x: location.x / scale, y: location.y / scale)
        return creatures.last { $0.id != lifted && $0.bounds.insetBy(dx: -2, dy: -3).contains(point) }
    }

    private func point(for creature: HabitatCreature) -> CGPoint {
        CGPoint(x: creature.bounds.midX * scale, y: creature.bounds.midY * scale)
    }

    private var pointerGesture: some Gesture {
        DragGesture(minimumDistance: 0, coordinateSpace: .named("creature-habitat"))
            .onChanged { value in
                if press != nil {
                    press?.pointer = value.location
                } else if !pointerDown {
                    pointerDown = true
                    guard let creature = creature(at: value.startLocation) else { return }
                    drop = nil
                    let next = Press(creature: creature, pointer: value.location)
                    press = next
                    DispatchQueue.main.asyncAfter(deadline: .now() + holdDelay) {
                        guard press?.token == next.token else { return }
                        press?.held = true
                        pinned = nil
                    }
                }
            }
            .onEnded { value in
                pointerDown = false
                guard let ending = press else {
                    pinned = nil
                    return
                }
                press = nil
                if ending.held {
                    let now = Date().timeIntervalSinceReferenceDate
                    let angle = tilt(ending.creature, time: now)
                    let point = heldPoint(ending.creature, pointer: value.location, angle: angle)
                    drop = Drop(creature: ending.creature, point: point, angle: angle, at: now)
                    hoverLocation = nil
                    DispatchQueue.main.asyncAfter(deadline: .now() + fallDuration + landingDuration) {
                        if drop?.at == now { drop = nil }
                    }
                } else if abs(value.translation.width) <= 8 && abs(value.translation.height) <= 8 {
                    pinned = pinned == ending.creature.id ? nil : ending.creature.id
                }
            }
    }

    private func tilt(_ creature: HabitatCreature, time: Double) -> Double {
        (creature.facesRight ? 1 : -1) * (creature.swims ? 57 : 27) + sin(time * 8) * 6
    }

    private func heldPoint(_ creature: HabitatCreature, pointer: CGPoint, angle: Double) -> CGPoint {
        let radians = angle * .pi / 180
        let width = creature.bounds.width * scale * zoom
        let height = creature.bounds.height * scale * zoom
        let tail = width * (creature.facesRight ? -0.38 : 0.38)
        let horizontal = CGFloat(cos(radians)), vertical = CGFloat(sin(radians))
        let halfWidth = (abs(horizontal) * width + abs(vertical) * height) / 2
        let halfHeight = (abs(vertical) * width + abs(horizontal) * height) / 2
        return CGPoint(x: max(halfWidth, min(size.width - halfWidth, pointer.x - horizontal * tail)),
                       y: max(halfHeight, min(size.height - halfHeight, pointer.y - vertical * tail)))
    }

    @ViewBuilder
    private var interaction: some View {
        if let press = press, press.held {
            let angle = tilt(press.creature, time: time)
            let center = heldPoint(press.creature, pointer: press.pointer, angle: angle)
            portrait(press.creature, zoom: zoom)
                .rotationEffect(.degrees(angle))
                .position(center)
                .allowsHitTesting(false)
            let radians = angle * .pi / 180
            let width = press.creature.bounds.width * scale * zoom
            let height = press.creature.bounds.height * scale * zoom
            let marker = CGSize(width: CGFloat(abs(cos(radians))) * width + CGFloat(abs(sin(radians))) * height + 6,
                                height: CGFloat(abs(sin(radians))) * width + CGFloat(abs(cos(radians))) * height + 6)
            corners(at: center, size: marker)
            card(press.creature, point: center, gap: marker.width / 2 + 7, canClose: false)
        } else if let drop = drop {
            let home = creatures.first { $0.id == drop.creature.id } ?? drop.creature
            let target = point(for: home)
            let elapsed = max(0, time - drop.at)
            let t = CGFloat(min(1, elapsed / fallDuration))
            let center = CGPoint(x: drop.point.x + (target.x - drop.point.x) * t,
                                 y: drop.point.y + (target.y - drop.point.y) * t * t)
            portrait(drop.creature, zoom: 1 + (1 - t) * (zoom - 1))
                .rotationEffect(.degrees(drop.angle * Double(1 - t)))
                .position(center)
                .allowsHitTesting(false)
            if elapsed >= fallDuration {
                landing(at: CGPoint(x: target.x, y: home.bounds.maxY * scale),
                        swims: home.swims, progress: min(1, (elapsed - fallDuration) / landingDuration))
            }
        } else if let creature = inspectedCreature {
            let center = point(for: creature)
            let marker = CGSize(width: creature.bounds.width * scale + 6, height: creature.bounds.height * scale + 6)
            corners(at: center, size: marker)
            card(creature, point: center, gap: marker.width / 2 + 7, canClose: pinned != nil)
        }
    }

    private var inspectedCreature: HabitatCreature? {
        if let pinned = pinned { return creatures.first { $0.id == pinned } }
        return hoverLocation.flatMap { creature(at: $0) }
    }

    @ViewBuilder
    private func portrait(_ creature: HabitatCreature, zoom: CGFloat) -> some View {
        switch creature.sprite {
        case .appFish(let palette):
            Canvas { context, area in
                let painter = Painter(ctx: context, s: area.width / CGFloat(Pixels.fish[0].count))
                painter.sprite(Pixels.fish, Pixels.appFishPalettes[palette], x: 0, y: 0, size: 1, flip: creature.facesRight)
            }
            .frame(width: creature.bounds.width * scale * zoom, height: creature.bounds.height * scale * zoom)
        case .raptor(let frame):
            if let image = ArtStore.shared.raptor(frame) {
                Image(nsImage: image).interpolation(.none).resizable()
                    .frame(width: creature.bounds.width * scale * zoom, height: creature.bounds.height * scale * zoom)
                    .scaleEffect(x: creature.facesRight ? 1 : -1, y: 1)
            }
        }
    }

    private func corners(at center: CGPoint, size: CGSize) -> some View {
        Path { path in
            for x in [CGFloat(0), size.width] {
                for y in [CGFloat(0), size.height] {
                    let corner = CGPoint(x: x, y: y)
                    path.move(to: CGPoint(x: x + (x == 0 ? 5 : -5), y: y))
                    path.addLine(to: corner)
                    path.addLine(to: CGPoint(x: x, y: y + (y == 0 ? 5 : -5)))
                }
            }
        }
        .stroke(accent, lineWidth: 1)
        .frame(width: size.width, height: size.height)
        .position(center)
        .allowsHitTesting(false)
    }

    private func card(_ creature: HabitatCreature, point: CGPoint, gap: CGFloat, canClose: Bool) -> some View {
        let width: CGFloat = 142, height: CGFloat = 43
        let value = creature.app.map { roster.app(id: $0.id)?.reading ?? "--" }
            ?? String(format: "%.0f%%", ram)
        let right = point.x + width / 2 + gap
        let left = point.x - width / 2 - gap
        let x = right + width / 2 <= size.width - 5 ? right : max(width / 2 + 5, left)
        let y = max(height / 2 + 4, min(size.height - height / 2 - 4, point.y - 8))
        return VStack(alignment: .leading, spacing: 3) {
            HStack {
                Text(creature.app?.name ?? "System RAM").font(.system(size: 11, weight: .bold)).lineLimit(1)
                if canClose {
                    Spacer()
                    Button {
                        pinned = nil
                        hoverLocation = nil
                    } label: {
                        Image(systemName: "xmark").font(.system(size: 8, weight: .semibold))
                    }
                    .buttonStyle(.plain)
                    .accessibilityLabel("Close memory details")
                }
            }
            HStack {
                Text("Memory").foregroundColor(Color(hex: habitat == .aquarium ? "#A6CBD0" : "#DFC19B"))
                Spacer()
                Text(value).fontWeight(.semibold).monospacedDigit()
            }
            .font(.system(size: 10))
        }
        .padding(.horizontal, 8)
        .frame(width: width, height: height)
        .foregroundColor(Color(hex: habitat == .aquarium ? "#E4F2ED" : "#F5E8CA"))
        .background(Color(hex: habitat == .aquarium ? "#0D2635" : "#302720"))
        .overlay(Rectangle().strokeBorder(accent, lineWidth: 1).allowsHitTesting(false))
        .position(x: x, y: y)
        .allowsHitTesting(canClose)
    }

    private func landing(at point: CGPoint, swims: Bool, progress: Double) -> some View {
        Canvas { context, _ in
            for i in 0..<4 {
                let x = point.x + CGFloat((Double(i) - 1.5) * (3 + progress * 9))
                let y = point.y - CGFloat(progress * Double(8 + i % 2 * 5))
                let rect = CGRect(x: x, y: y, width: 3, height: swims ? 3 : 2)
                if swims {
                    context.stroke(Path(ellipseIn: rect), with: .color(accent.opacity(0.8 * (1 - progress))))
                } else {
                    context.fill(Path(rect), with: .color(accent.opacity(0.8 * (1 - progress))))
                }
            }
        }
        .allowsHitTesting(false)
    }
}
