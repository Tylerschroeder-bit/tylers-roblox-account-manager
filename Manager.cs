// Tyler's Roblox Account Manager. Local modification of ic3w0lf22/Roblox-Account-Manager,
// commit 73a291ef3ba4834a9738cbce47f02f3b3b31c3b5. See REVIEW.md and LICENSE.txt.
// Modified 2026-12-18. GPL-3.0. Only the small sections identified below are derived from upstream.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
[assembly: AssemblyTitle("Tyler's Roblox Account Manager")]
[assembly: AssemblyDescription("Saved Roblox games and local Edge profiles")]
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

namespace RBX_Alt_Manager {
    // Classes/GameClass.cs and GameControl.cs. Local-only favorite and place link.
    sealed class FavoriteGame {
        public string Name;
        public long PlaceID;
        public FavoriteGame(string Name, long PlaceID) {
            this.Name = Name;
            this.PlaceID = PlaceID;
        }
        public string Description {get{return Name+"   "+PlaceID.ToString(CultureInfo.InvariantCulture);}}
        public string Page {
            get { return 
                "https://www.roblox.com/games/" + PlaceID.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/-"; }
        }
        public static FavoriteGame Parse(string input) {
            string text = input.Trim();
            if (text.Length == 0) throw new FormatException("Enter a Place ID.");
            if (text.Length > 2048) throw new FormatException("The place link is too long.");
            Match m = Regex.Match(text, @"\A(?:https://(?:www\.)?roblox\.com/games/)?([0-9]{1,19})(?:/[A-Za-z0-9_.~-]*)?/?(?:[?#][^\s]*)?\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            long id;
            if (!m.Success || !long.TryParse(m.Groups[1].Value, out id) || id <= 0)
                throw new FormatException("Use the numeric Place ID or a https://www.roblox.com/games/… link.");
            if (Regex.IsMatch(text,@"[?&](?:privateServer[^=&]*|accessCode|linkCode|gameInstanceId)=",RegexOptions.IgnoreCase))
                throw new FormatException("Open private invitations directly in the correct Edge window. Use the public game page here.");
            return new FavoriteGame("", id);
        }
    }

    // Classes/Account.cs. An account here is a browser slot, with no Roblox credentials.
    sealed class Account {
        public readonly int Slot;
        public string Alias;
        public Account(int slot, string alias) {
            if (slot < 1 || slot > 10) throw new ArgumentOutOfRangeException("slot");
            Slot = slot;
            Alias = Clean(alias);
        }
        public static string Clean(string name) {
            var s = new string((name ?? "").Where(c => !char.IsControl(c)).Take(32).ToArray()).Trim();
            return s.Length == 0 ? "Profile" : s;
        }
        public override string ToString() { return Slot.ToString("00") + "    " + Alias; }
        public string Profile { get {return Path.Combine(Manager.Root, "Browser", "Slot" + Slot.ToString("00"));} }
        public ProcessStartInfo Browser(string page) {
            string edge = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles }
                .Select(f => Environment.GetFolderPath(f)).Where(Path.IsPathRooted)
                .Select(p => Path.Combine(p, @"Microsoft\Edge\Application\msedge.exe")).FirstOrDefault(File.Exists);
            if (edge == null) throw new FileNotFoundException("Microsoft Edge was not found in Program Files.");
            if (!Regex.IsMatch(page, @"\Ahttps://www\.roblox\.com/games/[0-9]+/-\z") ||
                !Path.IsPathRooted(Profile) || Profile.Contains("\"")) throw new ArgumentException("Unexpected profile or page.");
            return new ProcessStartInfo(edge, "--user-data-dir=\"" + Profile + "\" \"" + page + "\"") {
                UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(edge)
            };
        }
    }


    static class Natives {
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    }

    static class Client {
        public static int Count() {
            int session, total = 0;
            using (var me = Process.GetCurrentProcess()) session = me.SessionId;
            foreach (var p in Process.GetProcessesByName("RobloxPlayerBeta")) using (p) {
                try { if (p.SessionId == session) total++; }
                catch (InvalidOperationException) {} catch (System.ComponentModel.Win32Exception) {}
            }
            return total;
        }
    }


    static class RobloxNames {
        [DataContract] sealed class Place {
            [DataMember(Name="universeId")] public long UniverseId {get;set;}
        }
        [DataContract] sealed class Games {
            [DataMember(Name="data")] public Experience[] Items {get;set;}
        }
        [DataContract] sealed class Experience {
            [DataMember(Name="id")] public long Id {get;set;}
            [DataMember(Name="name")] public string Name {get;set;}
        }
        static T Read<T>(byte[] bytes) {
            using(var stream=new MemoryStream(bytes))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }
        public static string Clean(string name) {
            return Regex.Replace(name ?? "",@"[\p{Cc}\p{Zl}\p{Zp}\s]+"," ").Trim();
        }
        internal static string Title(long universe,byte[] bytes){
            var payload=Read<Games>(bytes);
            var row=payload==null || payload.Items==null ? null :
                payload.Items.FirstOrDefault(x=>x!=null && x.Id==universe);
            string title=Clean(row==null ? "" : row.Name);
            if(title.Length==0 || title.Length>512)throw new InvalidDataException("Game name unavailable.");
            return title;
        }
        public static async Task<string> Fetch(long place) {
            if(place<=0)throw new ArgumentOutOfRangeException("place");
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            using(var handler=new HttpClientHandler {UseCookies=false,AllowAutoRedirect=false,UseDefaultCredentials=false})
            using(var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(8),MaxResponseContentBufferSize=262144}){
                var p=Read<Place>(await client.GetByteArrayAsync("https://apis.roblox.com/universes/v1/places/"+
                    place.ToString(CultureInfo.InvariantCulture)+"/universe"));
                if(p==null || p.UniverseId<=0)throw new InvalidDataException("Place unavailable.");
                return Title(p.UniverseId,await client.GetByteArrayAsync("https://games.roblox.com/v1/games?universeIds="+
                    p.UniverseId.ToString(CultureInfo.InvariantCulture)));
            }
        }
    }

    sealed class Library {
        readonly string settings, file;
        public readonly Account[] Slots=new Account[10];
        public readonly List<FavoriteGame> Games=new List<FavoriteGame>();
        public long Selected;
        public Library(string directory){
            settings=Path.Combine(directory,"slots.txt");
            file=Path.Combine(directory,"games.tsv");
            string[] lines=ReadLines(settings,4096);
            if(lines.Length>11)throw new InvalidDataException("Unexpected profile format.");
            for(int i=0;i<Slots.Length;i++){
                string name=lines.Length>i+1?lines[i+1]:(i==0?"Main":i==1?"Alt":"Profile "+(i+1));
                Slots[i]=new Account(i+1,name);
            }
            if(File.Exists(file)){
                string[] data=ReadLines(file,4*1024*1024);
                if(data.Length==0 || !long.TryParse(data[0],out Selected))throw new InvalidDataException("Invalid saved games.");
                var seen=new HashSet<long>();
                foreach(var line in data.Skip(1)){
                    string[] fields=line.Split('\t');
                    long id;
                    if(fields.Length!=2 || !long.TryParse(fields[0],out id) || id<=0 || !seen.Add(id))
                        throw new InvalidDataException("Invalid saved game.");
                    Games.Add(new FavoriteGame(RobloxNames.Clean(fields[1]),id));
                }
                if(!seen.Contains(Selected))Selected=Games.Count==0?0:Games[0].PlaceID;
            }else if(lines.Length>0 && !String.IsNullOrWhiteSpace(lines[0])){
                Selected=FavoriteGame.Parse(lines[0]).PlaceID;
                Games.Add(new FavoriteGame("",Selected));
                Save();
            }
        }
        static string[] ReadLines(string path,int maximum){
            if(!File.Exists(path))return new string[0];
            if(new FileInfo(path).Length>maximum)throw new InvalidDataException("Unexpected settings size.");
            return File.ReadAllLines(path);
        }
        static void Write(string path,IEnumerable<string> lines,int limit){
            string dir=Path.GetDirectoryName(path);
            Directory.CreateDirectory(dir);
            string temp=Path.Combine(dir,Path.GetRandomFileName());
            try{
                File.WriteAllLines(temp,lines.ToArray(),Encoding.UTF8);
                if(new FileInfo(temp).Length>limit)throw new IOException("Settings file too large.");
                if(File.Exists(path))File.Replace(temp,path,null);
                else File.Move(temp,path);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public void Save(){
            Write(file,new[]{Selected.ToString(CultureInfo.InvariantCulture)}.Concat(
                Games.Select(g=>g.PlaceID.ToString(CultureInfo.InvariantCulture)+"\t"+g.Name)),4*1024*1024);
        }
        public void Rename(int index,string name){
            string clean=Account.Clean(name);
            Write(settings,new[]{Selected==0?"":Selected.ToString(CultureInfo.InvariantCulture)}
                .Concat(Slots.Select((x,i)=>i==index?clean:x.Alias)),4096);
            Slots[index].Alias=clean;
        }
        public FavoriteGame Choose(long id,bool add){
            var game=Games.Find(g=>g.PlaceID==id);
            if(game!=null && Selected==id)return game;
            long prior=Selected;
            bool fresh=game==null;
            if(fresh){
                if(!add)throw new InvalidOperationException("Save or select a game first.");
                game=new FavoriteGame("",id);
                Games.Insert(0,game);
            }
            Selected=id;
            try{Save();}
            catch{Selected=prior;if(fresh)Games.Remove(game);throw;}
            return game;
        }
        public void Remove(FavoriteGame game){
            int index=Games.IndexOf(game);
            if(index<0)return;
            long prior=Selected;
            Games.RemoveAt(index);
            if(game.PlaceID==Selected)Selected=Games.Count==0?0:Games[Math.Min(index,Games.Count-1)].PlaceID;
            try{Save();}catch{Games.Insert(index,game);Selected=prior;throw;}
        }
    }

    // AccountManager.cs UpdateMultiRoblox, opt-in, session only. Never takes
    // ownership from another app, closes another process's handles or patches Roblox.
    sealed class PairMode : IDisposable {
        Mutex owned;
        public bool Active { get { return owned != null; } }
        public void Enable() {
            if(Active) return;
            if(Client.Count() > 0) throw new InvalidOperationException("Close Roblox in this Windows session first.");
            bool created;
            var m = new Mutex(true, "ROBLOX_singletonMutex", out created);
            if(!created) {m.Dispose();throw new InvalidOperationException("The session is already in use. Leave multi-client off.");}
            owned = m;
        }
        public void Dispose() {
            if(owned == null) return;
            try { owned.ReleaseMutex(); } finally { owned.Dispose(); owned = null; }
        }
    }



    sealed partial class Manager : Form {
        internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tyler's Roblox Account Manager");
        readonly Library library;
        readonly PairMode pair=new PairMode();
        readonly ComboBox profiles=new ComboBox();
        readonly TextBox place=new TextBox();
        readonly ListBox games=new ListBox();
        readonly CheckBox multi=new CheckBox();
        readonly Button join,save;
        readonly HashSet<FavoriteGame> working=new HashSet<FavoriteGame>();
        static readonly Color Ink=Color.FromArgb(23,43,67),Soft=Color.FromArgb(74,94,118),Blue=Color.FromArgb(22,81,185);
        bool rendering;
        Func<long,Task<string>> lookup=RobloxNames.Fetch;
        Action<Account,ProcessStartInfo> open=(account,info)=>{
            Directory.CreateDirectory(account.Profile);
            using(var process=Process.Start(info)){}
        };
        FavoriteGame Selected {get{return games.SelectedItem as FavoriteGame;}}
        public Manager():this(Root,false){}
        internal Manager(string dir,bool preview){
            library=new Library(dir);
            Text="Tyler's Roblox Account Manager";
            AutoScaleDimensions=new SizeF(96,96);
            AutoScaleMode=AutoScaleMode.Dpi;
            Font=new Font("Segoe UI",10);
            BackColor=Color.FromArgb(239,244,249);ForeColor=Ink;
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(604,478);
            var top=Block(14,14,576,323,Color.White);
            Caption(top,"Games",17,9,250,33,15,true,Ink);
            Caption(top,"Place ID or public Roblox game link",19,46,520,22,9,true,Soft);
            place.AccessibleName="Place ID or public Roblox game link";
            place.MaxLength=2048;place.SetBounds(20,75,388,29);top.Controls.Add(place);
            save=ButtonAt(top,"Save Game",420,70,136,SaveGame);
            place.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;if(save.Enabled)TryAction(SaveGame);}};
            place.TextChanged+=(s,e)=>{if(!rendering){UpdateButtons(); games.Invalidate();}};
            games.AccessibleName="Saved games";games.DisplayMember="Description";
            games.DrawMode=DrawMode.OwnerDrawFixed;games.BorderStyle=BorderStyle.None;
            games.IntegralHeight=false;games.ItemHeight=37;games.SetBounds(20,119,536,185);
            games.BackColor=Color.FromArgb(247,249,252);games.ForeColor=Ink;
            games.DrawItem+=PaintGame;
            games.SelectedIndexChanged+=(s,e)=>{if(!rendering && Selected!=null)TryAction(SelectGame);};
            games.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left && games.IndexFromPoint(e.Location)>=0 && Selected!=null)TryAction(SelectGame);};
            games.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Delete){e.Handled=true;TryAction(RemoveGame);}};
            games.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right){int i=games.IndexFromPoint(e.Location);if(i>=0)games.SelectedIndex=i;}};
            games.ContextMenuStrip=new ContextMenuStrip();
            games.ContextMenuStrip.Items.Add("Refresh name",null,(s,e)=>{if(Selected!=null)RequestName(Selected);});
            games.ContextMenuStrip.Items.Add("Remove game",null,(s,e)=>TryAction(RemoveGame));
            games.ContextMenuStrip.Opening+=(s,e)=>e.Cancel=Selected==null;
            top.Controls.Add(games);

            var bottom=Block(14,350,576,114,Color.White);
            Caption(bottom,"Account",17,9,250,33,15,true,Ink);
            multi.Text="Multi-client";multi.AutoCheck=false;multi.SetBounds(439,14,122,26);
            multi.Click+=(s,e)=>TryAction(Toggle);bottom.Controls.Add(multi);
            profiles.AccessibleName="Account";profiles.DropDownStyle=ComboBoxStyle.DropDownList;
            profiles.SetBounds(20,57,335,29);
            profiles.Items.AddRange(library.Slots);profiles.SelectedIndex=0;
            profiles.ContextMenuStrip=new ContextMenuStrip();
            profiles.ContextMenuStrip.Items.Add("Rename account",null,(s,e)=>TryAction(RenameAccount));
            profiles.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F2){e.Handled=true;TryAction(RenameAccount);}};
            bottom.Controls.Add(profiles);
            join=ButtonAt(bottom,"Join Game",369,52,187,Join,true);
            RenderList();
            if(!preview)Shown+=async(s,e)=>{
                foreach(var game in library.Games.Where(g=>g.Name.Length==0).ToArray()){
                    if(IsDisposed || Disposing)break;
                    if(library.Games.Contains(game))await LoadName(game);
                }
            };
        }
        static string Number(long id){return id.ToString(CultureInfo.InvariantCulture);}
        void PaintGame(object sender,DrawItemEventArgs e){
            if(e.Index<0 || e.Index>=games.Items.Count)return;
            var game=(FavoriteGame)games.Items[e.Index];
            bool selected=(e.State&DrawItemState.Selected)!=0 && join!=null && join.Enabled;
            Rectangle box=e.Bounds;
            using(var fill=new SolidBrush(selected?Color.FromArgb(221,235,255):games.BackColor))e.Graphics.FillRectangle(fill,box);
            int pad=Math.Max(9,box.Height/3);
            if(selected)using(var stripe=new SolidBrush(Blue))e.Graphics.FillRectangle(stripe,box.X,box.Y,3,box.Height);
            string digits=Number(game.PlaceID);
            string text=game.Name.Length>0?game.Name:working.Contains(game)?"Looking up name…":"Name unavailable";
            int numberWidth=TextRenderer.MeasureText(digits,e.Font).Width+4;
            var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(e.Graphics,text,e.Font,new Rectangle(box.X+pad,box.Y,Math.Max(10,box.Width-numberWidth-pad*3),box.Height),selected?Blue:Ink,flags);
            TextRenderer.DrawText(e.Graphics,digits,e.Font,new Rectangle(box.Right-numberWidth-pad,box.Y,numberWidth,box.Height),selected?Blue:Soft,flags|TextFormatFlags.Right);
            if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
        }
        void UpdateButtons(){
            save.Enabled=!String.IsNullOrWhiteSpace(place.Text);
            join.Enabled=Selected!=null && place.Text.Trim()==Number(Selected.PlaceID);
        }
        void RenderList(){
            rendering=true;games.BeginUpdate();
            try{
                games.Items.Clear();games.Items.AddRange(library.Games.ToArray());
                games.SelectedIndex=library.Games.FindIndex(g=>g.PlaceID==library.Selected);
                place.Text=Selected==null?"":Number(Selected.PlaceID);
                UpdateButtons();
            }finally{rendering=false;games.EndUpdate();}
        }
        void SelectGame(){
            var game=Selected;
            try{library.Choose(game.PlaceID,false);}catch{RenderList();throw;}
            place.Text=Number(game.PlaceID);UpdateButtons();games.Invalidate();
        }
        void SaveGame(){
            var parsed=FavoriteGame.Parse(place.Text);
            var game=library.Choose(parsed.PlaceID,true);
            RenderList();RequestName(game);
        }
        async void RequestName(FavoriteGame game){await LoadName(game);}
        async Task LoadName(FavoriteGame game){
            if(!working.Add(game))return;
            games.Invalidate();
            try{
                string name;
                try{name=await lookup(game.PlaceID);}
                catch(HttpRequestException){return;}
                catch(TaskCanceledException){return;}
                catch(InvalidDataException){return;}
                catch(SerializationException){return;}
                catch(System.Xml.XmlException){return;}
                if(IsDisposed || Disposing || !library.Games.Contains(game) || game.Name==name)return;
                game.Name=name;library.Save();
            }catch(Exception ex){if(!IsDisposed && !Disposing)Error(ex);}
            finally{working.Remove(game);if(!IsDisposed && !Disposing)games.Invalidate();}
        }
        void RemoveGame(){
            if(Selected==null)return;
            if(MessageBox.Show(this,"Remove "+(Selected.Name.Length>0?Selected.Name:Number(Selected.PlaceID))+" from saved games?",
                Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            library.Remove(Selected);RenderList();
        }
        void Join(){
            if(Selected==null || !join.Enabled)return;
            Account account=library.Slots[profiles.SelectedIndex];
            var info=account.Browser(Selected.Page);
            open(account,info);
        }
        void RenameAccount(){
            int i=profiles.SelectedIndex;
            using(var dialog=new Form{Text="Rename account",Font=Font,StartPosition=FormStartPosition.CenterParent,
                FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,ClientSize=new Size(342,112)}){
                var field=new TextBox{Text=library.Slots[i].Alias,MaxLength=32};field.SetBounds(15,15,312,28);dialog.Controls.Add(field);
                var done=new Button{Text="Save",DialogResult=DialogResult.OK};done.SetBounds(222,58,105,35);dialog.Controls.Add(done);dialog.AcceptButton=done;
                if(dialog.ShowDialog(this)==DialogResult.OK){
                    library.Rename(i,field.Text);profiles.Items[i]=library.Slots[i];profiles.SelectedIndex=i;
                }
            }
        }
        void TryAction(Action work){try{work();}catch(Exception ex){Error(ex);}}
        void Error(Exception ex){MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}

        Panel Block(int x,int y,int width,int height,Color color) {
            var p=new Panel {BackColor=color};p.SetBounds(x,y,width,height);Controls.Add(p);return p;
        }
        static Label Caption(Control parent,string text,int x,int y,int width,int height,float size,bool bold,Color color) {
            var l=new Label {Text=text,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,
                UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft};
            l.SetBounds(x,y,width,height);parent.Controls.Add(l);return l;
        }
        Button ButtonAt(Control parent,string text,int x,int y,int width,Action action,bool primary=false) {
            var b=new Button {Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?Blue:Color.FromArgb(229,239,250),
                ForeColor=primary?Color.White:Ink,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,width,35);parent.Controls.Add(b);
            b.Click += (s,e) => TryAction(action);return b;
        }

        void Toggle(){
            if(pair.Active){pair.Dispose();multi.Checked=false;return;}
            if(MessageBox.Show(this,"This optional upstream mode uses a Windows session mutex. Roblox may reject multiple clients or flag their use. It is not required for one client.\n\nOnly continue if allowed. Keep this manager open until both clients close. Enable for this session?",
                "Multi-client",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            pair.Enable();multi.Checked=pair.Active;
        }

        protected override void Dispose(bool disposing){
            if(disposing){pair.Dispose();}
            base.Dispose(disposing);
        }
    }

    static class Program {
        [STAThread] static void Main(string[] args) {
            Natives.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#if REVIEW_TESTS
            if(args.Length==1 && args[0]=="--test") { Tests.Run(); return; }
#endif
            using(var singleton=new Mutex(false,@"Local\TylersRobloxAccountManager-530fdf35-a459-44a0-821d-538786cbc513")) {
                bool ok;
                try {ok=singleton.WaitOne(0);}catch(AbandonedMutexException){ok=true;}
                if(!ok) {MessageBox.Show("Tyler's Roblox Account Manager is already open in this session.");return;}
                try {using(var frm=new Manager()) Application.Run(frm);}
                catch(Exception ex){MessageBox.Show(ex.Message,"Tyler's Roblox Account Manager",MessageBoxButtons.OK,MessageBoxIcon.Warning);} finally {singleton.ReleaseMutex();}
            }
        }
    }
}
