import SwiftUI
import AppKit

final class MonitorModel: ObservableObject {
    @Published var sample = SystemSample()
    @Published var habitat = Settings.habitat
    @Published var pet = Settings.pet(for: Settings.habitat)
    @Published var apps = AppRoster()
    let motion = Motion()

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

/// Colors taken from the Windows tank HUD.
struct Theme {
    let bar, line, label, reading, rule, track, cpuFill, ramFill, detail, accent: Color
    init(_ habitat: Habitat) {
        if habitat == .jurassic {
            bar = Color(hex: "#382F32"); line = Color(hex: "#A87852"); label = Color(hex: "#F0AC77")
            reading = Color(hex: "#F5E8CA"); rule = Color(hex: "#5E493B"); track = Color(hex: "#4A3A30")
            cpuFill = Color(hex: "#D89B68"); ramFill = Color(hex: "#A6B779"); detail = Color(hex: "#C9AF90"); accent = Color(hex: "#F0AC77")
        } else {
            bar = Color(hex: "#112A3A"); line = Color(hex: "#467E8A"); label = Color(hex: "#A8CDD0")
            reading = Color(hex: "#E4F2ED"); rule = Color(hex: "#2A5262"); track = Color(hex: "#1D4352")
            cpuFill = Color(hex: "#7FC9C1"); ramFill = Color(hex: "#7FC9C1"); detail = Color(hex: "#82B1BA"); accent = Color(hex: "#77BABF")
        }
    }
}

struct PopoverView: View {
    @ObservedObject var model: MonitorModel
    private var theme: Theme { Theme(model.habitat) }
    private let width: CGFloat = 352

    var body: some View {
        VStack(spacing: 0) {
            titleBar
            SceneView(model: model).frame(width: width, height: width * 160 / 256)
            footer
        }
        .frame(width: width)
        .background(theme.bar)
        .environment(\.colorScheme, .dark)
    }

    // MARK: title bar

    private var titleBar: some View {
        HStack(spacing: 8) {
            if let icon = ArtStore.shared.frame(model.pet, 1) {
                Image(nsImage: icon).interpolation(.none).resizable().frame(width: 25, height: 20)
            }
            Text(model.habitat == .jurassic ? "Taskquarium Jurassic" : "Taskquarium")
                .font(.system(size: 11, weight: .bold, design: .monospaced))
                .foregroundColor(Color(hex: "#D9ECE9"))
            Spacer()
            HStack(spacing: 4) { tab(.aquarium); tab(.jurassic) }
            Menu {
                Section("Habitat") {
                    ForEach(Habitat.allCases, id: \.self) { h in
                        Button((model.habitat == h ? "✓ " : "") + h.rawValue) { model.setHabitat(h) }
                    }
                }
                Section("Pet") {
                    ForEach(PetKind.choices(for: model.habitat), id: \.self) { kind in
                        Button((model.pet == kind ? "✓ " : "") + kind.displayName) { model.setPet(kind) }
                    }
                }
                Divider()
                Button("Quit Taskquarium") { NSApp.terminate(nil) }
            } label: {
                Image(systemName: "ellipsis").foregroundColor(Color(hex: "#B6D1D3")).frame(width: 22, height: 18)
            }
            .menuStyle(.borderlessButton)
            .menuIndicator(.hidden)
            .fixedSize()
        }
        .padding(.horizontal, 10)
        .frame(height: 30)
        .background(theme.bar)
        .overlay(Rectangle().fill(theme.accent.opacity(0.7)).frame(height: 1), alignment: .top)
    }

    private func tab(_ habitat: Habitat) -> some View {
        let on = model.habitat == habitat
        return Button(action: { model.setHabitat(habitat) }) {
            Text(habitat.rawValue)
                .font(.system(size: 9, weight: .bold, design: .monospaced))
                .padding(.horizontal, 6).padding(.vertical, 3)
                .foregroundColor(on ? theme.bar : theme.label)
                .background(on ? theme.accent : Color.clear)
                .overlay(Rectangle().stroke(theme.accent.opacity(0.6), lineWidth: 1))
        }
        .buttonStyle(.plain)
    }

    // MARK: footer (CPU | RAM | NET like the Windows tank)

    private var footer: some View {
        HStack(spacing: 0) {
            meterColumn("CPU", model.sample.cpu, theme.cpuFill).frame(width: width * 0.285)
            divider
            meterColumn("RAM", model.sample.ram, theme.ramFill).frame(width: width * 0.285)
            divider
            netColumn.frame(maxWidth: .infinity)
        }
        .frame(height: 40)
        .background(theme.bar)
        .overlay(Rectangle().fill(theme.line).frame(height: 1), alignment: .top)
    }

    private var divider: some View {
        Rectangle().fill(theme.rule).frame(width: 1).padding(.vertical, 6)
    }

    private func meterColumn(_ label: String, _ value: Double, _ fill: Color) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            HStack {
                Text(label).font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundColor(theme.label)
                Spacer()
                Text("\(Int(value.rounded()))%").font(.system(size: 12, weight: .bold, design: .monospaced)).foregroundColor(theme.reading)
            }
            GeometryReader { geo in
                ZStack(alignment: .leading) {
                    Rectangle().fill(theme.track)
                    Rectangle().fill(fill).frame(width: geo.size.width * CGFloat(min(100, max(0, value)) / 100))
                }
            }
            .frame(height: 5)
        }
        .padding(.horizontal, 10)
    }

    private var netColumn: some View {
        VStack(alignment: .leading, spacing: 4) {
            HStack {
                Text("NET").font(.system(size: 9, weight: .bold, design: .monospaced)).foregroundColor(theme.label)
                Spacer()
                Text(Format.rate(model.sample.netDown + model.sample.netUp))
                    .font(.system(size: 11, weight: .bold, design: .monospaced)).foregroundColor(theme.reading)
            }
            Text("↓ \(Format.compactRate(model.sample.netDown))  ↑ \(Format.compactRate(model.sample.netUp))")
                .font(.system(size: 9, design: .monospaced)).foregroundColor(theme.detail)
                .lineLimit(1).minimumScaleFactor(0.8)
        }
        .padding(.horizontal, 10)
    }
}
