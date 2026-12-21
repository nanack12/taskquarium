using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Taskquarium {
    internal static partial class AutoUpdate {
        private static string Q(string s){return "\""+s+"\"";}
        internal static void StartApply(ReadyUpdate update){
            VerifyFile(update.Candidate,update.Manifest);string current=Assembly.GetEntryAssembly().Location,stage=Path.Combine(Path.GetDirectoryName(current),StageName);
            string helper=Path.Combine(stage,"apply-"+Guid.NewGuid().ToString("N")+".exe"),manifest=Path.Combine(stage,"manifest-"+Guid.NewGuid().ToString("N")+".json");
            File.Copy(current,helper);File.WriteAllText(manifest,new JavaScriptSerializer().Serialize(update.Manifest));
            using(var self=Process.GetCurrentProcess())using(var p=Process.Start(new ProcessStartInfo(helper,"--apply-update "+self.Id+" "+Q(current)+" "+Q(update.Candidate)+" "+Q(manifest)){UseShellExecute=false,CreateNoWindow=true}))if(p==null)throw new IOException("Cannot start update helper.");
        }
        internal static void Apply(string[] args){
            string target=null,backup=null;bool replaced=false;
            try{
                if(args.Length!=5)throw new InvalidDataException("Invalid updater arguments.");int parent;if(!int.TryParse(args[1],out parent)||parent<=0)throw new InvalidDataException("Invalid app process.");
                target=Path.GetFullPath(args[2]);string candidate=Path.GetFullPath(args[3]),manifest=Path.GetFullPath(args[4]),stage=Path.Combine(Path.GetDirectoryName(target),StageName);
                if(!string.Equals(Path.GetFileName(target),"Taskquarium.exe",StringComparison.OrdinalIgnoreCase)||!string.Equals(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location),stage,StringComparison.OrdinalIgnoreCase)||!string.Equals(Path.GetDirectoryName(candidate),stage,StringComparison.OrdinalIgnoreCase)||!string.Equals(Path.GetDirectoryName(manifest),stage,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Invalid updater paths.");
                var m=Parse(File.ReadAllText(manifest));VerifyFile(candidate,m);if(VersionOf(m.version)<=VersionOf(CurrentVersion))throw new InvalidDataException("Refusing older or identical release.");
                try{using(var old=Process.GetProcessById(parent)){if(!old.WaitForExit(20000))throw new IOException("Close other Taskquarium windows first.");}}catch(ArgumentException){}
                VerifyFile(candidate,m);backup=Path.Combine(stage,"previous-"+CurrentVersion+"-"+Guid.NewGuid().ToString("N")+".exe");File.Replace(candidate,target,backup);replaced=true;
                using(var next=Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(target)})){if(next==null||next.WaitForExit(1800))throw new IOException("Updated application closed unexpectedly.");}
            }catch(Exception ex){if(replaced&&backup!=null&&File.Exists(backup))try{File.Replace(backup,target,null);Process.Start(new ProcessStartInfo(target){UseShellExecute=false});}catch{}MessageBox.Show("Update could not be installed.\r\n"+ex.Message,"Taskquarium",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
    }
}
