using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Steamworks;

namespace SquadOrder {
    sealed class Revision {
        public uint Date, Flags;
        public bool Accessible;
        // EItemState is a bit field. A pending transfer can be prioritised.
        public bool Subscribed => (Flags&1)!=0;
        public bool Downloading => (Flags&16)!=0;
        public bool Pending => (Flags&32)!=0;
        public bool Eligible(Row row) => Accessible && Subscribed && !Downloading &&
            row.Issue!="Deux dossiers Steam" && (Pending || (Flags&8)!=0 ||
            (Flags&4)==0 || (row.InstalledTime>0 && Date>row.InstalledTime));
        public string Status(Row row){
            if(!Accessible)return "Indisponible";
            if(!Subscribed)return "Non abonné";
            if(Downloading)return "En cours";
            if(Pending)return "En attente";
            if(Eligible(row))return "À télécharger";
            if(!row.Present || row.InstalledTime==0)return "À vérifier";
            return "À jour";
        }
    }

    static class Workshop {
        const string NativeHash="4df999c0c8cb12589f0864d52be5d4c775577aeb27fee28b49b188f9ba083eea";
        const string ManagedHash="4aa0242bc7544850d9a526f43a5a038a544054168d3c5b99f28f6040f54e531f";
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr LoadLibraryEx(string file,IntPtr h,uint flags);
        static Assembly managed;
        static void Load(EnvironmentInfo env){
            if(managed!=null)return;
            if(!Environment.Is64BitProcess)throw new InvalidOperationException("Windows 64 bits requis.");
            foreach(var root in env.Roots){
                var folder=Path.GetFullPath(Path.Combine(root,"..","..","..","common","Warhammer 40000 Gladius - Relics of War"));
                var dll=Path.Combine(folder,"Steamworks.NET.dll");
                var native=Path.Combine(folder,"steam_api64.dll");
                if(!File.Exists(dll)||!File.Exists(native))continue;
                byte[] lib=File.ReadAllBytes(dll);
                using(var guard=File.OpenRead(native)){
                    if(SteamVersions.Hash(lib)!=ManagedHash||SteamVersions.Hash(File.ReadAllBytes(native))!=NativeHash)
                        continue;
                    if(LoadLibraryEx(native,IntPtr.Zero,0x900)==IntPtr.Zero)
                        throw new InvalidOperationException("Bibliothèque Steam 64 bits indisponible.");
                }
                managed=Assembly.Load(lib);
                AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>e.Name==managed.FullName?managed:null;
                return;
            }
            throw new InvalidOperationException("Installation Steam de Gladius introuvable ou bibliothèques différentes. Vérifie le dossier du jeu et la version du Manager.");
        }
        internal static void Dispatch(Plan p,HashSet<string> requested,Dictionary<string,Revision> live,
                                      Func<string,uint> flags,Action<Row> download){
            foreach(var row in p.Rows.Where(r=>requested.Contains(r.Mod.Id))){
                if(p.Env.Busy())throw new InvalidOperationException("Gladius a été ouvert. Demandes interrompues.");
                var rev=live[row.Mod.Id];
                rev.Flags=flags(row.Mod.Id);
                if(rev.Eligible(row))download(row);
            }
        }
        public static Dictionary<string,Revision> Run(Plan plan,HashSet<string> requested=null,Action<string> progress=null){
            if(plan.Env.Busy())throw new InvalidOperationException("Ferme Gladius avant la connexion à Steam.");
            Load(plan.Env);
            var prior=Environment.GetEnvironmentVariable("SteamAppId");
            try{
                Environment.SetEnvironmentVariable("SteamAppId","489630");
                return Client.Query(plan,requested,progress);
            }finally{Environment.SetEnvironmentVariable("SteamAppId",prior);}
        }
    }
    static class Client {
        internal static Dictionary<string,Revision> Query(Plan p,HashSet<string> requested,Action<string> progress){
            if(!SteamAPI.Init())throw new InvalidOperationException("Ouvre Steam et connecte-toi au compte qui possède Gladius.");
            try{
                var app=new AppId_t(489630);
                if(SteamUtils.GetAppID()!=app || !SteamUser.BLoggedOn() || !SteamApps.BIsSubscribedApp(app))
                    throw new InvalidOperationException("Vérifie le compte Steam, la connexion et la licence Gladius.");
                var result=p.Rows.ToDictionary(r=>r.Mod.Id,r=>new Revision());
                var ids=result.Keys.Select(k=>new PublishedFileId_t(ulong.Parse(k))).ToArray();
                var h=SteamUGC.CreateQueryUGCDetailsRequest(ids,(uint)ids.Length);
                if(h==UGCQueryHandle_t.Invalid)throw new InvalidOperationException("Requête Workshop refusée.");
                try{
                    if(!SteamUGC.SetAllowCachedResponse(h,0))throw new InvalidOperationException("Impossible de désactiver le cache de la requête.");
                    bool done=false;
                    SteamUGCQueryCompleted_t answer=default;
                    using(var cb=CallResult<SteamUGCQueryCompleted_t>.Create((r,failed)=>{done=true;if(!failed)answer=r;})){
                        cb.Set(SteamUGC.SendQueryUGCRequest(h));
                        Pump(()=>done,30);
                    }
                    if(!done||answer.m_eResult!=EResult.k_EResultOK||answer.m_bCachedData)
                        throw new InvalidOperationException("Pas de réponse fraîche du Workshop. Réessaie en ligne.");
                    for(uint j=0;j<answer.m_unNumResultsReturned;j++){
                        if(!SteamUGC.GetQueryUGCResult(h,j,out var info)||info.m_eResult!=EResult.k_EResultOK||
                           info.m_nConsumerAppID!=app||info.m_bBanned||info.m_rtimeUpdated==0)continue;
                        var id=info.m_nPublishedFileId;
                        if(!result.TryGetValue(id.ToString(),out var rev))continue;
                        rev.Accessible=true;rev.Date=info.m_rtimeUpdated;rev.Flags=SteamUGC.GetItemState(id);
                    }
                }finally{SteamUGC.ReleaseQueryUGCRequest(h);}
                if(requested!=null){
                    Workshop.Dispatch(p,requested,result,
                        k=>SteamUGC.GetItemState(new PublishedFileId_t(ulong.Parse(k))),
                        row=>{progress?.Invoke(row.Mod.Title);Download(app,new PublishedFileId_t(ulong.Parse(row.Mod.Id)),row.Mod.Title);});
                }
                return result;
            }finally{SteamAPI.Shutdown();}
        }
        static void Pump(Func<bool> done,int seconds){
            var clock=Stopwatch.StartNew();
            while(!done()&&clock.Elapsed.TotalSeconds<seconds){SteamAPI.RunCallbacks();Thread.Sleep(60);}
        }
        static void Download(AppId_t app,PublishedFileId_t id,string title){
            EResult? status=null;
            using(var cb=Callback<DownloadItemResult_t>.Create(r=>{
                if(r.m_unAppID==app&&r.m_nPublishedFileId==id)status=r.m_eResult;
            })){
                if(!SteamUGC.DownloadItem(id,true))throw new InvalidOperationException(title+" · demande refusée par Steam.");
                Pump(()=>status.HasValue,120);
                if(status!=EResult.k_EResultOK)throw new InvalidOperationException(title+" · "+(status?.ToString()??"délai dépassé, consulte les téléchargements Steam avant de vérifier à nouveau."));
            }
        }
    }
#if PROBE
    static class Probe {
        static void Main(){
            var env=Detection.Find(null,null);
            foreach(bool full in new[]{true,false}){
                var plan=Profiles.Check(env,full);
                var result=Workshop.Run(plan);
                if(result.Count!=(full?29:14)||result.Values.Any(v=>!v.Accessible))throw new Exception("Collection incomplète");
                foreach(var r in plan.Rows){
                    var v=result[r.Mod.Id];
                    Console.WriteLine($"{r.Mod.Title} {v.Flags} {r.InstalledTime} {v.Date} {v.Status(r)}");
                }
            }
        }
    }
#endif
}

