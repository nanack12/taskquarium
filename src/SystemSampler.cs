using System;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace Taskquarium {
    internal struct TankStats {
        public double Cpu, Ram, NetDown, NetUp, UsedGB, TotalGB;
        public int ProcessCount;
        public bool CpuReady, RamReady, NetReady;
    }
    internal sealed class SystemSampler {
        [StructLayout(LayoutKind.Sequential)] private struct FileTime { public uint Low, High; public ulong Value { get { return ((ulong)High << 32) | Low; } } }
        [StructLayout(LayoutKind.Sequential)] private struct MemoryStatus { public uint Length, Load; public ulong Total, Available, TotalPage, AvailablePage, TotalVirtual, AvailableVirtual, AvailableExtended; }
        [DllImport("kernel32.dll", SetLastError=true)] private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);
        [DllImport("kernel32.dll", SetLastError=true)] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
        private ulong previousIdle, previousTotal;
        private long prevDown, prevUp;
        private bool cpuBaseline, netBaseline;
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private double lastNetTime;
        public TankStats Read() {
            var result=new TankStats();
            FileTime idle,kernel,user;
            if(GetSystemTimes(out idle,out kernel,out user)) {
                ulong i=idle.Value, t=kernel.Value+user.Value;
                if(cpuBaseline && t>previousTotal && i>=previousIdle) { result.Cpu=100*(1-Math.Min(1.0,(double)(i-previousIdle)/(t-previousTotal))); result.CpuReady=true; }
                previousIdle=i; previousTotal=t; cpuBaseline=true;
            }
            var mem=new MemoryStatus(); mem.Length=(uint)Marshal.SizeOf(typeof(MemoryStatus));
            if(GlobalMemoryStatusEx(ref mem) && mem.Total>0) { result.TotalGB=mem.Total/1073741824.0; result.UsedGB=(mem.Total-mem.Available)/1073741824.0; result.Ram=100*result.UsedGB/result.TotalGB; result.RamReady=true; }
            try {
                long d=0,u=0;
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()) {
                    if(nic.OperationalStatus!=OperationalStatus.Up || nic.NetworkInterfaceType==NetworkInterfaceType.Loopback || nic.NetworkInterfaceType==NetworkInterfaceType.Tunnel) continue;
                    var bytes=nic.GetIPv4Statistics(); d+=bytes.BytesReceived; u+=bytes.BytesSent;
                }
                double now=clock.Elapsed.TotalSeconds;
                if(netBaseline && now>lastNetTime && d>=prevDown && u>=prevUp) { result.NetDown=(d-prevDown)/(now-lastNetTime); result.NetUp=(u-prevUp)/(now-lastNetTime); result.NetReady=true; }
                prevDown=d; prevUp=u; lastNetTime=now; netBaseline=true;
            } catch { netBaseline=false; }
            try { var processes=Process.GetProcesses(); result.ProcessCount=processes.Length; foreach(var p in processes) p.Dispose(); } catch { }
            return result;
        }
    }
}
