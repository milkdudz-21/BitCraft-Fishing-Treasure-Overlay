using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using System.Drawing;
using System.Windows.Forms;
using System.Text.Json;

internal static class Program {
 [STAThread] static void Main() { ApplicationConfiguration.Initialize(); Application.Run(new MapWindow()); }
}
internal sealed class Preferences {
 public int X {get;set;} = -1; public int Y {get;set;} = -1;
 public int Width {get;set;} = 460; public int Height {get;set;} = 520;
 public int LargeWidth {get;set;} = 850; public int LargeHeight {get;set;} = 700;
 public int SmallWidth {get;set;} = 460; public int SmallHeight {get;set;} = 520;
 public bool TrimHeader {get;set;} = true;
 public int Region {get;set;}=12; public long ResourceId {get;set;}=4110002; public bool MinimalHud {get;set;} public bool SmartZoom {get;set;}=true; public bool AutoCenter {get;set;} = true; public bool Compact {get;set;} = true; public bool Pinned {get;set;} = true;
 public string PlayerName {get;set;} = "";
 public string PlayerId {get;set;} = "";
 public double Opacity {get;set;} = 1;
}
internal sealed class MapWindow : Form {
 private readonly WebView2 map = new() { Dock = DockStyle.Fill };
 private readonly ContextMenuStrip menu = new();
 private readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BitCraftFishingTreasure");
 private readonly Preferences prefs;
 private ToolStripMenuItem mode = null!, pin = null!;
 private bool ready;
 private int windTo=-2,windGain=40;
 private void ChooseWind(){
   if(dialogOpen)return;
   using var d=new WindDialog(windTo,windGain);
   if(ShowOverlayDialog(d,d.Bearing)!=DialogResult.OK)return;
   windTo=d.Direction;windGain=(int)d.Boost.Value;
   Text=Caption;ApplyCenter();
 }
 private bool trimHeader;
 private readonly Button playerButton = new() { AutoSize=true };
 private void UpdatePlayerLabel() => playerButton.Text = string.IsNullOrEmpty(prefs.PlayerId) ? "Add player" : "Player: " + (string.IsNullOrEmpty(prefs.PlayerName) ? prefs.PlayerId : prefs.PlayerName);

 private bool loadingCatalog;
 private readonly Dictionary<string,Label> statusLabels = new();
 private readonly DarkTabs tabs = new() { Dock=DockStyle.Top, Height=76, Multiline=true };
 private readonly Dictionary<string,ComboBox> selectors = new();
 private record Resource(long Id,string Name,int Tier,string Tag) { public override string ToString()=> Name.Equals("Lost Shipment",StringComparison.OrdinalIgnoreCase) ? "Sailing Lv 20 — Lost Shipment" : Name.Equals("Lost Treasure",StringComparison.OrdinalIgnoreCase) ? "Sailing Lv 50 — Lost Treasure" : $"T{Tier} — {Name}"; }
 private readonly List<Resource> catalog = new();
    private static List<Resource> ParseCatalog(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<Resource>();
        foreach (var r in doc.RootElement.GetProperty("resources").EnumerateArray())
        {
            if (!r.TryGetProperty("id", out var id) || !long.TryParse(id.ToString(), out var n) || !r.TryGetProperty("name", out var name)) continue;
            int tier = 0; if (r.TryGetProperty("tier", out var t)) int.TryParse(t.ToString(), out tier);
            var item = new Resource(n, name.ToString(), tier, r.TryGetProperty("tag", out var tag) ? tag.ToString() : "");
            if (Category(item) != "") list.Add(item);
        }
        if (!list.Any(x => Category(x) == "Ocean")) throw new InvalidDataException("Missing ocean resources");
        return list;
    }
    private void FindResource()
    {
        using var dialog = new Form { Text = $"Search R{prefs.Region} • Fish & treasure", StartPosition = FormStartPosition.CenterParent,
            MinimumSize = new(320,280), Size = new(Math.Clamp(Width,350,560),380), ShowInTaskbar = false,
            BackColor = Color.FromArgb(21,38,47), Padding = new Padding(8), TopMost = TopMost };
        var query = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Name, tier or category • e.g. t3 ocean" };
        var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None,
            BackColor = dialog.BackColor, ForeColor = Color.White, HorizontalScrollbar = true };
        var track = new Button { ForeColor=Color.White, BackColor=Color.Teal };
        track.Dock = DockStyle.Bottom; track.Height = 34;
        dialog.Controls.AddRange(new Control[] {list, query, track});Theme.Window(dialog);
        dialog.AcceptButton = track;
        void UpdateResults()
        {
            var terms = query.Text.Replace("nectro","centro",StringComparison.OrdinalIgnoreCase).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            list.BeginUpdate(); list.Items.Clear();
            foreach(var r in catalog.OrderBy(Category).ThenBy(x=>x.Tier).ThenBy(x=>x.Name))
            {
                var label = $"{Category(r)}  ·  {r}";
                var searchable = $"{label} {r.Name} {r.Tag}";
                if (terms.All(x=>searchable.Contains(x,StringComparison.OrdinalIgnoreCase)))
                    list.Items.Add(new SearchHit(r.Id,label));
            }
            if (list.Items.Count>0) list.SelectedIndex = 0;
            track.Enabled = list.Items.Count>0;
            track.Text = track.Enabled ? $"Show on map  ·  {list.Items.Count} matches" : "No matches";
            list.EndUpdate();
        }
        query.TextChanged += (_,_)=>UpdateResults();
        query.KeyDown += (_,e)=> {
            if ((e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) && list.Items.Count>0) {
                list.SelectedIndex = Math.Clamp(list.SelectedIndex+(e.KeyCode==Keys.Down?1:-1),0,list.Items.Count-1);
                e.SuppressKeyPress=true;
            }
        };
        dialog.KeyPreview=true;
        dialog.KeyDown += (_,e)=> { if(e.KeyCode==Keys.Escape) dialog.Close(); };
        track.Click += (_,_)=>dialog.DialogResult=DialogResult.OK;
        list.DoubleClick += (_,_)=>track.PerformClick();
        UpdateResults();
        if (ShowOverlayDialog(dialog,query)==DialogResult.OK && list.SelectedItem is SearchHit hit) SelectHit(hit.Id);
    }
    private record SearchHit(long Id,string Label) { public override string ToString()=>Label; }

 private bool syncing;
 private void SelectHit(long id){
  var r=catalog.FirstOrDefault(x=>x.Id==id);
  if(r==null)return;
  var box=selectors[Category(r)];
  syncing=true;
  tabs.SelectedTab=(TabPage)box.Parent!;
  box.SelectedItem=r;
  syncing=false;
  if(ready) NavigateResource(id);
 }
 private void FillTabs(string status){
  syncing=true;
  foreach(var pair in selectors){
   var box=pair.Value;
   var id=(box.SelectedItem as Resource)?.Id??4110002;
   box.BeginUpdate();box.Items.Clear();
   foreach(var r in catalog.Where(r=>Category(r)==pair.Key).OrderBy(r=>r.Tier).ThenBy(r=>r.Name)) box.Items.Add(r);
   box.SelectedItem=box.Items.Cast<Resource>().FirstOrDefault(x=>x.Id==id)??box.Items.Cast<Resource>().FirstOrDefault();
   box.EndUpdate();
   statusLabels[pair.Key].Text=$"R{prefs.Region} • {box.Items.Count} entries • {status}";
  }
  syncing=false;
 }
 private async Task LoadCatalog(){
  if(loadingCatalog)return;
  loadingCatalog=true;
  try{
   using var client=new System.Net.Http.HttpClient{Timeout=TimeSpan.FromSeconds(20)};
   client.DefaultRequestHeaders.UserAgent.ParseAdd("BitCraftFishingTreasure/2.8.0");
   var updated=ParseCatalog(await client.GetStringAsync("https://bitjita.com/api/resources")).UnionBy(catalog,x=>x.Id).ToList();
   if(IsDisposed||Disposing)return;
   catalog.Clear();catalog.AddRange(updated);FillTabs("BitJita updated");
  }catch{if(!IsDisposed&&!Disposing)FillTabs("Local list • retry via F10");}
  finally{loadingCatalog=false;}
 }
 private static string Category(Resource r) {
  var n=(r.Name+" "+r.Tag).ToLowerInvariant();
  if(r.Name.Trim().Equals("Lost Shipment",StringComparison.OrdinalIgnoreCase))return "Lost Shipment";
  if(r.Name.Trim().Equals("Lost Treasure",StringComparison.OrdinalIgnoreCase))return "Lost Treasure";
  if(n.Contains("treasure")||n.Contains("shipment")||n.Contains("chest"))return "";
  if(System.Text.RegularExpressions.Regex.IsMatch(n, @"\bbait[\s-]*fish\b"))return "Baitfish";
  if(n.Contains("ocean fish"))return "Ocean";
  if(n.Contains("lake fish"))return "Lake";
  if(n.Contains("fish")||n.Contains("school of")||n.Contains(" pod")||n.Contains("lobster"))return "Other";
  return "";
 }
 private void SetupTabs() {
  foreach(var name in new[]{"Ocean","Lake","Baitfish","Other","Lost Shipment","Lost Treasure"}) {
   var page=new TabPage(name); var combo=new DarkCombo {Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
   var info=new Label {Dock=DockStyle.Bottom,Text="Region • select a resource",Height=20};
   page.UseVisualStyleBackColor=false;page.BackColor=Theme.Panel;info.ForeColor=Theme.Muted;info.TextAlign=ContentAlignment.MiddleLeft;Theme.Selector(combo);page.Controls.Add(combo);page.Controls.Add(info);tabs.TabPages.Add(page);selectors[name]=combo;statusLabels[name]=info;
   combo.SelectedIndexChanged+=(_,_)=>{if(ready && !syncing && combo.SelectedItem is Resource r) {
    var current=map.Source?.Fragment??""; var pos=current.Split('&')[0]; if(!System.Text.RegularExpressions.Regex.IsMatch(pos,@"^#[-\d.]+/[-\d.]+/[-\d.]+$"))pos="#1.2/6482/3441";
    NavigateResource(r.Id);
   }};
  }
  tabs.SelectedIndexChanged+=(_,_)=>{ if(!ready || syncing || tabs.SelectedTab is null) return; var name=tabs.SelectedTab.Text; var combo=selectors[name]; if(combo.SelectedItem is Resource r) { var pos=(map.Source?.Fragment??"").Split('&')[0]; if(!System.Text.RegularExpressions.Regex.IsMatch(pos,@"^#[-\d.]+/[-\d.]+/[-\d.]+$"))pos="#1.2/6482/3441"; NavigateResource(r.Id); } };
  Controls.Add(tabs);tabs.BringToFront();
  tabs.Resize+=(_,_)=>{var h=54+tabs.RowCount*tabs.ItemSize.Height;if(tabs.Height!=h)tabs.Height=h;};
  using var reader=new StreamReader(typeof(MapWindow).Assembly.GetManifestResourceStream("Fallback.json")!);
  catalog.AddRange(ParseCatalog(reader.ReadToEnd()));FillTabs("Local list");
 }

 private static readonly int[] Regions={7,8,9,12,13,14,17,18,19};

 private string Caption=>$"Fishing & Treasure v2.8.0 — Region {prefs.Region}"+(windTo==-2?"   •   Auto wind":windTo<0?"":$"   •   Wind to {windTo}°");
 private string RegionUrl => "https://bitjita.com/map"+new Uri(DalenUrl).Fragment.Split("&res=")[0]+"&res="+prefs.ResourceId+"&r="+prefs.Region;
 private void UpdateRegion(int region){
   if(!Regions.Contains(region)||region==prefs.Region)return;
   prefs.Region=region;

   Text=Caption;
   foreach(var label in statusLabels.Values)
     label.Text=System.Text.RegularExpressions.Regex.Replace(label.Text,@"^R\d+", $"R{region}");
   SavePreferences();

 }

 public MapWindow() {
   Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  prefs = LoadPreferences(); if(!Regions.Contains(prefs.Region))prefs.Region=12;  trimHeader = true; prefs.TrimHeader = true; Text = Caption; MinimumSize = new(340,320);
  StartPosition = FormStartPosition.CenterScreen; Size = new(Math.Clamp(prefs.Width,340,3000),Math.Clamp(prefs.Height,320,2200));
  var saved = new Rectangle(prefs.X,prefs.Y,Width,Height);
  if (Screen.AllScreens.Any(s => Rectangle.Intersect(s.WorkingArea,saved).Width >= 100 && Rectangle.Intersect(s.WorkingArea,saved).Height >= 60)) { StartPosition = FormStartPosition.Manual; Location = saved.Location; }
  TopMost = prefs.Pinned; Opacity = Math.Clamp(prefs.Opacity,.5,1);
  Theme.Window(this);menu.Renderer=new DarkMenu();menu.BackColor=Theme.Field;menu.ForeColor=Theme.Ink;Controls.Add(map); SetupTabs(); if(!catalog.Any(r=>r.Id==prefs.ResourceId))prefs.ResourceId=4110002; SelectHit(prefs.ResourceId);
  var tools = new FlowLayoutPanel { Dock=DockStyle.Top, Height=34, WrapContents=false, AutoScroll=false };
  UpdatePlayerLabel(); playerButton.Click += async (_,_) => await ChoosePlayer();
  var find=new Button{Text="Find fish / treasure",AutoSize=true};
  find.Click+=(_,_)=>FindResource();
  tools.BackColor=Theme.Base;Theme.StyleButton(find);Theme.StyleButton(playerButton);tools.Controls.Add(find);tools.Controls.Add(playerButton);




  Controls.Add(tools);tools.BringToFront(); ContextMenuStrip = menu; KeyPreview = true;
  ToolStripMenuItem hud=null!;
  void SetHud(bool enabled){
    prefs.MinimalHud=enabled;
    hud.Checked=enabled;
    var outer=Bounds;
    SuspendLayout();
    tabs.Visible=tools.Visible=!enabled;
    FormBorderStyle=enabled?FormBorderStyle.None:FormBorderStyle.Sizable;
    if(WindowState==FormWindowState.Normal)Bounds=outer;
    ResumeLayout(true);
    if(ready){map.Focus();ApplyCenter();SavePreferences();}
  }
  hud=Add("Minimal HUD",()=>SetHud(!prefs.MinimalHud));
  Add("Wind routing…",ChooseWind).ShortcutKeyDisplayString="F9";
  hud.ShortcutKeyDisplayString="F8";
  if(prefs.MinimalHud)SetHud(true);
  KeyDown += (_,e) => { if(e.KeyCode==Keys.F9){e.SuppressKeyPress=true;ChooseWind();return;} if(e.Control&&e.KeyCode==Keys.F){FindResource();e.SuppressKeyPress=true;} if(e.KeyCode==Keys.F8){e.SuppressKeyPress=true;hud.PerformClick();} if(e.KeyCode == Keys.F10) { menu.Show(this,new Point(8,8)); e.Handled=true; } };
  mode = Add(prefs.Compact ? "Expand" : "Compact", ToggleMode);
  pin = Add("Always on top", () => {
    TopMost = !TopMost;
    pin.Checked = TopMost;
    SavePreferences();
    RestorePin();
  });
  pin.Checked = TopMost;
  var pinTimer = new System.Windows.Forms.Timer { Interval = 850 };
  pinTimer.Tick += (_,_) => RestorePin();
  Shown += (_,_) => { RestorePin(); pinTimer.Start(); };
  Deactivate += (_,_) => RestorePin();
  FormClosed += (_,_) => pinTimer.Dispose();
  ToolStripMenuItem center = null!;
  void SetCenter(bool enabled){
    prefs.AutoCenter=enabled;
    center.Checked=enabled;
    SavePreferences();
    ApplyCenter();
  }
  center=Add("Auto-center on player",()=>SetCenter(!prefs.AutoCenter));
  center.Checked=prefs.AutoCenter;
  ToolStripMenuItem zoom=null!;
  zoom=Add("Smart zoom",()=>{
    prefs.SmartZoom=!prefs.SmartZoom;
    zoom.Checked=prefs.SmartZoom;
    if(prefs.SmartZoom)SetCenter(true);
    else {SavePreferences();ApplyCenter();}
  });
  zoom.Checked=prefs.SmartZoom;
  Add("Fade", () => Opacity = Math.Max(.5,Opacity-.1)); Add("Solid", () => Opacity = 1);
  Add("Find fish / treasure",FindResource);
  Add("Map search", async () => { if (!ready) return; try { await map.CoreWebView2.ExecuteScriptAsync("(()=>{const e=[...document.querySelectorAll('input,button,[role=button]')].find(e=>[e.placeholder,e.getAttribute('aria-label'),e.textContent].some(t=>t&&t.trim().toLowerCase().startsWith('search the map')));if(e){e.click();e.focus();}})()"); map.Focus(); } catch { } });
  Add("Center on tracked player", () => SetCenter(true));
  Add("Refresh resource catalog", async () => await LoadCatalog());
  Add("Toggle donation banner", async () => { trimHeader = !trimHeader; prefs.TrimHeader=trimHeader; SavePreferences(); if (ready) await map.CoreWebView2.ExecuteScriptAsync("window.__bcTrimHeader?.(" + (trimHeader ? "true" : "false") + ")"); });
  Add("Reload", () => { if (ready) map.CoreWebView2.Reload(); });
  Shown += async (_,_) => { try {
   Directory.CreateDirectory(folder);
   var env = await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,"WebView2"));
   await map.EnsureCoreWebView2Async(env); ready = true;
   map.CoreWebView2.ContextMenuRequested += (_,e) => { e.Handled=true; BeginInvoke(new Action(() => menu.Show(map,e.Location))); };
   map.CoreWebView2.WebMessageReceived+=(_,e)=>{
     if(!e.Source.StartsWith("https://bitjita.com/map",StringComparison.Ordinal))return;
     using var msg=JsonDocument.Parse(e.WebMessageAsJson);
     var data=msg.RootElement;
     if(data.ValueKind==JsonValueKind.String && data.GetString()=="wind" && ContainsFocus && !dialogOpen){
       BeginInvoke(new Action(ChooseWind));return;
     }
     if(data.ValueKind==JsonValueKind.String && data.GetString()=="toggleHud" && ContainsFocus && !dialogOpen){
       BeginInvoke(new Action(()=>hud.PerformClick()));return;
     }
     if(data.ValueKind==JsonValueKind.Object && data.TryGetProperty("trackedPlayer",out var player)
        && player.ValueKind==JsonValueKind.String && player.GetString()==prefs.PlayerId
        && !string.IsNullOrEmpty(prefs.PlayerId) && data.TryGetProperty("trackedRegion",out var value)
        && value.ValueKind==JsonValueKind.Number && value.TryGetInt32(out var number))UpdateRegion(number);
   };
   await map.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(TrimScript);
   map.CoreWebView2.NavigationCompleted += (_,e) => { if (!e.IsSuccess) Text = "BitCraft Map — load failed; use Reload"; else { ApplyCenter(); Text = Caption; _ = map.CoreWebView2.ExecuteScriptAsync("window.__bcTrimHeader?.("+(trimHeader?"true":"false")+")"); } };
   map.Source = new Uri(WithPlayer(RegionUrl));
   await LoadCatalog();
  } catch(Exception ex) { MessageBox.Show(this,ex.Message,"Map startup error"); } };
  FormClosing += (_,_) => SavePreferences();
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
 private bool dialogOpen;
 private DialogResult ShowOverlayDialog(Form dialog, Control initialFocus) {
   // WinForms disables the owner natively during ShowDialog. Suppress both
   // pin callbacks explicitly so neither can raise the map over the dialog.
   dialogOpen=true;
   try {
     dialog.ShowInTaskbar=false;
     dialog.TopMost=TopMost;
     dialog.Shown+=(_,_)=>{
       dialog.BringToFront();
       dialog.Activate();
       initialFocus.Focus();
     };
     return dialog.ShowDialog(this);
   } finally {
     dialogOpen=false;
     RestorePin();
   }
 }
 private void RestorePin() {
   if (dialogOpen || !TopMost || !IsHandleCreated || !Visible || !Enabled || menu.Visible ||
       WindowState == FormWindowState.Minimized || ContainsFocus || IsDisposed) return;
   // HWND_TOPMOST, no resize, move, activation or owner reordering.
   SetWindowPos(Handle, new IntPtr(-1), 0,0,0,0, 0x0001|0x0002|0x0010|0x0200);
 }
 private void ApplyCenter(){
   if(ready) _=map.CoreWebView2.ExecuteScriptAsync("window.__bcCenter?.("+JsonSerializer.Serialize(prefs.AutoCenter)+","+JsonSerializer.Serialize(prefs.SmartZoom)+","+JsonSerializer.Serialize(prefs.MinimalHud)+","+windTo+","+windGain+")");
 }
 private string WithPlayer(string url) {
  url=System.Text.RegularExpressions.Regex.Replace(url,@"&pid=[^&]*", "");
  return string.IsNullOrEmpty(prefs.PlayerId)?url:url+"&pid="+Uri.EscapeDataString(prefs.PlayerId);
 }
 private void NavigateResource(long id) {
  prefs.ResourceId=id; SavePreferences();
  var fragment=map.Source?.Fragment ?? "";
  if(!System.Text.RegularExpressions.Regex.IsMatch(fragment,@"^#[-\d.]+/[-\d.]+/[-\d.]+")) fragment=new Uri(DalenUrl).Fragment;
  fragment=System.Text.RegularExpressions.Regex.Replace(fragment,@"&(res|r|pid|live|t|follow|mob|sel|hm)=[^&]*", "");
  map.CoreWebView2.Navigate(WithPlayer("https://bitjita.com/map"+(map.Source?.Query??"")+fragment+"&res="+id+"&r="+prefs.Region));
 }
 private async Task ChoosePlayer() {
  using var dialog=new Form {Text="Choose your character",Size=new(400,320),StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false};
  var query=new TextBox {Dock=DockStyle.Top,PlaceholderText="Character name or player ID"};
  var search=new Button {Dock=DockStyle.Top,Text="Search"};
  var results=new ListBox {Dock=DockStyle.Fill};
  var select=new Button {Dock=DockStyle.Bottom,Text="Track selected player"};
  var clear=new Button {Dock=DockStyle.Bottom,Text="Stop tracking"};
  dialog.Controls.Add(results);dialog.Controls.Add(clear);dialog.Controls.Add(select);dialog.Controls.Add(search);dialog.Controls.Add(query);Theme.Window(dialog);
  results.Items.Add(new PlayerChoice("Current player",prefs.PlayerId));
  search.Click+=async (_,_)=>{var q=query.Text.Trim(); if(q.Length<2)return; search.Enabled=false;results.Items.Clear();try {
   if(q.All(char.IsAsciiDigit)){results.Items.Add(new PlayerChoice("Player ID",q));return;}
   using var client=new System.Net.Http.HttpClient {Timeout=TimeSpan.FromSeconds(20)};client.DefaultRequestHeaders.UserAgent.ParseAdd("BitCraftFishingTreasure/2.8.0");
   using var doc=JsonDocument.Parse(await client.GetStringAsync("https://bitjita.com/api/players?q="+Uri.EscapeDataString(q)));
   if(dialog.IsDisposed)return;
   foreach(var player in doc.RootElement.GetProperty("players").EnumerateArray()) if(player.TryGetProperty("entityId",out var id)&&player.TryGetProperty("username",out var name))results.Items.Add(new PlayerChoice(name.ToString(),id.ToString()));
   if(results.Items.Count==0)MessageBox.Show(dialog,"No matching players.");
  }catch(Exception ex){if(!dialog.IsDisposed)MessageBox.Show(dialog,ex.Message);}finally{if(!dialog.IsDisposed)search.Enabled=true;}};
  select.Click+=(_,_)=>{if(results.SelectedItem is PlayerChoice choice && !string.IsNullOrEmpty(choice.Id)){prefs.PlayerId=choice.Id;prefs.PlayerName=choice.Name;dialog.DialogResult=DialogResult.OK;}};
  clear.Click+=(_,_)=>{prefs.PlayerId="";prefs.PlayerName="";dialog.DialogResult=DialogResult.OK;};
  if(ShowOverlayDialog(dialog,query)==DialogResult.OK){UpdatePlayerLabel();SavePreferences();if(ready){
   var uri=new UriBuilder(map.Source??new Uri(RegionUrl));
   uri.Query=uri.Query.Contains("refresh=1")?"":"refresh=1";
   map.CoreWebView2.Navigate(WithPlayer(uri.Uri.AbsoluteUri));}}
  await Task.CompletedTask;
 }
 private record PlayerChoice(string Name,string Id){public override string ToString()=>Name+" — "+Id;}
 private ToolStripMenuItem Add(string title, Action action) { var item = new ToolStripMenuItem(title); item.Click += (_,_) => action(); menu.Items.Add(item); return item; }
 private const string DalenUrl = "https://bitjita.com/map#1.2/6482/3441&l=+cave,+claim-border,-cave.t1,-cave.t2,-cave.t3,-cave.t4,-cave.t5,-cave.t6,-cave.t7,-cave.t8,-claim~bank,-empire-resource,-event,-grid,-ruined-city,-temple,-territory,-wonder&res=4110002&r=12";
    private const string TrimScript = """
 (() => {
   if (location.origin !== 'https://bitjita.com' || !location.pathname.startsWith('/map')) return;
   const regions=[7,8,9,12,13,14,17,18,19];
   let region=Number(new URLSearchParams(location.hash.slice(1)).get('r'))||12;
   function playerRegion(player,store){
     if(!player)return null;
     if(regions.includes(Number(player.region)))return Number(player.region);
     for(const id of regions){
       const b=store.regionBounds?.get(id);
       if(b && player.x>=b.x0 && player.x<b.x0+b.w && player.z>=b.z0 && player.z<b.z0+b.h)return id;
     }
     return null;
   }
   let autoCenter=false,smartZoom=false,manualUntil=0;
   let bearing=-2,gain=0.4,grid=null;
   window.__bcCenter=(enabled,zoom,hud,to=-2,bonus=40)=>{
     bearing=to;gain=bonus/100;
     autoCenter=!!enabled;
     smartZoom=!!zoom;
     document.documentElement?.classList.toggle('bc-hud',!!hud);
   };
   window.addEventListener?.('keydown',e=>{
     if(e.key!=='F8' && e.key!=='F9')return;
     e.preventDefault();e.stopImmediatePropagation();
     if(!e.repeat)window.chrome?.webview?.postMessage(e.key==='F9'?'wind':'toggleHud');
   },true);
   window.addEventListener?.('wheel',()=>{manualUntil=performance.now()+6000;},{capture:true,passive:true});
   function follow(engine,from,target,time){
     const cam=engine.camera;
     let scale;
     if(smartZoom && target && time>=manualUntil && cam.viewportW>40 && cam.viewportH>40){
       // Half the viewport is available in each direction from the player.
       const dx=Math.abs(target.x-from.x),dy=Math.abs(target.y-from.y);
       const fit=Math.min(cam.viewportW*0.38/Math.max(1,dx),cam.viewportH*0.38/Math.max(1,dy),1.4);
       const wanted=Math.max(cam.minScale,Math.min(cam.maxScale,fit));
       const ratio=wanted/cam.scale;
       // Zoom out immediately for distant targets. Ease in without jitter.
       if(ratio<0.94)scale=wanted;
       else if(ratio>1.08)scale=Math.min(wanted,cam.scale*1.08);
     }
     if(scale!==undefined || cam.x!==from.x || cam.y!==from.y){
       cam.setView(from.x,from.y,scale);
       engine.requestRender();
     }
   }
   // Observe the map context once, then restore normal Map behavior.
   const originalSet = Map.prototype.set;
   function detach() {
     if (Map.prototype.set === observe) Map.prototype.set = originalSet;
   }
   function observe(key,value) {
     const result = originalSet.call(this,key,value);
     if (typeof key === 'symbol' && key.description === 'bitjita-map' &&
         typeof value?.setTypeMarkers === 'function') {
       detach();
       queueMicrotask(()=>guide(value));
     }
     return result;
   }
   Map.prototype.set = observe;
   setTimeout(detach,60000);

   // Mirror the terrain renderer's linear interpolation of RG wind vectors.
   function sample(x,y){
     if(bearing===-1)return null;
     if(bearing>=0){
       const a=bearing*Math.PI/180;
       return [Math.sin(a),Math.cos(a)];
     }
     if(!grid?.complete)return null;
     const {size:n,data,worldW,worldH}=grid;
     const u=Math.max(0,Math.min(n-1,x*n/worldW-.5));
     const v=Math.max(0,Math.min(n-1,y*n/worldH-.5));
     const i=Math.floor(u),j=Math.floor(v),fx=u-i,fy=v-j;
     const a=2*(j*n+i),b=a+(i<n-1?2:0),row=j<n-1?2*n:0;
     const channel=k=>((data[a+k]*(1-fx)+data[b+k]*fx)*(1-fy)+
       (data[a+row+k]*(1-fx)+data[b+row+k]*fx)*fy)/127.5-1;
     const east=channel(0),north=channel(1),length=Math.hypot(east,north);
     return length>.05?[east/length,north/length]:null;
   }
   function cost(a,b){
     const dx=b.x-a.x,dy=b.y-a.y,d=Math.hypot(dx,dy);
     if(!d || bearing===-1 || (bearing===-2&&!grid?.complete))return d;
     const count=Math.min(16,Math.ceil(d/20));
     let total=0;
     for(let i=0;i<count;i++){
       const t=(i+.5)/count,w=sample(a.x+t*dx,a.y+t*dy);
       const alignment=w?(dx*w[0]+dy*w[1])/d:0;
       total+=d/count/(1+gain*(1+alignment)/2);
     }
     return total;
   }
   // Keep five lowest-cost distinct destinations. Fix stop one and compare
   // all remaining orders (at most 24) for the shortest open route.
   function plan(map,from,res) {
     const stops=[];
     for(const nodes of map.extraByType.values()) for(const node of nodes){
       if(node.cat!=='res-node'||String(node.kind)!==res||
          (node.region!=null && Number(node.region)!==region)) continue;
       const p=map.store.worldOf(node);
       if(stops.length===5 && Math.hypot(p.x-from.x,p.y-from.y)>stops[4].d*(1+gain))continue;
       const d=cost(from,p);
       if(!Number.isFinite(d)||(stops.length===5 && d>=stops[4].d)) continue;
       if(stops.some(q=>q.x===p.x && q.y===p.y))continue;
       stops.push({x:p.x,y:p.y,d});
       stops.sort((a,b)=>a.d-b.d);
       if(stops.length>5)stops.pop();
     }
     if(stops.length<3)return stops;
     const legs=stops.map(a=>stops.map(b=>cost(a,b)));
     const path=[stops[0]];
     let best=stops,min=Infinity;
     function visit(prev,total){
       if(total>=min)return;
       if(path.length===stops.length){min=total;best=path.slice();return;}
       for(const p of stops){
         if(path.includes(p))continue;
         path.push(p);
         visit(p,total+legs[stops.indexOf(prev)][stops.indexOf(p)]);
         path.pop();
       }
     }
     visit(stops[0],0);
     return best;
   }
   function guide(map) {
     const layer=document.createElement('canvas');
     layer.style.cssText='position:fixed;pointer-events:none;z-index:30;display:none';
     layer.setAttribute('aria-hidden','true');
     document.body.append(layer);
     const ctx=layer.getContext('2d');
     let last='',next=0,route=[],planKey='',refreshAt=0;
     let seenLive=false;
     function frame(time) {
       requestAnimationFrame(frame);
       if(time<next)return;
       next=time+40;
       const engine=map.engine;
       const params=new URLSearchParams(location.hash.slice(1));
       const id=params.get('pid')?.split(',')[0], res=params.get('res')?.split(',')[0];
       if(id && engine){
         for(const [name,category] of [['live-players','player:'+id],['live-watch-ghosts','watch-last:'+id]]){
           const layer=engine.getLayer(name);
           const style=layer?.styles?.[category];
           if(style && style.color!=='#FFD700') layer.setStyle(category,{...style,color:'#FFD700'});
         }
       }
       const live=id && engine?.getLayer('live-players')?.store.byId(id);
       const player=live || (id && engine?.getLayer('live-watch-ghosts')?.store.byId(id));
       const from=player && map.store.worldOf(player);
       // Live subscriptions span all regions. Do not switch back to a stale ghost.
       const detected=playerRegion(player,map.store);
       if(live && detected)seenLive=true;
       if(detected && detected!==region && (live || !seenLive)){
         region=detected;
         planKey='';last='';layer.style.display='none';
         const next=location.hash.replace(/&r=[^&]*/g,'')+'&r='+region;
         if(location.hash!==next)location.hash=next;
         window.chrome?.webview?.postMessage({trackedPlayer:id,trackedRegion:region});
       }
       const field=map.terrain?.windGrid;
       grid=bearing===-2 && field?.size>0 && field.worldW>0 && field.worldH>0 &&
         field.data?.length===2*field.size*field.size?field:null;
       // The renderer pauses wind at low zoom. Keep the same field current.
       if(grid && from && res && typeof grid.step==='function' &&
          (!map.terrain.windAnimEnabled || engine.camera.scale<=2))grid.step(1.5);
       const state=[!!grid?.complete,id,res,region,from?.x,from?.y,bearing,gain,map.extraRev].join(',');
       if(state!==planKey || time>=refreshAt){
         route=from && res ? plan(map,from,res) : [];
         planKey=state;
         refreshAt=time+500;
       }
       if(autoCenter && live && Number.isFinite(from?.x) && Number.isFinite(from?.y))
         follow(engine,from,route?.[0],time);
       if(!route?.length){layer.style.display='none';last='';return;}
       const cam=engine.camera, rect=engine.canvas.getBoundingClientRect();
       const points=[from,...route].map(p=>cam.worldToScreen(p.x,p.y));
       const wind=sample(from.x,from.y);
       const deg=wind?(Math.round(Math.atan2(wind[0],wind[1])*180/Math.PI)+360)%360:null;
       const key=[deg,...points.flatMap(p=>[p.x,p.y]),rect.left,rect.top,rect.width,rect.height,devicePixelRatio,!!live,bearing,gain].join(',');
       if(key===last)return;
       last=key;
       Object.assign(layer.style,{display:'block',left:rect.left+'px',top:rect.top+'px',
         width:rect.width+'px',height:rect.height+'px'});
       layer.width=Math.round(rect.width*devicePixelRatio);
       layer.height=Math.round(rect.height*devicePixelRatio);
       ctx.scale(layer.width/cam.viewportW,layer.height/cam.viewportH);
       const color=live?'#63fff3':'#ffce64';
       function stroke(){
         ctx.strokeStyle='#071525';ctx.lineWidth=5;ctx.stroke();
         ctx.strokeStyle=color;ctx.lineWidth=2.5;ctx.stroke();
       }
       ctx.lineCap='round';
       ctx.save();
       for(let i=points.length-1;i>0;i--){
         const a=points[i-1], b=points[i];
         ctx.globalAlpha=i===1?1:0.72;
         ctx.save();
         ctx.translate(a.x,a.y);
         ctx.rotate(Math.atan2(b.y-a.y,b.x-a.x));
         const len=Math.hypot(b.x-a.x,b.y-a.y);
         if(len>18){
           ctx.beginPath();ctx.moveTo(8,0);ctx.lineTo(len-9,0);
           ctx.setLineDash(i===1?[8,6]:[3,5]);stroke();ctx.setLineDash([]);
           if(len>38){
             ctx.beginPath();ctx.moveTo(len-20,-4);ctx.lineTo(len-12,0);ctx.lineTo(len-20,4);stroke();
           }
         }
         ctx.restore();
       }
       ctx.globalAlpha=1;
       for(let i=points.length-1;i>0;i--){
         const p=points[i];
         ctx.beginPath();
         ctx.arc(p.x,p.y,i===1?9:6,0,Math.PI*2);
         stroke();
       }
       ctx.restore();
       if(bearing!==-1){
         const x=9,y=Math.max(4,cam.viewportH-75);
         ctx.fillStyle='#071525';ctx.fillRect(x,y,188,25);
         ctx.fillStyle='#56e8df';ctx.font='bold 12px Segoe UI';
         const label=deg===null?'No wind data · distance':(bearing===-2?'Auto':'Manual')+
            ' '+'↑↗→↘↓↙←↖'[Math.round(deg/45)%8]+' '+deg+'°  +'+Math.round(gain*100)+'%';
         ctx.fillText(label+'  ·  F9',x+9,y+17);
       }
       if(!live){
         ctx.font='bold 12px Segoe UI';
         ctx.fillStyle='#071525';ctx.fillRect(8,cam.viewportH-31,146,23);
         ctx.fillStyle=color;ctx.fillText('Last known position',17,cam.viewportH-15);
       }
     }
     requestAnimationFrame(frame);
   }

   function keepRegion() {
     const hash = location.hash;
     if (!/^#[-\d.]+\/[-\d.]+\/[-\d.]+/.test(hash)) return;
     const next = hash.replace(/&r=[^&]*/g, '') + '&r='+region;
     if (new URLSearchParams(hash.slice(1)).get("r")!==String(region))location.hash=next;
   }
   // Scope the layer-panel rules to this WebView on the BitJita map.
   function suppressLayers(){
     if(document.getElementById('bc-region-layout'))return;
     const css=document.createElement('style');
     css.id='bc-region-layout';
     css.textContent='html.bc-hud :is(button,[role=button],header,nav):not([role=dialog] *){display:none!important} [role="region"][aria-label="Layers and live data"],button[aria-label="Layers and live data"]{display:none!important}';
     document.head.appendChild(css);
   }
   let trim = false;
   const hidden = new Map();
   function restore(){ for(const [el,old] of hidden){ if(old.value) el.style.setProperty('display',old.value,old.priority); else el.style.removeProperty('display'); } hidden.clear(); }
   function safe(el){ return el && !el.matches('button,input,canvas,[role=button]') && !el.querySelector('canvas, [role="dialog"], input, [aria-label*="layer" i], [title*="layer" i]') && !/filter layers|search the map/i.test(el.textContent||''); }
   function hide(el){ if(!safe(el)||hidden.has(el))return; hidden.set(el,{value:el.style.getPropertyValue('display'),priority:el.style.getPropertyPriority('display')}); el.style.setProperty('display','none','important'); }
   function trimChrome(){
     if(!trim)return;
     for(const a of document.querySelectorAll('a[href*="ko-fi.com"]')){
       let el=a;
       for(let i=0;i<4 && el.parentElement;i++){
         const p=el.parentElement;
         if(!safe(p)||! /enjoying bitjita|support the site/i.test(p.textContent||'')||(p.textContent||'').trim().length>160)break;
         el=p;
       }
       if(/enjoying bitjita|support the site/i.test(el.textContent||''))hide(el);
     }
   }
   window.__bcTrimHeader = enabled => {trim=enabled;if(trim)trimChrome();else restore();window.dispatchEvent(new Event('resize'));};
   function start(){
     suppressLayers(); keepRegion(); trimChrome();
     let queued=false;
     function refresh(){ if(queued)return; queued=true; requestAnimationFrame(()=>{queued=false;suppressLayers();keepRegion();trimChrome();}); }
     new MutationObserver(refresh).observe(document.body,{childList:true,subtree:true});
     window.addEventListener('resize',refresh);
     window.addEventListener('hashchange',refresh);


   }
   if(document.readyState==='loading') document.addEventListener('DOMContentLoaded',start,{once:true}); else start();
 })();
 """;
 private void ToggleMode() {
  if (prefs.Compact) { prefs.SmallWidth=Width; prefs.SmallHeight=Height; Size=new(Math.Max(340,prefs.LargeWidth),Math.Max(320,prefs.LargeHeight)); }
  else { prefs.LargeWidth=Width; prefs.LargeHeight=Height; Size=new(Math.Max(340,prefs.SmallWidth),Math.Max(320,prefs.SmallHeight)); }
  prefs.Compact=!prefs.Compact; mode.Text=prefs.Compact?"Expand":"Compact";
  var area=Screen.FromControl(this).WorkingArea; Size=new(Math.Min(Width,area.Width),Math.Min(Height,area.Height)); Location=new(Math.Clamp(Left,area.Left,Math.Max(area.Left,area.Right-Width)),Math.Clamp(Top,area.Top,Math.Max(area.Top,area.Bottom-Height)));
 }
 private Preferences LoadPreferences() { try { return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Path.Combine(folder,"settings.json"))) ?? new(); } catch { return new(); } }
 private void SavePreferences() { try { var r=WindowState==FormWindowState.Normal?Bounds:RestoreBounds; prefs.X=r.X; prefs.Y=r.Y; prefs.Width=r.Width; prefs.Height=r.Height; prefs.Pinned=TopMost; prefs.Opacity=Opacity; Directory.CreateDirectory(folder); File.WriteAllText(Path.Combine(folder,"settings.json"),JsonSerializer.Serialize(prefs)); } catch { } }
}









internal static class Theme {
 internal static readonly Color Base=Color.FromArgb(9,12,19), Panel=Color.FromArgb(18,21,29),
 Field=Color.FromArgb(26,30,39), Hover=Color.FromArgb(37,48,61), Line=Color.FromArgb(48,55,68),
 Ink=Color.FromArgb(241,244,249), Muted=Color.FromArgb(177,185,198), Signal=Color.FromArgb(86,211,237);
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr window,int attr,ref int value,int size);
 internal static void Window(Form f){
   f.BackColor=Panel; f.ForeColor=Ink;
   f.HandleCreated+=(_,_)=>{int dark=1;DwmSetWindowAttribute(f.Handle,20,ref dark,4);};
   if(f.IsHandleCreated){int dark=1;DwmSetWindowAttribute(f.Handle,20,ref dark,4);}
   foreach(Control c in f.Controls){
     if(c is Button b) StyleButton(b);
     if(c is TextBox t){t.BackColor=Field;t.ForeColor=Ink;t.BorderStyle=BorderStyle.FixedSingle;}
     if(c is ListBox l){l.BorderStyle=BorderStyle.None;l.BackColor=Panel;l.ForeColor=Ink;}
   }
 }
 internal static void StyleButton(Button b){
   b.FlatStyle=FlatStyle.Flat;b.UseVisualStyleBackColor=false;b.BackColor=Field;b.ForeColor=Signal;
   b.FlatAppearance.BorderColor=Line;b.FlatAppearance.MouseOverBackColor=Hover;
   b.FlatAppearance.MouseDownBackColor=Base;
 }
 internal static void Selector(ComboBox box){
   box.FlatStyle=FlatStyle.Flat;box.BackColor=Field;box.ForeColor=Ink;
   box.DrawMode=DrawMode.OwnerDrawFixed;box.ItemHeight=box.Font.Height+5;
   box.DrawItem+=(_,e)=>{
     bool hot=e.State.HasFlag(DrawItemState.Selected)&&!e.State.HasFlag(DrawItemState.ComboBoxEdit);
     using var fill=new SolidBrush(hot?Hover:Field);
     e.Graphics.FillRectangle(fill,e.Bounds);
     if(e.Index<0 || e.Index>=box.Items.Count)return;
     TextRenderer.DrawText(e.Graphics,box.GetItemText(box.Items[e.Index]),box.Font,e.Bounds,hot?Signal:Ink,
       TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
   };
 }
}
internal sealed class DarkTabs:TabControl {
 int hover=-1;
 public DarkTabs(){
   SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
   Padding=new Point(8,5);
   SelectedIndexChanged+=(_,_)=>Invalidate();
   MouseLeave+=(_,_)=>{hover=-1;Invalidate();};
   MouseMove+=(_,e)=>{
     int next=-1;
     for(int i=0;i<TabCount;i++)if(GetTabRect(i).Contains(e.Location)){next=i;break;}
     if(next!=hover){hover=next;Invalidate();}
   };
 }
 protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(Theme.Panel);
   using var accent=new SolidBrush(Theme.Signal);
   for(int i=0;i<TabCount;i++){
     var r=GetTabRect(i);bool active=i==SelectedIndex;
     using var fill=new SolidBrush(active?Theme.Hover:i==hover?Theme.Field:Theme.Panel);
     e.Graphics.FillRectangle(fill,r);
     if(active)e.Graphics.FillRectangle(accent,r.Left,r.Bottom-2,r.Width,2);
     TextRenderer.DrawText(e.Graphics,TabPages[i].Text,Font,r,active?Theme.Signal:i==hover?Theme.Ink:Theme.Muted,
       TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
   }
 }
}
internal sealed class DarkMenu:ToolStripProfessionalRenderer {
 public DarkMenu():base(new Colors()){RoundedEdges=false;}
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   e.TextColor=e.Item.Selected?Theme.Signal:Theme.Ink;base.OnRenderItemText(e);
 }
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
   var r=e.ImageRectangle;
   using var pen=new Pen(Theme.Signal,2);
   e.Graphics.DrawLines(pen,new Point[]{new(r.Left+2,r.Top+r.Height/2),new(r.Left+6,r.Bottom-3),new(r.Right-1,r.Top+2)});
 }
 sealed class Colors:ProfessionalColorTable{
   public override Color ToolStripDropDownBackground=>Theme.Field;
   public override Color ImageMarginGradientBegin=>Theme.Panel;
   public override Color ImageMarginGradientMiddle=>Theme.Panel;
   public override Color ImageMarginGradientEnd=>Theme.Panel;
   public override Color MenuBorder=>Theme.Line;
   public override Color MenuItemBorder=>Theme.Hover;
   public override Color MenuItemSelected=>Theme.Hover;
 }
}


internal sealed class DarkCombo:ComboBox {
 protected override void WndProc(ref Message m){
   base.WndProc(ref m);
   if(m.Msg!=0xF || !IsHandleCreated || Width<30)return;
   using var g=Graphics.FromHwnd(Handle);
   using var fill=new SolidBrush(Theme.Field);
   using var border=new Pen(Focused?Theme.Signal:Theme.Line);
   using var arrow=new Pen(Theme.Signal,1.6f);
   int w=SystemInformation.VerticalScrollBarWidth+2;
   g.FillRectangle(fill,Width-w,0,w,Height);
   g.DrawRectangle(border,0,0,Width-1,Height-1);
   int x=Width-w/2-1,y=Height/2;
   g.DrawLines(arrow,new Point[]{new(x-4,y-2),new(x,y+2),new(x+4,y-2)});
 }
}
