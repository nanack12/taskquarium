using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace Taskquarium {
    internal sealed class MemoryCandidate {
        public int Pid;
        public long Started, WorkingSet, PrivateBytes;
        public string Name;
    }
    internal static class MemoryCleaner {
        private const uint QueryLimited=0x1000, SetQuota=0x0100, TokenQuery=0x0008;
        [DllImport("kernel32.dll",SetLastError=true)] private static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool CloseHandle(IntPtr handle);
        [DllImport("advapi32.dll",SetLastError=true)] private static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
        [DllImport("psapi.dll",SetLastError=true)] private static extern bool EmptyWorkingSet(IntPtr process);
        private static readonly HashSet<string> Excluded=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"system","idle","registry","smss","csrss","wininit","services","lsass","winlogon","svchost","dwm","explorer","taskmgr","securityhealthservice","msmpeng","fontdrvhost","sihost","shellexperiencehost","startmenuexperiencehost","searchhost","applicationframehost","runtimebroker","taskquarium"};
        private static bool CurrentUser(IntPtr process){
            IntPtr token;if(!OpenProcessToken(process,TokenQuery,out token))return false;
            try{using(var owner=new WindowsIdentity(token))using(var current=WindowsIdentity.GetCurrent())return owner.User!=null&&owner.User.Equals(current.User);}catch{return false;}finally{CloseHandle(token);}
        }
        private static bool Eligible(Process p){
            try{using(var self=Process.GetCurrentProcess())return p.Id!=self.Id&&p.SessionId==self.SessionId&&p.MainWindowHandle!=IntPtr.Zero&&!Excluded.Contains(p.ProcessName);}catch{return false;}
        }
        public static List<MemoryCandidate> ListCandidates(){
            var items=new List<MemoryCandidate>();foreach(var p in Process.GetProcesses())using(p){
                if(!Eligible(p))continue;IntPtr handle=OpenProcess(QueryLimited,false,p.Id);if(handle==IntPtr.Zero)continue;
                try{if(!CurrentUser(handle))continue;items.Add(new MemoryCandidate{Pid=p.Id,Started=p.StartTime.ToUniversalTime().Ticks,WorkingSet=p.WorkingSet64,PrivateBytes=p.PrivateMemorySize64,Name=p.ProcessName});}catch{}finally{CloseHandle(handle);}
            }return items.OrderByDescending(x=>x.WorkingSet).ToList();
        }
        public static long Trim(MemoryCandidate c,out long before){
            before=0;using(var p=Process.GetProcessById(c.Pid)){
                // The original selection is checked again before calling the native API.
                if(!Eligible(p)||p.StartTime.ToUniversalTime().Ticks!=c.Started)throw new InvalidOperationException("This app is no longer eligible. Refresh and try again.");
                IntPtr handle=OpenProcess(QueryLimited|SetQuota,false,c.Pid);if(handle==IntPtr.Zero)throw new InvalidOperationException("Windows denied access. No elevation will be attempted.");
                try{if(!CurrentUser(handle))throw new InvalidOperationException("Only the current user's apps can be cleaned.");p.Refresh();if(p.StartTime.ToUniversalTime().Ticks!=c.Started)throw new InvalidOperationException("Process changed.");before=p.WorkingSet64;if(!EmptyWorkingSet(handle))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());p.Refresh();return p.WorkingSet64;}finally{CloseHandle(handle);}
            }
        }
        public static void SelfTest(string path){
            using(var p=Process.GetCurrentProcess()){
                if(Eligible(p))throw new Exception("Own-process exclusion failed.");IntPtr h=OpenProcess(QueryLimited|SetQuota,false,p.Id);if(h==IntPtr.Zero)throw new Exception("Cannot open isolated test process.");
                try{if(!CurrentUser(h)||!EmptyWorkingSet(h))throw new Exception("Native cleanup API failed on isolated test process.");}finally{CloseHandle(h);}
            }File.WriteAllText(path,"PASS: own-process exclusion, owner SID check, native EmptyWorkingSet call on isolated test process");
        }
    }

    internal sealed class CleanupDialog : Form {
        private readonly ListView list=new ListView();
        private readonly Label status=new Label();
        private readonly Button clean=new Button(),refresh=new Button();
        public CleanupDialog(){
            Text="Clean aquarium";FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;ClientSize=new Size(560,394);BackColor=Color.FromArgb(15,35,47);ForeColor=Color.FromArgb(222,238,235);Font=new Font("Segoe UI",10);
            Controls.Add(new Label{Text="Clean aquarium",Font=new Font("Segoe UI",16,FontStyle.Bold),ForeColor=ForeColor,Location=new Point(18,13),AutoSize=true});
            Controls.Add(new Label{Text="Choose a visible app to trim its physical working set.",Location=new Point(20,49),Size=new Size(520,23),ForeColor=Color.FromArgb(164,197,203)});
            list.SetBounds(20,81,520,202);list.View=View.Details;list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;list.BackColor=Color.FromArgb(23,48,61);list.ForeColor=ForeColor;list.BorderStyle=BorderStyle.FixedSingle;
            list.Columns.Add("App",190);list.Columns.Add("PID",72);list.Columns.Add("Working set",120,HorizontalAlignment.Right);list.Columns.Add("Private bytes",118,HorizontalAlignment.Right);Controls.Add(list);
            status.SetBounds(20,292,520,42);status.ForeColor=Color.FromArgb(168,206,203);status.Text="Windows may reload pages after a trim. No apps are terminated.";Controls.Add(status);
            refresh.Text="Refresh";refresh.SetBounds(20,344,106,32);refresh.FlatStyle=FlatStyle.Flat;refresh.BackColor=Color.FromArgb(34,64,76);refresh.ForeColor=ForeColor;Controls.Add(refresh);
            clean.Text="Clean selected";clean.SetBounds(386,344,154,32);clean.FlatStyle=FlatStyle.Flat;clean.BackColor=Color.FromArgb(73,138,135);clean.ForeColor=Color.White;clean.Enabled=false;Controls.Add(clean);
            list.SelectedIndexChanged+=(s,e)=>clean.Enabled=list.SelectedItems.Count==1;refresh.Click+=(s,e)=>LoadRows();clean.Click+=(s,e)=>CleanSelected();Shown+=(s,e)=>LoadRows();
        }
        private static string MB(long bytes){return (bytes/1048576.0).ToString("0.0")+" MB";}
        private void LoadRows(){list.BeginUpdate();list.Items.Clear();try{foreach(var c in MemoryCleaner.ListCandidates()){var row=new ListViewItem(new[]{c.Name,c.Pid.ToString(),MB(c.WorkingSet),MB(c.PrivateBytes)});row.Tag=c;list.Items.Add(row);}if(list.Items.Count==0)status.Text="No eligible visible apps found.";}finally{list.EndUpdate();clean.Enabled=false;}}
        private void CleanSelected(){if(list.SelectedItems.Count!=1)return;var c=(MemoryCandidate)list.SelectedItems[0].Tag;if(MessageBox.Show(this,"Trim the working set of "+c.Name+" (PID "+c.Pid+")?\r\nThe app stays open, but may temporarily slow down.","Confirm cleanup",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            try{long before;long after=MemoryCleaner.Trim(c,out before);LoadRows();status.Text="Working set: "+MB(before)+" → "+MB(after)+". "+(after<before?"Reduced by "+MB(before-after)+" at this sample.":"No immediate reduction.");}
            catch(Exception ex){LoadRows();status.Text="Not cleaned: "+ex.Message;}
        }
    }
}
