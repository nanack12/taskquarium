using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Taskquarium {
    internal sealed class AppMemory {
        public readonly string Path, Name;
        public readonly long Bytes;
        public AppMemory(string path,string name,long bytes){Path=path;Name=name;Bytes=bytes;}
        public string Value {
            get { return Bytes>=1073741824 ? (Bytes/1073741824.0).ToString("0.0")+" GB" : (Bytes/1048576.0).ToString("0")+" MB"; }
        }
    }

    internal static class AppMemorySampler {
        private const uint QueryLimitedInformation=0x1000;
        private delegate bool WindowCallback(IntPtr window,IntPtr context);
        [DllImport("user32.dll")] private static extern bool EnumWindows(WindowCallback callback,IntPtr context);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr window);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr process,int flags,StringBuilder path,ref int size);

        public static AppMemory[] Sample() {
            var windows=new HashSet<int>();
            EnumWindows((window,context)=>{
                int pid;
                if(IsWindowVisible(window)&&GetWindowTextLength(window)>0&&GetWindowThreadProcessId(window,out pid)!=0)windows.Add(pid);
                return true;
            },IntPtr.Zero);
            int session;
            using(var self=Process.GetCurrentProcess())session=self.SessionId;
            var ownApps=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var totals=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
            Process[] processes=Process.GetProcesses();
            try {
                foreach(Process process in processes) {
                    if(!windows.Contains(process.Id))continue;
                    string name,path;
                    if(!TryReadIdentity(process,session,null,out name,out path))continue;
                    ownApps.Add(path);
                    names.Add(name);
                    AddMemory(totals,path,process);
                }
                foreach(Process process in processes) {
                    if(windows.Contains(process.Id))continue;
                    string name,path;
                    if(!TryReadIdentity(process,session,names,out name,out path)||!ownApps.Contains(path))continue;
                    AddMemory(totals,path,process);
                }
            } finally {
                foreach(Process process in processes)process.Dispose();
            }
            return totals.Select(e=>new AppMemory(e.Key,GetDisplayName(e.Key),e.Value))
                .OrderByDescending(app=>app.Bytes).ThenBy(app=>app.Path,StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static bool TryReadIdentity(Process process,int session,HashSet<string> allowedNames,out string name,out string path){
            name=null;path=null;
            try {
                if(process.SessionId!=session)return false;
                name=process.ProcessName;
                if(!MemoryCleaner.IsAppName(name)||(allowedNames!=null&&!allowedNames.Contains(name)))return false;
                IntPtr handle=MemoryCleaner.OpenProcess(QueryLimitedInformation,false,process.Id);
                if(handle==IntPtr.Zero)return false;
                try {
                    var buffer=new StringBuilder(1024);
                    int length=buffer.Capacity;
                    if(!QueryFullProcessImageName(handle,0,buffer,ref length)||!MemoryCleaner.CurrentUser(handle))return false;
                    path=buffer.ToString();
                    return true;
                } finally { MemoryCleaner.CloseHandle(handle); }
            } catch(InvalidOperationException) { return false; }
              catch(System.ComponentModel.Win32Exception) { return false; }
        }

        private static void AddMemory(Dictionary<string,long> totals,string path,Process process){
            try {
                long previous;
                totals.TryGetValue(path,out previous);
                totals[path]=previous+process.WorkingSet64;
            } catch(InvalidOperationException) {}
              catch(System.ComponentModel.Win32Exception) {}
        }

        private static string GetDisplayName(string path){
            try {
                var version=FileVersionInfo.GetVersionInfo(path);
                if(!string.IsNullOrWhiteSpace(version.FileDescription))return version.FileDescription.Trim();
            } catch(IOException) {}
              catch(System.ComponentModel.Win32Exception) {}
              catch(UnauthorizedAccessException) {}
            return System.IO.Path.GetFileNameWithoutExtension(path);
        }
    }

    internal sealed class ProcessFish {
        public const int Capacity=5;
        private readonly AppMemory[] fish=new AppMemory[Capacity];
        private readonly Dictionary<string,int> sightings=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        public AppMemory[] Slots {get{return fish;}}

        public void Refresh(AppMemory[] ranked){
            var live=ranked.ToDictionary(app=>app.Path,StringComparer.OrdinalIgnoreCase);
            var leading=ranked.Take(Capacity).ToArray();
            var top=new HashSet<string>(leading.Select(app=>app.Path),StringComparer.OrdinalIgnoreCase);
            foreach(string path in sightings.Keys.ToArray())if(!top.Contains(path))sightings.Remove(path);
            foreach(AppMemory app in leading){
                int count;
                sightings.TryGetValue(app.Path,out count);
                sightings[app.Path]=Math.Min(3,count+1);
            }
            for(int i=0;i<fish.Length;i++){
                if(fish[i]==null)continue;
                AppMemory current;
                live.TryGetValue(fish[i].Path,out current);
                fish[i]=current;
            }
            foreach(AppMemory app in leading){
                if(fish.Any(slot=>slot!=null&&StringComparer.OrdinalIgnoreCase.Equals(slot.Path,app.Path)))continue;
                int index=Array.FindIndex(fish,slot=>slot==null);
                if(index<0&&sightings[app.Path]>=3)
                    index=Array.FindIndex(fish,slot=>!top.Contains(slot.Path));
                if(index>=0)fish[index]=app;
            }
        }
    }
}
