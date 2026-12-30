using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
namespace SquadOrder {
    static class Preview {
        [STAThread] static void Main(){
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new OrderWindow(true)){
                form.StartPosition=FormStartPosition.Manual;
                form.Location=new Point(-27000,-28000);
                form.ShowInTaskbar=false;
                form.Show();
                Application.DoEvents();
                foreach(bool full in new[]{true,false}){
                    var p=new Plan{Full=full,Env=new EnvironmentInfo(Path.GetFullPath("build/fixture/Configuration/Gladius.xml"),new string[0],()=>false)};
                    var cfg=new Config(System.Text.Encoding.UTF8.GetBytes("<configuration><entry name='Mods/Installed' value=''/></configuration>"));
                    p.Original=cfg;p.Proposed=full?new byte[]{0}:cfg.Bytes;
                    int i=0;
                    foreach(var mod in Catalogue.For(full)){
                        i++;
                        p.Rows.Add(new Row{Mod=mod,InstalledId=mod.Manifest,Version=mod.Local==null?"Référence":mod.Id=="3865828209"?"T74":"T68",Current=full?(i>9?0:i==2?7:i==7?2:i):i});
                    }
                    if(full) for(int j=0;j<8;j++)p.Disable.Add("test");
                    form.Display(p,false);
                    form.PerformLayout();
                    Application.DoEvents();
                    using(var img=new Bitmap(form.Width,form.Height)){
                        form.DrawToBitmap(img,new Rectangle(Point.Empty,form.Size));
                        img.Save(full?"build/etendue.png":"build/officielle.png");
                    }
                }
            }
        }
    }
}
