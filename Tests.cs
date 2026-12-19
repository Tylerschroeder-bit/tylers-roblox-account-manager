#if REVIEW_TESTS
using System;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
namespace RBX_Alt_Manager {
    static class Tests {
        public static void Run(){
            try{Manager.RunChecks();}catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
        }
    }
    sealed partial class Manager {
        static void Check(bool ok,string msg){
            if(!ok)throw new Exception(msg);
            Console.WriteLine("PASS  "+msg);
        }
        static void ShowForTests(Manager x){
            x.ShowInTaskbar=false;x.StartPosition=FormStartPosition.Manual;
            x.Location=new Point(-18000,-18000);x.Show();x.Refresh();
        }
        static void Preview(Manager x,string name){
            x.Refresh();
            using(var img=new Bitmap(x.Width,x.Height)){
                x.DrawToBitmap(img,new Rectangle(Point.Empty,x.Size));
                img.Save(Path.Combine(Application.StartupPath,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        internal static void RunChecks(){
            var dir=Path.Combine(Application.StartupPath,"test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var expectedRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tyler's Roblox Account Manager");
            Check(Root==expectedRoot,"per-user data folder uses the current app name");
            string title="Example public experience";
            Check(RobloxNames.Clean("  Example\tpublic \nexperience ")==title,"title normalization");
            
            Check(RobloxNames.Title(42,Encoding.UTF8.GetBytes("{\"data\":[{\"id\":42,\"name\":\"Test \\u0026 Fun\"}]}"))=="Test & Fun","JSON name decoding");
            try{RobloxNames.Title(77,Encoding.UTF8.GetBytes("{\"data\":[{\"id\":42,\"name\":\"Test\"}]}"));throw new Exception("Wrong ID accepted");}catch(InvalidDataException){Check(true,"mismatched IDs rejected");}
            string[] testNames={"Flood Escape 2","Work at a Pizza Place","Tower of Hell","Natural Disaster Survival","Epic Minigames","Doors","Murder Mystery 2"};
            long[] testIds={738339342,192800,1962086868,189707,277751860,6516141723,142823291};
            using(var x=new Manager(dir,true)){
                ShowForTests(x);
                Check(!x.join.Enabled && !x.save.Enabled,"empty state");
                x.lookup=n=>Task.FromResult(n==6589932674L ? title : testNames[Array.IndexOf(testIds,n)]);
                x.place.Text="https://www.roblox.com/games/6589932674/Game?ref=public";
                x.save.PerformClick();
                Check(x.games.Items.Count==1 && x.Selected.Name==title && x.place.Text=="6589932674","public link save");
                x.save.PerformClick();
                Check(x.games.Items.Count==1,"deduplicate");
                foreach(long id in testIds){x.place.Text=id.ToString();x.save.PerformClick();}
                Check(x.games.Items.Count==8 && x.games.PreferredHeight>x.games.Height,"scrollable games");
                x.games.SelectedIndex=2;
                Check(x.place.Text==testIds[4].ToString(),"list selection fills place field");
                ProcessStartInfo sent=null;
                x.open=(a,info)=>sent=info;
                x.join.PerformClick();
                Check(sent!=null && sent.FileName.EndsWith("msedge.exe") && sent.Arguments.Contains("--user-data-dir=\"" + Path.Combine(expectedRoot,"Browser","Slot01") + "\"") && sent.Arguments.Contains("/games/277751860/-") && !sent.Arguments.Contains("--new-window"),"Join Game opens Main Edge game tab");
                x.profiles.SelectedIndex=1;x.join.PerformClick();
                Check(sent.Arguments.Contains("--user-data-dir=\"" + Path.Combine(expectedRoot,"Browser","Slot02") + "\"") && sent.Arguments.Contains("/games/277751860/-"),"Alt uses its own Edge profile");
                x.library.Rename(1,"Alt 2");
                x.games.TopIndex=0;
                Preview(x,"list");
            }
            var renamed=dir+"-renamed";
            Directory.Move(dir,renamed);
            dir=renamed;
            using(var x=new Manager(dir,true)){
                ShowForTests(x);
                Check(x.games.Items.Count==8 && x.Selected.Name=="Epic Minigames" && x.library.Slots[1].Alias=="Alt 2","selected ID, titles and aliases survive folder rename and restart");
                x.lookup=id=>{throw new System.Net.Http.HttpRequestException();};
                x.place.Text="1818"; x.save.PerformClick();
                Check(x.Selected.PlaceID==1818 && x.join.Enabled && x.Selected.Name=="","lookup failure still allows join");
                x.lookup=id=>Task.FromResult("Restored name");x.save.PerformClick();
                Check(x.Selected.Name=="Restored name" && x.games.Items.Count==9,"retry name without duplicate");
                var pending=new TaskCompletionSource<string>();
                x.lookup=id=>pending.Task;x.place.Text="555";x.save.PerformClick();
                x.games.SelectedIndex=1;
                pending.SetResult("Delayed response");Application.DoEvents();
                Check(x.Selected.PlaceID==1818 && x.library.Games[0].Name=="Delayed response","late result does not change selection");
                x.library.Remove(x.Selected);x.RenderList();Check(!x.library.Games.Any(g=>g.PlaceID==1818),"remove just one game");
            }
            foreach(string invalid in new[]{"0","-32","https://other.example/games/12","https://www.roblox.com/games/111?privateServerLinkCode=test","123 & calc"}){
                try{FavoriteGame.Parse(invalid);throw new Exception("Bad ID accepted");}catch(FormatException){Check(true,"reject invalid or private link");}
            }
            foreach (string id in new[]{"189707","6589932674"}) {
                string fixture=Directory.CreateDirectory(Path.Combine(dir,"import-"+id)).FullName;
                string original=Path.Combine(fixture,"slots.txt");
                var lines=new[]{id}.Concat(Enumerable.Range(1,10).Select(i=>"Sample "+i)).ToArray();
                File.WriteAllLines(original,lines);
                var migrated=new Library(fixture);
                Check(migrated.Games.Count==1 && migrated.Selected.ToString()==id &&
                      migrated.Slots.Select(a=>a.Alias).SequenceEqual(lines.Skip(1)) &&
                      File.ReadAllLines(original).SequenceEqual(lines),
                      "legacy import preserves ID and aliases");
            }
        }
    }
}
#endif
