using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SquadOrder {
    sealed partial class OrderWindow {
        Button online,download;
        readonly HashSet<string> candidates=new HashSet<string>();
        void SteamButtons(Panel top){
            online=Btn(top,"Vérifier sur Steam",439,23,180,38,()=>QuerySteam(false),White,Ink,false);
            online.Anchor=TopRight;
            download=Btn(top,"Forcer le téléchargement",630,23,212,38,()=>QuerySteam(true),Green,White,false);
            download.Anchor=TopRight;
            download.Enabled=false;download.BackColor=C("DBE5EA");
        }
        async void QuerySteam(bool force){
            if(preview||running||plan==null)return;
            if(env.Busy()){Alert("Ferme Gladius avant de vérifier le Workshop.");return;}
            var requested=force?new HashSet<string>(candidates):null;
            if(force){
                if(requested.Count==0)return;
                string list=string.Join("\n",plan.Rows.Where(r=>requested.Contains(r.Mod.Id)).Select(r=>"• "+r.Mod.Title));
                if(MessageBox.Show(this,"Demander à Steam de télécharger en priorité les articles suivants ?\n\n"+list+
                   "\n\nSteam peut suspendre temporairement d’autres téléchargements. Aucun abonnement ne sera modifié.",
                   "Téléchargement prioritaire",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            }
            Busy(true);
            state.Text="Interrogation du Workshop…";
            note.Text="Garde Steam connecté. Aucun changement dans Gladius.xml.";
            IProgress<string> progress=new Progress<string>(text=>{if(running)state.Text="Téléchargement · "+text;});
            try{
                var result=await Task.Run(()=>{
                    var local=Profiles.Check(env,full);
                    var remote=Workshop.Run(local,requested,progress.Report);
                    if(force){
                        local=Profiles.Check(env,full);
                        remote=Workshop.Run(local);
                    }
                    return (local,remote);
                });
                int problems=0;
                foreach(var row in result.local.Rows){
                    var v=result.remote[row.Mod.Id];
                    string status=v.Status(row);
                    row.Info+="\n    Workshop · "+status+"    Publication UTC · "+TimeOf(v.Date)+"    Installation UTC · "+TimeOf(row.InstalledTime)+"\n    Contrôle local · "+row.Version;
                    if(v.Eligible(row))candidates.Add(row.Mod.Id);
                    if(status!="À jour"){problems++;row.Issue=row.Issue??"Steam à vérifier";}
                    row.Version=status;
                }
                Display(result.local,env.Busy());
                download.Enabled=candidates.Count>0&&!env.Busy();
                download.BackColor=download.Enabled?Green:C("DBE5EA");
                if(problems>0){
                    state.Text=$"Workshop · {candidates.Count} à télécharger · {problems-candidates.Count} autres à vérifier";
                    note.Text="Consulte « Détails ». Double-clique sur un article pour ouvrir sa fiche Steam.";
                }else if(!result.local.Changed && result.local.Extras.Count==0){
                    state.Text=$"Steam à jour · {result.local.Rows.Count} mods en ordre";
                    note.Text="Les versions installées correspondent au Workshop. « Vérifier les fichiers » contrôle aussi leur contenu.";
                }
                foot.Text="Workshop · "+DateTime.Now.ToString("HH:mm:ss")+"     ·     Code des versions   "+result.local.Signature;
            }catch(Exception e){
                Busy(false);apply.Enabled=false;download.Enabled=false;
                state.Text=force?"Téléchargement à confirmer dans Steam":"Workshop indisponible";
                note.Text="Ouvre Steam puis réessaie. Le contrôle local reste disponible.";
                foot.Text=e.GetBaseException().Message;Alert(foot.Text);
            }
        }
        static string TimeOf(long stamp)=>stamp<=0?"?":DateTimeOffset.FromUnixTimeSeconds(stamp).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
