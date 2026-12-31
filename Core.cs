using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Xml;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace SquadOrder {
    sealed class Mod {
        public string Id,Code,Title,Local,Manifest;
        public long Updated;
        public Dictionary<string,string> Digests=new Dictionary<string,string>();
        public Dictionary<string,string> Checks=new Dictionary<string,string>();
        public List<string> Required=new List<string>();
    }
    static class Catalogue {
        public const string Official="3864714839",Extended="3864715067";
        public static string Url(bool full)=>"https://steamcommunity.com/sharedfiles/filedetails/?id="+(full?Extended:Official);
        public static readonly List<Mod> All=Read();
        static List<Mod> Read(){
            var list=new List<Mod>();
            using(var zip=new GZipStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("SA.catalogue"),CompressionMode.Decompress))
            using(var src=new StreamReader(zip,Encoding.UTF8)){
                string line;
                while((line=src.ReadLine())!=null){
                    if(line.StartsWith("#"))continue;
                    if(line.StartsWith(" ")){
                        var file=line.Substring(1).Split('\t');
                        list.Last().Required.Add(file[0]);
                        list.Last().Digests.Add(file[0],file[1]);
                        if(file.Length==2)list.Last().Checks.Add(file[0],file[1]);
                    }
                    else{
                        var s=line.Split('\t');
                        list.Add(new Mod{Id=s[0],Code=s[1],Title=s[2],Local=s[3]=="-"?null:s[3],Updated=long.Parse(s[4]),Manifest=s[5]});
                    }
                }
            }
            if(list.Count!=29||list.Select(x=>x.Id).Distinct().Count()!=29||list.Sum(x=>x.Required.Count)!=10250||list.Sum(x=>x.Checks.Count)!=728||list.Sum(x=>x.Digests.Count)!=10250)
                throw new InvalidDataException("Catalogue incomplet.");
            return list;
        }
        public static IEnumerable<Mod> For(bool full)=>full?All.AsEnumerable():All.Where(m=>m.Code!="17-Amis" && (m.Local!=null || m.Id=="2988658895" || m.Id=="2988659037" || m.Id=="2983861458"));
    }

    // Edit just the value spans identified by the XML reader. Preserve BOM, layout, comments and other keys.
    sealed class Config {
        readonly string text;
        readonly Dictionary<string,Tuple<int,int,string>> spans=new Dictionary<string,Tuple<int,int,string>>();
        readonly Dictionary<string,string[]> values=new Dictionary<string,string[]>();
        int end;
        static readonly UTF8Encoding Utf=new UTF8Encoding(false,true);
        public readonly byte[] Bytes;
        public string[] Installed=>values["Mods/Installed"];
        public string[] Disabled=>values.TryGetValue("Mods/Disabled",out var a)?a:Array.Empty<string>();
        static void Validate(bool ok){if(!ok)throw new InvalidOperationException("Configuration Gladius ambiguë ou invalide. Aucune écriture.");}
        public Config(byte[] bytes){
            Bytes=bytes;
            text=Utf.GetString(bytes);
            int start=text.StartsWith("\uFEFF",StringComparison.Ordinal)?1:0;
            var lines=new List<int>{start};
            bool language=false, session=false;
            for(int i=start;i<text.Length;i++){
                if(text[i]=='\n'||(text[i]=='\r'&&(i+1==text.Length||text[i+1]!='\n')))lines.Add(i+1);
            }
            try{
                var opts=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=16*1024*1024};
                using(var reader=XmlReader.Create(new StringReader(text.Substring(start)),opts)){
                    var line=(IXmlLineInfo)reader;
                    while(reader.Read()){
                        if(reader.NodeType==XmlNodeType.EndElement && reader.Depth==0)
                            end=text.LastIndexOf("</",lines[line.LineNumber-1]+line.LinePosition-1,StringComparison.Ordinal);
                        if(reader.NodeType!=XmlNodeType.Element)continue;
                        if(reader.Depth==0)Validate(reader.Name=="configuration");
                        if(reader.Depth!=1||reader.Name!="entry")continue;
                        string name=reader.GetAttribute("name");
                        if(name=="General/Language")language=true;
                        if(name=="General/TerminatedAbnormally")session=true;
                        if(name!="Mods/Installed"&&name!="Mods/Disabled")continue;
                        Validate(!values.ContainsKey(name)&&reader.MoveToAttribute("value"));
                        int pos=lines[line.LineNumber-1]+line.LinePosition-1;
                        var match=Regex.Match(text.Substring(pos),@"^value\s*=\s*(['""])");
                        Validate(match.Success);
                        int left=pos+match.Length;
                        int right=text.IndexOf(match.Groups[1].Value[0],left);
                        Validate(right>=left);
                        spans.Add(name,Tuple.Create(left,right-left,match.Groups[1].Value));
                        values.Add(name,reader.Value.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries));
                        reader.MoveToElement();
                    }
                }
            }catch(XmlException){throw new InvalidOperationException("Gladius.xml est illisible. Aucun changement effectué.");}
            Validate(end>0&&(values.ContainsKey("Mods/Installed")||(language&&session)));
            if(!values.ContainsKey("Mods/Installed"))values["Mods/Installed"]=Array.Empty<string>();
        }
        public byte[] Render(string[] installed,string[] disabled){
            var edits=new List<Tuple<int,int,string>>();
            foreach(string k in new[]{"Mods/Installed","Mods/Disabled"}){
                string[] paths=k=="Mods/Installed"?installed:disabled;
                if((k=="Mods/Installed"?Installed:Disabled).SequenceEqual(paths))continue;
                Validate(paths.All(p=>p.IndexOfAny(new[]{',','\r','\n','\t'})<0));
                string escaped=System.Security.SecurityElement.Escape(string.Join(",",paths));
                if(spans.TryGetValue(k,out var span))edits.Add(Tuple.Create(span.Item1,span.Item2,escaped));
                else edits.Add(Tuple.Create(end,0,"\t<entry name=\""+k+"\" value=\""+escaped+"\" />"+(text.Contains("\r\n")?"\r\n":"\n")));
            }
            var result=new StringBuilder(text);
            foreach(var e in edits.OrderByDescending(x=>x.Item1))result.Remove(e.Item1,e.Item2).Insert(e.Item1,e.Item3);
            byte[] data=Utf.GetBytes(result.ToString());
            var reread=new Config(data);
            Validate(reread.Installed.SequenceEqual(installed)&&reread.Disabled.SequenceEqual(disabled));
            return data;
        }
    }

    sealed class Row {
        public Mod Mod;
        public string Path,Issue; public long InstalledTime;
        public string Version="—",Info="",InstalledId="";
        public int Current;
        public bool Present=>Issue==null;
        public string State(int target)=>Issue??(Current==0?"À activer":Current==target?"En place":"À déplacer");
    }
    sealed class Plan {
        public EnvironmentInfo Env;
        public bool Full;
        public string RestoreSource;
        public Config Original;
        public byte[] Proposed;
        public List<Row> Rows=new List<Row>();
        public List<string> Disable=new List<string>(), Extras=new List<string>();
        public string[] Active,Disabled;
        public string Signature=>Ready&&Rows.Count>0?SteamVersions.Hash(Encoding.UTF8.GetBytes(string.Join("\n",Rows.Select(r=>r.Mod.Id+"="+r.InstalledId)))).Substring(0,12).ToUpperInvariant():"—";
        public bool Ready=>Rows.All(r=>r.Present);
        public bool Changed=>!Original.Bytes.SequenceEqual(Proposed);
    }

    static class Profiles {
        static readonly StringComparer Paths=Detection.Paths;
        static readonly Regex WorkshopPath=new Regex(@"/workshop/content/489630/([0-9]+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        static void Guard(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
        static bool Link(string path)=>(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;
        static Config Load(EnvironmentInfo env){
            Guard(File.Exists(env.Config),"Gladius.xml introuvable. Choisis le fichier Configuration/Gladius.xml créé par Gladius.");
            Guard(Paths.Equals(Path.GetFileName(env.Config),"Gladius.xml")&&!Link(env.Config),"Sélectionne le fichier Gladius.xml d’origine.");
            return new Config(File.ReadAllBytes(env.Config));
        }
        static string WorkshopId(string path)=>WorkshopPath.Match(Detection.Slash(path)).Groups[1].Value;
        static string Inspect(Mod mod,string folder){
            if(folder==null||!Directory.Exists(Path.Combine(folder,"Data")))return "Absent";
            var root=Path.Combine(folder,"Data");
            if(mod.Required.Count==0){
                if(!Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories).Any(f=>new FileInfo(f).Length>0))return "Dossier vide";
            } else {
                var existing=new HashSet<string>(new DirectoryInfo(root).EnumerateFiles("*",SearchOption.AllDirectories)
                    .Where(f=>f.Length>0).Select(f=>Detection.Slash(f.FullName)),Paths);
                foreach(string file in mod.Required)
                    if(!existing.Contains(Detection.Slash(Path.Combine(root,file))))return "Incomplet";
            }
            return null;
        }
        static Plan NewPlan(EnvironmentInfo env){
            var cfg=Load(env);
            var disabled=new HashSet<string>(cfg.Disabled.Select(Detection.Slash),Paths);
            var active=cfg.Installed.Where(p=>!disabled.Contains(Detection.Slash(p))).ToArray();
            return new Plan{Env=env,Original=cfg,Active=active,Disabled=cfg.Disabled};
        }
        public static bool Suggest(EnvironmentInfo env){
            var plan=NewPlan(env);
            return plan.Active.Any(p=>WorkshopId(p)==Catalogue.All[0].Id);
        }

        public static Plan Check(EnvironmentInfo env,bool full){
            var plan=NewPlan(env);
            plan.Full=full;
            var cfg=plan.Original;
            var roots=new HashSet<string>(env.Roots.Select(Detection.Slash),Paths);
            foreach(string path in cfg.Installed.Concat(cfg.Disabled).Select(Detection.Slash))
                if(WorkshopId(path)!=""&&Path.IsPathRooted(path)&&!path.StartsWith("//",StringComparison.Ordinal)
                    &&Directory.Exists(Path.GetDirectoryName(path)))
                    roots.Add(Detection.Slash(Path.GetDirectoryName(path)));
            var target=new List<string>();
            var chosen=new HashSet<string>(Paths);
            var managedIds=new HashSet<string>(Catalogue.All.Select(m=>m.Id));
            var selectedIds=new HashSet<string>(Catalogue.For(full).Select(m=>m.Id));
            var localNames=new HashSet<string>(Catalogue.All.Where(m=>m.Local!=null).Select(m=>Detection.Slash(Path.Combine(env.Home,"Mods",m.Local))),Paths);
            var installed=cfg.Installed.ToList();
            var known=new HashSet<string>(installed.Select(Detection.Slash),Paths);
            var oldOff=new HashSet<string>(cfg.Disabled.Select(Detection.Slash),Paths);
            var turnOff=new List<string>();
            var versions=new SteamVersions();
            foreach(var mod in Catalogue.All){
                var candidates=roots.Select(r=>Detection.Slash(Path.Combine(r,mod.Id)))
                    .Where(p=>Directory.Exists(Path.Combine(p,"Data"))).Distinct(Paths).ToList();
                foreach(string path in candidates)if(known.Add(path))installed.Add(path);
                if(!selectedIds.Contains(mod.Id))continue;
                string selected=candidates.FirstOrDefault();
                int index=plan.Active.ToList().FindIndex(p=>Paths.Equals(Detection.Slash(p),selected));
                var issue=candidates.Count>1?"Deux dossiers Steam":Inspect(mod,selected);
                var row=new Row{Mod=mod,Path=selected,Current=index+1,Issue=issue};
                versions.Check(row);plan.Rows.Add(row);
                if(selected!=null){target.Add(selected);chosen.Add(selected);}
            }
            var localRoot=Path.Combine(env.Home,"Mods");
            if(Directory.Exists(localRoot)){
                foreach(string dir in Directory.GetDirectories(localRoot).OrderBy(f=>f,StringComparer.Ordinal)){
                    var path=Detection.Slash(dir);
                    if(!Directory.Exists(Path.Combine(dir,"Data"))||!known.Add(path))continue;
                    if(localNames.Contains(path))installed.Add(path);
                    else if(!oldOff.Contains(path))plan.Extras.Add(path);
                }
            }
            var keptManaged=new HashSet<string>(Paths);
            foreach(var raw in installed){
                string path=Detection.Slash(raw);
                if(chosen.Contains(path))continue;
                bool isOurs=localNames.Contains(path)||managedIds.Contains(WorkshopId(path));
                if(!isOurs){
                    target.Add(raw);
                    if(!oldOff.Contains(path))plan.Extras.Add(raw);
                    continue;
                }
                if(!keptManaged.Add(path))continue;
                if(Directory.Exists(Path.Combine(path,"Data"))){
                    target.Add(path);
                    turnOff.Add(path);
                    if(!oldOff.Contains(path))plan.Disable.Add(path);
                }
            }
            var managed=new HashSet<string>(turnOff,Paths);
            var off=cfg.Disabled.Where(p=>!chosen.Contains(Detection.Slash(p))&&!managed.Contains(Detection.Slash(p))).Concat(turnOff).ToArray();
            // Inactive entries can be interleaved by the game. Do not rewrite an equivalent profile.
            if(plan.Ready && target.Count==cfg.Installed.Length && plan.Disable.Count==0 &&
               plan.Rows.Select((r,j)=>r.Current==j+1).All(b=>b)&&
               new HashSet<string>(target.Select(Detection.Slash),Paths).SetEquals(cfg.Installed.Select(Detection.Slash))){
                target=cfg.Installed.ToList();
                off=cfg.Disabled;
            }
            plan.Proposed=plan.Ready?cfg.Render(target.ToArray(),off):cfg.Bytes;
            return plan;
        }
        public static string Latest(EnvironmentInfo env){
            if(!Directory.Exists(env.Archive))return null;
            return Directory.GetFiles(env.Archive,"Gladius-*.xml").OrderByDescending(f=>f,StringComparer.Ordinal).FirstOrDefault();
        }
        public static Plan Restore(EnvironmentInfo env){
            var plan=NewPlan(env);
            string file=Latest(env);
            Guard(file!=null&&!Link(file),"Aucune sauvegarde disponible.");
            var saved=new Config(File.ReadAllBytes(file));
            plan.RestoreSource=file;
            plan.Proposed=plan.Original.Render(saved.Installed,saved.Disabled);
            return plan;
        }
        public static string Apply(Plan plan){
            Guard(plan.Ready,"Vérifie les fichiers et versions. Termine les téléchargements Steam puis vérifie à nouveau.");
            if(!plan.Changed)return null;
            var env=plan.Env;
            Guard(!env.Busy(),"Ferme Gladius avant de modifier la configuration.");
            var live=plan.RestoreSource==null?Check(env,plan.Full):Restore(env);
            Guard(live.Ready && live.Signature==plan.Signature && live.RestoreSource==plan.RestoreSource &&
                live.Original.Bytes.SequenceEqual(plan.Original.Bytes)&&live.Proposed.SequenceEqual(plan.Proposed),
                "La configuration ou les installations ont changé. Relance la vérification.");
            var now=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff",System.Globalization.CultureInfo.InvariantCulture);
            string suffix=now+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
            Directory.CreateDirectory(env.Archive);
            Guard(!Link(env.Archive)&&!Link(Path.GetDirectoryName(env.Archive)),"Dossier de sauvegarde redirigé.");
            string backup=Path.Combine(env.Archive,"Gladius-"+suffix+".xml");
            string temp=Path.Combine(Path.GetDirectoryName(env.Config),".sa-"+suffix+".tmp");
            bool own=false;
            try{
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    own=true; f.Write(plan.Proposed,0,plan.Proposed.Length); f.Flush(true);
                }
                Guard(File.ReadAllBytes(temp).SequenceEqual(plan.Proposed),"Erreur de préparation du fichier.");
                File.Copy(env.Config,backup,false);
                Guard(File.ReadAllBytes(backup).SequenceEqual(plan.Original.Bytes),"La configuration a changé lors de la sauvegarde.");
#if NET8_0_OR_GREATER
                if(!OperatingSystem.IsWindows())File.SetUnixFileMode(temp,File.GetUnixFileMode(env.Config));
#endif
                Guard(!env.Busy()&&Load(env).Bytes.SequenceEqual(plan.Original.Bytes),"Gladius a démarré ou la configuration a changé.");
                File.Replace(temp,env.Config,null);
                own=false;
                Guard(Load(env).Bytes.SequenceEqual(plan.Proposed),"Échec de la relecture. Sauvegarde : "+backup);
                return backup;
            }finally{if(own&&File.Exists(temp))File.Delete(temp);}
        }
    }
}


