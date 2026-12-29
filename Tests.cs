using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Text;
using System.Collections.Generic;
using System.Threading;

namespace SquadOrder {
    static class Tests {
        internal static int Checks;
        static void Expect(bool ok,string name){
            if(!ok) throw new Exception("ÉCHEC : "+name);
            Console.WriteLine("OK "+name); Checks++;
        }
        static void Refuses(Action f,string name){
            try{ f(); }catch(InvalidOperationException){Expect(true,name);return;}
            throw new Exception("Écriture non refusée : "+name);
        }
        static string P(string s){return s.Replace('\\','/');}
        static string X(string s){return s.Replace("&","&amp;");}
        static void Create(string file,string content="test"){
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file,content,new UTF8Encoding(false));
        }
        static void Main(){
            string root=Path.Combine(Path.GetTempPath(),"SA-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try{Run(root);}
            finally{Directory.Delete(root,true);}
        }
        static void Run(string root){
            var home=Path.Combine(root,"Émilie & Zoé","Proxy Studios","Gladius");
            var cfg=Path.Combine(home,"Configuration","Gladius.xml");
            var ws=Path.Combine(root,"Bibliothèque Steam","steamapps","workshop","content","489630");
            string[] official="3864713809 3865827933 3865828071 3864712790 3864713233 3864713343 3864713481 3864713614 3864713707 3864714066 3865828209 2988658895 2988659037 2983861458".Split(' ');
            string[] extended=new[]{"3864714146"}.Concat(official.Take(11)).Concat("2687318191 1918454158 2151033716 2571507843 2930131196 2417954545 2608754953 2948573618 2510489637 2776994696 2988658895 2988659037 2983861458 2126041761 2615628831 2626455568 2626456161".Split(' ')).ToArray();
            Func<string,string> path=id=>P(Path.Combine(ws,id));
            var selected=extended.Select(path).ToArray();
            var local=new[]{"Squad Armoury","Squad Armoury - 01 Wargear","Squad Armoury - 02 A Units","Squad Armoury - 03 B Adaptations","Squad Armoury - 04 Heroes","Squad Armoury - 05 Fortifications","Squad Armoury - 07 Visual Overhaul","Squad Armoury - 08 Interface"}.Select(n=>P(Path.Combine(home,"Mods",n))).ToArray();
            var unknown=P(Path.Combine(home,"Mods","Squad Armoury Fan Translation"));
            var stale=P(Path.Combine(ws,"111111111"));
            var unrelated="  <entry name=\"Video/Resolution\" value=\"2560 × 1440\" />\r\n";
            var before="\uFEFF<?xml version=\"1.0\"?>\r\n<configuration>\r\n"+unrelated+"  <!-- <entry name=\"Mods/Installed\" value=\"fake\"/> -->\r\n"
                +"  <entry value='"+X(string.Join(",",selected.Skip(12).Concat(new[]{stale})))+"' name='Mods/Disabled'/>\r\n"
                +"  <entry name=\"Mods/Installed\" value=\""+X(string.Join(",",local.Concat(selected.Reverse()).Concat(new[]{unknown,path(extended[1])})))+"\"/>\r\n</configuration>\r\n";
            Create(cfg,before);
            foreach(string d in local.Concat(new[]{unknown})) Create(Path.Combine(d,"Data","tiny.xml"));
            foreach(string d in selected) Create(Path.Combine(d,"Data","tiny.xml"));
            var env=new EnvironmentInfo(cfg,new[]{ws},()=>false);
            foreach(var mod in Catalogue.All)
                foreach(var file in mod.Required)Create(Path.Combine(path(mod.Id),"Data",file));
            var acf=Path.GetFullPath(Path.Combine(ws,"..","..","appworkshop_489630.acf"));
            string mock(string old="",string pending="",string newer=""){
                string rows(bool remote)=>string.Join("\n",Catalogue.All.Select(m=>{
                    bool up=m.Id==newer||remote&&m.Id==pending;
                    long revision=m.Updated+(up?1:m.Id==old?-1:0);
                    var id=up?"121212":m.Id==old?"6706476781395199928":m.Manifest=="-"?"123456":m.Manifest;
                    return $"\"{m.Id}\" {{ \"manifest\" \"{id}\" \"timeupdated\" \"{revision}\" }}";
                }));
                return "\"AppWorkshop\" { \"appid\" \"489630\" \"WorkshopItemDetails\" { "+rows(true)+" } \"WorkshopItemsInstalled\" { "+rows(false)+" } }";
            }
            var van=Catalogue.All.Single(m=>m.Code=="02");
            foreach(var mod in Catalogue.All)foreach(string k in mod.Checks.Keys.ToList())mod.Checks[k]=SteamVersions.Hash(Encoding.UTF8.GetBytes("test"));
            Expect(!Profiles.Check(env,false).Ready,"Sans manifeste Steam, aucune conformité supposée");
            Create(acf,"\"AppWorkshop\" {");
            Expect(!Profiles.Check(env,true).Ready,"Manifeste tronqué");
            Create(acf,mock(van.Id));
            var hf3=Profiles.Check(env,false);
            Expect(!hf3.Ready && hf3.Rows.Any(r=>r.Version=="Ancienne version"),"Vanguard HF3 bloqué même si Steam ne connaît pas la HF11-HF2");
            Refuses(()=>Profiles.Apply(hf3),"Pas d’écriture si version obsolète");
            Create(acf,mock(pending:extended.Last()));
            Expect(!Profiles.Check(env,true).Ready && Profiles.Check(env,false).Ready,"Mise à jour tierce isolée au profil étendu");
            Create(acf,mock(old:extended.First()));
            Expect(!Profiles.Check(env,true).Ready && Profiles.Check(env,false).Ready,"Ancien Compat 17");
            Create(acf,mock());
            var wild=Catalogue.All.Single(m=>m.Id=="3865828209");
            Expect(wild.Required.Count==205 && wild.Checks.Keys.Count(k=>k.Contains("MoveBegin")||k.Contains("MoveEnd"))==24,"Wildlands, 24 transitions vérifiées");
            Expect(wild.Checks.Count==45,"Wildlands, contrôle rapide des 20 fichiers modifiés et des 25 témoins précédents");
            foreach(var suffix in new[]{"SAWLGyrinx.xml","SAWLPsychneuein.xml","SAWLGyrinxHide.dds"}){
                var packFile=Path.Combine(path(wild.Id),"Data",wild.Checks.Keys.Single(k=>k.EndsWith(suffix)));
                Create(packFile,"old");
                Expect(!Profiles.Check(env,false).Ready && !Profiles.Check(env,true).Ready,"Mise à jour incomplète détectée dans les deux collections pour "+suffix);
                Create(packFile);
            }
            var wolf=Path.Combine(path(wild.Id),"Data",wild.Checks.Keys.Single(k=>k.Contains("FenrisianWolfMoveBegin")));
            File.Delete(wolf);
            Expect(!Profiles.Check(env,false).Ready && !Profiles.Check(env,true).Ready,"Loup incomplet dans les deux collections");
            Create(wolf);
            Create(acf,mock(old:wild.Id));
            Expect(!Profiles.Check(env,false).Ready && !Profiles.Check(env,true).Ready,"Ancien Wildlands détecté");
            Create(acf,mock());
            var patch=Path.Combine(path(van.Id),"Data",van.Checks.Keys.First());
            Create(patch,"bad");
            Expect(Profiles.Check(env,false).Rows.Any(r=>r.Version=="Correctif altéré"),"Manifeste HF11-HF2 mais correctif absent");
            Create(patch);
            Create(acf,mock(old:"3864712790"));
            Expect(!Profiles.Check(env,true).Ready,"Ancien Core refusé après le correctif de chargement");
            Create(acf,mock());
            var baseline=Profiles.Check(env,true);
            var candidates=baseline.Rows.Take(4).Select(r=>r.Mod.Id).ToArray();
            var states=baseline.Rows.ToDictionary(r=>r.Mod.Id,r=>new Revision{Accessible=true,Date=(uint)r.InstalledTime,Flags=13});
            states[candidates[2]].Accessible=false;
            var sent=new List<string>();
            Workshop.Dispatch(baseline,new HashSet<string>(candidates),
                states,k=>k==candidates[1]?5u:k==candidates[3]?21u:13u,r=>sent.Add(r.Mod.Id));
            Expect(sent.SequenceEqual(candidates.Take(1)),"Envoi simulé limité aux articles confirmés, visibles et encore obsolètes");
            var rowProbe=new Row{InstalledTime=20};
            var rev=new Revision{Accessible=true,Date=20,Flags=5};
            Expect(!rev.Eligible(rowProbe)&&rev.Status(rowProbe)=="À jour","Version identique ignorée");
            rev.Date=21;
            Expect(rev.Eligible(rowProbe),"Serveur plus récent malgré cache inchangé");
            rev.Flags=21;
            Expect(!rev.Eligible(rowProbe),"Téléchargement en cours ignoré");
            rev.Flags=4;
            Expect(!rev.Eligible(rowProbe),"Aucun abonnement ajouté");
            rev.Flags=37;rev.Date=20;
            Expect(rev.Eligible(rowProbe),"Priorisation en attente");
            rev.Flags=13;
            Expect(rev.Eligible(rowProbe),"Mise à jour signalée par le client");
            rev.Accessible=false;
            Expect(!rev.Eligible(rowProbe),"Article inaccessible exclu");
            rev.Accessible=true;rowProbe.Issue="Deux dossiers Steam";
            Expect(!rev.Eligible(rowProbe),"Bibliothèque ambiguë exclue");
            var probe=Profiles.Check(env,true);
            foreach(var m in Catalogue.All.Where(m=>m.Required.Count>0)){
                File.Delete(Path.Combine(path(m.Id),"Data","tiny.xml"));
                foreach(var k in m.Required)m.Digests[k]=SteamVersions.Hash(Encoding.UTF8.GetBytes("test"));
            }
            SteamVersions.VerifyFiles(probe);
            Expect(probe.Ready,"Intégrité complète des douze modules");
            var core=Catalogue.All.Single(m=>m.Code=="00");
            var hidden=Path.Combine(path(core.Id),"Data",core.Required.First(k=>!core.Checks.ContainsKey(k)));
            Create(hidden,"tEst");
            var split=Profiles.Check(env,true);
            Expect(split.Ready,"Fichier hors contrôle rapide");
            SteamVersions.VerifyFiles(split);
            Expect(!split.Ready&&split.Rows.Any(r=>r.Info.Contains("Différent")),"Mise à jour partielle malgré manifeste conforme");
            Create(hidden);
            var leftover=Path.Combine(path(core.Id),"Data","obsolete.xml");
            Create(leftover);
            var extra=Profiles.Check(env,true);
            SteamVersions.VerifyFiles(extra);
            Expect(!extra.Ready&&extra.Rows.Any(r=>r.Info.Contains("obsolete.xml")),"Fichier résiduel identifié");
            File.Delete(leftover);
            Create(acf,mock(newer:extended.Last()));
            var advanced=Profiles.Check(env,true);
            Expect(advanced.Ready&&advanced.Signature!=baseline.Signature&&advanced.Rows.Last().Version=="Plus récente","Nouvelle version tierce reconnue et code modifié");
            Refuses(()=>Profiles.Apply(baseline),"Version changée après le contrôle");
            Create(acf,mock());
            var p=Profiles.Check(env,true);
            Expect(p.Ready&&p.Changed&&p.Rows.Count==29&&p.Disable.Count==8,"Reproduction des huit doubles installations et du correctif isolé");
            Expect(File.ReadAllBytes(cfg).SequenceEqual(Encoding.UTF8.GetBytes(before))&&!Directory.Exists(env.Archive),"Lecture seule à l'ouverture");
            Expect(p.Extras.SequenceEqual(new[]{unknown}),"Pas de confusion avec un autre mod");
            var result=Profiles.Apply(p);
            var expected=selected.Concat(new[]{unknown});
            var check=Profiles.Check(env,true);
            Expect(check.Active.SequenceEqual(expected)&&!check.Changed,"29 en priorité, autre mod préservé, application idempotente");
            Expect(check.Disabled.Contains(stale)&&local.All(x=>check.Disabled.Contains(x)),"Clés étrangères et désactivation des copies");
            Expect(File.ReadAllBytes(result).SequenceEqual(Encoding.UTF8.GetBytes(before)),"Sauvegarde exacte avant écriture");
            var after=Encoding.UTF8.GetString(File.ReadAllBytes(cfg));
            Expect(after.StartsWith("\uFEFF",StringComparison.Ordinal)&&after.Contains(unrelated)&&after.Contains("value=\"fake\""),"BOM, CRLF, commentaire et autres réglages inchangés");
            Expect(Profiles.Apply(check)==null,"Aucune réécriture superflue");
            var vanilla=Profiles.Check(env,false);
            Expect(vanilla.Disable.Count==15,"Compat 17 et les 14 autres mods connus signalés");
            Profiles.Apply(vanilla);
            Expect(Profiles.Check(env,false).Active.SequenceEqual(official.Select(path).Concat(new[]{unknown})),"Passage à la collection officielle");
            Create(cfg,Encoding.UTF8.GetString(File.ReadAllBytes(cfg)).Replace("2560 × 1440","1920 × 1080"));
            var undo=Profiles.Restore(env);
            Profiles.Apply(undo);
            Expect(Profiles.Check(env,true).Active.SequenceEqual(expected)&&File.ReadAllText(cfg).Contains("1920 × 1080"),"Annulation du dernier changement sans écraser la résolution");
            var safety=Profiles.Check(env,false);
            Create(cfg,File.ReadAllText(cfg).Replace("1920","1600"));
            Refuses(()=>Profiles.Apply(safety),"Modification concurrente");
            var busy=new EnvironmentInfo(cfg,new[]{ws},()=>true);
            Refuses(()=>Profiles.Apply(Profiles.Check(busy,false)),"Gladius ouvert");
            var f=Path.Combine(selected[0],"Data",Catalogue.All[0].Required.First());
            var prev=Profiles.Check(env,true);
            File.Delete(f);
            Expect(!Profiles.Check(env,true).Ready&&Profiles.Check(env,false).Ready,"Téléchargement partiel bloqué uniquement pour le profil concerné");
            Create(f);
            prev=Profiles.Check(env,false);
            var failed=Path.Combine(path(official[1]),"Data",Catalogue.All.First(m=>m.Id==official[1]).Required.First());
            File.Delete(failed);
            Refuses(()=>Profiles.Apply(prev),"Fichier disparu après la vérification");
            Create(failed);
            var alt=Path.Combine(root,"other","steamapps","workshop","content","489630");
            Create(Path.Combine(alt,official[0],"Data","sample.xml"));
            var dual=new EnvironmentInfo(cfg,new[]{ws,alt},()=>false);
            Expect(Profiles.Check(dual,false).Rows.First().Issue=="Deux dossiers Steam","Deux véritables installations Steam restent bloquées");
            var alias=new EnvironmentInfo(cfg,new[]{ws,Path.Combine(ws,".")},()=>false);
            Expect(Profiles.Check(alias,false).Ready,"Plusieurs écritures du même dossier");
            Directory.Move(selected[11],selected[11]+".absent");
            var incomplete=Profiles.Check(env,true);
            Expect(!incomplete.Ready&&!incomplete.Rows[11].Present,"Mod tiers absent");
            Refuses(()=>Profiles.Apply(incomplete),"Pas de configuration partielle");
            Directory.Move(selected[11]+".absent",selected[11]);
            Create(cfg,"<configuration><entry name='Mods/Installed' value=''/></configuration>");
            var fresh=Profiles.Check(env,false);
            Profiles.Apply(fresh);
            var clean=Profiles.Check(env,false);
            Expect(clean.Active.SequenceEqual(official.Select(path)) && clean.Extras.SequenceEqual(new[]{unknown})&&!clean.Changed,"Profil vierge et mod non enregistré signalé sans l'inscrire");
            Create(cfg,"<configuration><entry name='General/Language' value='English'/><entry name='General/TerminatedAbnormally' value='0'/></configuration>");
            var missingBoth=Profiles.Check(env,true);
            Profiles.Apply(missingBoth);
            Expect(Profiles.Check(env,true).Active.SequenceEqual(selected),"Les deux clés de mods absentes au premier démarrage");
            Create(cfg,"<configuration><entry name='Mods/Installed' value=''/><entry name='Mods/Installed' value=''/></configuration>");
            Refuses(()=>Profiles.Check(env,true),"Entrées de configuration ambiguës");
            Create(cfg,"<configuration/>");
            Refuses(()=>Profiles.Check(env,true),"Configuration étrangère");
            Create(cfg,"<!DOCTYPE x SYSTEM 'missing'><configuration><entry name='Mods/Installed' value=''/></configuration>");
            Refuses(()=>Profiles.Check(env,true),"Document contenant une DTD");
            string libraryFile=Path.Combine(root,"steamapps","libraryfolders.vdf");
            Create(libraryFile,"\"libraryfolders\"\n{\n \"1\"\n { \"path\" \""+Path.Combine(root,"Bibliothèque Steam").Replace("\\","\\\\")+"\" }\n}");
            Expect(Detection.Libraries(libraryFile).Contains(ws),"Bibliothèque Steam sur un autre disque");
            Console.WriteLine("Réussite : "+Checks+" contrôles.");
        }
    }
}

