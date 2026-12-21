import Darwin
import Foundation

struct SystemSample {
    var cpu: Double = 0   // 0...100
    var ram: Double = 0   // 0...100
    var netDown: Double = 0  // bytes per second
    var netUp: Double = 0
}

/// Reads CPU load (host_processor_info tick deltas) and RAM use (host_statistics64).
final class SystemSampler {
    private var previousTicks: (user: UInt64, system: UInt64, idle: UInt64, nice: UInt64)?

    private var previousNet: [String: (down: UInt32, up: UInt32)] = [:]
    private var previousNetTime: TimeInterval?

    func sample() -> SystemSample {
        let net = readNet()
        return SystemSample(cpu: readCPU(), ram: readRAM(), netDown: net.down, netUp: net.up)
    }

    /// Sums per-interface byte counters (32-bit, wrap-safe) for active physical interfaces.
    private func readNet() -> (down: Double, up: Double) {
        var head: UnsafeMutablePointer<ifaddrs>?
        guard getifaddrs(&head) == 0, let first = head else { return (0, 0) }
        defer { freeifaddrs(head) }
        let now = ProcessInfo.processInfo.systemUptime
        var current: [String: (down: UInt32, up: UInt32)] = [:]
        var cursor: UnsafeMutablePointer<ifaddrs>? = first
        while let entry = cursor {
            let ifa = entry.pointee
            cursor = ifa.ifa_next
            let flags = Int32(bitPattern: ifa.ifa_flags)
            guard let addr = ifa.ifa_addr, addr.pointee.sa_family == sa_family_t(AF_LINK),
                  flags & IFF_UP != 0, flags & IFF_LOOPBACK == 0, let data = ifa.ifa_data else { continue }
            let name = String(cString: ifa.ifa_name)
            guard name.hasPrefix("en") || name.hasPrefix("pdp_ip") else { continue }
            let counters = data.assumingMemoryBound(to: if_data.self).pointee
            current[name] = (counters.ifi_ibytes, counters.ifi_obytes)
        }
        defer { previousNet = current; previousNetTime = now }
        guard let last = previousNetTime, now > last else { return (0, 0) }
        var down: UInt64 = 0, up: UInt64 = 0
        for (name, c) in current {
            guard let p = previousNet[name] else { continue }
            down += UInt64(c.down &- p.down)
            up += UInt64(c.up &- p.up)
        }
        let dt = now - last
        return (Double(down) / dt, Double(up) / dt)
    }

    private func readCPU() -> Double {
        var cpuCount: natural_t = 0
        var info: processor_info_array_t?
        var infoCount: mach_msg_type_number_t = 0
        let result = host_processor_info(mach_host_self(), PROCESSOR_CPU_LOAD_INFO, &cpuCount, &info, &infoCount)
        guard result == KERN_SUCCESS, let info = info else { return 0 }
        defer {
            vm_deallocate(mach_task_self_, vm_address_t(UInt(bitPattern: info)),
                          vm_size_t(infoCount) * vm_size_t(MemoryLayout<integer_t>.stride))
        }
        var user: UInt64 = 0, system: UInt64 = 0, idle: UInt64 = 0, nice: UInt64 = 0
        for cpu in 0..<Int(cpuCount) {
            let base = cpu * Int(CPU_STATE_MAX)
            user += UInt64(info[base + Int(CPU_STATE_USER)])
            system += UInt64(info[base + Int(CPU_STATE_SYSTEM)])
            idle += UInt64(info[base + Int(CPU_STATE_IDLE)])
            nice += UInt64(info[base + Int(CPU_STATE_NICE)])
        }
        defer { previousTicks = (user, system, idle, nice) }
        guard let prev = previousTicks else { return 0 }
        let busy = Double((user - prev.user) + (system - prev.system) + (nice - prev.nice))
        let total = busy + Double(idle - prev.idle)
        return total > 0 ? min(100, max(0, busy / total * 100)) : 0
    }

    private func readRAM() -> Double {
        var stats = vm_statistics64()
        var count = mach_msg_type_number_t(MemoryLayout<vm_statistics64>.stride / MemoryLayout<integer_t>.stride)
        let result = withUnsafeMutablePointer(to: &stats) {
            $0.withMemoryRebound(to: integer_t.self, capacity: Int(count)) {
                host_statistics64(mach_host_self(), HOST_VM_INFO64, $0, &count)
            }
        }
        guard result == KERN_SUCCESS else { return 0 }
        let total = Double(ProcessInfo.processInfo.physicalMemory)
        let pageSize = Double(vm_kernel_page_size)
        // Active + wired + compressed approximates "used" like Activity Monitor.
        let used = Double(stats.active_count + stats.wire_count + stats.compressor_page_count) * pageSize
        return min(100, max(0, used / total * 100))
    }
}
