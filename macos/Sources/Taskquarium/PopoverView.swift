import SwiftUI
import AppKit

final class MonitorModel: ObservableObject {
    @Published var sample = SystemSample()
    @Published var habitat = Settings.habitat
    @Published var pet = Settings.pet(for: Settings.habitat)
    @Published var frame = 0

    func setHabitat(_ value: Habitat) {
        habitat = value
        Settings.habitat = value
        pet = Settings.pet(for: value)
    }
    func setPet(_ kind: PetKind) {
        pet = kind
        Settings.setPet(kind, for: habitat)
    }
}

struct PopoverView: View {
    @ObservedObject var model: MonitorModel

    var body: some View {
        VStack(spacing: 8) {
            scene
                .frame(width: 320, height: 200)
                .clipShape(RoundedRectangle(cornerRadius: 8))
            HStack {
                meter("CPU", model.sample.cpu)
                meter("RAM", model.sample.ram)
            }
            Picker("", selection: Binding(get: { model.habitat }, set: model.setHabitat)) {
                ForEach(Habitat.allCases, id: \.self) { Text($0.rawValue).tag($0) }
            }
            .pickerStyle(.segmented)
            .labelsHidden()
            HStack {
                Picker("Pet", selection: Binding(get: { model.pet }, set: model.setPet)) {
                    ForEach(PetKind.choices(for: model.habitat), id: \.self) { Text($0.displayName).tag($0) }
                }
                Spacer()
                Button("Quit") { NSApp.terminate(nil) }
            }
        }
        .padding(12)
        .frame(width: 344)
    }

    private var scene: some View {
        ZStack {
            if let bg = ArtStore.shared.background(model.habitat) {
                Image(nsImage: bg).interpolation(.none).resizable()
            }
            GeometryReader { geo in
                let t = Double(model.frame)
                let cpu = model.sample.cpu / 100
                let size = 56 + 40 * cpu
                let speed = 0.05 + 0.1 * cpu
                let x = geo.size.width / 2 + sin(t * speed) * (geo.size.width / 2 - size / 2 - 8)
                let y = geo.size.height * (model.habitat == .jurassic ? 0.68 : 0.45) + sin(t * speed * 0.7) * 12
                if let img = ArtStore.shared.frame(model.pet, model.frame / 4) {
                    Image(nsImage: img).interpolation(.none).resizable()
                        .frame(width: size * 1.25, height: size)
                        .scaleEffect(x: cos(t * speed) >= 0 ? -1 : 1, y: 1)
                        .position(x: x, y: y)
                }
                if model.habitat == .jurassic {
                    // One raptor per ~25% RAM, roaming the valley floor.
                    ForEach(0..<max(1, Int(model.sample.ram / 25)), id: \.self) { i in
                        if let r = ArtStore.shared.raptor(model.frame / 4 + i) {
                            let rx = (t * 0.8 + Double(i) * 90).truncatingRemainder(dividingBy: geo.size.width + 60) - 30
                            Image(nsImage: r).interpolation(.none).resizable()
                                .frame(width: 40, height: 32)
                                .position(x: rx, y: geo.size.height * 0.9)
                        }
                    }
                } else {
                    // One fish-sized bubble trail per 10% RAM would go here; keep to a bubble count.
                    ForEach(0..<min(10, Int(model.sample.ram / 10)), id: \.self) { i in
                        Circle().fill(Color.white.opacity(0.5)).frame(width: 5, height: 5)
                            .position(x: 20 + Double(i) * 30,
                                      y: geo.size.height - (t * 0.6 + Double(i) * 37).truncatingRemainder(dividingBy: geo.size.height))
                    }
                }
            }
        }
    }

    private func meter(_ label: String, _ value: Double) -> some View {
        VStack(alignment: .leading, spacing: 2) {
            Text("\(label) \(Int(value.rounded()))%").font(.system(.caption, design: .monospaced))
            ProgressView(value: value, total: 100)
        }
    }
}
