using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Taskquarium {
    internal sealed class UpdateManifest {
        public string version {get;set;}
        public string sha256 {get;set;}
        public long size {get;set;}
    }
    internal sealed class ReadyUpdate {
        public UpdateManifest Manifest;
        public string Candidate;
    }
    internal static partial class AutoUpdate {
        private const string Repo="https://github.com/nanack12/taskquarium/releases/";
        private const int MaxBinary=16*1024*1024, MaxManifest=8192;
        private const string StageName=".taskquarium-update";
        public static string CurrentVersion {get{return Assembly.GetEntryAssembly().GetName().Version.ToString(3);}}
        private static Version VersionOf(string s){Version v;if(string.IsNullOrEmpty(s)||!Version.TryParse(s,out v)||v.Build<0||v.Revision>=0||v.ToString(3)!=s)throw new InvalidDataException("Invalid release version.");return v;}
        internal static UpdateManifest Parse(string json){
            var m=new JavaScriptSerializer().Deserialize<UpdateManifest>(json);
            if(m==null||!Regex.IsMatch(m.sha256??"",@"\A[0-9a-fA-F]{64}\z")||m.size<=0||m.size>MaxBinary)throw new InvalidDataException("Invalid release manifest.");VersionOf(m.version);return m;
        }
        private static bool Allowed(Uri uri){return uri.Scheme==Uri.UriSchemeHttps&&uri.IsDefaultPort&&(uri.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)||uri.Host.EndsWith(".githubusercontent.com",StringComparison.OrdinalIgnoreCase));}
        private static byte[] Fetch(string address,int limit){
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;var uri=new Uri(address);
            for(int i=0;i<7;i++){
                if(!Allowed(uri))throw new InvalidDataException("Untrusted update redirect.");
                var req=(HttpWebRequest)WebRequest.Create(uri);req.UserAgent="Taskquarium/"+CurrentVersion;req.Timeout=15000;req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
                using(var res=(HttpWebResponse)req.GetResponse()){
                    int status=(int)res.StatusCode;
                    if(status>=300&&status<400){var location=res.Headers["Location"];if(string.IsNullOrEmpty(location))throw new InvalidDataException("Missing redirect.");uri=new Uri(uri,location);continue;}
                    if(status!=200||res.ContentLength>limit)throw new InvalidDataException("Unexpected update response.");
                    using(var stream=res.GetResponseStream())using(var data=new MemoryStream()){
                        if(stream==null)throw new IOException("Missing response body.");byte[] buf=new byte[8192];int n;
                        while((n=stream.Read(buf,0,buf.Length))!=0){if(data.Length+n>limit)throw new InvalidDataException("Update asset too large.");data.Write(buf,0,n);}return data.ToArray();
                    }
                }
            }throw new IOException("Too many redirects.");
        }
        private static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}
        private static void Verify(byte[] bytes,UpdateManifest m){if(bytes.LongLength!=m.size||!string.Equals(Hash(bytes),m.sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("SHA-256 checksum mismatch.");}
        private static void VerifyFile(string path,UpdateManifest m){if(!File.Exists(path)||new FileInfo(path).Length!=m.size)throw new InvalidDataException("Update file size mismatch.");Verify(File.ReadAllBytes(path),m);var ver=AssemblyName.GetAssemblyName(path).Version;if(ver.ToString(3)!=m.version||ver.Revision!=0)throw new InvalidDataException("Update executable version mismatch.");}
        internal static ReadyUpdate CheckAndDownload(){
            var m=Parse(Encoding.UTF8.GetString(Fetch(Repo+"latest/download/taskquarium-update.json",MaxManifest)));
            if(VersionOf(m.version)<=VersionOf(CurrentVersion))return null;
            string stage=Path.Combine(Path.GetDirectoryName(Assembly.GetEntryAssembly().Location),StageName);Directory.CreateDirectory(stage);
            string path=Path.Combine(stage,"Taskquarium-"+m.version+"-"+Guid.NewGuid().ToString("N")+".exe");
            byte[] bytes=Fetch(Repo+"download/v"+m.version+"/Taskquarium.exe",MaxBinary);Verify(bytes,m);File.WriteAllBytes(path,bytes);VerifyFile(path,m);return new ReadyUpdate{Manifest=m,Candidate=path};
        }
        internal static void SelfTest(string output){
            byte[] data=Encoding.UTF8.GetBytes("test");var m=Parse("{\"version\":\"99.0.0\",\"sha256\":\""+Hash(data)+"\",\"size\":"+data.Length+"}");Verify(data,m);bool bad=false;try{Verify(new byte[]{1,2,3,4},m);}catch(InvalidDataException){bad=true;}
            if(!bad||Allowed(new Uri("https://github.com.example.com"))||Allowed(new Uri("http://github.com"))||!Allowed(new Uri("https://release-assets.githubusercontent.com"))||VersionOf("0.4.0")<=VersionOf("0.3.0"))throw new Exception("Updater test failed.");File.WriteAllText(output,"PASS: version comparison, HTTPS host validation, checksum verification, corrupted asset rejection");
        }
    }
}
