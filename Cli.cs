using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
namespace SquadOrder {
    static class Cli {
        static void Help(){
            Console.WriteLine(@"Squad Armoury • Ordre des mods 1.3 · Wildlands T74
dotnet Ordre.dll [official|extended] [--apply | --integrity] [--config fichier] [--steam dossier]
dotnet Ordre.dll restore [--apply | --integrity] [--config fichier]
Sans --apply, lecture seule. Officielle 14 mods, étendue 29 mods.
--config désigne Gladius.xml. --steam indique la bibliothèque Steam ou le dossier 489630.
Retour 0 conforme, 1 erreur, 2 changement proposé, 3 fichiers ou versions à vérifier, 4 mods en plus.");
        }
        static int Main(string[] args){
            Console.OutputEncoding=new UTF8Encoding(false);
            try{
                bool write=false,deep=false;
                string file=null,workshop=null,mode=null;
                for(int i=0;i<args.Length;i++){
                    string a=args[i];
                    if(a=="--help"||a=="-h"){Help();return 0;}
                    if(a=="--config"&&i+1<args.Length&&file==null)file=args[++i];
                    else if(a=="--steam"&&i+1<args.Length&&workshop==null)workshop=args[++i];
                    else if(a=="--integrity")deep=true;
                    else if(a=="--apply"&&!write)write=true;
                    else if(mode==null&&(a=="official"||a=="extended"||a=="restore"))mode=a;
                    else throw new InvalidOperationException("Argument invalide. Consulte --help.");
                }
                if(deep&&(write||mode=="restore"))throw new InvalidOperationException("Vérification des fichiers en lecture seule.");
                if(write&&mode==null)throw new InvalidOperationException("Précise official, extended ou restore.");
                var env=Detection.Find(file,workshop);
                if(mode==null)mode=Profiles.Suggest(env)?"extended":"official";
                var p=mode=="restore"?Profiles.Restore(env):Profiles.Check(env,mode=="extended");
                if(deep)Console.WriteLine(SteamVersions.VerifyFiles(p));
                Console.WriteLine("Gladius.xml  "+env.Config);
                if(p.RestoreSource!=null)Console.WriteLine("Retour aux paramètres de mods de "+p.RestoreSource);
                else{
                    Console.WriteLine(Catalogue.Url(p.Full));
                    for(int i=0;i<p.Rows.Count;i++){
                        var r=p.Rows[i];
                        Console.WriteLine($"{i+1:00}  {r.State(i+1),-19} {r.Mod.Title}  [{r.Mod.Id}]   {r.Version}\n    {r.Info}");
                    }
                    Console.WriteLine("Code des versions   "+p.Signature);
                    foreach(string s in p.Disable)Console.WriteLine("À désactiver   "+s);
                    foreach(string s in p.Extras)Console.WriteLine("Hors collection, conservé   "+s);
                }
                if(!p.Ready){Console.WriteLine("Fichiers ou versions à vérifier. Aucun changement.");return 3;}
                if(p.Changed&&!write){Console.WriteLine("Vérification seule. Pour appliquer, ajoute --apply.");return 2;}
                if(p.Changed){
                    Console.WriteLine("Profil appliqué. Sauvegarde  "+Profiles.Apply(p));
                }else Console.WriteLine("Configuration conforme. Aucun changement.");
                return p.Extras.Count>0?4:0;
            }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
        }
    }
}
