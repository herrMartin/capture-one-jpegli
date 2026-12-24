// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using PhaseOne.Plugin;

public sealed class C1JpegliPlugin : IOpenWithPlugin, ISettingsPlugin {
    const string ActionId="local.c1jpegli.export";
    static readonly object settingsGate=new object();
    public IEnumerable<PluginAction> GetOpenWithActions(IDictionary<string,int> files,OpenWithPluginRole role) {
        if(role==OpenWithPluginRole.OpenWithPluginRolePostProcessOutput)
            yield return new PluginAction("JPEGli Export",ActionId);
    }
    public IEnumerable<FileHandlingPluginTask> GetTasks(PluginAction a,IEnumerable<string> paths) {
        var list=paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(list.Length>0)yield return new FileHandlingPluginTask(Guid.NewGuid(),a,list);
    }
    public PluginActionOpenWithResult StartOpenWithTask(FileHandlingPluginTask task,ReportProgress progress) {
        if(task.PluginAction.Identifier!=ActionId)throw new PluginException(Lang.T("JPEGli: unbekannte Aktion."));
        Lang.English=Lang.Read();
        var o=Options.Load();
        var errors=new ConcurrentQueue<string>();
        var paths=task.Files.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        Jpegli.Log("Start "+o.Formats+"  "+paths.Length+" TIFF");
        int count=0; object sync=new object();
        Parallel.ForEach(paths,new ParallelOptions{MaxDegreeOfParallelism=Jpegli.Workers},p=>{
            try {Jpegli.ProcessFile(p,o,null,"",false,true,true);}
            catch(Exception e){Jpegli.Log(Lang.T("FEHLER ")+p+"  "+e.ToString());errors.Enqueue(Path.GetFileName(p)+" – "+e.Message);}
            lock(sync){count++;if(progress!=null)try{progress(count,paths.Length,"JPEGli  "+count+" / "+paths.Length);}catch{}}
        });
        if(!errors.IsEmpty) throw new PluginException("JPEGli: "+errors.Count+Lang.T(" Fehler. ")+errors.First()+Lang.T("  Details im JPEGli-Exportprotokoll."));
        return new PluginActionOpenWithResult(true){SupressNotifications=true};
    }
    static string Text(string de,string en){return Lang.English?en:de;}
    static BoolItem Toggle(string id,string title,bool value,string tip){
        return new BoolItem(id,title,value){InformativeText=tip};
    }
    static TextItem Number(string id,string title,int value,string tip){
        return new TextItem(id,title){Value=value.ToString(CultureInfo.InvariantCulture),InformativeText=tip};
    }
    static ListItem Choice(string id,string title,int value,string tip,params ListOption[] entries){
        string selected=value.ToString(CultureInfo.InvariantCulture);
        return new ListItem(id,title,entries){Value=entries.First(x=>x.Id==selected),InformativeText=tip};
    }
    static Options ReadSettings(){
        try{return Options.Load();}
        catch(Exception e){Jpegli.Log(Lang.T("Einstellungen nicht lesbar. Bitte neu speichern.")+" "+e.Message);return new Options();}
    }
    public IEnumerable<ElementsGroup> GetSettings() {
        Lang.English=Lang.Read();
        var o=ReadSettings();
        string gpuHelp=Lang.GpuHelp;
        if(o.GpuMode!=2)gpuHelp=Lang.GpuDevice(o.GpuMode,GpuResize.DeviceName)+"\n"+gpuHelp;
        return new[]{
            new ElementsGroup("formats",Text("Ausgabeformate","Output formats"),new Element[]{
                Toggle("jpg","JPG",o.Jpg,Text("Exportiert eine JPG-Datei mit JPEGli.","Export a JPG using JPEGli.")),
                Number("quality",Lang.T("JPG-Qualität (1 bis 100)"),o.Q,
                    Text("Höhere Werte erhalten mehr Details und erzeugen größere Dateien.","Higher values retain more detail and produce larger files.")),
                Toggle("web","WebP",o.Web,Text("WebP unterstützt Transparenz und verlustfreien Export.","WebP supports transparency and lossless export.")),
                Number("webQuality",Text("WebP-Qualität (0 bis 100)","WebP quality (0 to 100)"),o.WebQuality,
                    Text("Legt die Qualität bei verlustbehafteter WebP-Kompression fest.","Sets the quality for lossy WebP compression.")),
                Toggle("lossless",Text("WebP verlustfrei","Lossless WebP"),o.Lossless,
                    Text("Speichert die vorbereiteten 8-Bit-Pixel ohne Kompressionsverluste.","Preserves the prepared 8-bit pixels during compression.")),
                Toggle("avif","AVIF",o.Avif,Text("AVIF unterstützt Transparenz und bis zu 10 Bit pro Farbkanal.",
                    "AVIF supports transparency and up to 10 bits per color channel.")),
                Number("avifQuality",Text("AVIF-Qualität (0 bis 100)","AVIF quality (0 to 100)"),o.AvifQuality,
                    Text("Höhere Werte erhalten mehr Details und erzeugen größere Dateien.","Higher values retain more detail and produce larger files.")),
                Choice("avifDepth",Text("AVIF-Bittiefe für 16-Bit-TIFFs","AVIF depth for 16-bit TIFFs"),o.AvifDepth,
                    Text("10 Bit erhalten feinere Tonwertabstufungen. 8-Bit-TIFFs ergeben immer 8-Bit-AVIFs.",
                        "10-bit output retains finer tonal gradations. 8-bit TIFFs always produce 8-bit AVIFs."),
                    new ListOption("8",Text("8 Bit","8-bit")),new ListOption("10",Text("10 Bit","10-bit"))),
                Toggle("folders",Text("Ordner pro Format","Folders by format"),o.Folders,
                    Text("Legt im Ausgabeordner die Unterordner JPG, WebP oder AVIF für die gewählten Formate an.",
                        "Creates JPG, WebP or AVIF subfolders in the output folder for the selected formats."))
            }),
            new ElementsGroup("sizing",Text("Bildgröße","Image size"),new Element[]{
                Toggle("resize",Lang.T("Größe ändern"),o.Resize,
                    Text("Skaliert die Pixelmaße proportional mit Lanczos-3.","Resizes proportionally using Lanczos-3.")),
                Choice("axis",Text("Kante","Edge"),o.Axis,
                    Text("Wählt die Kante, an der der Zielwert pro Bild gemessen wird.","Chooses which edge the target size applies to for each image."),
                    new ListOption("0",Lang.T("Breite")),new ListOption("1",Lang.T("Höhe")),
                    new ListOption("2",Text("Längste Kante","Longest edge")),new ListOption("3",Text("Kürzeste Kante","Shortest edge"))),
                Number("size",Text("Pixel (1 bis 65535)","Pixels (1 to 65535)"),o.Size,
                    Text("Zielmaß für die gewählte Kante. Die Formatgrenzen gelten für beide Ausgabekanten.",
                        "Target length for the selected edge. Format limits apply to both output edges.")),
                Choice("direction",Lang.T("Skalierung"),o.Direction,
                    Text("Legt fest, ob Bilder verkleinert, vergrößert oder in beiden Richtungen skaliert werden.",
                        "Chooses whether images may be reduced, enlarged, or resized in either direction."),new ListOption("0",Lang.T("Nur verkleinern")),
                    new ListOption("1",Lang.T("Nur vergrößern")),new ListOption("2",Lang.T("Vergrößern und verkleinern"))),
                Toggle("gamma",Lang.T("Gammakorrektur"),o.Gamma,
                    Text("Berechnet die Größenänderung mit linearen sRGB-Lichtwerten.","Resizes using linear-light sRGB values.")),
                Choice("gpuMode",Lang.T("Hardwarebeschleunigung"),o.GpuMode,gpuHelp,
                    new ListOption("0",Lang.GpuAuto),new ListOption("1",Lang.T("GPU bevorzugen")),new ListOption("2",Lang.T("Nur CPU")))
            }),
            new ElementsGroup("recipe",Text("Capture-One-Exportrezept","Capture One export recipe"),new Element[]{
                new LabelItem("recipeInfo",Text("Übergabe als TIFF","TIFF handoff")){
                    Value=Text("Bittiefe und Ausgabeordner im Capture-One-Rezept wählen.","Set TIFF bit depth and output location in the Capture One recipe."),
                    InformativeText=Text("Das JPEGli-Rezept übergibt TIFFs im Unterordner _C1-JPEGli-TIFF.",
                        "The JPEGli recipe hands off TIFFs in the _C1-JPEGli-TIFF subfolder.")}
            }),
            new ElementsGroup("app",Text("JPEGli-App","JPEGli app"),new Element[]{
                Number("sliderMax",Text("Reglermaximum (1 bis 65535 px)","Slider maximum (1 to 65535 px)"),o.SliderMax,
                    Text("Bevorzugtes Maximum des Größenreglers in der App. Für größere Zielwerte erweitert sich der sichtbare Bereich.",
                        "Preferred maximum for the app's resize slider. The displayed range expands for larger target sizes.")),
                Number("zoom",Text("Zoom (75 bis 150 %)","Zoom (75 to 150%)"),o.Zoom,
                    Text("Ändert die Größe der Bedienoberfläche der JPEGli-App.","Changes the size of the JPEGli app interface.")),
                new ButtonItem("open",Text("JPEGli-App öffnen","Open JPEGli app")){
                    InformativeText=Text("Öffnet die eigenständige App mit Dateiauswahl und Exportprotokoll.",
                        "Opens the standalone app with file selection and the export log.")}
            })
        };
    }
    public bool UpdateSettings(string id,object value) {
        var option=value as ListOption;
        string raw=option!=null?option.Id:Convert.ToString(value,CultureInfo.InvariantCulture);
        int n;bool enabled;
        bool number=int.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out n),flag=bool.TryParse(raw,out enabled);
        lock(settingsGate){
            var o=ReadSettings();
            switch(id){
                case "jpg":if(!flag)return false;o.Jpg=enabled;break;
                case "web":if(!flag)return false;o.Web=enabled;break;
                case "avif":if(!flag)return false;o.Avif=enabled;break;
                case "lossless":if(!flag)return false;o.Lossless=enabled;break;
                case "folders":if(!flag)return false;o.Folders=enabled;break;
                case "resize":if(!flag)return false;o.Resize=enabled;break;
                case "gamma":if(!flag)return false;o.Gamma=enabled;break;
                case "quality":if(!number)return false;o.Q=n;break;
                case "webQuality":if(!number)return false;o.WebQuality=n;break;
                case "avifQuality":if(!number)return false;o.AvifQuality=n;break;
                case "avifDepth":if(!number)return false;o.AvifDepth=n;break;
                case "axis":if(!number)return false;o.Axis=n;break;
                case "direction":if(!number)return false;o.Direction=n;break;
                case "gpuMode":if(!number||n<0||n>2)return false;o.GpuMode=n;break;
                case "size":if(!number)return false;o.Size=n;break;
                case "sliderMax":if(!number)return false;o.SliderMax=n;break;
                case "zoom":if(!number)return false;o.Zoom=n;break;
                default:return false;
            }
            try{o.Save();return true;}
            catch(IOException ex){Jpegli.Log(ex.Message);return false;}
            catch(UnauthorizedAccessException ex){Jpegli.Log(ex.Message);return false;}
        }
    }
    public bool HandleEvent(SettingsEvent e,Item i) {
        if(e!=SettingsEvent.ButtonClick||i==null||i.Id!="open")return false;
        Process.Start(Path.Combine(Jpegli.Home,"JPEGli.exe")); return true;
    }
}

