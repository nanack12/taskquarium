import AppKit
import Darwin
import Foundation

struct AppMemory: Equatable {
    let id: String
    let name: String
    let bytes: UInt64

    var reading: String {
        bytes >= 1_073_741_824
            ? String(format: "%.1f GB", Double(bytes) / 1_073_741_824)
            : String(format: "%.0f MB", Double(bytes) / 1_048_576)
    }
}

struct AppMemorySampler {
    struct RunningApp {
        let id: String
        let name: String
        let pid: Int32
    }

    static func runningApps() -> [RunningApp] {
        NSWorkspace.shared.runningApplications.compactMap { app in
            guard app.activationPolicy == .regular,
                  app.processIdentifier != ProcessInfo.processInfo.processIdentifier,
                  let directory = app.bundleURL?.standardizedFileURL.path,
                  let name = app.localizedName else { return nil }
            return RunningApp(id: directory, name: name, pid: app.processIdentifier)
        }
    }

    static func sample(_ apps: [RunningApp]) -> [AppMemory]? {
        guard !apps.isEmpty else { return [] }
        let ps = Process()
        let output = Pipe()
        ps.executableURL = URL(fileURLWithPath: "/bin/ps")
        ps.arguments = ["-ww", "-x", "-U", String(getuid()), "-o", "pid=", "-o", "rss=", "-o", "comm="]
        ps.standardOutput = output
        ps.standardError = FileHandle.nullDevice
        do { try ps.run() } catch { return nil }
        let data = output.fileHandleForReading.readDataToEndOfFile()
        ps.waitUntilExit()
        guard ps.terminationStatus == 0, let text = String(data: data, encoding: .utf8) else { return nil }
        return readings(apps, processTable: text)
    }

    static func readings(_ apps: [RunningApp], processTable: String) -> [AppMemory] {
        let byPID = Dictionary(apps.map { ($0.pid, $0) }, uniquingKeysWith: { first, _ in first })
        let byPath = apps.sorted { $0.id.count > $1.id.count }
        let names = Dictionary(apps.map { ($0.id, $0.name) }, uniquingKeysWith: { first, _ in first })
        var totals: [String: UInt64] = [:]
        for line in processTable.split(whereSeparator: \.isNewline) {
            let parts = line.split(maxSplits: 2, whereSeparator: \.isWhitespace)
            guard parts.count == 3, let pid = Int32(parts[0]), let kib = UInt64(parts[1]),
                  kib <= UInt64.max / 1024 else { continue }
            let path = String(parts[2]).trimmingCharacters(in: .whitespaces)
            guard let app = byPID[pid] ?? byPath.first(where: { path.hasPrefix($0.id + "/") }) else { continue }
            totals[app.id, default: 0] += kib * 1024
        }
        return totals.map { AppMemory(id: $0.key, name: names[$0.key] ?? $0.key, bytes: $0.value) }
            .sorted { $0.bytes == $1.bytes ? $0.id < $1.id : $0.bytes > $1.bytes }
    }
}

struct AppRoster {
    private(set) var slots = [AppMemory?](repeating: nil, count: 5)
    private(set) var hasSample = false
    private var live: [String: AppMemory] = [:]
    private var sightings: [String: Int] = [:]

    func app(id: String) -> AppMemory? { live[id] }

    mutating func refresh(_ ranked: [AppMemory]) {
        hasSample = true
        live = Dictionary(ranked.map { ($0.id, $0) }, uniquingKeysWith: { first, _ in first })
        let top = ranked.prefix(slots.count)
        let leading = Set(top.map(\.id))
        sightings = sightings.filter { leading.contains($0.key) }
        slots = slots.map { item in item.flatMap { live[$0.id] } }
        for app in top {
            sightings[app.id] = min(3, (sightings[app.id] ?? 0) + 1)
            guard !slots.contains(where: { $0?.id == app.id }) else { continue }
            if let empty = slots.firstIndex(where: { $0 == nil }) {
                slots[empty] = app
            } else if sightings[app.id] == 3,
                      let outgoing = slots.firstIndex(where: { item in item.map { !leading.contains($0.id) } ?? false }) {
                slots[outgoing] = app
            }
        }
    }
}
