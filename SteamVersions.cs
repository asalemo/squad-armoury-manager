using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace SquadOrder {
    // Read only the installed items and the last update advertised by the Steam client.
    sealed class SteamVersions {
        sealed class Node : Dictionary<string,Node> {
            public string Value;
            public Node Get(string k) => TryGetValue(k,out var n)?n:null;
            public string Field(string k) => Get(k)?.Value;
        }
        static readonly Regex Token=new Regex("\\G\\s*(?:\"((?:[^\"\\\\]|\\\\.)*)\"|([{}]))");
        static string Next(string text,ref int pos,out bool quoted) {
            var match=Token.Match(text,pos);
            if(!match.Success)throw new InvalidDataException();
            pos+=match.Length;
            quoted=match.Groups[1].Success;
            return match.Groups[quoted?1:2].Value;
        }
        static Node Block(string text,ref int pos,int depth){
            if(depth>32)throw new InvalidDataException();
            var node=new Node();
            while(true){
                var key=Next(text,ref pos,out var quoted);
                if(!quoted && key=="}")return node;
                if(!quoted || node.ContainsKey(key))throw new InvalidDataException();
                var val=Next(text,ref pos,out quoted);
                if(!quoted && val!="{")throw new InvalidDataException();
                node[key]=quoted?new Node{Value=val}:Block(text,ref pos,depth+1);
            }
        }
        static Node Read(string file){
            try{
                if(!File.Exists(file)||new FileInfo(file).Length>32000000)return null;
                string s=File.ReadAllText(file);int pos=0;
                if(Next(s,ref pos,out var q)!="AppWorkshop"||!q||Next(s,ref pos,out q)!="{"||q)return null;
                var top=Block(s,ref pos,0);
                return top.Field("appid")=="489630" && s.Substring(pos).Trim()==""?top:null;
            }catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is InvalidDataException){return null;}
        }
        readonly Dictionary<string,Node> docs=new Dictionary<string,Node>(Detection.Paths);
        static bool Valid(string s)=>s!=null&&s.Length<=20&&s.All(c=>c>='0'&&c<='9')&&ulong.TryParse(s,out var n)&&n>0;
        internal static string Hash(byte[] data){
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
        }
        public static string VerifyFiles(Plan plan){
            int count=0,modules=0,unknown=0,errors=0;
            foreach(var r in plan.Rows.Where(x=>x.Mod.Digests.Count>0)){
                if(r.Path==null||r.Issue=="Deux dossiers Steam"){unknown++;continue;}
                var root=Path.Combine(r.Path,"Data");
                if(!Directory.Exists(root)){unknown++;continue;}
                bool future=r.Version=="Plus récente";
                if(future)unknown++;
                var problems=new List<string>();
                foreach(var pair in r.Mod.Digests){
                    string path=Path.Combine(root,pair.Key);
                    try{
                        if(!File.Exists(path)){problems.Add("Absent · "+pair.Key);continue;}
                        using(var hash=SHA256.Create())
                        using(var file=File.OpenRead(path)){
                            string digest=BitConverter.ToString(hash.ComputeHash(file)).Replace("-","").ToLowerInvariant();
                            count++;
                            if(digest!=pair.Value)problems.Add("Différent · "+pair.Key);
                        }
                    }catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){
                        problems.Add("Illisible · "+pair.Key);
                    }
                }
                foreach(var f in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)){
                    string rel=f.Substring(root.Length+1).Replace('\\','/');
                    if(!r.Mod.Digests.ContainsKey(rel))problems.Add("Supplémentaire · "+rel);
                }
                if(problems.Count==0){
                    modules++;
                    r.Info+="\n    "+r.Mod.Digests.Count+" fichiers identiques à la publication.";
                }else{
                    errors+=problems.Count;
                    r.Issue=r.Issue??(future?"Hors référence":"Écart de fichiers");
                    r.Info+="\n    "+problems.Count+" écart(s) avec la référence du catalogue"+
                     (future?" · version plus récente, écarts possibles":"")+"\n    "+string.Join("\n    ",problems.Take(20));
                }
            }
            return $"{count} fichiers lus · {modules} modules identiques · {errors} écart(s) · {unknown} version(s) à confirmer";
        }
        public void Check(Row row){
            if(row.Path==null||row.Issue=="Deux dossiers Steam")return;
            string file=Path.GetFullPath(Path.Combine(row.Path,"..","..","..","appworkshop_489630.acf"));
            if(!docs.TryGetValue(file,out var doc))docs[file]=doc=Read(file);
            Mod m=row.Mod;
            var inst=doc?.Get("WorkshopItemsInstalled")?.Get(m.Id);
            var remote=doc?.Get("WorkshopItemDetails")?.Get(m.Id);
            string id=inst?.Field("manifest"), stamp=inst?.Field("timeupdated");
            string latest=remote?.Field("latest_manifest"), date=remote?.Field("latest_timeupdated");
            if(!Valid(latest))latest=remote?.Field("manifest");
            if(!Valid(date))date=remote?.Field("timeupdated");
            long.TryParse(stamp,out row.InstalledTime);row.InstalledId=Valid(id)?id:"";
            row.Info="Installé : "+(id??"inconnu")+"   •   Référence : "+(m.Manifest=="-"?m.Updated.ToString():m.Manifest)+"   •   Cache Steam : "+(latest??"inconnu");
            string problem=null;
            if(doc==null)problem="ACF indisponible";
            else if(!Valid(id)||!Valid(stamp))problem="Non confirmé";
            else if(long.TryParse(stamp,out long t)){
                if(t<m.Updated)problem="Ancienne version";
                else if(t==m.Updated && m.Manifest!="-" && id!=m.Manifest)problem="Version différente";
                else if(!Valid(latest)||!long.TryParse(date,out long last))problem="Cache incomplet";
                else if(last>t || (last==t && latest!=id))problem="Mise à jour";
                else if(last<t)problem="Cache en retard";
                else if(t>m.Updated)row.Version="Plus récente";
                else row.Version=m.Local==null?"Référence":m.Id=="3865828209"?"T74":"T68";
            }else problem="Date invalide";
            if(problem==null && row.Issue==null && stamp==m.Updated.ToString()){
                foreach(var f in m.Checks){
                    if(Hash(File.ReadAllBytes(Path.Combine(row.Path,"Data",f.Key)))!=f.Value){
                        problem="Correctif altéré";row.Info+="   •   "+f.Key;break;
                    }
                }
            }
            if(problem!=null){row.Version=problem;row.Issue=row.Issue??"À vérifier";}
        }
    }
}

