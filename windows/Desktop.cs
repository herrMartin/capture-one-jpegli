// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Collections.Generic;

class QualityBar:Control {
    internal int Minimum=1,Value=90;
    public Action<int> Change;
    public QualityBar(){
        DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;AccessibleName=Lang.T("Qualität");AccessibleRole=AccessibleRole.Slider;
    }
    protected override void OnPaint(PaintEventArgs e) {
        if(Width<4||Height<4)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        float m=Height*.38f,y=Height/2f,end=Width-m,x=m+(end-m)*(Value-Minimum)/(100f-Minimum);
        using(var rail=new Pen(Color.FromArgb(52,63,93),Height*.18f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            g.DrawLine(rail,m,y,end,y);
        if(!Enabled)return;
        using(var brush=new LinearGradientBrush(ClientRectangle,Color.FromArgb(0,175,253),Color.FromArgb(99,255,177),0f))
        using(var p=new Pen(brush,Height*.18f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
            g.DrawLine(p,m,y,x,y);
            using(var glow=new SolidBrush(Color.FromArgb(Focused?95:45,49,245,219)))g.FillEllipse(glow,x-m,y-m,2*m,2*m);
            float r=m*.69f;g.FillEllipse(Brushes.White,x-r,y-r,2*r,2*r);r*=.58f;g.FillEllipse(brush,x-r,y-r,2*r,2*r);
        }
    }
    void SetAt(int x){float m=Height*.38f;Change((int)Math.Round(Minimum+(100-Minimum)*(x-m)/(Width-2*m)));}
    protected override void OnMouseDown(MouseEventArgs e){Focus();if(e.Button==MouseButtons.Left)SetAt(e.X);}
    protected override void OnMouseMove(MouseEventArgs e){if(e.Button==MouseButtons.Left)SetAt(e.X);}
    protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Left)Change(Value-1);if(e.KeyCode==Keys.Right)Change(Value+1);if(e.KeyCode==Keys.Home)Change(Minimum);if(e.KeyCode==Keys.End)Change(100);}
    protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){Invalidate();}
    protected override void OnLostFocus(EventArgs e){Invalidate();}
}
class Desktop:Form {
    const string Version="1.3.0 Beta 1";
    static readonly Color bg=Color.FromArgb(6,10,35),card=Color.FromArgb(18,26,57),light=Color.FromArgb(175,193,221),
       mint=Color.FromArgb(91,248,202),ink=Color.FromArgb(4,23,42),field=Color.FromArgb(33,46,81),danger=Color.FromArgb(255,176,132);
    NumericUpDown number,webNumber,avifNumber,dimension;
    QualityBar bar,webBar,avifBar;
    Label feedback,preview,folderLabel,measure;
    ComboBox axis,direction,language,depth;
    ProgressBar progress;
    TextBox suffix;
    CheckBox use,jpg,web,avif,lossless,resize,gamma;
    Button[] modes=new Button[3];
    Button drop,browse,stop,showFolder,save,clear;
    string folder="",last="";int mode;bool busy;volatile bool cancel;
    string[] pending=new string[0];
    readonly List<Action<float,int,int>> layout=new List<Action<float,int,int>>();
    static float dpi=1;
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args) {
        SetProcessDPIAware();
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length>0&&args[0]=="--selection"){
            try{args=Explorer.Read(args);}catch(Exception e){MessageBox.Show(e.Message,"JPEGli");return;}
        }
        var win=new Desktop();
        if(args.Length>0)win.Queue(args);
        Application.Run(win);
    }
    static Font F(float size,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);}
    T Put<T>(T c,int x,int y,int w,int h,int stretch=0,int shift=0,int bottom=0) where T:Control{
        Controls.Add(c);
        float font=c.Font.SizeInPoints*96/72;bool bold=c.Font.Name.EndsWith("Semibold");
        layout.Add((s,dx,dy)=>{
            float size=(float)Math.Round(s*font,1);
            if(Math.Abs(c.Font.SizeInPoints*96/72-size)>.09f)c.Font=F(size,bold);
            c.SetBounds((int)Math.Round(x*s)+shift*dx/2,(int)Math.Round(y*s)+(bottom==1?dy:0),
                (int)Math.Round(w*s)+stretch*dx/2,(int)Math.Round(h*s)+(bottom==2?dy:0));
        });
        return c;
    }
    Label L(string text,int x,int y,int w,int h,float f,Color color,bool bold=false,int stretch=0,int shift=0,int bottom=0){
        return Put(new Label{Text=text,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Font=F(f,bold),ForeColor=color,BackColor=Color.Transparent,UseMnemonic=false},x,y,w,h,stretch,shift,bottom);
    }
    Button Btn(string text,int x,int y,int w,int h,Action action,int stretch=0,int shift=0,int bottom=0,int size=15){
        var b=Put(new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=field,ForeColor=Color.White,Font=F(size,true),Cursor=Cursors.Hand},x,y,w,h,stretch,shift,bottom);
        b.FlatAppearance.BorderSize=0;b.Click+=delegate{action();};return b;
    }
    CheckBox Box(string text,int x,int y,int w,bool on,int shift=0,int size=15){
        return Put(new CheckBox{Text=text,Checked=on,BackColor=card,ForeColor=Color.White,Font=F(size,true),Cursor=Cursors.Hand},x,y,w,32,0,shift);
    }
    NumericUpDown Num(string title,int x,int y,int w,int low,int high,int n,int shift){
        return Put(new NumericUpDown{Minimum=low,Maximum=high,Value=n,BackColor=field,ForeColor=mint,BorderStyle=BorderStyle.FixedSingle,Font=F(19,true),TextAlign=HorizontalAlignment.Center,AccessibleName=title},x,y,w,34,0,shift);
    }
    ComboBox MenuList(string title,string[] items,int selected,int x,int y,int w,int shift=0,int stretch=0){
        var c=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=field,ForeColor=Color.White,Font=F(16),AccessibleName=title},x,y,w,31,stretch,shift);
        c.DrawMode=DrawMode.OwnerDrawFixed;
        c.DrawItem+=delegate(object sender,DrawItemEventArgs e){if(e.Index<0)return;using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(41,69,105):field))e.Graphics.FillRectangle(b,e.Bounds);TextRenderer.DrawText(e.Graphics,c.Items[e.Index].ToString(),c.Font,e.Bounds,c.Enabled?Color.White:light,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.NoPrefix);};
        c.FontChanged+=delegate{c.ItemHeight=c.Font.Height+3;};c.ItemHeight=c.Font.Height+3;
        c.Items.AddRange(items);c.SelectedIndex=selected;return c;
    }
    QualityBar Slider(int x,int shift,NumericUpDown n,int y=148,int width=308,int stretch=1){
        var b=Put(new QualityBar{Minimum=(int)n.Minimum,Value=(int)n.Value,BackColor=card,AccessibleName=n.AccessibleName},x,y,width,40,stretch,shift);
        b.Change=v=>n.Value=Math.Max((int)n.Minimum,Math.Min(100,v));
        n.ValueChanged+=delegate{b.Value=(int)n.Value;b.Invalidate();};return b;
    }
    float scale;int extraX,extraY;
    void Arrange(){
        if(WindowState==FormWindowState.Minimized||drop==null)return;
        scale=Math.Min(ClientSize.Width/920f,ClientSize.Height/790f);
        extraX=ClientSize.Width-(int)Math.Round(920*scale);extraY=ClientSize.Height-(int)Math.Round(790*scale);
        SuspendLayout();foreach(var a in layout)a(scale,extraX,extraY);ResumeLayout(false);Invalidate(true);
    }
    void Card(Graphics g,int x,int y,int w,int h,int shift,int stretch){
        float left=x*scale+shift*extraX/2,top=y*scale,right=left+w*scale+stretch*extraX/2,bot=top+h*scale,d=24*scale;
        using(var path=new GraphicsPath())using(var b=new SolidBrush(card)){
            path.AddArc(left,top,d,d,180,90);path.AddArc(right-d,top,d,d,270,90);
            path.AddArc(right-d,bot-d,d,d,0,90);path.AddArc(left,bot-d,d,d,90,90);path.CloseFigure();g.FillPath(b,path);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(scale<=0)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        Card(g,24,94,429,132,0,1);Card(g,467,94,429,132,1,1);
        Card(g,24,240,872,62,0,2);
        Card(g,24,316,872,116,0,2);Card(g,24,446,872,143,0,2);
    }
    public Desktop(){
        SuspendLayout();DoubleBuffered=true;Text="JPEGli "+Version+" · Windows";BackColor=bg;ForeColor=Color.White;
        Font=F(15);FormBorderStyle=FormBorderStyle.Sizable;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using(var g=CreateGraphics())dpi=Math.Max(1,g.DpiX/96f);
        var area=Screen.FromControl(this).WorkingArea;
        float init=Math.Min(Math.Max(1.05f,dpi),Math.Min((area.Width-32)/920f,(area.Height-54)/790f));
        ClientSize=new Size((int)(920*init),(int)(790*init));
        MinimumSize=SizeFromClientSize(new Size(Math.Min(ClientSize.Width,828),Math.Min(ClientSize.Height,710)));
        Options o;bool reset=false;
        try{o=Options.Load();}catch{o=new Options();reset=true;}
        var logo=Assembly.GetExecutingAssembly().GetManifestResourceStream("Logo.png");
        Put(new PictureBox{Image=Image.FromStream(logo),SizeMode=PictureBoxSizeMode.Zoom},25,15,62,62);
        L("JPEGli",100,11,101,41,30,Color.White,true);
        L("v"+Version,203,19,117,29,15,mint,true);
        L(Lang.T("TIFF, JPG, PNG und WebP"),102,51,215,24,15,light);
        L(Lang.T("Verarbeitung"),328,12,150,22,14,light,false,0,2);
        depth=MenuList(Lang.T("Bittiefe pro Kanal"),new[]{Lang.T("8 Bit/Kanal"),Lang.T("16 Bit/Kanal")},o.Bits==16?1:0,328,38,146,2);
        language=MenuList("Language / Sprache",new[]{"Deutsch","English"},Lang.English?1:0,488,31,135,2);
        language.SelectedIndexChanged+=delegate{ChangeLanguage();};
        Btn("GitHub  ↗",636,28,122,37,delegate{try{Process.Start(new ProcessStartInfo("https://github.com/herrMartin/capture-one-jpegli"){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message);}},0,2);
        Btn(Lang.T("Protokoll"),770,28,126,37,delegate{string f=Path.Combine(Jpegli.Home,"Export.log");if(File.Exists(f))Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+f+"\"");else MessageBox.Show(Lang.T("Noch keine Exporte."));},0,2);
        jpg=Box("JPG  ·  JPEGli",45,105,213,o.Jpg,0,19);
        Btn(Lang.T("Standard 90"),302,106,131,30,delegate{if(!busy)number.Value=90;},0,1,0,14);
        number=Num(Lang.T("JPG-Qualität"),359,152,74,1,100,o.Q,1);bar=Slider(41,0,number);
        L(Lang.T("Kleinere Datei"),45,187,172,26,14,light);
        L(Lang.T("Mehr Details"),266,187,140,26,14,light,false,0,1);
        web=Box("WebP",488,105,128,o.Web,1,19);lossless=Box(Lang.T("Verlustfrei"),756,106,130,o.Lossless,2);
        webNumber=Num(Lang.T("WebP-Qualität"),802,152,74,0,100,o.WebQuality,2);webBar=Slider(484,1,webNumber);
        L(Lang.T("Kleinere Datei"),488,187,171,26,14,light,false,0,1);
        L(Lang.T("Mehr Details"),709,187,144,26,14,light,false,0,2);
        avif=Box(Lang.T("AVIF  ·  10 Bit"),45,255,184,o.Avif,0,19);
        L(Lang.T("Qualität"),250,255,93,32,15,light);
        avifNumber=Num(Lang.T("AVIF-Qualität"),802,255,74,0,100,o.AvifQuality,2);
        avifBar=Slider(348,0,avifNumber,251,443,2);
        resize=Box(Lang.T("Größe ändern"),45,327,198,o.Resize,0,18);
        measure=L(Lang.T("Lanczos-3  ·  Proportionen beibehalten"),249,328,385,29,15,light,false,2);
        gamma=Box(Lang.T("Gammakorrektur"),688,327,190,o.Gamma,2);
        axis=MenuList(Lang.T("Vorgabe"),new[]{Lang.T("Breite"),Lang.T("Höhe")},o.Height?1:0,45,376,155);
        dimension=Num(Lang.T("Pixel"),214,374,114,1,65535,o.Size,0);
        L("px",338,375,38,28,16,light);
        direction=MenuList(Lang.T("Skalierung"),new[]{Lang.T("Nur verkleinern"),Lang.T("Nur vergrößern"),Lang.T("Vergrößern und verkleinern")},o.Direction,388,376,287,0,2);
        L("Lanczos-3",708,374,161,29,16,mint,true,0,2);
        L(Lang.T("Speicherort"),45,459,149,32,18,Color.White,true);
        string[] labels={Lang.T("Neben Original"),Lang.T("Eigener Ordner"),Lang.T("Original ersetzen")};
        for(int i=0;i<3;i++){int j=i;modes[i]=Btn(labels[i],208+224*i,458,217,36,delegate{if(j==1&&folder==""&&!ChooseFolder())return;mode=j;UpdateTarget();},0,2);}
        folderLabel=L("",45,500,716,33,15,light,false,2);
        browse=Btn(Lang.T("Ändern"),775,501,98,31,delegate{ChooseFolder();UpdateTarget();},0,2);
        use=Box(Lang.T("Namenszusatz"),45,541,159,true);
        suffix=Put(new TextBox{Text="-JPEGli",MaxLength=70,BorderStyle=BorderStyle.FixedSingle,Font=F(16),BackColor=field,ForeColor=Color.White,AccessibleName=Lang.T("Namenszusatz")},208,544,216,30);
        preview=L("",435,540,445,33,14,mint,false,2);
        drop=Btn(Lang.T("↓   Bilder hier ablegen oder auswählen"),24,604,872,67,Pick,2,0,2,20);
        drop.BackColor=Color.FromArgb(10,45,65);drop.ForeColor=mint;drop.FlatAppearance.BorderSize=1;drop.FlatAppearance.BorderColor=mint;
        drop.FlatAppearance.MouseOverBackColor=Color.FromArgb(12,65,84);
        feedback=L(reset?Lang.T("Einstellungen nicht lesbar. Bitte neu speichern."):Lang.T("Bereit für einzelne Bilder oder ganze Stapel."),25,678,870,28,15,light,false,2,0,1);
        progress=Put(new ProgressBar{Style=ProgressBarStyle.Continuous},25,711,870,6,2,0,1);
        showFolder=Btn(Lang.T("Zielordner öffnen"),24,731,185,39,delegate{if(Directory.Exists(last))Process.Start("explorer.exe","\""+last+"\"");},0,0,1);
        showFolder.Enabled=false;
        stop=Btn(Lang.T("Anhalten"),228,731,160,39,delegate{cancel=true;stop.Enabled=false;feedback.Text=Lang.T("Laufende Bilder werden noch abgeschlossen.");},0,0,1);stop.Visible=false;
        clear=Btn(Lang.T("Auswahl leeren"),228,731,160,39,delegate{Queue(new string[0]);},0,0,1);clear.Visible=false;
        save=Btn(Lang.T("Einstellungen speichern"),652,731,244,39,delegate{try{Snapshot().Save();feedback.Text=Lang.T("Gespeichert. In Capture One gilt die Bittiefe des TIFF-Rezepts.");}catch(Exception e){MessageBox.Show(e.Message);}},0,2,1);save.ForeColor=mint;
        foreach(var c in new[]{jpg,web,avif,lossless,resize,use})c.CheckedChanged+=delegate{UpdateTarget();};
        suffix.TextChanged+=delegate{UpdateTarget();};axis.SelectedIndexChanged+=delegate{UpdateTarget();};
        AllowDrop=true;
        DragEnter+=delegate(object sender,DragEventArgs e){e.Effect=!busy&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;};
        DragDrop+=delegate(object sender,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)){var a=(string[])e.Data.GetData(DataFormats.FileDrop);if(pending.Length>0)Queue(pending.Concat(a).ToArray());else Start(a);}};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){e.Cancel=true;cancel=true;feedback.Text=Lang.T("Bitte kurz warten, bis die laufenden Bilder fertig sind.");}};
        Resize+=delegate{Arrange();};UpdateTarget();ResumeLayout(false);Arrange();
    }
    void ChangeLanguage(){
        Lang.English=language.SelectedIndex==1;
        foreach(Control c in Controls){
            if(c is Button||c is CheckBox||c is Label && c!=folderLabel && c!=preview && c!=feedback)
                c.Text=Lang.Refresh(c.Text);
            c.AccessibleName=Lang.Refresh(c.AccessibleName);
        }
        foreach(var menu in new[]{axis,direction,depth}){
            int index=menu.SelectedIndex;
            for(int i=0;i<menu.Items.Count;i++)menu.Items[i]=Lang.Refresh(menu.Items[i].ToString());
            menu.SelectedIndex=index;menu.Invalidate();
        }
        Queue(pending);
        try{Lang.Save();ShellMenu.UpdateLabel();}
        catch(Exception e){feedback.Text=e.Message;}
    }
    Options Snapshot(){
        return new Options{Avif=avif.Checked,AvifQuality=(int)avifNumber.Value,Bits=depth.SelectedIndex==1?16:8,Jpg=jpg.Checked,Web=web.Checked,Q=(int)number.Value,WebQuality=(int)webNumber.Value,Lossless=lossless.Checked,
            Resize=resize.Checked,Height=axis.SelectedIndex==1,Size=(int)dimension.Value,Direction=direction.SelectedIndex,Gamma=gamma.Checked};
    }
    string Tail {get{return use.Checked?suffix.Text.Trim():"";}}
    void UpdateTarget(){
        for(int j=0;j<3;j++){modes[j].BackColor=j==mode?(mode==2?danger:mint):field;modes[j].ForeColor=j==mode?ink:Color.White;modes[j].Enabled=!busy;}
        browse.Visible=mode==1;folderLabel.ForeColor=mode==2?danger:light;
        folderLabel.Text=mode==1?folder:mode==2?Lang.T("Originale werden erst nach Rückfrage und Prüfung aller Ausgaben ersetzt."):Lang.T("Kopien im Quellordner. Bei gleichen Namen wird nummeriert.");
        avif.Enabled=depth.Enabled=language.Enabled=jpg.Enabled=web.Enabled=resize.Enabled=use.Enabled=browse.Enabled=!busy;
        suffix.Enabled=!busy&&use.Checked;
        bar.Enabled=number.Enabled=!busy&&jpg.Checked;
        avifBar.Enabled=avifNumber.Enabled=!busy&&avif.Checked;
        lossless.Enabled=!busy&&web.Checked;
        webBar.Enabled=webNumber.Enabled=lossless.Enabled&&!lossless.Checked;
        axis.Enabled=direction.Enabled=dimension.Enabled=gamma.Enabled=!busy&&resize.Checked;
        measure.Text=!resize.Checked?Lang.T("Originalgröße beibehalten"):axis.SelectedIndex==0?Lang.T("Höhe wird proportional berechnet"):Lang.T("Breite wird proportional berechnet");
        bool any=web.Checked||jpg.Checked||avif.Checked;
        save.Enabled=drop.Enabled=any&&!busy;
        preview.Text=any?String.Join(" + ",new[]{jpg.Checked?Lang.T("Foto")+Tail+".jpg":null,web.Checked?Lang.T("Foto")+Tail+".webp":null,avif.Checked?Lang.T("Foto")+Tail+".avif":null}.Where(x=>x!=null)):Lang.T("Mindestens ein Format auswählen");
        Text="JPEGli "+Version+" · Windows"+(pending.Length>0?" · "+pending.Length+Lang.T(" ausgewählt"):"");
        clear.Visible=!busy&&pending.Length>0;
        drop.Text=pending.Length==0?Lang.T("↓   Bilder hier ablegen oder auswählen"):(Lang.English?"Export "+pending.Length+(pending.Length==1?" image":" images"):pending.Length+" Bild"+(pending.Length==1?"":"er")+" exportieren")+(any?"   →   "+Snapshot().Formats:"");
    }
    internal bool Busy {get{return busy;}}
    internal void Queue(string[] paths){
        pending=paths.Where(Jpegli.Supported).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        feedback.Text=pending.Length==0?Lang.T("Bereit für TIFF, JPG, PNG und WebP."):Lang.T("Auswahl   ·   ")+Path.GetFileName(pending[0])+(pending.Length>1?Lang.T(" und ")+(pending.Length-1)+Lang.T(" weitere"):"");
        UpdateTarget();
    }
    bool ChooseFolder(){using(var d=new FolderBrowserDialog{Description=Lang.T("Zielordner für die komprimierten Bilder"),SelectedPath=folder}){
        if(d.ShowDialog(this)!=DialogResult.OK)return false;folder=d.SelectedPath;return true;}}
    void Pick(){
        if(pending.Length>0){Start(pending);return;}
        using(var d=new OpenFileDialog{Multiselect=true,Filter=Lang.T("Bilder|*.tif;*.tiff;*.jpg;*.jpeg;*.png;*.webp"),Title=Lang.T("Bilder zur Kompression auswählen")}){
            if(d.ShowDialog(this)==DialogResult.OK)Start(d.FileNames);}
    }
    static string SizeText(long n){return n<1048576?(n/1024.0).ToString("0.#")+" KB":(n/1048576.0).ToString("0.#")+" MB";}
    public async void Start(string[] paths) {
        if(busy)return;
        var files=paths.Where(p=>File.Exists(p)&&Jpegli.Supported(p)).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(files.Length==0){feedback.Text=Lang.T("Bitte TIFF, PNG, WebP oder JPG auswählen.");return;}
        string tail=Tail,folderOut=mode==1?folder:null;bool replace=mode==2;var o=Snapshot();
        try{o.Validate();}catch(Exception e){feedback.Text=e.Message;return;}
        if(tail.IndexOfAny(Path.GetInvalidFileNameChars())>=0){feedback.Text=Lang.T("Der Zusatz enthält ein ungültiges Zeichen.");return;}
        if(mode==1 && !Directory.Exists(folder)){feedback.Text=Lang.T("Bitte einen erreichbaren Ordner auswählen.");return;}
        if(replace) {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string path in files)foreach(string target in Jpegli.Targets(path,o,null,tail,true)){
                if(!names.Add(target)||(!target.Equals(path,StringComparison.OrdinalIgnoreCase)&&File.Exists(target))){
                    MessageBox.Show(this,Lang.T("Zielname bereits belegt. Bitte den Zusatz ändern oder Kopien erstellen.\n")+target,Lang.T("Kein Bild verändert"));return;
                }
            }
            if(MessageBox.Show(this,(Lang.English?"Replace "+files.Length+" original(s) with "+o.Formats+"?\n\n":files.Length+" Original(e) durch "+o.Formats+" ersetzen?\n\n")+Path.GetFileName(files[0])+" → "+String.Join(" + ",Jpegli.Targets(files[0],o,null,tail,true).Select(Path.GetFileName))+Lang.T("\n\nDie Originale werden nach Prüfung der Ergebnisse in den Papierkorb verschoben. Je nach Windows-Einstellungen kann dies endgültig sein. Bildgröße, Details, Ebenen und Bittiefe können verloren gehen. JPG ersetzt Transparenz durch Weiß. Nur mit Sicherung fortfahren."),Lang.T("Originale ersetzen"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        }
        pending=new string[0];busy=true;cancel=false;stop.Visible=stop.Enabled=true;UpdateTarget();
        progress.Maximum=files.Length;progress.Value=0;feedback.Text=Lang.T("JPEGli startet …");showFolder.Enabled=false;
        int done=0,errors=0;long before=0,after=0;last="";object sync=new object();
        var elapsed=Stopwatch.StartNew();
        try{
            await Task.Run(()=>Parallel.ForEach(files,new ParallelOptions{MaxDegreeOfParallelism=Jpegli.Workers},(path,state)=>{
                if(cancel){state.Stop();return;}
                try{
                    long n=new FileInfo(path).Length;
                    var results=Jpegli.ProcessFile(path,o,folderOut,tail,replace,false,false);
                    long bytes=results.Sum(result=>new FileInfo(result).Length);
                    lock(sync){last=Path.GetDirectoryName(results[0]);before+=n;after+=bytes;}
                }catch(Exception e){Interlocked.Increment(ref errors);Jpegli.Log(Lang.T("FEHLER ")+path+"  "+e.Message);}
                int count=Interlocked.Increment(ref done);
                BeginInvoke((Action)delegate{progress.Value=Math.Max(progress.Value,count);if(!cancel)feedback.Text=progress.Value+" / "+files.Length+"   ·   "+(progress.Value/Math.Max(.01,elapsed.Elapsed.TotalSeconds)).ToString("0.0")+Lang.T(" Bilder/s   ·   ")+Path.GetFileName(path);});
            }));
            elapsed.Stop();
            feedback.Text=(cancel?Lang.T("Gestoppt   ·   "):"")+(done-errors)+" / "+files.Length+Lang.T(" fertig   ·   ")+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" s   ·   "+SizeText(before)+" → "+SizeText(after)+(errors>0?"   ·   "+errors+Lang.T(" Fehler, siehe Protokoll"):"")+(paths.Length>files.Length?"   ·   "+(paths.Length-files.Length)+Lang.T(" ignoriert"):"");
        }catch(Exception e){feedback.Text=e.Message;}
        finally{
            busy=false;stop.Visible=false;drop.Enabled=true;showFolder.Enabled=Directory.Exists(last);
            UpdateTarget();
        }
    }
}

