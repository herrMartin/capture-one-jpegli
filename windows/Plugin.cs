// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using PhaseOne.Plugin;

public sealed class C1JpegliPlugin : IOpenWithPlugin, ISettingsPlugin {
    const string ActionId="local.c1jpegli.export";
    public IEnumerable<PluginAction> GetOpenWithActions(IDictionary<string,int> files,OpenWithPluginRole role) {
        if(role!=OpenWithPluginRole.OpenWithPluginRoleOpenOriginal)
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
        var paths=task.Files.ToArray();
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
    public IEnumerable<ElementsGroup> GetSettings() {
        Lang.English=Lang.Read();
        return new[]{new ElementsGroup("options","JPEGli Export",new Element[]{
            new TextItem("quality",Lang.T("JPG-Qualität (1 bis 100)")){Value=Jpegli.Quality.ToString(),InformativeText=Lang.T("8 oder 16 Bit pro Kanal im TIFF-Rezept wählen. JPEGli übernimmt die Bittiefe automatisch.")},
            new ButtonItem("open",Lang.T("JPG, WebP, AVIF und Größe einstellen"))
        })};
    }
    public bool UpdateSettings(string id,object value) {
        int n;
        if(id!="quality" || !int.TryParse(Convert.ToString(value),out n) || n<1 || n>100)return false;
        Jpegli.Quality=n;return true;
    }
    public bool HandleEvent(SettingsEvent e,Item i) {
        if(i.Id!="open")return false;
        Process.Start(Path.Combine(Jpegli.Home,"JPEGli.exe")); return true;
    }
}

