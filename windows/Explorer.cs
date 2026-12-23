// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

internal static class ShellMenu {
    public const string Id="{3025CA60-6971-4A94-B70D-5913A0372196}";
    public const string Library="JPEGliSelection-1.2.0.dll";
    const string server=@"Software\Classes\CLSID\"+Id;
    const string verb=@"Software\Classes\*\shell\JPEGli.Export";
    [DllImport("shell32.dll")]static extern void SHChangeNotify(int what,uint flags,IntPtr a,IntPtr b);
    public static void UpdateLabel(){
        using(var key=Registry.CurrentUser.OpenSubKey(verb,true)){
            if(key==null)return;
            using(var target=key.OpenSubKey("DropTarget")){
                if(target==null||!Id.Equals(target.GetValue("CLSID") as string,StringComparison.OrdinalIgnoreCase))return;
            }
            key.SetValue("",Lang.T("Mit JPEGli exportieren"));
        }
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
    }
    public static void Register(string app,bool add){
        var user=Registry.CurrentUser;
        string exe=Path.Combine(app,"JPEGli.exe"),dll=Path.Combine(app,Library);
        if(add){
            if(!File.Exists(dll))throw new FileNotFoundException(Library);
            using(var k=user.CreateSubKey(server+@"\InprocServer32")){
                k.SetValue("",dll);
                k.SetValue("ThreadingModel","Apartment");
            }
            using(var k=user.CreateSubKey(verb)){
                k.SetValue("",Lang.T("Mit JPEGli exportieren"));
                k.SetValue("Icon","\""+exe+"\",0");
                k.SetValue("MultiSelectModel","Player");
                k.SetValue("AppliesTo",String.Join(" OR ",new[]{"jpg","jpeg","png","tif","tiff","webp"}.Select(x=>"System.FileExtension:=\"."+x+"\"")));
                using(var d=k.CreateSubKey("DropTarget"))d.SetValue("CLSID",Id);
            }
            // Remove only this app's previous development registration.
            const string old=@"Software\Classes\CLSID\{53DA2C6D-CB5D-4D47-986F-FEC977172C28}";
            if(("\""+exe+"\" --explorer").Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+old+@"\LocalServer32","","") as string,StringComparison.OrdinalIgnoreCase))
                user.DeleteSubKeyTree(old,false);
        }else{
            if(dll.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+server+@"\InprocServer32","","") as string,StringComparison.OrdinalIgnoreCase)){
                if(Id.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+verb+@"\DropTarget","CLSID","") as string,StringComparison.OrdinalIgnoreCase))
                    user.DeleteSubKeyTree(verb,false);
                user.DeleteSubKeyTree(server,false);
            }
        }
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
    }
}
#if !SETUP
internal static class Explorer {
    [DllImport("kernel32.dll")]static extern IntPtr MapViewOfFile(IntPtr h,uint access,uint hi,uint lo,UIntPtr bytes);
    [DllImport("kernel32.dll")]static extern bool UnmapViewOfFile(IntPtr p);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")]static extern bool SetHandleInformation(IntPtr h,uint mask,uint flags);
    public static string[] Read(string[] args){
        long value;int chars;
        if(args.Length!=3||!long.TryParse(args[1],out value)||value<=0||!int.TryParse(args[2],out chars)||chars<=0||chars>16777216)
            throw new IOException(Lang.T("Die Dateiauswahl ist ungültig."));
        IntPtr h=new IntPtr(value);
        IntPtr p=MapViewOfFile(h,4,0,0,(UIntPtr)(chars*2));
        if(p==IntPtr.Zero)throw new IOException(Lang.T("Die Dateiauswahl konnte nicht geladen werden."));
        try{
            SetHandleInformation(h,1,0);
            string raw=Marshal.PtrToStringUni(p,chars);
            if(raw.Length!=chars||raw[chars-1]!='\0')throw new IOException(Lang.T("Unvollständige Auswahl."));
            return raw.Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
        }finally{UnmapViewOfFile(p);CloseHandle(h);}
    }
}
#endif
