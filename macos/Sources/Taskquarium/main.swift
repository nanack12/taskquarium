import AppKit
import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate {
    private let model = MonitorModel()
    private let sampler = SystemSampler()
    private var statusItem: NSStatusItem!
    private let popover = NSPopover()
    private var timer: Timer?
    private var ticks = 0

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)  // menu bar only, no Dock icon
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let button = statusItem.button {
            button.target = self
            button.action = #selector(toggle(_:))
            button.imagePosition = .imageLeft
            button.font = NSFont.monospacedDigitSystemFont(ofSize: 11, weight: .regular)
        }
        popover.behavior = .transient
        popover.contentViewController = NSHostingController(rootView: PopoverView(model: model))
        _ = sampler.sample()  // baseline for CPU deltas
        timer = Timer.scheduledTimer(withTimeInterval: 1.0 / 15.0, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(timer!, forMode: .common)
        tick()
    }

    private func tick() {
        ticks += 1
        model.frame += 1
        if ticks % 15 == 1 { model.sample = sampler.sample() }  // ~1 Hz stats
        guard let button = statusItem.button else { return }
        let cpu = model.sample.cpu / 100
        // Pet animates faster under CPU load.
        let step = max(2, Int(8 - 6 * cpu))
        if let art = ArtStore.shared.frame(model.pet, model.frame / step) {
            let height: CGFloat = 16
            let icon = (art.copy() as? NSImage) ?? art
            icon.size = NSSize(width: height * 1.25, height: height)
            button.image = icon
        }
        button.title = String(format: " CPU %.0f%% RAM %.0f%%", model.sample.cpu, model.sample.ram)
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
