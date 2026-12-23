// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PhaseOne.Plugin;

class PrecisionTests {
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Fixture(string path,ushort[] rgb,int side){
        var frame=BitmapSource.Create(side,side,96,96,PixelFormats.Rgb48,null,rgb,side*6);
        var enc=new TiffBitmapEncoder{Compression=TiffCompressOption.Zip};
        enc.Frames.Add(BitmapFrame.Create(frame));
        using(var stream=File.Create(path))enc.Save(stream);
    }
    static void CheckData(ushort[] rgb,byte[] ppm,int side,bool wide){
        var head=Encoding.ASCII.GetBytes("P6\n"+side+" "+side+(wide?"\n65535\n":"\n255\n"));
        Check(ppm.Take(head.Length).SequenceEqual(head),"PPM header");
        int j=head.Length;
        foreach(int n in rgb){
            int actual=wide?ppm[j++]*256+ppm[j++]:ppm[j++];
            if(actual!=(wide?n:(n+128)/257))throw new Exception("Sample "+n+" became "+actual);
        }
        Check(j==ppm.Length,"PPM length");
    }
    [STAThread] static int Main(){
        try{Run();return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    static void Run(){
        string dir=Directory.CreateDirectory("precision-"+Guid.NewGuid().ToString("N").Substring(0,8)).FullName;
        string config=Path.Combine(Jpegli.Home,"Export-v2.txt");
        Check(Path.GetFullPath(Jpegli.Home).StartsWith(Environment.CurrentDirectory+Path.DirectorySeparatorChar),"Use test runner in isolated directory");
        File.WriteAllText(config,"True|False|68|False|False|False|1111|0|False");
        var o=Options.Load();
        Check(o.Bits==16&&o.WebQuality==68&&o.Size==1111,"v2 migration");
        o.Bits=8;o.Q=100;o.Save();Check(Options.Load().Bits==8,"save 8");
        o.Bits=16;o.Save();Check(Options.Load().Bits==16,"save 16");
        var input=Path.Combine(dir,"Ramp.tif");
        var ramp=Enumerable.Range(0,256*256*3).Select(i=>(ushort)(i*257)).ToArray();
        Fixture(input,ramp,256);
        using(var file=File.OpenRead(input)){
            var img=new TiffBitmapDecoder(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None).Frames[0];
            Check(img.Format==PixelFormats.Rgb48,"RGB48 fixture");
            foreach(bool wide in new[]{true,false}){
                var ppm=new MemoryStream();Jpegli.WriteRgb(img,ppm,wide);CheckData(ramp,ppm.ToArray(),256,wide);
            }
            var p=new Pixels(img,true);var buf=new MemoryStream();p.Ppm(buf);
            CheckData(ramp,buf.ToArray(),256,true);
            var bytes=p.ForWebP().Data;
            for(int i=0;i<65536;i++)for(int c=0;c<3;c++)
                Check(bytes[4*i+c]==(ramp[3*i+2-c]+128)/257,"WebP conversion");
        }
        Console.WriteLine("All 65536 values per channel preserved in direct and dual PPM, WebP rounding and settings OK");
        var plugin=new C1JpegliPlugin();
        var action=plugin.GetOpenWithActions(null,OpenWithPluginRole.OpenWithPluginRolePostProcessOutput).First();
        string stage=Directory.CreateDirectory(Path.Combine(dir,Jpegli.Stage)).FullName;
        string previous=null,previous8=null;
        foreach(int low in new[]{20,115}){
            string stem="Constant"+low;
            string file=Path.Combine(dir,stem+".tif");
            ushort v=(ushort)(120*256+low);
            Fixture(file,Enumerable.Repeat(v,64*64*3).ToArray(),64);
            o.Bits=16;o.Resize=false;o.Web=false;
            var direct=Jpegli.ProcessFile(file,o,dir,"-direct",false,false,true)[0];
            o.Web=true;
            var dual=Jpegli.ProcessFile(file,o,dir,"-dual",false,false,true);
            Check(File.ReadAllBytes(direct).SequenceEqual(File.ReadAllBytes(dual[0])),"JPG changed in dual mode");
            o.Bits=8;o.Web=false;o.Save();
            var eight=Jpegli.ProcessFile(file,o,dir,"-8",false,false,true)[0];
            if(previous!=null){
                Check(!File.ReadAllBytes(previous).SequenceEqual(File.ReadAllBytes(direct)),"low bits ignored");
                Check(File.ReadAllBytes(previous8).SequenceEqual(File.ReadAllBytes(eight)),"expected equivalent 8-bit pair");
            }
            previous=direct;previous8=eight;
            var temp=Path.Combine(stage,Path.GetFileName(file));File.Copy(file,temp);
            plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{temp}).First(),null);
            Check(!File.Exists(temp)&&File.ReadAllBytes(direct).SequenceEqual(File.ReadAllBytes(Path.ChangeExtension(file,"jpg"))),"recipe overrides standalone depth");
            o.Bits=16;o.Web=true;o.Resize=true;o.Size=31;
            foreach(bool gamma in new[]{false,true}){
                o.Gamma=gamma;
                using(var f=File.OpenRead(file)){
                    var src=new TiffBitmapDecoder(f,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None).Frames[0];
                    var p=Lanczos.Resize(new Pixels(src,true),31,31,gamma);
                    var stream=new MemoryStream();p.Ppm(stream);
                    CheckData(Enumerable.Repeat(v,31*31*3).ToArray(),stream.ToArray(),31,true);
                }
                Jpegli.ProcessFile(file,o,dir,"-scaled"+gamma,false,false,true);
            }
        }
        o=new Options{Jpg=false,Avif=true,AvifQuality=81};
        o.Save();Check(Options.Load().Avif&&Options.Load().AvifQuality==81,"AVIF options");
        var alone=Jpegli.ProcessFile(input,o,dir,"-10",false,false,true);
        Check(alone.Length==1&&alone[0].EndsWith(".avif"),"AVIF alone");
        o.Jpg=o.Web=o.Resize=o.Gamma=true;o.Size=129;o.Bits=8;o.Save();
        var staged=Path.Combine(stage,"Triple.tif");File.Copy(input,staged);
        plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{staged}).First(),null);
        Check(!File.Exists(staged)&&new[]{"jpg","webp","avif"}.All(ext=>File.Exists(Path.Combine(dir,"Triple."+ext))),"three outputs");
        // Exercise an embedded sRGB profile and both TIFF input depths.
        var color=new ColorContext(new Uri(Path.Combine(Environment.SystemDirectory,@"spool\drivers\color\sRGB Color Space Profile.icm")));
        foreach(bool high in new[]{true,false}){
            string stem=high?"ICC16":"ICC8";
            var capture=Path.Combine(stage,stem+".tif");
            BitmapSource image=BitmapSource.Create(256,256,300,300,PixelFormats.Rgb48,null,ramp,256*6);
            if(!high)image=new FormatConvertedBitmap(image,PixelFormats.Rgb24,null,0);
            var enc=new TiffBitmapEncoder{Compression=TiffCompressOption.None};
            enc.Frames.Add(BitmapFrame.Create(image,null,null,Array.AsReadOnly(new[]{color})));
            using(var f=File.Create(capture))enc.Save(f);
            o.Resize=false;o.Bits=high?8:16;o.Save();
            plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{capture}).First(),null);
            Check(!File.Exists(capture),"profiled TIFF failed");
            Check(File.ReadAllLines(Path.Combine(Jpegli.Home,"Export.log")).Last().Contains(high?"OK 16 bit":"OK 8 bit"),"Capture One depth");
        }
        Console.WriteLine("8/16-bit Capture One TIFF with sRGB ICC OK");
        // Simulate an encoder outage after the JPG and WebP were written.
        var fail=Path.Combine(stage,"Interrupted.tif");File.Copy(input,fail);
        var encoder=Path.Combine(Jpegli.Home,@"AVIF\avifenc.exe");
        File.Move(encoder,encoder+".disabled");
        try {
            try{plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{fail}).First(),null);}catch(PluginException){}
            Check(File.Exists(fail)&&!Directory.GetFiles(dir,"Interrupted.*").Any(),"failed AVIF must retain TIFF and publish nothing");
            Check(!Directory.GetFiles(dir,"c1jpegli-*").Any(),"temporary files left");
        }finally{File.Move(encoder+".disabled",encoder);}
        Console.WriteLine("AVIF failure preserves the staged TIFF, no incomplete output");
        var test=Path.Combine(stage,"Bad.tif");File.WriteAllText(test,"bad");
        try{plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{test}).First(),null);}catch(PluginException){}
        Check(File.Exists(test),"preserve malformed input");
        Console.WriteLine("AVIF alone, Capture One triple output, malformed input protection OK");
        Console.WriteLine("JPEGli low bits, Capture One action, dual output, resizing, gamma and cleanup OK");
    }
}
