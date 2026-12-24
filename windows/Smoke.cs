// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Security.Cryptography;
using System.Linq;
using System.IO;
using System.Reflection;
class Smoke {
    static string Hash(string p){using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(File.ReadAllBytes(p)));}
    static void CheckCopies(string[] args){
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

 static T Get<T>(Desktop d,string s) where T:class{return (T)typeof(Desktop).GetField(s,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(d);}
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
 static void Shot(Desktop d,string image){
    d.UpdateLayout();var root=Get<StackPanel>(d,"root");
    double z=d.Snapshot().Zoom/100.0;
    var target=new RenderTargetBitmap((int)Math.Ceiling(1132*z),(int)Math.Ceiling((root.ActualHeight+20)*z),96,96,PixelFormats.Pbgra32);
    var v=new DrawingVisual();
    using(var dc=v.RenderOpen()){
      dc.DrawRectangle(d.Background,null,new Rect(0,0,target.PixelWidth,target.PixelHeight));
      dc.DrawRectangle(new VisualBrush(root),null,new Rect(16*z,8*z,root.ActualWidth*z,root.ActualHeight*z));
    }
    target.Render(v);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(target));
    using(var f=File.Create(image))encoder.Save(f);
    Console.WriteLine(image+" "+target.PixelWidth+"x"+target.PixelHeight);
 }
 [STAThread] static int Main(string[] args){
  try{
    if(!Path.GetFullPath(Jpegli.Home).StartsWith(Environment.CurrentDirectory+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        throw new Exception("Test requires an isolated copy of the app");
    new Application();Lang.English=false;
    new Options().Save();
    var d=new Desktop{ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,Left=-8000,Top=-8000};
    d.Show();d.UpdateLayout();
    var gpu=Get<ComboBox>(d,"gpuMode");
    Assert(gpu.Items.Count==3&&gpu.SelectedIndex==0&&d.Snapshot().GpuMode==0,"default GPU mode");
    Shot(d,"Initial.png");
    d.Queue(Enumerable.Range(1,24).Select(n=>"Portrait_"+n.ToString("00")+".tif").ToArray());
    foreach(string field in new[]{"web","avif","resize","gamma","folders"})Get<CheckBox>(d,field).IsChecked=true;
    Get<CheckBox>(d,"use").IsChecked=false;
    Get<ComboBox>(d,"axis").SelectedIndex=2;
    var size=Get<IntField>(d,"dimension");var max=Get<IntField>(d,"maximum");var rail=Get<Rail>(d,"range");
    size.Text="12000";Assert(rail.Maximum==12000,"dynamic max");
    max.Text="8192";Assert(size.Value==12000,"no clamp");
    size.Text="5873";Assert(rail.Maximum==8192&&size.Value==5873,"arbitrary");
    max.Text="873";size.Text="654";Assert(rail.Maximum==873,"short range");
    max.Text="8192";size.Text="2880";d.UpdateLayout();
    Assert(rail.ValueAt(34+6*(rail.ActualWidth-68)/11,false)==2880,"snap");
    gpu.SelectedIndex=1;
    Shot(d,"Deutsch.png");
    foreach(bool english in new[]{true,false}){
     Get<ComboBox>(d,"language").SelectedIndex=english?1:0;
     Assert(d.Snapshot().Axis==2&&d.Snapshot().Size==2880&&d.Snapshot().Avif,"state");
     gpu=Get<ComboBox>(d,"gpuMode");
     Assert(d.Snapshot().GpuMode==1&&((ComboBoxItem)gpu.SelectedItem).Content.ToString()==(english?"Prefer GPU":"GPU bevorzugen"),"GPU mode after language change");
     Assert(System.Windows.Automation.AutomationProperties.GetHelpText(gpu).Contains("4:4:4"),"GPU and AVIF help");
     Assert(Get<Button>(d,"export").Content.ToString().Contains(english?"Export 24 images":"24 Bilder exportieren"),"count");
     Assert(Get<ComboBox>(d,"axis").ToolTip!=null,"hover");
     if(english){Get<ComboBox>(d,"zoom").SelectedIndex=5;Shot(d,"English.png");}
    }
    gpu.SelectedIndex=2;
    Get<Button>(d,"gear").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Assert(Get<TextBlock>(d,"gpuDevice").Text=="Nur CPU","CPU-only device label");
    Get<Button>(d,"save").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Assert(Options.Load().GpuMode==2,"CPU-only preset");
    Shot(d,"Settings.png");
    Get<ComboBox>(d,"location").SelectedIndex=2;
    Assert(!d.Snapshot().Folders&&!Get<CheckBox>(d,"folders").IsEnabled,"replace");
    d.Close();CheckCopies(args);Console.WriteLine("OK Windows UI, scaling, language, safe folders, size controls, GPU modes");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
