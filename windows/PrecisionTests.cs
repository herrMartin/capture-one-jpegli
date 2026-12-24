// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PhaseOne.Plugin;

class PrecisionTests {
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Fixture(string path,ushort[] rgb,int side){
        Fixture(path,BitmapSource.Create(side,side,96,96,PixelFormats.Rgb48,null,rgb,side*6));
    }
    static void Fixture(string path,BitmapSource frame,BitmapMetadata metadata=null){
        var enc=new TiffBitmapEncoder{Compression=TiffCompressOption.Zip};
        enc.Frames.Add(BitmapFrame.Create(frame,null,metadata,null));
        using(var stream=File.Create(path))enc.Save(stream);
    }
    static void Dimensions(Options o,int w,int h,bool rotated,int ew,int eh){
        int tw,th;
        o.Dimensions(w,h,rotated,out tw,out th);
        Check(tw==ew&&th==eh,"Dimensions axis "+o.Axis+", input "+w+"x"+h+", rotated "+rotated+": "+tw+"x"+th);
    }
    static string AvifInfo(string file){
        var tool=new ProcessStartInfo(Path.Combine(Jpegli.Home,@"AVIF\avifdec.exe"),"--info -j 1 \""+Path.GetFileName(file)+"\""){
            WorkingDirectory=Path.GetDirectoryName(file),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true
        };
        using(var p=Process.Start(tool)){
            string result=p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            Check(p.ExitCode==0,"Unable to decode AVIF "+file);
            return result.Replace(" ",String.Empty);
        }
    }
    static void AvifDepth(string file,int depth){
        Check(AvifInfo(file).Contains("BitDepth:"+depth),"AVIF depth expected "+depth+" in "+file);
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
    static void CheckGamma(){
        var method=typeof(Lanczos).GetMethod("Color16",BindingFlags.NonPublic|BindingFlags.Static);
        var encode=(Func<double,bool,ushort>)Delegate.CreateDelegate(typeof(Func<double,bool,ushort>),method);
        for(int i=0;i<65535*16;i++){
            double f=i/16.0,c=f/65535.0;
            var expected=(ushort)(65535*(c<=.0031308?12.92*c:1.055*Math.Pow(c,1/2.4)-.055)+.5);
            if(encode(f,true)!=expected)throw new Exception("16-bit sRGB rounding at linear input "+f);
        }
    }
    static void CheckGpu(){
        Check(GpuResize.Wins(1000,900)&&!GpuResize.Wins(1000,1000)&&!GpuResize.Wins(1000,980),"automatic speed gate");
        Check(!GpuResize.Eligible(10000,10000,5000,5000,true)&&
            !GpuResize.Eligible(6000,4000,32,21,true),"memory and kernel limits");
        bool require=Environment.GetEnvironmentVariable("JPEGLI_TEST_GPU")=="1";
        foreach(bool wide in new[]{true,false})foreach(bool gamma in new[]{true,false}){
            var src=new Pixels(789,533,wide);
            uint state=125;
            for(int i=0;i<4*src.W*src.H;i++){
                state=unchecked(state*1664525u+1013904223u);
                int v=(int)(state>>16);
                if((i&3)==3 && i%5!=0)v=i%7==0?0:65535;
                if(wide)src.Wide[i]=(ushort)v;else src.Data[i]=(byte)(v>>8);
            }
            foreach(int w in new[]{402,817}){
                int h=w==402?271:553;
                var reference=Lanczos.Resize(src,w,h,gamma);
                var cpu=GpuResize.Resize(src,w,h,gamma,2);
                Check(GpuResize.Status=="CPU"&&GpuResize.Same(reference,cpu),"CPU only");
                if(wide)cpu.Wide[3]^=1;else cpu.Data[3]^=1;
                Check(!GpuResize.Same(reference,cpu),"reject a one-bit difference");
                var preferred=GpuResize.Resize(src,w,h,gamma,1);
                Check(GpuResize.Same(reference,preferred),"GPU calibration parity");
                if(require)Check(GpuResize.Status.StartsWith("GPU"),"GPU requested but unavailable: "+GpuResize.Status);
                // A new picture at the same size must exercise the cached decision.
                if(wide)src.Wide[5]^=12345;else src.Data[5]^=123;
                reference=Lanczos.Resize(src,w,h,gamma);
                Check(GpuResize.Same(reference,GpuResize.Resize(src,w,h,gamma,1)),"GPU parity after calibration");
                Check(GpuResize.Same(reference,GpuResize.Resize(src,w,h,gamma,0)),"automatic parity");
            }
        }
        Console.WriteLine("DirectCompute {0}: 8/16-bit gamma, alpha, up/downscaling and exact pixel comparisons OK",GpuResize.DeviceName);
    }
    static void CheckNativeSettings(C1JpegliPlugin plugin){
        var settings=plugin.GetSettings().SelectMany(group=>group.Elements).OfType<Item>().ToDictionary(i=>i.Id);
        Check(settings["open"] is ButtonItem&&settings["recipeInfo"] is LabelItem,"native recipe guidance and app entry point");
        Check(settings.Values.All(item=>!String.IsNullOrWhiteSpace(item.InformativeText)),"native settings help");
        Check(plugin.UpdateSettings("web",true)&&plugin.UpdateSettings("avif",true)&&plugin.UpdateSettings("jpg",false),"native format toggles");
        Check(plugin.UpdateSettings("quality","96")&&plugin.UpdateSettings("webQuality",61)&&plugin.UpdateSettings("avifQuality","73"),"native quality fields");
        Check(plugin.UpdateSettings("lossless",true)&&plugin.UpdateSettings("folders",true)&&plugin.UpdateSettings("resize",true)&&
            plugin.UpdateSettings("gamma",true),"native checkboxes");
        var gpu=(ListItem)settings["gpuMode"];
        Check(gpu.Entries.Count()==3&&plugin.UpdateSettings("gpuMode",gpu.Entries.OfType<ListOption>().First(i=>i.Id=="1"))&&
            Options.Load().GpuMode==1&&!plugin.UpdateSettings("gpuMode","3")&&!plugin.UpdateSettings("gpuMode","-1")&&
            !plugin.UpdateSettings("gpuMode","typo")&&Options.Load().GpuMode==1,"native GPU mode and validation");
        var axis=(ListItem)settings["axis"];
        var longest=axis.Entries.OfType<ListOption>().Single(i=>i.Id=="2");
        Check(longest.Title==(Lang.English?"Longest edge":"Längste Kante")&&
            axis.Entries.OfType<ListOption>().Single(i=>i.Id=="3").Title==(Lang.English?"Shortest edge":"Kürzeste Kante"),"native edge labels");
        Check(plugin.UpdateSettings("sliderMax","6500")&&plugin.UpdateSettings("zoom",110),"native JPEGli app settings");
        Check(plugin.UpdateSettings("axis",longest)&&plugin.UpdateSettings("avifDepth","8")&&
            plugin.UpdateSettings("direction","2")&&plugin.UpdateSettings("size","10000"),"native depth and scaling controls");
        Check(!plugin.UpdateSettings("avifDepth","12")&&!plugin.UpdateSettings("quality","0")&&!plugin.UpdateSettings("size","65536")&&
            !plugin.UpdateSettings("axis","invalid")&&!plugin.UpdateSettings("sliderMax",0)&&!plugin.UpdateSettings("zoom",151)&&
            !plugin.UpdateSettings("unexpected",true),"native settings validation");
        var o=Options.Load();
        Check(!o.Jpg&&o.Web&&o.Avif&&o.Q==96&&o.WebQuality==61&&o.AvifQuality==73&&o.Lossless&&o.Folders&&o.Resize&&o.Gamma&&
            o.Axis==2&&o.AvifDepth==8&&o.Direction==2&&o.Size==10000&&o.SliderMax==6500&&o.Zoom==110,"native values saved for both entry points");
        Check(plugin.UpdateSettings("web",false)&&!plugin.UpdateSettings("avif",false)&&Options.Load().Avif,"keep one format selected");
        settings=plugin.GetSettings().SelectMany(group=>group.Elements).OfType<Item>().ToDictionary(i=>i.Id);
        Check(!((BoolItem)settings["web"]).Value&&((BoolItem)settings["avif"]).Value&&((ListItem)settings["axis"]).Value.Id=="2"&&
            ((TextItem)settings["size"]).Value=="10000"&&((TextItem)settings["sliderMax"]).Value=="6500"&&
            ((ListItem)settings["gpuMode"]).Value.Id=="1"&&((TextItem)settings["zoom"]).Value=="110","native controls reload saved values");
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
        Check(o.Bits==16&&o.WebQuality==68&&o.Size==1111&&o.Axis==0&&o.SliderMax==8192&&
            o.AvifDepth==10&&!o.Folders&&o.Zoom==100&&o.GpuMode==0,"v2 migration");
        File.WriteAllText(config,"True|False|68|False|True|True|12345|0|False|16|True|83");
        o=Options.Load();
        Check(o.Height&&o.Axis==1&&o.SliderMax==12345&&o.Avif&&o.AvifQuality==83,"height setting migration");
        o.Axis=3;o.SliderMax=15000;o.AvifDepth=8;o.Folders=true;o.Zoom=125;o.GpuMode=2;o.Save();
        o=Options.Load();
        Check(o.Axis==3&&o.SliderMax==15000&&o.AvifDepth==8&&o.Folders&&o.Zoom==125&&o.GpuMode==2,"new options round trip");
        File.WriteAllText(config,File.ReadAllText(config).Replace("|125|2","|125|invalid"));
        var recovered=Options.Load();
        Check(recovered.GpuMode==0&&recovered.Zoom==125&&recovered.Size==o.Size,"recover invalid GPU mode only");
        o.GpuMode=0;
        o.Avif=o.Folders=false;o.AvifDepth=10;
        o.Bits=8;o.Q=100;o.Save();Check(Options.Load().Bits==8,"save 8");
        o.Bits=16;o.Save();Check(Options.Load().Bits==16,"save 16");
        var sizeOptions=new Options{Resize=true,Size=500,Direction=2};
        Dimensions(sizeOptions,1000,800,false,500,400);
        Dimensions(sizeOptions,1000,800,true,625,500);
        sizeOptions.Axis=1;
        Dimensions(sizeOptions,1000,800,false,625,500);
        Dimensions(sizeOptions,1000,800,true,500,400);
        sizeOptions.Axis=2;
        Dimensions(sizeOptions,800,1000,false,400,500);
        Dimensions(sizeOptions,1000,800,true,500,400);
        sizeOptions.Axis=3;
        Dimensions(sizeOptions,800,1000,true,500,625);
        Dimensions(sizeOptions,500,500,true,500,500);
        sizeOptions.Direction=0;
        Dimensions(sizeOptions,200,300,false,200,300);
        sizeOptions.Direction=1;
        Dimensions(sizeOptions,800,1000,false,800,1000);
        sizeOptions.Resize=false;
        Dimensions(sizeOptions,200,300,true,200,300);
        CheckGamma();CheckGpu();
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
        CheckNativeSettings(plugin);o.Save();
        Check(!plugin.GetOpenWithActions(null,OpenWithPluginRole.OpenWithPluginRoleOpenOriginal).Any()&&
            !plugin.GetOpenWithActions(null,OpenWithPluginRole.OpenWithPluginRolePostProcessInDocument).Any(),"only offer a supported TIFF handoff");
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
        AvifDepth(alone[0],10);
        o.Bits=8;
        var independent=Jpegli.ProcessFile(input,o,dir,"-work8",false,false,true)[0];
        AvifDepth(independent,10);
        Check(File.ReadAllBytes(alone[0]).SequenceEqual(File.ReadAllBytes(independent)),"8-bit working preference changed the 10-bit AVIF");
        o.AvifDepth=8;o.Bits=16;
        AvifDepth(Jpegli.ProcessFile(input,o,dir,"-avif8",false,false,true)[0],8);
        o.AvifDepth=10;
        foreach(bool high in new[]{true,false}){
            var png=Path.Combine(dir,high?"RGB16.png":"RGB8.png");
            BitmapSource image=BitmapSource.Create(256,256,96,96,PixelFormats.Rgb48,null,ramp,256*6);
            if(!high)image=new FormatConvertedBitmap(image,PixelFormats.Rgb24,null,0);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
            using(var f=File.Create(png))enc.Save(f);
            AvifDepth(Jpegli.ProcessFile(png,o,dir,"-png",false,false,true)[0],high?10:8);
        }
        o.Jpg=o.Web=o.Resize=o.Gamma=true;o.Size=129;o.Bits=8;o.Save();
        var staged=Path.Combine(stage,"Triple.tif");File.Copy(input,staged);
        plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{staged}).First(),null);
        Check(!File.Exists(staged)&&new[]{"jpg","webp","avif"}.All(ext=>File.Exists(Path.Combine(dir,"Triple."+ext))),"three outputs");
        var expected=new[]{"jpg","webp","avif"}.Select(ext=>File.ReadAllBytes(Path.Combine(dir,"Triple."+ext))).ToArray();
        o.GpuMode=1;o.Save();
        var gpuStage=Path.Combine(stage,"TripleGPU.tif");File.Copy(input,gpuStage);
        plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{gpuStage}).First(),null);
        int gi=0;
        foreach(string ext in new[]{"jpg","webp","avif"})
            Check(expected[gi++].SequenceEqual(File.ReadAllBytes(Path.Combine(dir,"TripleGPU."+ext))),"GPU handoff parity "+ext);
        Check(AvifInfo(Path.Combine(dir,"TripleGPU.avif")).Contains("Format:YUV444"),"keep software 4:4:4 AVIF");
        Check(!File.Exists(gpuStage),"clean GPU handoff TIFF");
        Console.WriteLine("CPU + GPU Capture One JPG, WebP, 10-bit AVIF 4:4:4 byte equality OK");
        o.GpuMode=0;
        // Exercise an embedded sRGB profile and both TIFF input depths.
        var color=new ColorContext(new Uri(Path.Combine(Environment.SystemDirectory,@"spool\drivers\color\sRGB Color Space Profile.icm")));
        o.Folders=true;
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
            Check(File.Exists(Path.Combine(dir,"JPG",stem+".jpg"))&&File.Exists(Path.Combine(dir,"WebP",stem+".webp")),"Capture One format folders");
            AvifDepth(Path.Combine(dir,"AVIF",stem+".avif"),high?10:8);
        }
        Console.WriteLine("8/16-bit Capture One TIFF with sRGB ICC OK");
        // A collision in any format increments the shared suffix even when the source is itself at a candidate destination.
        string original=Path.Combine(dir,"JPG","Grouped.jpg");
        File.Copy(previous,original);
        byte[] sourceBytes=File.ReadAllBytes(original);
        Directory.CreateDirectory(Path.Combine(dir,"WebP","Grouped (1).webp"));
        var group=Jpegli.ProcessFile(original,o,dir,"",false,false,true);
        string[] names={"JPG","WebP","AVIF"};
        for(int i=0;i<group.Length;i++){
            Check(Path.GetDirectoryName(group[i])==Path.Combine(dir,names[i]),"format destination");
            Check(Path.GetFileNameWithoutExtension(group[i])=="Grouped (2)"&&File.Exists(group[i]),"coordinated collision numbering");
        }
        AvifDepth(group[2],8);
        try{Jpegli.ProcessFile(original,o,null,"",true,false,false);throw new Exception("folder replacement accepted");}catch(IOException){}
        Check(File.ReadAllBytes(original).SequenceEqual(sourceBytes),"source overwritten");
        var nested=Jpegli.ProcessFile(group[1],new Options{Jpg=false,Avif=true,Folders=true},null,"",false,false,true)[0];
        Check(Path.GetDirectoryName(nested)==Path.Combine(dir,"WebP","AVIF"),"next to original format folder");
        AvifDepth(nested,8);
        // EXIF orientation exchanges visual width and height without altering the input pixels.
        var turn=new BitmapMetadata("tiff");turn.SetQuery("/ifd/{ushort=274}",(ushort)6);
        var rotated=Path.Combine(dir,"Turned.tif");
        var rect=BitmapSource.Create(160,90,96,96,PixelFormats.Rgb48,null,new ushort[160*90*3],160*6);
        Fixture(rotated,rect,turn);
        var turned=Jpegli.ProcessFile(rotated,new Options{Jpg=false,Web=true,Resize=true,Size=45},dir,"",false,false,true)[0];
        using(var f=File.OpenRead(turned)){
            int w,h;byte[] icc;bool orientation;
            WebP.Read(f,out w,out h,out icc,out orientation);
            Check(w==80&&h==45&&orientation,"visual width and orientation metadata after resizing");
        }
        // Simulate an encoder outage after the JPG and WebP were written.
        var fail=Path.Combine(stage,"Interrupted.tif");File.Copy(input,fail);
        var encoder=Path.Combine(Jpegli.Home,@"AVIF\avifenc.exe");
        File.Move(encoder,encoder+".disabled");
        try {
            try{plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{fail}).First(),null);}catch(PluginException){}
            Check(File.Exists(fail)&&Directory.GetFiles(dir,"Interrupted.*",SearchOption.AllDirectories).SequenceEqual(new[]{fail}),
                "failed AVIF must retain TIFF and publish nothing");
            Check(!Directory.GetFiles(dir,"c1jpegli-*",SearchOption.AllDirectories).Any(),"temporary files left");
        }finally{File.Move(encoder+".disabled",encoder);}
        Console.WriteLine("AVIF failure preserves the staged TIFF, no incomplete output");
        var test=Path.Combine(stage,"Bad.tif");File.WriteAllText(test,"bad");
        try{plugin.StartOpenWithTask(plugin.GetTasks(action,new[]{test}).First(),null);}catch(PluginException){}
        Check(File.Exists(test),"preserve malformed input");
        Console.WriteLine("Adaptive AVIF depth, visual dimensions, coordinated format folders, malformed input protection OK");
        Console.WriteLine("JPEGli low bits, native Capture One settings and handoff, dual output, resizing, gamma and cleanup OK");
    }
}
