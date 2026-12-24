// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

class Setup:Form {
    static readonly string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string start=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    static readonly string sdk=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Capture One\Capture One\PluginHost\PhaseOne.Plugin.dll");
    static readonly string link="JPEGli für Capture One.lnk";
    static readonly string plugin=@"CaptureOne\Plugins\local.c1jpegli";
    static readonly string[] recipes={@"CaptureOne\Recipes165\JPEGli – sRGB.xml",@"CaptureOne\Recipes165\JPEGli – sRGB 16 Bit.xml"};
    static readonly string[] files={"C1JPEGli.dll","Icon.png","PhaseOne.Plugin.dll","manifest.xml"};
    readonly ToolTip help=new ToolTip{InitialDelay=350,AutoPopDelay=20000,ShowAlways=true};
    RadioButton standalone,both; Button install,remove;
    [STAThread] static void Main(){
        Application.EnableVisualStyles();Application.Run(new Setup());
    }
    Setup(){
        Text="JPEGli "+BuildInfo.Label+" · Windows Setup";BackColor=Color.FromArgb(10,8,13);ForeColor=Color.White;Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);
        ClientSize=new Size(500,350);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(new PictureBox{Location=new Point(24,22),Size=new Size(62,62),SizeMode=PictureBoxSizeMode.Zoom,Image=Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("Logo.png"))});
        Controls.Add(new Label{Location=new Point(100,31),Size=new Size(243,44),Font=new Font("Segoe UI Semibold",25,GraphicsUnit.Pixel),Text=Lang.T("JPEGli installieren")});
        var language=new ComboBox{Location=new Point(351,40),Size=new Size(122,30),DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Language / Sprache"};
        language.Items.AddRange(new[]{"Deutsch","English"});language.SelectedIndex=Lang.English?1:0;
        language.SelectedIndexChanged+=delegate{
            Lang.English=language.SelectedIndex==1;
            foreach(Control c in Controls)if(c is Label||c is RadioButton||c is Button)c.Text=Lang.Refresh(c.Text);
        };
        Controls.Add(language);
        standalone=new RadioButton{Location=new Point(30,99),Size=new Size(410,30),Text=Lang.T("Nur App"),Checked=true};
        both=new RadioButton{Location=new Point(30,166),Size=new Size(410,30),Text="App + Capture One"};
        Controls.AddRange(new Control[]{standalone,both});
        if(File.Exists(Path.Combine(root,plugin,"C1JPEGli.dll")))both.Checked=true;
        Controls.Add(new Label{Location=new Point(50,130),Size=new Size(443,31),Text=Lang.T("JPG, WebP und AVIF per Drag-and-drop oder Rechtsklick.")});
        Controls.Add(new Label{Location=new Point(50,197),Size=new Size(432,64),Text=Lang.T("Zusätzlich das Plug-in und die TIFF-Rezepte für 8 und 16 Bit einrichten. Capture One vorher schließen.")});
        install=new Button{Location=new Point(291,282),Size=new Size(180,43),Text=Lang.T("Installieren"),FlatStyle=FlatStyle.Flat,ForeColor=Color.Black,BackColor=Color.FromArgb(255,38,132)};
        remove=new Button{Location=new Point(30,282),Size=new Size(170,43),Text=Lang.T("Deinstallieren"),FlatStyle=FlatStyle.Flat,Visible=File.Exists(Path.Combine(root,@"C1JPEGli\JPEGli.exe"))};
        Controls.AddRange(new Control[]{install,remove});
        Action tips=delegate{
            help.SetToolTip(language,Lang.English?"Change the setup and app language.":"Sprache des Setups und der App ändern.");
            help.SetToolTip(standalone,Lang.English?"Install JPEGli and its Explorer menu without Capture One.":"JPEGli und das Explorer-Menü ohne Capture One installieren.");
            help.SetToolTip(both,Lang.English?"Also install the Capture One plug-in and two TIFF recipes. Close Capture One first.":"Zusätzlich Plug-in und beide TIFF-Rezepte installieren. Capture One vorher schließen.");
            help.SetToolTip(install,Lang.English?"Install or update for this Windows account. Saved settings are kept.":"Für dieses Windows-Konto installieren oder aktualisieren. Gespeicherte Einstellungen bleiben erhalten.");
            help.SetToolTip(remove,Lang.English?"Remove JPEGli, its integration and the supplied recipes after confirmation.":"JPEGli mit Integration und den mitgelieferten Rezepten nach Rückfrage entfernen.");
        };
        language.SelectedIndexChanged+=delegate{tips();};tips();
        Disposed+=delegate{help.Dispose();};
        install.Click+=delegate{Execute(false);};remove.Click+=delegate{Execute(true);};
    }
    void Execute(bool uninstall){
        bool full=both.Checked;
        if(!Environment.Is64BitOperatingSystem){MessageBox.Show(Lang.T("Windows x64 erforderlich."));return;}
        if(uninstall&&Directory.Exists(Path.Combine(root,plugin)))full=true;
        if(Process.GetProcessesByName("JPEGli").Any() || (full && Process.GetProcessesByName("CaptureOne").Any())){
            MessageBox.Show(full?Lang.T("Bitte JPEGli und Capture One schließen."):Lang.T("Bitte JPEGli schließen."));return;
        }
        try {
            if(uninstall && MessageBox.Show(Lang.T("JPEGli mit zugehöriger Integration und beiden JPEGli-Rezepten entfernen? Bilder, Einstellungen und Protokolle bleiben erhalten."),"JPEGli",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            Enabled=false;UseWaitCursor=true;Refresh();
            if(uninstall)Remove(root,start,full);else Install(root,start,sdk,full);
            MessageBox.Show(uninstall?Lang.T("JPEGli wurde entfernt."):full?Lang.T("JPEGli ist im Startmenü. In Capture One „JPEGli – sRGB“ oder „JPEGli – sRGB 16 Bit“ auswählen. Den Unterordner _C1-JPEGli-TIFF unverändert lassen."):Lang.T("JPEGli ist im Startmenü. Bilder auf die App ziehen oder dort auswählen."));
            Close();
        }catch(Exception e){MessageBox.Show(e.Message,"JPEGli");Enabled=true;UseWaitCursor=false;}
    }
    static string Hash(string f){using(var s=File.OpenRead(f))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s));}
    static void CheckPath(string baseDir,string path){
        if(!Path.GetFullPath(path).StartsWith(Path.GetFullPath(baseDir)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException(Lang.T("Ungültiges Ziel"));
        var d=new DirectoryInfo(Path.GetDirectoryName(path));
        while(d!=null && !d.FullName.Equals(baseDir,StringComparison.OrdinalIgnoreCase)){
            if(d.Exists && (d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(Lang.T("Verknüpftes Installationsziel."));
            d=d.Parent;
        }
        if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException(Lang.T("Verknüpfte Datei."));
    }
    public static void Install(string local,string menu,string library,bool full){
        if(full && (!File.Exists(library)||!Directory.Exists(Path.Combine(local,@"CaptureOne\Recipes165"))))
            throw new Exception(Lang.T("Capture One 16.9 mit Standardpfad erforderlich. Bitte einmal starten und schließen oder „Nur App“ wählen."));
        string app=Path.Combine(local,"C1JPEGli");
        if(full)foreach(string recipe in recipes)
            if(File.Exists(Path.Combine(local,recipe))&&!File.ReadAllText(Path.Combine(local,recipe)).Contains("local.c1jpegli"))throw new IOException(Lang.T("Gleichnamiges fremdes Rezept vorhanden."));
        Directory.CreateDirectory(app);Directory.CreateDirectory(menu);
        var inventory=new List<string>();
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
            foreach(var entry in archive.Entries){
                if(entry.Name.Length==0)continue;
                string path=entry.FullName.Replace('/','\\');
                if(!full && !path.StartsWith("C1JPEGli\\"))continue;
                string dst=Path.Combine(local,path);
                CheckPath(local,dst);
                if(recipes.Contains(path)&&File.Exists(dst))continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                // Explorer may keep an identical DLL loaded across reinstalls.
                bool skip=false;
                if(entry.Name==ShellMenu.Library&&File.Exists(dst)){
                    using(var input=entry.Open())using(var hash=SHA256.Create())
                        skip=Hash(dst)==BitConverter.ToString(hash.ComputeHash(input));
                }
                if(!skip)entry.ExtractToFile(dst,true);
                if(path.StartsWith("C1JPEGli\\"))inventory.Add(path+"|"+Hash(dst));
            }
        }
        if(full){
            var dest=Path.Combine(local,plugin,"PhaseOne.Plugin.dll");CheckPath(local,dest);File.Copy(library,dest,true);
        }
        File.WriteAllLines(Path.Combine(app,"Installed.txt"),inventory);
        var shortcut=Path.Combine(menu,link);
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic l=shell.CreateShortcut(shortcut);
        l.TargetPath=Path.Combine(app,"JPEGli.exe");l.WorkingDirectory=app;l.IconLocation=Path.Combine(app,"JPEGli.exe")+",0";l.Save();
        if(local==root){Lang.Save();ShellMenu.Register(app,true);}
    }
    public static void Remove(string local,string menu,bool full){
        string app=Path.Combine(local,"C1JPEGli"), inventory=Path.Combine(app,"Installed.txt");
        CheckPath(local,inventory);
        if(!File.Exists(inventory))throw new IOException(Lang.T("Keine verwaltete Installation gefunden."));
        if(local==root)ShellMenu.Register(app,false);
        foreach(var line in File.ReadAllLines(inventory)){
            var parts=line.Split('|');if(parts.Length!=2)continue;
            string dest=Path.Combine(local,parts[0]);CheckPath(app,dest);
            if(File.Exists(dest)&&Hash(dest)==parts[1]){
                try{File.Delete(dest);}catch(IOException){if(Path.GetFileName(dest)!=ShellMenu.Library)throw;}
                catch(UnauthorizedAccessException){if(Path.GetFileName(dest)!=ShellMenu.Library)throw;}
            }
        }
        File.Delete(inventory);
        if(full) {
            foreach(string recipe in recipes){
                var r=Path.Combine(local,recipe);CheckPath(local,r);
                if(File.Exists(r)&&File.ReadAllText(r).Contains("local.c1jpegli"))File.Delete(r);
            }
            foreach(string item in files){string dest=Path.Combine(local,plugin,item);CheckPath(local,dest);if(File.Exists(dest))File.Delete(dest);}
            var pd=Path.Combine(local,plugin);if(Directory.Exists(pd)&&!Directory.EnumerateFileSystemEntries(pd).Any())Directory.Delete(pd);
        }
        var shortcut=Path.Combine(menu,link);if(File.Exists(shortcut))File.Delete(shortcut);
    }
}
