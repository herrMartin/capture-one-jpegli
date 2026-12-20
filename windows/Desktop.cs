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
    internal int Value=90;
    public Action<int> Change;
    public QualityBar(){
        DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;AccessibleName="Qualität";AccessibleRole=AccessibleRole.Slider;
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        float m=Height*.38f,y=Height/2f,end=Width-m,x=m+(end-m)*(Value-1)/99f;
        using(var rail=new Pen(Color.FromArgb(52,63,93),Height*.18f){StartCap=LineCap.Round,EndCap=LineCap.Round})
            g.DrawLine(rail,m,y,end,y);
        using(var brush=new LinearGradientBrush(ClientRectangle,Color.FromArgb(0,175,253),Color.FromArgb(99,255,177),0f))
        using(var p=new Pen(brush,Height*.18f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
            g.DrawLine(p,m,y,x,y);
            using(var glow=new SolidBrush(Color.FromArgb(Focused?95:45,49,245,219)))g.FillEllipse(glow,x-m,y-m,2*m,2*m);
            float r=m*.69f;g.FillEllipse(Brushes.White,x-r,y-r,2*r,2*r);r*=.58f;g.FillEllipse(brush,x-r,y-r,2*r,2*r);
        }
    }
    void SetAt(int x){float m=Height*.38f;Change((int)Math.Round(1+99*(x-m)/(Width-2*m)));}
    protected override void OnMouseDown(MouseEventArgs e){Focus();if(e.Button==MouseButtons.Left)SetAt(e.X);}
    protected override void OnMouseMove(MouseEventArgs e){if(e.Button==MouseButtons.Left)SetAt(e.X);}
    protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Left)Change(Value-1);if(e.KeyCode==Keys.Right)Change(Value+1);if(e.KeyCode==Keys.Home)Change(1);if(e.KeyCode==Keys.End)Change(100);}
    protected override void OnGotFocus(EventArgs e){Invalidate();}
    protected override void OnLostFocus(EventArgs e){Invalidate();}
}
class Desktop:Form {
    static Color bg=Color.FromArgb(6,10,35),card=Color.FromArgb(18,26,57),light=Color.FromArgb(175,193,221),
       mint=Color.FromArgb(91,248,202),ink=Color.FromArgb(4,23,42),field=Color.FromArgb(33,46,81),danger=Color.FromArgb(255,176,132);
    NumericUpDown number; QualityBar bar;Label feedback,preview,folderLabel;ProgressBar progress;
    TextBox suffix;CheckBox use;Button[] modes=new Button[3];Button drop,browse,stop,showFolder,save;
    string folder="",last="";int mode;bool busy;volatile bool cancel;
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        var win=new Desktop();
        if(args.Length>0)win.Shown+=delegate{win.Start(args);};
        Application.Run(win);
    }
    static Font F(float size,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);}
    T Put<T>(T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);Controls.Add(c);return c;}
    Label L(string s,int x,int y,int w,int h,float f,Color color,bool bold=false){
        return Put(new Label{Text=s,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Font=F(f,bold),ForeColor=color,BackColor=Color.Transparent,UseMnemonic=false},x,y,w,h);
    }
    Button Btn(string s,int x,int y,int w,int h,Action action){
        var b=Put(new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=field,ForeColor=Color.White,Font=F(14,true),Cursor=Cursors.Hand},x,y,w,h);
        b.FlatAppearance.BorderSize=0;b.Click+=delegate{action();};return b;
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);float s=ClientSize.Width/610f;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        g.ScaleTransform(s,s);
        foreach(Rectangle r in new[]{new Rectangle(22,96,566,136),new Rectangle(22,246,566,205)}){
            using(var p=new GraphicsPath())using(var b=new SolidBrush(card)){
                p.AddArc(r.Left,r.Top,28,28,180,90);p.AddArc(r.Right-28,r.Top,28,28,270,90);
                p.AddArc(r.Right-28,r.Bottom-28,28,28,0,90);p.AddArc(r.Left,r.Bottom-28,28,28,90,90);p.CloseFigure();g.FillPath(b,p);
            }
        }
    }
    public Desktop(){
        SuspendLayout();DoubleBuffered=true;Text="JPEGli 1.1.1 · Windows";BackColor=bg;ForeColor=Color.White;
        Font=F(14);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(610,690);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var logo=Assembly.GetExecutingAssembly().GetManifestResourceStream("Logo.png");
        Put(new PictureBox{Image=Image.FromStream(logo),SizeMode=PictureBoxSizeMode.Zoom},23,17,62,62);
        L("JPEGli",98,12,175,42,30,Color.White,true);
        L("Bildkompression  /  TIFF und JPEG",100,52,325,24,14,light);
        Btn("Protokoll",478,30,108,34,delegate{string f=Path.Combine(Jpegli.Home,"Export.log");if(File.Exists(f))Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+f+"\"");else MessageBox.Show("Noch keine Exporte.");});
        L("JPEG-Qualität",40,108,180,28,18,Color.White,true);
        Btn("Standard 90",431,109,133,30,delegate{number.Value=90;});
        number=Put(new NumericUpDown{Minimum=1,Maximum=100,Value=90,BackColor=field,ForeColor=mint,BorderStyle=BorderStyle.None,Font=F(25,true),TextAlign=HorizontalAlignment.Center,AccessibleName="Qualität eingeben"},472,157,90,37);
        bar=Put(new QualityBar{BackColor=card},31,149,423,42);
        bar.Change=n=>number.Value=Math.Max(1,Math.Min(100,n));number.ValueChanged+=delegate{bar.Value=(int)number.Value;bar.Invalidate();};
        try{number.Value=Jpegli.Quality;}catch{}
        L("Kleinere Datei",40,193,165,23,13,light);L("Mehr Details",357,193,104,23,13,light);
        L("Speicherort",40,254,179,32,18,Color.White,true);
        string[] labels={"Neben Original","Eigener Ordner","Original ersetzen"};
        for(int i=0;i<3;i++){int j=i;modes[i]=Btn(labels[i],42+177*i,294,169,37,delegate{if(j==1 && folder=="" && !ChooseFolder())return;mode=j;UpdateTarget();});}
        folderLabel=L("",41,339,524,29,14,light);
        browse=Btn("Ändern",475,338,90,31,delegate{ChooseFolder();UpdateTarget();});
        use=Put(new CheckBox{Text="Namenszusatz",Checked=true,ForeColor=Color.White,BackColor=card,Font=F(14,true)},43,375,151,31);
        suffix=Put(new TextBox{Text="-JPEGli",MaxLength=70,BorderStyle=BorderStyle.FixedSingle,Font=F(16),BackColor=field,ForeColor=Color.White,AccessibleName="Namenszusatz"},199,378,365,31);
        preview=L("",41,408,525,28,14,mint);
        suffix.TextChanged+=delegate{UpdateTarget();};use.CheckedChanged+=delegate{UpdateTarget();};
        drop=Btn("↓   Bilder hier ablegen oder auswählen",22,469,566,78,Pick);
        drop.BackColor=Color.FromArgb(10,45,65);drop.ForeColor=mint;drop.Font=F(20,true);drop.FlatAppearance.BorderSize=1;drop.FlatAppearance.BorderColor=mint;
        drop.FlatAppearance.MouseOverBackColor=Color.FromArgb(12,65,84);
        feedback=L("Bereit für einzelne Bilder oder ganze Stapel.",23,557,562,28,14,light);
        progress=Put(new ProgressBar{Style=ProgressBarStyle.Continuous},24,595,562,7);
        showFolder=Btn("Zielordner öffnen",22,624,175,41,delegate{if(Directory.Exists(last))Process.Start("explorer.exe","\""+last+"\"");});
        showFolder.Enabled=false;
        stop=Btn("Anhalten",460,624,126,41,delegate{cancel=true;stop.Enabled=false;feedback.Text="Laufende Bilder werden noch abgeschlossen.";});stop.Visible=false;
        save=Btn("Qualität speichern",211,624,226,41,delegate{try{Jpegli.Quality=(int)number.Value;feedback.Text="Qualität "+number.Value+" für App und Capture One gespeichert.";}catch(Exception e){MessageBox.Show(e.Message);}});save.ForeColor=mint;
        AllowDrop=true;
        DragEnter+=delegate(object sender,DragEventArgs e){e.Effect=!busy&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;};
        DragDrop+=delegate(object sender,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))Start((string[])e.Data.GetData(DataFormats.FileDrop));};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){e.Cancel=true;cancel=true;feedback.Text="Bitte kurz warten, bis die laufenden Bilder fertig sind.";}};
        UpdateTarget();ResumeLayout(false);
    }
    string Tail {get{return use.Checked?suffix.Text.Trim():"";}}
    void UpdateTarget(){
        for(int j=0;j<3;j++){modes[j].BackColor=j==mode?(mode==2?danger:mint):field;modes[j].ForeColor=j==mode?ink:Color.White;}
        browse.Visible=mode==1;folderLabel.Width=mode==1?420:525;folderLabel.ForeColor=mode==2?danger:light;
        folderLabel.Text=mode==1?folder:mode==2?"Originale werden nach Prüfung der JPGs ersetzt. Mit Rückfrage.":"Kopien im Quellordner. Bei gleichen Namen wird nummeriert.";
        suffix.Enabled=use.Checked;preview.Text="Vorschau     Foto.tif  →  Foto"+Tail+".jpg";
    }
    bool ChooseFolder(){using(var d=new FolderBrowserDialog{Description="Zielordner für die komprimierten JPGs",SelectedPath=folder}){
        if(d.ShowDialog(this)!=DialogResult.OK)return false;folder=d.SelectedPath;return true;}}
    void Pick(){using(var d=new OpenFileDialog{Multiselect=true,Filter="Bilder|*.tif;*.tiff;*.jpg;*.jpeg",Title="Bilder zur Kompression auswählen"}){
        if(d.ShowDialog(this)==DialogResult.OK)Start(d.FileNames);}}
    static string SizeText(long n){return n<1048576?(n/1024.0).ToString("0.#")+" KB":(n/1048576.0).ToString("0.#")+" MB";}
    public async void Start(string[] paths) {
        if(busy)return;
        var files=paths.Where(p=>File.Exists(p)&&Jpegli.Supported(p)).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(files.Length==0){feedback.Text="Bitte TIFF- oder JPEG-Dateien auswählen.";return;}
        string tail=Tail,folderOut=mode==1?folder:null;bool replace=mode==2;int q=(int)number.Value;
        if(tail.IndexOfAny(Path.GetInvalidFileNameChars())>=0){feedback.Text="Der Zusatz enthält ein ungültiges Zeichen.";return;}
        if(mode==1 && !Directory.Exists(folder)){feedback.Text="Bitte einen erreichbaren Ordner auswählen.";return;}
        if(replace) {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string path in files){
                string target=Jpegli.Target(path,null,tail,true);
                if(!names.Add(target)||(!target.Equals(path,StringComparison.OrdinalIgnoreCase)&&File.Exists(target))){
                    MessageBox.Show(this,"Zielname bereits belegt. Bitte den Zusatz ändern oder Kopien erstellen.\n"+target,"Kein Bild verändert");return;
                }
            }
            if(MessageBox.Show(this,files.Length+" Original(e) durch verlustbehaftete JPEGs ersetzen?\n\nBeispiel\n"+Path.GetFileName(files[0])+" → "+Path.GetFileName(Jpegli.Target(files[0],null,tail,true))+"\n\nDie Originale werden nach Prüfung der Ergebnisse in den Papierkorb verschoben. Je nach Windows-Einstellungen kann dies endgültig sein. TIFFs verlieren dabei Bittiefe und ggf. Ebenen. Nur mit Sicherung fortfahren.","Originale ersetzen",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        }
        busy=true;cancel=false;stop.Visible=stop.Enabled=true;drop.Enabled=false;
        foreach(var b in modes)b.Enabled=false;use.Enabled=suffix.Enabled=browse.Enabled=number.Enabled=bar.Enabled=false;
        progress.Maximum=files.Length;progress.Value=0;feedback.Text="JPEGli startet …";showFolder.Enabled=false;
        int done=0,errors=0;long before=0,after=0;last="";object sync=new object();
        var elapsed=Stopwatch.StartNew();
        try{
            await Task.Run(()=>Parallel.ForEach(files,new ParallelOptions{MaxDegreeOfParallelism=Jpegli.Workers},(path,state)=>{
                if(cancel){state.Stop();return;}
                try{
                    long n=new FileInfo(path).Length;
                    string result=Jpegli.Drop(path,q,folderOut,tail,replace);
                    long bytes=new FileInfo(result).Length;
                    lock(sync){last=Path.GetDirectoryName(result);before+=n;after+=bytes;}
                }catch(Exception e){Interlocked.Increment(ref errors);Jpegli.Log("FEHLER "+path+"  "+e.Message);}
                int count=Interlocked.Increment(ref done);
                BeginInvoke((Action)delegate{progress.Value=Math.Max(progress.Value,count);if(!cancel)feedback.Text=progress.Value+" / "+files.Length+"   ·   "+(progress.Value/Math.Max(.01,elapsed.Elapsed.TotalSeconds)).ToString("0.0")+" Bilder/s   ·   "+Path.GetFileName(path);});
            }));
            elapsed.Stop();
            feedback.Text=(cancel?"Gestoppt   ·   ":"")+(done-errors)+" / "+files.Length+" fertig   ·   "+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" s   ·   "+SizeText(before)+" → "+SizeText(after)+(errors>0?"   ·   "+errors+" Fehler, siehe Protokoll":"")+(paths.Length>files.Length?"   ·   "+(paths.Length-files.Length)+" ignoriert":"");
        }catch(Exception e){feedback.Text=e.Message;}
        finally{
            busy=false;stop.Visible=false;drop.Enabled=true;showFolder.Enabled=Directory.Exists(last);
            foreach(var b in modes)b.Enabled=true;use.Enabled=browse.Enabled=number.Enabled=bar.Enabled=true;UpdateTarget();
        }
    }
}

