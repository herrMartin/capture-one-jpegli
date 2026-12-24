// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Markup;
using Microsoft.Win32;

internal sealed class Desktop : Window {
    const string Version=BuildInfo.Label;
    static readonly Brush pink=Paint("#FF2184"),card=Paint("#111015"),muted=Paint("#D2CDD7"),edge=Paint("#716C76");
    static readonly int[] scales={75,85,90,100,110,125,150};
    readonly ScrollViewer viewport=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly StackPanel root=new StackPanel{Width=1100,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
    readonly List<FrameworkElement> edit=new List<FrameworkElement>();
    IntField number,webNumber,avifNumber,dimension,maximum;
    Rail bar,webBar,avifBar,range;
    TextBlock feedback,folderLabel,selection,safety,measure,gpuDevice;
    TextBlock[] preview=new TextBlock[3];
    ComboBox axis,direction,language,depth,location,zoom,gpuMode;
    ProgressBar progress;
    TextBox suffix;
    CheckBox jpg,web,avif,lossless,resize,gamma,use,folders;
    Button drop,browse,stop,showFolder,save,clear,export,eight,ten,gear;
    FrameworkElement settings;
    string folder="",last="";
    int mode,avifDepth,percent;
    bool busy,building;
    volatile bool cancel;
    string[] pending=new string[0];

    [STAThread] static void Main(string[] args){
        if(args.Length>0&&args[0]=="--selection"){
            try{args=Explorer.Read(args);}catch(Exception e){MessageBox.Show(e.Message,"JPEGli");return;}
        }
        var app=new Application();
        var win=new Desktop();
        if(args.Length>0)win.Queue(args);
        app.Run(win);
    }
    static string T(string de,string en){return Lang.English?en:de;}
    static Brush Paint(string hex){var b=(Brush)new BrushConverter().ConvertFromString(hex);b.Freeze();return b;}
    static FrameworkElement Gap(double width){return new Border{Width=width};}
    static Border Line(){return new Border{Background=Paint("#47434C"),Height=1,Margin=new Thickness(0,4,0,4)};}
    static TextBlock Label(string s,double font=18,Brush color=null){
        return new TextBlock{Text=s,FontWeight=FontWeights.SemiBold,Foreground=color??Brushes.White,
            FontSize=font,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    }
    static TextBlock Glyph(string glyph,double size=25,Brush color=null){
        var icon=Label(glyph,size,color??pink);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.FontWeight=FontWeights.Normal;return icon;
    }
    static FrameworkElement FolderIcon(){
        return new System.Windows.Shapes.Path{Data=Geometry.Parse("M 2 4 L 11 4 L 14 7 L 29 7 Q 31 7 31 9 L 31 24 Q 31 26 29 26 L 3 26 Q 1 26 1 24 L 1 6 Q 1 4 2 4 Z"),
            Stroke=pink,StrokeThickness=2.4,StrokeLineJoin=PenLineJoin.Round,VerticalAlignment=VerticalAlignment.Center};
    }
    static StackPanel Stack(params UIElement[] children){
        var p=new StackPanel();foreach(var c in children)p.Children.Add(c);return p;
    }
    static Grid Row(double height,params FrameworkElement[] items){
        var g=new Grid{Height=height};
        foreach(var c in items){
            // The one flexible cell in each row is marked with a star.
            bool flex=c.Tag as string=="*";
            g.ColumnDefinitions.Add(new ColumnDefinition{Width=flex?new GridLength(1,GridUnitType.Star):GridLength.Auto});
            Grid.SetColumn(c,g.Children.Count);g.Children.Add(c);
        }
        return g;
    }
    static TItem Flex<TItem>(TItem c) where TItem:FrameworkElement {c.Tag="*";return c;}
    static TItem W<TItem>(TItem c,double w) where TItem:FrameworkElement {c.Width=w;return c;}
    static Border Card(UIElement content){
        return new Border{Background=card,BorderBrush=edge,BorderThickness=new Thickness(1.3),CornerRadius=new CornerRadius(16),
            Padding=new Thickness(21,12,21,12),Child=content};
    }
    static TItem Help<TItem>(TItem c,string description,string name=null) where TItem:FrameworkElement {
        c.ToolTip=new ToolTip{Content=new TextBlock{Text=description,MaxWidth=410,TextWrapping=TextWrapping.Wrap,FontSize=17,Foreground=Brushes.White},
            Background=Paint("#29242E"),BorderBrush=pink,Padding=new Thickness(12,9,12,9)};
        ToolTipService.SetShowOnDisabled(c,true);ToolTipService.SetInitialShowDelay(c,330);ToolTipService.SetShowDuration(c,30000);
        c.SetValue(AutomationProperties.HelpTextProperty,description);
        if(name!=null)AutomationProperties.SetName(c,name);
        return c;
    }
    static Button Btn(string label,Action action,string help,double font=18){
        var b=new Button{Content=label,FontSize=font,Height=41,VerticalAlignment=VerticalAlignment.Center};
        b.Click+=delegate{try{action();}catch(Exception e){MessageBox.Show(e.Message,"JPEGli");}};
        return Help(b,help,label);
    }
    static CheckBox Box(string label,bool on,string help,double font=18){
        return Help(new CheckBox{Content=label,IsChecked=on,FontSize=font,VerticalAlignment=VerticalAlignment.Center},help,label);
    }
    static ComboBox Menu(string title,string[] items,int selected,string help,int width,params string[] hints){
        var c=new ComboBox{FontSize=18,Height=41,Width=width,VerticalAlignment=VerticalAlignment.Center};
        for(int i=0;i<items.Length;i++)c.Items.Add(Help(new ComboBoxItem{Content=items[i]},i<hints.Length?hints[i]:help,items[i]));
        c.SelectedIndex=selected;
        return Help(c,help,title);
    }
    static bool On(CheckBox c){return c.IsChecked==true;}
    static void Visible(UIElement c,bool show){c.Visibility=show?Visibility.Visible:Visibility.Collapsed;}
    static Brush Sky(){
        // A small cached tile keeps window resizing and scrolling independent of the number of stars.
        var visual=new DrawingGroup();var random=new Random(31);
        using(var dc=visual.Open()){
            dc.PushClip(new RectangleGeometry(new Rect(0,0,680,440)));
            dc.DrawRectangle(Paint("#08070B"),null,new Rect(0,0,680,440));
            var halo=new RadialGradientBrush(Color.FromArgb(72,202,15,99),Color.FromArgb(0,202,15,99));
            dc.PushTransform(new RotateTransform(-25,365,76));
            dc.DrawEllipse(halo,null,new Point(365,76),244,72);dc.Pop();
            Brush[] dust={Paint("#933559"),Paint("#BA4379"),Paint("#513143"),Paint("#DD8CB6")};
            for(int i=0;i<570;i++){
                double r=.28+.73*random.NextDouble();
                dc.DrawEllipse(dust[i%4],null,new Point(random.Next(680),random.Next(440)),r,r);
            }
            dc.Pop();
        }
        var sky=new DrawingBrush(visual){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,680,440)};
        sky.Freeze();return sky;
    }
    static BitmapSource Logo(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Logo.png")){
            var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;
            b.DecodePixelWidth=192;b.StreamSource=s;b.EndInit();b.Freeze();return b;
        }
    }
    public Desktop(){
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
            Resources=(ResourceDictionary)XamlReader.Load(s);
        Background=Sky();Foreground=Brushes.White;FontSize=18;FontFamily=new FontFamily("Segoe UI");
        UseLayoutRounding=true;WindowStartupLocation=WindowStartupLocation.CenterScreen;Icon=Logo();
        MinWidth=560;MinHeight=420;Content=viewport;viewport.Content=root;root.Margin=new Thickness(16,6,16,10);
        Options o;bool reset=false;
        try{o=Options.Load();}catch{o=new Options();reset=true;}
        Build(o,"-JPEGli",true);
        if(reset)feedback.Text=Lang.T("Einstellungen nicht lesbar. Bitte neu speichern.");
        AllowDrop=true;
        DragOver+=delegate(object sender,DragEventArgs e){e.Effects=!busy&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        Drop+=delegate(object sender,DragEventArgs e){if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))Queue(pending.Concat((string[])e.Data.GetData(DataFormats.FileDrop)).ToArray());};
        Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(busy){e.Cancel=true;cancel=true;feedback.Text=Lang.T("Bitte kurz warten, bis die laufenden Bilder fertig sind.");}};
    }
    void Scale(int value){
        percent=value;double scale=value/100.0;
        root.LayoutTransform=new ScaleTransform(scale,scale);
        Rect area=SystemParameters.WorkArea;
        if(WindowState!=WindowState.Normal)return;
        Width=Math.Min(area.Width-12,Math.Ceiling(1100*scale)+74);
        Height=Math.Min(area.Height-12,Math.Ceiling(834*scale)+68);
        if(IsVisible){Left=Math.Max(area.Left,Math.Min(Left,area.Right-Width));Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-Height));}
    }
    void Build(Options o,string tail,bool useTail){
        building=true;root.Children.Clear();edit.Clear();avifDepth=o.AvifDepth;
        root.Children.Add(Header(o));
        var left=Formats(o);var right=Destination(o,tail,useTail);
        root.Children.Add(Row(395,W(left,590),Gap(14),Flex(right)));
        root.Children.Add(new Border{Height=14});
        var size=Sizing(o);root.Children.Add(size);
        root.Children.Add(new Border{Height=14});
        root.Children.Add(Actions());
        edit.AddRange(new FrameworkElement[]{left,right,size,settings,language,zoom,drop});
        foreach(var c in new[]{jpg,web,avif,lossless,resize,use,folders}){
            c.Checked+=delegate{UpdateTarget();};c.Unchecked+=delegate{UpdateTarget();};
        }
        suffix.TextChanged+=delegate{UpdateTarget();};
        building=false;Scale(o.Zoom);Queue(pending);showFolder.IsEnabled=Directory.Exists(last);
    }
    FrameworkElement Header(Options o){
        var zooms=scales.Concat(new[]{o.Zoom}).Distinct().OrderBy(x=>x).ToArray();
        zoom=Menu("Zoom",zooms.Select(v=>"Aa   "+v+" %").ToArray(),Array.IndexOf(zooms,o.Zoom),
            T("Vergrößert Schrift, Symbole und Regler. Mit der Vorgabe speichern.","Scales text, icons and controls. Save the preset to remember this size."),141);
        zoom.SelectionChanged+=delegate{if(!building)Scale(zooms[zoom.SelectedIndex]);};
        language=Menu("Language / Sprache",new[]{"Deutsch","English"},Lang.English?1:0,
            T("Sprache der App und der Plug-in-Texte ändern.","Change the language of the app and plug-in."),144);
        language.SelectionChanged+=delegate{
            if(building)return;
            Lang.English=language.SelectedIndex==1;
            Build(Snapshot(),suffix.Text,On(use));
            try{Lang.Save();ShellMenu.UpdateLabel();}catch(Exception e){feedback.Text=e.Message;}
        };
        depth=Menu(Lang.T("Verarbeitung"),new[]{Lang.T("8 Bit/Kanal"),Lang.T("16 Bit/Kanal")},o.Bits==16?1:0,
            T("Verarbeitung in der App. In Capture One entscheidet die Bittiefe des TIFF-Rezepts. Die AVIF-Bittiefe wird separat gewählt.",
              "Standalone processing. Capture One follows the TIFF recipe. AVIF depth is set separately."),177,
            T("Reduziert die interne Präzision für JPG und WebP auf 8 Bit.","Use 8-bit working precision for JPG and WebP."),
            T("Erhält die feinen Abstufungen höherbittiger Quellen bis zur Übergabe an JPEGli.","Keep high-bit-depth gradations until the JPEGli encoder."));
        var log=Btn(Lang.T("Protokoll"),delegate{
            string f=Path.Combine(Jpegli.Home,"Export.log");
            if(File.Exists(f))Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+f+"\"");
            else MessageBox.Show(Lang.T("Noch keine Exporte."));
        },T("Zeigt Details zu den Exporten und mögliche Fehler.","Read export details and error messages."));
        var github=Btn("GitHub  ↗",()=>Process.Start(new ProcessStartInfo("https://github.com/herrMartin/capture-one-jpegli"){UseShellExecute=true}),
            T("Anleitung, Quellcode und Downloads im Browser öffnen.","Open the guide, source code and downloads in your browser."));
        var reset=Btn(T("JPG auf 90","Reset JPG to 90"),delegate{number.Value=90;},
            T("Setzt nur die JPG-Qualität auf den Standardwert 90 zurück.","Reset only JPG quality to the default of 90."));
        gpuDevice=Label("",16,muted);
        settings=Card(Row(48,Label(Lang.T("Verarbeitung")),Gap(16),depth,Gap(18),reset,Gap(20),Flex(gpuDevice),Gap(16),log,Gap(14),github));
        Visible(settings,false);
        gear=W(Btn(T("Einstellungen","Settings"),delegate{
            Visible(settings,settings.Visibility!=Visibility.Visible);RefreshGpuDevice();
        },T("Bittiefe, JPG-Standard, erkannte GPU, Protokoll und GitHub ein- oder ausblenden.",
            "Toggle processing depth, JPG reset, detected GPU, log and GitHub.")),49);
        gear.Content=Glyph("\uE713",26,Brushes.White);gear.Padding=new Thickness(0);edit.Add(gear);
        selection=Label("",21);
        clear=Btn(T("Leeren","Clear"),delegate{Queue(new string[0]);},T("Entfernt die Auswahl aus der Liste. Alle Dateien bleiben erhalten.","Clear the selection. Files on disk are untouched."),16);
        clear.Height=35;
        return Stack(Row(78,Help(new Image{Source=Icon,Width=57,Height=57},"JPEGli "+Version),Gap(13),Label("JPEGli",34),Gap(30),
            Glyph("\uE91B",25,Brushes.White),Gap(14),Flex(selection),clear,Gap(14),zoom,Gap(14),language,Gap(14),gear),settings);
    }
    async void RefreshGpuDevice(){
        // Avoid initializing the graphics driver at launch or in CPU-only mode.
        if(settings.Visibility!=Visibility.Visible)return;
        var menu=gpuMode;int mode=menu.SelectedIndex;
        string device=null;
        if(mode!=2){
            gpuDevice.Text=T("GPU wird ermittelt …","Detecting GPU…");
            device=await Task.Run(()=>GpuResize.DeviceName);
            if(menu!=gpuMode||menu.SelectedIndex!=mode)return;
        }
        gpuDevice.Text=Lang.GpuDevice(mode,device);
        Help(gpuDevice,gpuDevice.Text+"\n"+Lang.GpuHelp);
    }
    Grid Format(CheckBox enable,int value,int low,out IntField input,out Rail rail,string tip,FrameworkElement option=null){
        string name=enable.Content+" "+Lang.T("Qualität");
        input=W(Help(new IntField(value,low,100),tip,name),78);
        rail=Help(new Rail(input,low,100),tip,name);
        return Row(57,W(enable,144),option??Gap(0),Flex(rail),Gap(14),input);
    }
    Border Formats(Options o){
        jpg=Box("JPG",o.Jpg,T("Kompatibles JPEG mit JPEGli. Transparente Bereiche werden weiß.","JPEGli creates standard JPEGs. Transparent areas become white."),25);
        web=Box("WebP",o.Web,T("WebP mit Transparenz und 8 Bit pro Kanal ausgeben.","Export WebP with transparency at 8 bits per channel."),25);
        avif=Box("AVIF",o.Avif,T("AVIF mit 8 oder 10 Bit exportieren. Das Codieren kann länger dauern.","Export 8- or 10-bit AVIF. Encoding may take longer."),25);
        lossless=Box(T("WebP verlustfrei","Lossless WebP"),o.Lossless,T("WebP ohne Qualitätsverlust nach der Umwandlung in 8 Bit speichern. Der Qualitätsregler entfällt.","Lossless WebP after conversion to 8 bits. The quality setting is ignored."),16);
        var j=Format(jpg,o.Q,1,out number,out bar,T("JPG von 1 bis 100. Höhere Werte erhalten mehr Details und erzeugen meist größere Dateien. Standard ist 90.","JPG from 1 to 100. Higher values retain more detail and usually produce larger files. The default is 90."));
        var w=Format(web,o.WebQuality,0,out webNumber,out webBar,T("WebP von 0 bis 100. Höhere Werte erhalten mehr Details. Gilt nur bei verlustbehafteter Kompression.","WebP from 0 to 100. Higher values retain more detail. Only used in lossy mode."));
        var a=Format(avif,o.AvifQuality,0,out avifNumber,out avifBar,T("AVIF von 0 bis 100. Höhere Werte reduzieren Kompressionsartefakte und benötigen meist mehr Speicher.","AVIF from 0 to 100. Higher values reduce compression artifacts and usually use more space."));
        eight=W(Btn("8 Bit",delegate{avifDepth=8;UpdateTarget();},T("Auch höherbittige Quellen als AVIF mit 8 Bit pro Kanal exportieren.","Export even higher-bit-depth images as 8-bit AVIF.")),103);
        ten=W(Btn("10 Bit",delegate{avifDepth=10;UpdateTarget();},T("Für Quellen über 8 Bit mehr Tonwertstufen erhalten. 8-Bit-Quellen bleiben automatisch bei 8 Bit.","Preserve more tones for sources above 8 bits. 8-bit sources automatically remain 8-bit.")),103);
        return Card(Stack(Row(42,Glyph("\uE81E"),Gap(14),Label(T("Ausgabeformate","Output formats"),28)),
            Row(34,Gap(144),Flex(Label(Lang.T("Qualität"),17,muted)),lossless),
            j,Line(),w,Line(),a,Line(),
            Row(51,Label(T("AVIF-Bittiefe","AVIF bit depth"),21),Gap(22),eight,Gap(5),ten),
            Help(Row(35,Glyph("\uE946",20,muted),Gap(12),Label(T("8-Bit-Fotos bleiben automatisch bei 8 Bit.","8-bit photos always stay 8-bit."),17,muted)),
                T("Bei gemischten Stapeln wird jedes Bild einzeln geprüft.","Each image is checked separately in a mixed batch."))));
    }
    Border Destination(Options o,string tail,bool useTail){
        location=Menu(Lang.T("Speicherort"),new[]{Lang.T("Neben Original"),Lang.T("Eigener Ordner"),Lang.T("Original ersetzen")},mode,
            T("Speicherort für die App wählen. In Capture One gilt das Exportrezept.","Choose the app output location. Capture One uses its export recipe."),270,
            T("Kopien neben der jeweiligen Quelldatei speichern.","Save copies beside each source file."),
            T("Einen gemeinsamen Zielordner für alle Bilder wählen.","Choose one folder for all images."),
            T("Erst nach Rückfrage und Prüfung ersetzen. Deaktiviert Formatordner. Nur mit Sicherung verwenden.","Replace only after confirmation and verification. Turns off format folders. Back up originals first."));
        location.SelectionChanged+=delegate{
            if(building||location.SelectedIndex==mode)return;
            if(location.SelectedIndex==1&&folder==""&&!ChooseFolder()){location.SelectedIndex=mode;return;}
            mode=location.SelectedIndex;if(mode==2)folders.IsChecked=false;UpdateTarget();
        };
        browse=Btn(Lang.T("Ändern"),delegate{if(ChooseFolder()){location.SelectedIndex=1;UpdateTarget();}},
            T("Zielordner auswählen und für diesen Stapel verwenden.","Choose a destination for this batch."));
        folderLabel=Label("",16,muted);
        folders=Box(T("Je Format einen Ordner anlegen","Create a folder for each format"),o.Folders,
            T("Erstellt im Zielordner nur die gewählten Unterordner JPG, WebP und AVIF. Bei Namenskonflikten wird nummeriert. Beim Ersetzen nicht verfügbar.",
              "Create only the selected JPG, WebP and AVIF folders. Name conflicts are numbered. Unavailable in replace mode."));
        use=Box(Lang.T("Namenszusatz"),useTail,T("Hängt den Text vor der Dateiendung an. Gilt nur für diesen Stapel in der App.","Add text before the extension. Applies to this app batch only."),17);
        suffix=Help(new TextBox{Text=tail,FontSize=17,Height=35,MaxLength=70},
            T("Beispiel „-Web“ ergibt Foto-Web.jpg. Capture One verwendet den Namen aus dem Rezept.","For example, “-Web” creates Photo-Web.jpg. Capture One uses the recipe name."),Lang.T("Namenszusatz"));
        for(int i=0;i<preview.Length;i++)preview[i]=Label("",18);
        safety=Label("",17);
        return Card(Stack(Row(42,FolderIcon(),Gap(14),Label(Lang.T("Speicherort"),28)),
            Row(54,location,Gap(12),Flex(browse)),Row(29,Flex(folderLabel)),Row(44,folders),
            Row(34,Flex(preview[0])),Row(34,Flex(preview[1])),Row(34,Flex(preview[2])),Line(),
            Row(46,use,Gap(12),Flex(suffix)),Row(35,Glyph("\uEA18",20),Gap(10),Flex(safety))));
    }
    Border Sizing(Options o){
        resize=Box(T("Bildgröße ändern","Resize images"),o.Resize,
            T("Ein Zielmaß für jedes Bild berechnen. Ausgeschaltet bleibt die Originalgröße erhalten.","Apply a target length to each image. Turn off to keep original dimensions."),26);
        resize.Style=(Style)FindResource("Switch");
        axis=Menu(T("Kante","Edge"),new[]{Lang.T("Breite"),Lang.T("Höhe"),T("Längste Kante","Longest edge"),T("Kürzeste Kante","Shortest edge")},o.Axis,
            T("Welche Seite soll das Pixelmaß erhalten? Die andere wird proportional berechnet.","Choose the side to measure. The other side is calculated proportionally."),210,
            T("Die Breite nach Berücksichtigung der Ausrichtung festlegen.","Set width after applying image orientation."),
            T("Die Höhe nach Berücksichtigung der Ausrichtung festlegen.","Set height after applying image orientation."),
            T("Begrenzt die längere Seite bei Hoch- und Querformat auf dasselbe Maß.","Use the same long edge for portrait and landscape images."),
            T("Gibt die kürzere Seite vor. Die lange Seite kann deutlich größer werden.","Set the short side. The longer side may be much larger."));
        dimension=W(Help(new IntField(o.Size,1,Options.MaxSize),
            T("Freies Maß in Pixeln. Größere Eingaben erweitern den Regler automatisch. Die technischen Bildgrenzen gelten für beide Seiten.",
              "Enter an exact pixel count. Larger values extend the slider automatically. Image format limits apply to both sides."),Lang.T("Pixel")),107);
        direction=Menu(Lang.T("Skalierung"),new[]{Lang.T("Nur verkleinern"),Lang.T("Nur vergrößern"),T("Beide Richtungen","Both directions")},o.Direction,
            T("Legt fest, ob kleinere oder größere Originale unverändert bleiben.","Choose when images should keep their original size."),224,
            T("Bilder kleiner als das Zielmaß bleiben unverändert.","Keep images smaller than the target unchanged."),
            T("Bilder größer als das Zielmaß bleiben unverändert.","Keep images larger than the target unchanged."),
            T("Das Zielmaß wird auch erreicht, wenn dafür vergrößert werden muss.","Always scale to the target, including upscaling."));
        gamma=Box(Lang.T("Gammakorrektur"),o.Gamma,
            T("Skaliert in linearem Licht für natürlichere Helligkeitsübergänge. Kann länger dauern.","Resize in linear light for more natural brightness transitions. Can take longer."));
        gpuMode=Menu(Lang.T("Hardwarebeschleunigung"),new[]{Lang.GpuAuto,Lang.T("GPU bevorzugen"),Lang.T("Nur CPU")},o.GpuMode,
            Lang.GpuHelp+"\n"+T("Das Zahnrad zeigt die erkannte GPU an.","Open Settings to see the detected GPU."),224,
            T("Die GPU nur nutzen, wenn sie schneller skaliert als die CPU.","Use the GPU only when it resizes faster than the CPU."),
            T("Die GPU auch ohne Zeitvorteil nutzen, sofern sie exakt dieselben Pixel liefert.","Use the GPU even without a speed advantage, provided it produces exactly the same pixels."),
            T("Bilder ausschließlich auf der CPU skalieren.","Always resize images on the CPU."));
        AutomationProperties.SetAutomationId(gpuMode,"gpuMode");
        gpuMode.SelectionChanged+=delegate{RefreshGpuDevice();};
        maximum=W(Help(new IntField(o.SliderMax,1,Options.MaxSize),
            T("Bevorzugtes Reglerende von 1 bis 65535 px. Ein größeres Zielmaß bleibt gültig und erweitert den Bereich, bis du ein kleineres Maß wählst.",
              "Preferred end of the slider, from 1 to 65535 px. Larger dimensions extend the range until a smaller size is chosen."),T("Reglermaximum","Slider maximum")),91);
        maximum.FontSize=18;maximum.Height=36;
        range=Help(new Rail(dimension,1,Math.Max(o.Size,o.SliderMax),true),
            T("Marken anklicken oder ziehen. Dazwischen frei wählen. Pfeiltasten ändern um 1 px, Bild auf und ab springen zur nächsten Marke.",
              "Click a mark or drag freely between sizes. Arrows step by one pixel. Page Up and Page Down jump to a mark."),Lang.T("Pixel"));
        maximum.Changed+=delegate{range.SetRange(Math.Max(maximum.Value,dimension.Value));};
        dimension.Changed+=delegate{
            if(!range.IsMouseCaptured)range.SetRange(Math.Max(maximum.Value,dimension.Value));
        };
        range.LostMouseCapture+=delegate{range.SetRange(Math.Max(maximum.Value,dimension.Value));};
        measure=Label("",18);
        return Card(Stack(Row(56,Flex(resize),axis,Gap(14),dimension,Gap(8),Label("px",20),Gap(21),direction),
            range,Line(),Row(52,Glyph("\uE71B",23),Gap(12),Flex(measure),
            Help(Label(T("Regler-Max.","Slider max"),17,muted),T("Ändert die Skala. Das Bildmaß steht oben.","Changes the scale. The image size is set above.")),Gap(10),maximum,Gap(7),Label("px",17,muted),Gap(25),gamma,Gap(25),
            Help(Label("Lanczos-3",18),T("Der feste Skalierungsfilter erhält feine Strukturen und scharfe Kanten.","The built-in resampling filter retains fine details and sharp edges.")),Gap(14),gpuMode)));
    }
    FrameworkElement Actions(){
        drop=W(Btn(T("＋  Bilder hinzufügen","＋  Add images"),Pick,
            T("TIFF, JPG, PNG oder WebP wählen oder ins Fenster ziehen. Du kannst weitere Bilder hinzufügen, bevor du exportierst.",
              "Select TIFF, JPG, PNG or WebP, or drop files into the window. You can add more before exporting."),22),360);
        save=W(Btn(T("Vorgabe speichern","Save preset"),delegate{
            Snapshot().Save();
            feedback.Text=T("Vorgabe gespeichert. Für Capture One gilt die Bittiefe des TIFF-Rezepts.","Preset saved. Capture One uses the TIFF recipe depth.");
        },T("Speichert Formate, Qualität, Größe, Hardwarebeschleunigung, Zoom und Formatordner. Pfad, Namenszusatz und Ersetzen werden nicht gespeichert.",
            "Save formats, quality, size, hardware acceleration, zoom and folder grouping. The path, suffix and replace permission are never saved."),20),284);
        export=Btn("",delegate{Start(pending);},T("Verarbeitet die Auswahl mit den aktuellen Einstellungen. Die Vorgabe bleibt unverändert.",
            "Export selected images using the current settings. The saved preset stays unchanged."),23);
        export.Background=pink;export.Foreground=Brushes.Black;export.BorderBrush=pink;
        export.Height=drop.Height=save.Height=62;
        feedback=Label("",16,muted);
        progress=Help(new ProgressBar{Minimum=0,Maximum=1,Height=4,Foreground=pink,BorderThickness=new Thickness(0),Background=Paint("#332A36")},
            T("Anteil der bereits bearbeiteten Bilder.","Fraction of images processed so far."));
        showFolder=Btn(Lang.T("Zielordner öffnen"),delegate{if(Directory.Exists(last))Process.Start("explorer.exe","\""+last+"\"");},
            T("Öffnet den zuletzt verwendeten Zielordner im Explorer.","Open the most recent destination in Explorer."),16);
        stop=Btn(Lang.T("Anhalten"),delegate{cancel=true;stop.IsEnabled=false;feedback.Text=Lang.T("Laufende Bilder werden noch abgeschlossen.");},
            T("Schließt laufende Bilder ab und startet keine weiteren.","Finish images in progress and skip remaining files."),16);
        showFolder.Height=stop.Height=33;Visible(stop,false);
        return Stack(Row(67,drop,Gap(16),save,Gap(16),Flex(export)),Row(15,Flex(progress)),Row(40,Flex(feedback),Gap(8),stop,Gap(8),showFolder));
    }
    internal Options Snapshot(){
        return new Options{Jpg=On(jpg),Web=On(web),Avif=On(avif),AvifQuality=avifNumber.Value,AvifDepth=avifDepth,
            Bits=depth.SelectedIndex==1?16:8,Q=number.Value,WebQuality=webNumber.Value,Lossless=On(lossless),
            Resize=On(resize),Axis=axis.SelectedIndex,Size=dimension.Value,Direction=direction.SelectedIndex,Gamma=On(gamma),
            SliderMax=maximum.Value,Folders=On(folders),Zoom=percent,GpuMode=gpuMode.SelectedIndex};
    }
    string Tail{get{return On(use)?suffix.Text.Trim():"";}}
    void UpdateTarget(){
        if(building)return;
        foreach(var c in edit)c.IsEnabled=!busy;
        bool split=On(folders),any=On(jpg)||On(web)||On(avif);
        folders.IsEnabled=mode!=2;
        folderLabel.Text=mode==1?folder:mode==2?T("Nur mit Sicherung fortfahren.","Back up originals before continuing."):
            T("Kopien im jeweiligen Quellordner","Copies in each source folder");
        Help(folderLabel,folderLabel.Text);
        safety.Text=mode==2?T("Ersetzen erst nach Rückfrage","Confirmation required before replacing"):
            T("Originale bleiben erhalten","Originals are preserved");
        safety.Foreground=mode==2?Brushes.Orange:Brushes.White;
        Help(safety,mode==2?T("Die Originale werden nach Prüfung der Ergebnisse entfernt.","Originals are removed after the outputs pass verification."):
            T("Gleiche Dateinamen werden automatisch nummeriert.","Conflicting names are numbered automatically."));
        suffix.IsEnabled=On(use);
        bar.IsEnabled=number.IsEnabled=On(jpg);lossless.IsEnabled=On(web);
        webBar.IsEnabled=webNumber.IsEnabled=On(web)&&!On(lossless);
        avifBar.IsEnabled=avifNumber.IsEnabled=eight.IsEnabled=ten.IsEnabled=On(avif);
        foreach(var b in new[]{eight,ten}){
            bool selected=(b==eight)==(avifDepth==8);
            b.Background=selected?pink:card;b.Foreground=selected?Brushes.Black:Brushes.White;b.BorderBrush=selected?pink:edge;
            AutomationProperties.SetItemStatus(b,selected?T("Ausgewählt","Selected"):"");
        }
        axis.IsEnabled=direction.IsEnabled=dimension.IsEnabled=gamma.IsEnabled=range.IsEnabled=On(resize);
        measure.Text=On(resize)?T("Proportionen beibehalten","Preserve aspect ratio"):Lang.T("Originalgröße beibehalten");
        string file=pending.Length>0?Path.GetFileNameWithoutExtension(pending[0]):Lang.T("Foto");
        string[] labels={"JPG","WebP","AVIF"};bool[] enabled={On(jpg),On(web),On(avif)};
        int k=0;
        for(int i=0;i<3;i++)if(enabled[i]){
            string name=file+Tail+"."+labels[i].ToLowerInvariant();
            var p=preview[k++];p.Inlines.Clear();
            if(split){
                p.Inlines.Add(new System.Windows.Documents.Run("  └   "+labels[i]+"  /  "){Foreground=pink});
            }
            p.Inlines.Add(name);
            Help(p,T("Vorschau der ersten Datei. Bei Namenskonflikten wird nummeriert.","Preview of the first file. Name conflicts are numbered.")+"\n"+p.Text);
        }
        if(!any)preview[k++].Text=Lang.T("Mindestens ein Format auswählen");
        while(k<3){preview[k].Text="";preview[k++].ToolTip=null;}
        save.IsEnabled=!busy&&any;
        export.IsEnabled=!busy&&any&&pending.Length>0;
        Visible(clear,!busy&&pending.Length>0);
        int n=pending.Length;
        string count=n+(Lang.English?(n==1?" image":" images"):(n==1?" Bild":" Bilder"));
        selection.Text=n==0?T("Keine Bilder ausgewählt","No images selected"):count+T(" ausgewählt"," selected");
        Help(selection,T("Du kannst weitere Bilder hinzufügen oder die Auswahl leeren.","Add more images or clear the current selection."));
        export.Content=(busy?T("Export läuft …","Exporting…"):n==0?T("Bilder exportieren","Export images"):
            Lang.English?"Export "+count:count+" exportieren")+"   →";
        AutomationProperties.SetName(export,export.Content.ToString());
        Title="JPEGli "+Version+" · Windows";
    }
    internal bool Busy{get{return busy;}}
    internal void Queue(string[] paths){
        pending=paths.Where(Jpegli.Supported).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        feedback.Text=pending.Length==0?Lang.T("Bereit für TIFF, JPG, PNG und WebP."):Lang.T("Auswahl   ·   ")+Path.GetFileName(pending[0])+(pending.Length>1?Lang.T(" und ")+(pending.Length-1)+Lang.T(" weitere"):"");
        UpdateTarget();
    }
    bool ChooseFolder(){
        using(var d=new System.Windows.Forms.FolderBrowserDialog{Description=Lang.T("Zielordner für die komprimierten Bilder"),SelectedPath=folder}){
            if(d.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return false;folder=d.SelectedPath;return true;
        }
    }
    void Pick(){
        var d=new OpenFileDialog{Multiselect=true,Filter=Lang.T("Bilder|*.tif;*.tiff;*.jpg;*.jpeg;*.png;*.webp"),Title=Lang.T("Bilder zur Kompression auswählen")};
        if(d.ShowDialog(this)==true)Queue(pending.Concat(d.FileNames).ToArray());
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
            if(MessageBox.Show(this,(Lang.English?"Replace "+files.Length+" original(s) with "+o.Formats+"?\n\n":files.Length+" Original(e) durch "+o.Formats+" ersetzen?\n\n")+Path.GetFileName(files[0])+" → "+String.Join(" + ",Jpegli.Targets(files[0],o,null,tail,true).Select(Path.GetFileName))+Lang.T("\n\nDie Originale werden nach Prüfung der Ergebnisse in den Papierkorb verschoben. Je nach Windows-Einstellungen kann dies endgültig sein. Bildgröße, Details, Ebenen und Bittiefe können verloren gehen. JPG ersetzt Transparenz durch Weiß. Nur mit Sicherung fortfahren."),Lang.T("Originale ersetzen"),MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        }
        pending=new string[0];busy=true;cancel=false;stop.IsEnabled=true;Visible(stop,true);UpdateTarget();
        progress.Maximum=files.Length;progress.Value=0;feedback.Text=Lang.T("JPEGli startet …");showFolder.IsEnabled=false;
        int done=0,errors=0,gpuPasses=0;long before=0,after=0;last="";object sync=new object();
        var elapsed=Stopwatch.StartNew();
        try{
            await Task.Run(()=>Parallel.ForEach(files,new ParallelOptions{MaxDegreeOfParallelism=Jpegli.Workers},(path,state)=>{
                if(cancel){state.Stop();return;}
                try{
                    long n=new FileInfo(path).Length;
                    int gpuStart=GpuResize.Passes;
                    var results=Jpegli.ProcessFile(path,o,folderOut,tail,replace,false,false);
                    Interlocked.Add(ref gpuPasses,GpuResize.Passes-gpuStart);
                    long bytes=results.Sum(result=>new FileInfo(result).Length);
                    lock(sync){last=Path.GetDirectoryName(results[0]);if(o.Folders)last=Path.GetDirectoryName(last);before+=n;after+=bytes;}
                }catch(Exception e){Interlocked.Increment(ref errors);Jpegli.Log(Lang.T("FEHLER ")+path+"  "+e.Message);}
                int count=Interlocked.Increment(ref done);
                Dispatcher.BeginInvoke((Action)delegate{progress.Value=Math.Max(progress.Value,count);if(!cancel)feedback.Text=progress.Value+" / "+files.Length+"   ·   "+(progress.Value/Math.Max(.01,elapsed.Elapsed.TotalSeconds)).ToString("0.0")+Lang.T(" Bilder/s   ·   ")+Path.GetFileName(path);});
            }));
            elapsed.Stop();
            feedback.Text=(cancel?Lang.T("Gestoppt   ·   "):"")+(done-errors)+" / "+files.Length+Lang.T(" fertig   ·   ")+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" s   ·   "+SizeText(before)+" → "+SizeText(after)+(o.Resize?"   ·   "+T("GPU-Durchläufe ","GPU passes ")+gpuPasses:"")+(errors>0?"   ·   "+errors+Lang.T(" Fehler, siehe Protokoll"):"")+(paths.Length>files.Length?"   ·   "+(paths.Length-files.Length)+Lang.T(" ignoriert"):"");
        }catch(Exception e){feedback.Text=e.Message;}
        finally{
            busy=false;Visible(stop,false);showFolder.IsEnabled=Directory.Exists(last);
            UpdateTarget();
        }
    }
}
