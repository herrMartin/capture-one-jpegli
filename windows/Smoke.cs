// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Security.Cryptography;
class Smoke {
    static string Hash(string p){using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(File.ReadAllBytes(p)));}
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();
        using(var d=new Desktop())using(var bmp=new Bitmap(d.Width,d.Height)){d.ShowInTaskbar=false;d.StartPosition=FormStartPosition.Manual;d.Location=new Point(-8000,-8000);d.Show();d.Refresh();d.DrawToBitmap(bmp,new Rectangle(Point.Empty,d.Size));bmp.Save("Preview.png",System.Drawing.Imaging.ImageFormat.Png);}
        if(args.Length<2)return;
        var root=Path.GetFullPath("Run"+DateTime.Now.ToString("HHmmss"));Directory.CreateDirectory(root);
        var dest=Directory.CreateDirectory(Path.Combine(root,"Ziel Ä")).FullName;
        var tif=Path.Combine(root,"Foto.TIF");File.Copy(args[0],tif);
        var jpg=Path.Combine(root,"Foto.JPG");File.Copy(args[1],jpg);
        var original=Hash(jpg);var originalTif=Hash(tif);
        Console.WriteLine(Jpegli.Drop(tif,90,null,"",false));
        Console.WriteLine(Jpegli.Drop(jpg,82,dest,"_klein",false));
        Console.WriteLine(Jpegli.Drop(jpg,72,null,"",false));
        if(original!=Hash(jpg)||originalTif!=Hash(tif))throw new Exception("Original changed");
        try{Jpegli.Drop(tif,90,null,"",true);throw new Exception("Collision");}catch(IOException){}
        if(original!=Hash(jpg)||originalTif!=Hash(tif))throw new Exception("Collision changed file");
        var bad=Path.Combine(root,"Defekt.jpg");File.WriteAllText(bad,"test");
        try{Jpegli.Drop(bad,72,null,"",true);}catch(Exception){}
        if(File.ReadAllText(bad)!="test")throw new Exception("Bad input deleted");
        Console.WriteLine(Jpegli.Drop(jpg,72,null,"",true));
        if(original==Hash(jpg))throw new Exception("Unchanged");
        var res=Jpegli.Drop(tif,87,null,"-neu",true);
        if(File.Exists(tif)||!File.Exists(res))throw new Exception("TIFF replace");
        Console.WriteLine("OK "+root);
    }
}

