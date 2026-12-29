using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;

[assembly: AssemblyTitle("Squad Armoury • Ordre des mods")]
[assembly: AssemblyProduct("Squad Armoury")]
[assembly: AssemblyVersion("1.3.0.0")]
namespace SquadOrder {
    sealed partial class OrderWindow : Form {
        static Color C(string code)=>ColorTranslator.FromHtml("#"+code);
        static Color Ink=C("162939"), Grey=C("506577"), Green=C("086451"), Ochre=C("8E480D"), White=Color.White, Paper=C("F3F6F7");
        readonly DataGridView table=new DataGridView();
        Label state,note,foot;
        Button official,extended,refresh,apply,undo,setup,collection,details,integrity;
        ContextMenuStrip menu;
        Plan plan;
        EnvironmentInfo env;
        bool full,running;
        string config,custom,last;
        readonly bool preview;
        static Font Face(float size,bool bold=false)=>new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);
        Label TextBlock(Control parent,string label,int x,int y,int w,int h,float size,Color fg,bool bold=false){
            var box=new Label{Text=label,ForeColor=fg,BackColor=parent.BackColor,Font=Face(size,bold),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
            box.SetBounds(x,y,w,h);
            parent.Controls.Add(box); return box;
        }
        Panel Band(int y,int h,Color bg,AnchorStyles edges){
            var panel=new Panel{BackColor=bg}; panel.SetBounds(0,y,ClientSize.Width,h);panel.Anchor=edges;
            Controls.Add(panel);return panel;
        }
        Button Btn(Control parent,string label,int x,int y,int w,int h,Action click,Color bg,Color fg,bool border=true){
            var b=new Button{Text=label,FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=fg,Cursor=Cursors.Hand,Font=Face(10,true),UseVisualStyleBackColor=false};
            b.FlatAppearance.BorderColor=C("BBCAD1"); b.FlatAppearance.BorderSize=border?1:0;
            b.SetBounds(x,y,w,h); b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
        }
        const AnchorStyles Across=AnchorStyles.Left|AnchorStyles.Right;
        const AnchorStyles TopBar=AnchorStyles.Top|Across;
        const AnchorStyles BottomBar=AnchorStyles.Bottom|Across;
        const AnchorStyles TopRight=AnchorStyles.Top|AnchorStyles.Right;
        public OrderWindow(bool test=false){
            preview=test;
            SuspendLayout();
            Text="Squad Armoury  /  Ordre des mods";
            AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
            StartPosition=FormStartPosition.CenterScreen;
            BackColor=Paper;Font=Face(10);ClientSize=new Size(868,680);
            MinimumSize=SizeFromClientSize(new Size(820,530));
            var top=Band(0,84,Ink,TopBar);
            var accent=new Panel{BackColor=C("CF9F52")};accent.SetBounds(0,0,6,84);top.Controls.Add(accent);
            TextBlock(top,"Squad Armoury",23,6,400,40,19,White,true);
            TextBlock(top,"Gladius    /    Ordre des mods    /    1.3.0 · HF11-HF2",25,43,373,27,10,C("D3E1E9"));
            SteamButtons(top);
            collection=Btn(this,"Collection",435,101,125,40,()=>Open(Catalogue.Url(full)),C("30475A"),White,false);
            collection.Anchor=TopRight;
            official=Btn(this,"Officielle   ·   14 mods",24,101,193,40,()=>SelectProfile(false),White,Ink);
            extended=Btn(this,"Étendue   ·   29 mods",225,101,198,40,()=>SelectProfile(true),White,Ink);
            setup=Btn(this,"Dossiers…",570,101,122,40,()=>menu.Show(setup,new Point(0,setup.Height)),White,Ink);
            setup.Anchor=TopRight;
            menu=new ContextMenuStrip();
            menu.Items.Add("Choisir Gladius.xml…",null,(s,e)=>ChooseFile());
            menu.Items.Add("Choisir la bibliothèque Steam…",null,(s,e)=>ChooseRoot());
            menu.Items.Add("Rétablir la détection automatique",null,(s,e)=>{config=null;custom=null;Scan(false);});
            menu.Items.Add("Ouvrir les sauvegardes",null,(s,e)=>{if(env!=null&&Directory.Exists(env.Archive))Open(env.Archive);else Alert("Aucune sauvegarde disponible.");});
            refresh=Btn(this,"Vérifier",701,101,141,40,()=>Scan(false),White,Ink);refresh.Anchor=TopRight;
            state=TextBlock(this,"Vérification en cours…",22,151,814,32,14,Ink,true);state.Anchor=TopBar;
            note=TextBlock(this,"",23,182,817,27,10,Grey);note.Anchor=TopBar;
            table.SetBounds(25,221,817,340);table.Anchor=TopBar|AnchorStyles.Bottom;
            table.BackgroundColor=White;table.BorderStyle=BorderStyle.None;table.AllowUserToAddRows=table.AllowUserToDeleteRows=table.AllowUserToResizeRows=false;
            table.RowHeadersVisible=false;table.MultiSelect=false;table.ReadOnly=true;table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
            table.GridColor=C("E0E7EA");table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
            table.EnableHeadersVisualStyles=false;table.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
            table.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            table.ColumnHeadersHeight=36;table.RowTemplate.Height=36;
            table.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=C("DBE5EA"),ForeColor=Ink,Font=Face(10,true),Padding=new Padding(8,0,0,0),Alignment=DataGridViewContentAlignment.MiddleLeft};
            table.DefaultCellStyle=new DataGridViewCellStyle{BackColor=White,ForeColor=Ink,Font=Face(10),Padding=new Padding(8,0,0,0),SelectionBackColor=C("D5EBE6"),SelectionForeColor=Ink,Alignment=DataGridViewContentAlignment.MiddleLeft};
            table.AlternatingRowsDefaultCellStyle.BackColor=C("F7FAFB");
            foreach(var pair in new[]{("Cible",73),("Mod",283),("Actuel",85),("Ordre",136),("Version Steam",191)}){
                int j=table.Columns.Add(pair.Item1,pair.Item1);
                var col=table.Columns[j]; col.Width=pair.Item2;col.SortMode=DataGridViewColumnSortMode.NotSortable;
                if(j==1)col.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
            }
            table.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0&&plan!=null)Open("https://steamcommunity.com/sharedfiles/filedetails/?id="+plan.Rows[e.RowIndex].Mod.Id);};
            Controls.Add(table);
            foot=TextBlock(this,"",23,566,820,31,9,Grey);foot.Anchor=BottomBar;
            var actions=Band(610,70,White,BottomBar);
            undo=Btn(actions,"Restaurer…",25,14,133,41,Restore,White,Ink);
            details=Btn(actions,"Détails",169,14,108,41,Details,White,Ink);
            apply=Btn(actions,"Appliquer l’ordre",605,14,237,41,()=>Confirm(plan),Green,White,false);apply.Anchor=TopRight;
            integrity=Btn(actions,"Vérifier les fichiers",290,14,205,41,()=>Scan(false,true),White,Ink);
            ResumeLayout(true);
            if(!test) Shown+=(s,e)=>Scan(true);
        }
        void Alert(string msg)=>MessageBox.Show(this,msg,"Squad Armoury",MessageBoxButtons.OK,MessageBoxIcon.Information);
        void Open(string uri){try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}catch(Exception e){Alert(e.Message);}}
        void ChooseFile(){
            using(var d=new OpenFileDialog{Title="Configuration de Gladius",Filter="Gladius.xml|Gladius.xml",CheckFileExists=true,RestoreDirectory=true}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                config=d.FileName;Scan(false);
            }
        }
        void ChooseRoot(){
            using(var d=new FolderBrowserDialog{Description="Choisis la bibliothèque qui contient steamapps, ou le dossier workshop/content/489630.",ShowNewFolderButton=false}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                custom=d.SelectedPath;Scan(false);
            }
        }
        void Colors(){
            foreach(var b in new[]{official,extended}){
                bool selected=(b==extended)==full;
                b.BackColor=selected?Ink:White;b.ForeColor=selected?White:Ink;
                b.FlatAppearance.BorderSize=selected?0:1;
            }
        }
        void SelectProfile(bool extendedMode){full=extendedMode;Scan(false);}
        void Busy(bool busy){
            if(busy){candidates.Clear();download.Enabled=false;download.BackColor=C("DBE5EA");}
            running=busy; UseWaitCursor=busy;
            foreach(var b in new[]{official,extended,refresh,setup,details,integrity,collection,online})b.Enabled=!busy;
            if(busy){undo.Enabled=apply.Enabled=false;state.ForeColor=Ink;note.Text="";foot.Text="";}
        }
        protected override void OnFormClosing(FormClosingEventArgs e){if(running)e.Cancel=true;base.OnFormClosing(e);}
        async void Scan(bool suggest,bool deep=false){
            Busy(true);plan=null;table.Rows.Clear();Colors();
            state.Text=deep?"Comparaison des fichiers Squad Armoury…":"Lecture de la configuration et des fichiers Steam…";
            try{
                env=Detection.Find(config,custom);
                if(suggest)full=Profiles.Suggest(env);
                Colors();
                string summary=null;
                var result=await Task.Run(()=>{var p=Profiles.Check(env,full);if(deep)summary=SteamVersions.VerifyFiles(p);return p;});
                Display(result,env.Busy());
                if(deep){foot.Text=summary;if(!result.Ready)note.Text="Consulte « Détails » puis vérifie les téléchargements Steam avant de relancer le contrôle."; }
            }catch(Exception e){
                Busy(false);online.Enabled=false;state.ForeColor=Ochre;state.Text="Vérification interrompue";note.Text=e.Message;
                foot.Text="Ouvre « Dossiers » pour choisir le fichier ou la bibliothèque Steam.";last=e.Message;
            }
        }
        public void Display(Plan p,bool game){
            Busy(false);env=p.Env;plan=p;full=p.Full;Colors();table.Rows.Clear();
            int i=0;
            foreach(var r in p.Rows){
                i++;
                var row=table.Rows[table.Rows.Add(i.ToString("00"),r.Mod.Title,r.Current==0?"—":r.Current.ToString("00"),r.State(i),r.Version)];
                row.Cells[4].ToolTipText=r.Info;
                row.Cells[4].Style.ForeColor=!r.Present?C("A92620"):r.Version=="Plus récente"?Ochre:Green;
                row.Cells[1].ToolTipText="Steam "+r.Mod.Id+" · Double-clique pour ouvrir la fiche.";
                row.Cells[3].Style.ForeColor=!r.Present?C("A92620"):r.Current==i?Green:Ochre;
            }
            table.ClearSelection();
            int missing=p.Rows.Count(r=>!r.Present);
            int activate=p.Rows.Count(r=>r.Current==0);
            int move=p.Rows.Where((r,j)=>r.Current>0&&r.Current!=j+1).Count();
            string outside=p.Extras.Count==0?"":$"  ·  Hors collection : {p.Extras.Count}";
            state.ForeColor=(!p.Ready||p.Changed||p.Extras.Count>0)?Ochre:Green;
            state.Text=!p.Ready?$"Contrôle HF11-HF2   ·   {missing} sur {i} à vérifier":
                p.Changed?"Ordre ou activation à corriger":p.Extras.Count>0?"Ordre correct, autres mods détectés":$"Ordre conforme   ·   {i} mods actifs";
            note.Text=!p.Ready?"Survole la version pour voir les identifiants. Termine les téléchargements puis clique sur « Vérifier ».":
                p.Changed?$"À activer : {activate}     À déplacer : {move}     À désactiver : {p.Disable.Count}"+outside:
                p.Extras.Count>0?"Les mods hors collection sont conservés. Compare-les avec tes amis dans « Détails ».":"Compare le code de versions avec celui de tes amis avant de rejoindre la partie.";
            foot.Text=game?"Gladius est ouvert. Ferme-le, puis clique sur « Vérifier » pour autoriser les changements.":
                p.Extras.Count>0?"Vérifie les mods hors collection dans « Détails » avant une partie multijoueur.":
                p.Ready?"Code des versions    "+p.Signature+"     ·     "+p.Rows.Count(r=>r.Version=="Plus récente")+" version(s) plus récente(s) que la référence":"Détails indique les versions installées, attendues et annoncées par le client Steam.";
            apply.Enabled=p.Ready&&p.Changed&&!game;
            apply.Text=game?"Jeu ouvert":!p.Ready?"Contrôle requis":p.Changed?"Appliquer l’ordre":"Ordre déjà appliqué";
            apply.BackColor=apply.Enabled?Green:C("DBE5EA");
            undo.Enabled=!game&&(preview||Profiles.Latest(env)!=null);
        }
        string ListChanges(Plan p){
            var lines=new List<string>();
            if(p.Disable.Count>0)lines.Add("Désactivation dans Gladius\n"+string.Join("\n",p.Disable.Select(s=>"• "+ModLabel(s))));
            if(p.Extras.Count>0)lines.Add("Autres mods conservés ou détectés sur le disque\n"+string.Join("\n",p.Extras.Select(s=>"• "+ModLabel(s))));
            return string.Join("\n\n",lines);
        }
        static string ModLabel(string path)=>Catalogue.All.FirstOrDefault(m=>m.Id==Path.GetFileName(path))?.Title??Path.GetFileName(path);
        void Details(){
            if(plan==null){Alert(last);return;}
            string report="Code des versions   "+plan.Signature+"\n\nConfiguration\n"+env.Config+"\n\nBibliothèques repérées\n"+string.Join("\n",env.Roots.Concat(plan.Rows.Where(r=>r.Path!=null).Select(r=>Path.GetDirectoryName(r.Path))).Select(Detection.Slash).Distinct(Detection.Paths))+
             "\n\n"+ListChanges(plan)+"\n\nOrdre demandé dans Gladius\n"+string.Join("\n",plan.Rows.Select((r,j)=>$"{j+1:00}. {r.Mod.Title}  ·  {r.Mod.Id}  ·  {r.State(j+1)}  ·  {r.Version}\n    {r.Info}"))+"\n\nSauvegardes\n"+env.Archive;
            using(var d=new Form{Text="Détails du profil",StartPosition=FormStartPosition.CenterParent,Size=new Size(710,490),ShowInTaskbar=false}){
                d.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text=report.Replace("\n",Environment.NewLine),Dock=DockStyle.Fill,Font=Face(10),BackColor=White});
                d.ShowDialog(this);
            }
        }
        void Restore(){try{Confirm(Profiles.Restore(env));}catch(Exception e){Alert(e.Message);}}
        async void Confirm(Plan p){
            if(preview||p==null||!p.Ready||running)return;
            if(!p.Changed){Alert("La configuration correspond déjà au profil.");return;}
            bool restoring=p.RestoreSource!=null;
            string msg=restoring?"Restaurer l’ordre et les activations de la dernière sauvegarde ?\n\n"+p.RestoreSource+"\n\nCette opération peut rétablir les doublons de l’ancien profil.":
                $"Appliquer la collection {(p.Full?"étendue":"officielle")} ({p.Rows.Count} mods) ?\n\n"+ListChanges(p);
            if(msg.Length>1150)msg=msg.Substring(0,1110)+"…\nListe complète dans Détails.";
            if(MessageBox.Show(this,msg+"\n\nUne copie de Gladius.xml sera sauvegardée avant modification.","Squad Armoury",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            Busy(true);state.Text="Vérification et sauvegarde…";
            try{
                string saved=await Task.Run(()=>Profiles.Apply(p));
                Alert((restoring?"Profil précédent restauré.":"Profil appliqué et relu.")+"\n\nSauvegarde\n"+saved);
            }catch(Exception e){Alert(e.Message);}
            Scan(restoring);
        }
#if WINDOWS
        [STAThread] static void Main(){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new OrderWindow());
        }
#endif
    }
}

