using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;

namespace SquadOrder {
    sealed class EnvironmentInfo {
        public readonly string Config, Home, Archive;
        public readonly string[] Roots;
        public readonly Func<bool> Busy;
        public EnvironmentInfo(string file, IEnumerable<string> roots, Func<bool> busy) {
            Config=Path.GetFullPath(file);
            Home=Path.GetDirectoryName(Path.GetDirectoryName(Config));
            Archive=Path.Combine(Home,"SquadArmoury-Backups","ModOrder");
            Roots=roots.Where(r=>!string.IsNullOrWhiteSpace(r)).Select(r=>Path.GetFullPath(r)).Distinct(Detection.Paths).ToArray();
            Busy=busy;
        }
    }

    static class Detection {
        public static readonly bool Windows=Path.DirectorySeparatorChar=='\\';
        public static readonly StringComparer Paths=Windows?StringComparer.OrdinalIgnoreCase:StringComparer.Ordinal;
        [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern uint GetLongPathName(string path, System.Text.StringBuilder buffer, uint size);
        public static string Slash(string path){
            if(Windows && path.IndexOf('~')>=0 && path.Length>=3 && path[1]==':'){
                var name=new System.Text.StringBuilder(512);
                uint n=GetLongPathName(path.Replace('/','\\'),name,(uint)name.Capacity);
                if(n>0&&n<name.Capacity)path=name.ToString();
            }
            return path.Replace('\\','/').TrimEnd('/');
        }
        public static bool Running() {
            foreach(var proc in Process.GetProcesses()) {
                using(proc){
                    try{
                        string n=proc.ProcessName;
                        if(n.Equals("Gladius",StringComparison.OrdinalIgnoreCase)||
                           n.Equals("Gladius.exe",StringComparison.OrdinalIgnoreCase)||
                           n.Equals("Gladius.bin",StringComparison.OrdinalIgnoreCase)||
                           n.Equals("Gladius.x86_64",StringComparison.OrdinalIgnoreCase))return true;
                    } catch(InvalidOperationException){} catch(System.ComponentModel.Win32Exception){}
                }
            }
            return false;
        }
        public static string ConfigPath(){
            string user=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string config=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var locations=new[]{
                Windows?Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments):Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"),
                Windows?Path.Combine(user,"Documents"):Path.Combine(user,".config"),
                Windows?null:config,Windows?null:Path.Combine(user,"Library","Application Support"),
                Windows?null:Path.Combine(user,".var","app","com.valvesoftware.Steam","config"),
                Windows?null:Path.Combine(user,"Documents")
            }.Where(x=>!String.IsNullOrEmpty(x)).Select(p=>Path.Combine(p,"Proxy Studios","Gladius","Configuration","Gladius.xml")).Distinct(Paths).ToArray();
            return locations.FirstOrDefault(File.Exists)??locations.First();
        }
        public static string Workshop(string library)=>Path.Combine(library,"steamapps","workshop","content","489630");
        public static IEnumerable<string> Libraries(string vdf){
            if(!File.Exists(vdf))yield break;
            string data=File.ReadAllText(vdf);
            foreach(Match m in Regex.Matches(data,"\"path\"\\s*\"((?:\\\\.|[^\"\\\\])+)\"",RegexOptions.IgnoreCase)){
                string path=m.Groups[1].Value.Replace(@"\\",@"\");
                if(Path.IsPathRooted(path))yield return Workshop(path);
            }
        }
        static IEnumerable<string> Defaults() {
            string user=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if(Windows) {
#if NET8_0_OR_GREATER
                if(OperatingSystem.IsWindows())
#endif
                {
                    string steam=null;
                    try{steam=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;}catch(System.Security.SecurityException){}
                    if(!string.IsNullOrEmpty(steam)) yield return steam;
                }
                yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
            } else {
                yield return Path.Combine(user,".steam","steam");
                yield return Path.Combine(user,".local","share","Steam");
                yield return Path.Combine(user,".var","app","com.valvesoftware.Steam",".local","share","Steam");
                yield return Path.Combine(user,"Library","Application Support","Steam");
            }
        }
        public static EnvironmentInfo Find(string config=null,string custom=null){
            var roots=new HashSet<string>(Paths);
            if(!string.IsNullOrWhiteSpace(custom)){
                string path=Path.GetFullPath(custom).TrimEnd(Path.DirectorySeparatorChar);
                if(Path.GetFileName(path)!="489630")path=Workshop(path);
                if(!Directory.Exists(path))throw new InvalidOperationException("Choisis la bibliothèque Steam ou son dossier workshop/content/489630.");
                roots.Add(path);
            } else {
                foreach(string folder in Defaults().Distinct(Paths)){
                    roots.Add(Workshop(folder));
                    foreach(string path in Libraries(Path.Combine(folder,"steamapps","libraryfolders.vdf")))roots.Add(path);
                }
            }
            return new EnvironmentInfo(config??ConfigPath(),roots.Where(Directory.Exists),Running);
        }
    }
}
