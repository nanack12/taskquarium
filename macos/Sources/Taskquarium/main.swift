import AppKit
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate {
    private let model = MonitorModel()
    private let sampler = SystemSampler()
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private var timer: Timer?
    private var ticks = 0
    private var nextAppSample: TimeInterval = 0
    private var samplingApps = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)  // menu bar only, no Dock icon
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.target = self
            button.action = #selector(toggle(_:))
            button.imagePosition = .imageOnly
        }
        popover.behavior = .transient
        popover.appearance = NSAppearance(named: .darkAqua)
        popover.contentViewController = NSHostingController(rootView: PopoverView(model: model))
        _ = sampler.sample()  // baseline for CPU and network deltas
        timer = Timer.scheduledTimer(withTimeInterval: 1.0 / 15.0, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(timer!, forMode: .common)
        tick()
    }

    private func tick() {
        ticks += 1
        if ticks % 15 == 1 { model.sample = sampler.sample() }  // ~1 Hz stats
        if popover.isShown && model.habitat == .jurassic { sampleAppsIfNeeded() }
        guard let button = statusItem.button else { return }
        let s = model.sample
        // Pet animates faster under CPU load.
        let step = max(2, Int(8 - 6 * s.cpu / 100))
        let poses = [0, 1, 2, 1]
        let pet = ArtStore.shared.frame(model.pet, poses[(ticks / step) % 4])
        let line1 = "CPU " + Format.pad(String(format: "%.0f%%", s.cpu), 4) + " ↓" + Format.pad(Format.compactRate(s.netDown), 8)
        let line2 = "RAM " + Format.pad(String(format: "%.0f%%", s.ram), 4) + " ↑" + Format.pad(Format.compactRate(s.netUp), 8)
        button.image = Self.statusImage(pet: pet, line1: line1, line2: line2)
    }

    private func sampleAppsIfNeeded() {
        let now = ProcessInfo.processInfo.systemUptime
        guard !samplingApps, now >= nextAppSample else { return }
        samplingApps = true
        nextAppSample = now + 4
        let apps = AppMemorySampler.runningApps()
        DispatchQueue.global(qos: .utility).async { [weak self] in
            let readings = AppMemorySampler.sample(apps)
            DispatchQueue.main.async { [weak self] in
                guard let self = self else { return }
                self.samplingApps = false
                if let readings = readings { self.model.apps.refresh(readings) }
            }
        }
    }

    /// Pixel pet followed by two compact lines of text, like other menu bar monitors.
    private static func statusImage(pet: NSImage?, line1: String, line2: String) -> NSImage {
        let attributes: [NSAttributedString.Key: Any] = [
            .font: NSFont.monospacedSystemFont(ofSize: 9, weight: .medium),
            .foregroundColor: NSColor.labelColor,
        ]
        let textWidth = ceil(max((line1 as NSString).size(withAttributes: attributes).width,
                                 (line2 as NSString).size(withAttributes: attributes).width))
        let size = NSSize(width: 25 + 4 + textWidth, height: 22)
        let image = NSImage(size: size, flipped: false) { _ in
            NSGraphicsContext.current?.imageInterpolation = .none
            pet?.draw(in: NSRect(x: 0, y: 1, width: 25, height: 20))
            NSAttributedString(string: line1, attributes: attributes).draw(at: NSPoint(x: 29, y: 11))
            NSAttributedString(string: line2, attributes: attributes).draw(at: NSPoint(x: 29, y: 1))
            return true
        }
        image.isTemplate = false
        return image
    }

    @objc private func toggle(_ sender: Any?) {
        guard let button = statusItem.button else { return }
        if popover.isShown {
            popover.performClose(sender)
        } else {
            popover.show(relativeTo: button.bounds, of: button, preferredEdge: .minY)
            NSApp.activate(ignoringOtherApps: true)
        }
    }
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.run()
