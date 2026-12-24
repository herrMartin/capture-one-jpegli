// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Collections.Generic;

internal static class Jpegli {
    public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"C1JPEGli");
    public const string Stage = "_C1-JPEGli-TIFF";
    static string Config { get {return Path.Combine(Home,"Qualitaet.txt");} }
    public static int Quality {
        get {
            if(!File.Exists(Config)) return 90;
            int n;
            if(!int.TryParse(File.ReadAllText(Config).Trim(),out n) || n<1 || n>100)
                throw new Exception(Lang.T("Bitte die JPEGli-Qualität neu einstellen (1 bis 100)."));
            return n;
        }
        set {
            if(value<1 || value>100) throw new ArgumentOutOfRangeException();
            Directory.CreateDirectory(Home);
            string temp=Config+"."+Guid.NewGuid().ToString("N");
            File.WriteAllText(temp,value.ToString());
            if(File.Exists(Config)) File.Replace(temp,Config,null); else File.Move(temp,Config);
        }
    }
    static readonly object gate=new object();
    public static void Log(string msg) {
        try { lock(gate) {
            string f=Path.Combine(Home,"Export.log");
            if(File.Exists(f) && new FileInfo(f).Length>4000000) File.Copy(f,f+".alt",true);
            string s=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"  "+msg+Environment.NewLine;
            if(File.Exists(f) && new FileInfo(f).Length>4000000) File.WriteAllText(f,s);
            else File.AppendAllText(f,s);
        }} catch {}
    }
    static string Run(string program,string args,string wd,Action<Stream> feed) {
        var info=new ProcessStartInfo(program,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=wd,
            RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true};
        info.EnvironmentVariables["LC_ALL"]="C";
        using(var p=Process.Start(info)) {
            var err=p.StandardError.ReadToEndAsync();
            var output=p.StandardOutput.ReadToEndAsync();
            using(var timeout=new Timer(delegate {try {if(!p.HasExited)p.Kill();}catch{}},null,240000,Timeout.Infinite)) {
                try { using(var st=p.StandardInput.BaseStream) feed(st); }
                finally {p.WaitForExit();}
                if(p.ExitCode!=0) throw new IOException(Path.GetFileName(program)+" "+err.Result+" "+output.Result);
                if(!String.IsNullOrWhiteSpace(err.Result)) Log(err.Result.Trim());
                return output.Result;
            }
        }
    }
    internal static void WriteRgb(BitmapSource src,Stream s,bool use16) {
        int w=src.PixelWidth,h=src.PixelHeight;
        bool wide=src.Format==PixelFormats.Rgb48;
        if(!wide && src.Format!=PixelFormats.Rgb24 && src.Format!=PixelFormats.Bgr24 &&
           src.Format!=PixelFormats.Bgr32 && src.Format!=PixelFormats.Gray8 && src.Format!=PixelFormats.Gray16)
            throw new Exception(Lang.T("Bitte ein RGB-Bild ohne Transparenz wählen. Format war ")+src.Format);
        if(!wide && src.Format!=PixelFormats.Rgb24) src=new FormatConvertedBitmap(src,PixelFormats.Rgb24,null,0);
        Pixels.Header(s,w,h,wide&&use16);
        int stride=checked(w*(wide?6:3));
        byte[] data=new byte[stride*Math.Min(64,h)];
        for(int y=0;y<h;y+=64) {
            int rows=Math.Min(64,h-y);
            src.CopyPixels(new Int32Rect(0,y,w,rows),data,stride,0);
            int count=stride*rows;
            if(wide&&use16){
                for(int i=0;i<count;i+=2){
                    byte lo=data[i];data[i]=data[i+1];data[i+1]=lo;
                }
            }else if(wide){
                count/=2;
                for(int i=0;i<count;i++)data[i]=(byte)((data[2*i]+256*data[2*i+1]+128)/257);
            }
            s.Write(data,0,count);
        }
    }
    // One writer per session. A matching ready marker and zero status are
    // required before the result may leave the temporary folder.
    sealed class MetadataSession : IDisposable {
        readonly Process p;
        readonly Stream input;
        readonly StreamReader output;
        static int request;
        public MetadataSession(string tool) {
            var info=new ProcessStartInfo(tool,"-config \"\" -stay_open True -@ -"){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(tool),
                RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true
            };
            info.EnvironmentVariables["LC_ALL"]="C";
            p=Process.Start(info);
            input=p.StandardInput.BaseStream;output=p.StandardOutput;
            p.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(!String.IsNullOrWhiteSpace(e.Data))Log(e.Data);};
            p.BeginErrorReadLine();
        }
        void Write(string text) {
            byte[] b=Encoding.UTF8.GetBytes(text);
            input.Write(b,0,b.Length);input.Flush();
        }
        public void Copy(string source,string temp) {
            string id=Interlocked.Increment(ref request).ToString();
            string end="{ready"+id+"}", status="JPEGli"+id+"=";
            using(var t=new Timer(delegate {try{if(!p.HasExited)p.Kill();}catch{}},null,120000,Timeout.Infinite)){
                Write("-charset\nfilename=UTF8\n-overwrite_original\n-TagsFromFile\n"+source+
                    "\n-all:all\n-ICC_Profile\n-XMP\n-IPTC\n-TagsFromFile\n@\n-EXIF:ExifImageWidth<ImageWidth\n-EXIF:ExifImageHeight<ImageHeight\n"+
                    temp+"\n-echo3\n"+status+"$"+"{status}\n-execute"+id+"\n");
                bool ok=false;
                for(;;){
                    string s=output.ReadLine();
                    if(s==null)throw new IOException(Lang.T("ExifTool wurde vorzeitig beendet."));
                    if(s==end)break;
                    if(s==status+"0")ok=true;
                }
                if(!ok)throw new IOException(Lang.T("ExifTool konnte die Metadaten nicht übernehmen."));
            }
        }
        public void Dispose(){
            try{Write("-stay_open\nFalse\n");}catch{}
            try{input.Close();if(!p.WaitForExit(1500))p.Kill();}catch{}
            p.Dispose();
        }
    }
    static readonly Stack<MetadataSession> idle=new Stack<MetadataSession>();
    static readonly SemaphoreSlim metaSlots=new SemaphoreSlim(2);
    static readonly Timer expire=new Timer(delegate{
        MetadataSession[] old;
        lock(idle){old=idle.ToArray();idle.Clear();}
        foreach(var s in old)s.Dispose();
    },null,Timeout.Infinite,Timeout.Infinite);
    // Let ExifTool load its Perl modules while the first images encode.
    static int warming;
    static void Preload(){
        lock(idle){
            if(idle.Count!=0 || metaSlots.CurrentCount!=2 || Interlocked.Exchange(ref warming,1)!=0)return;
        }
        try {
            var session=new MetadataSession(ToolPath());
            lock(idle){idle.Push(session);expire.Change(20000,Timeout.Infinite);}
        } finally {Interlocked.Exchange(ref warming,0);}
    }
    static string ToolPath(){
        string tool=Path.Combine(Home,@"ExifTool\exiftool.exe");
        if(!File.Exists(tool)) tool=@"C:\exiftool\exiftool.exe";
        if(!File.Exists(tool)) tool=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"XnViewMP\AddOn\exiftool.exe");
        if(!File.Exists(tool)) throw new FileNotFoundException(Lang.T("ExifTool fehlt."));
        return tool;
    }
    static void Metadata(string source,string temp) {
        metaSlots.Wait();
        MetadataSession session=null;
        try {
            lock(idle){if(idle.Count>0)session=idle.Pop();}
            if(session==null)session=new MetadataSession(ToolPath());
            session.Copy(source,temp);
            lock(idle){idle.Push(session);session=null;expire.Change(20000,Timeout.Infinite);}
        } finally {
            if(session!=null)session.Dispose();
            metaSlots.Release();
        }
    }
    public static readonly int Workers=Math.Max(1,Math.Min(12,(Environment.ProcessorCount*2+2)/3));
    static readonly SemaphoreSlim slots=new SemaphoreSlim(Workers);
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryStatus { public uint Size,Load; public ulong Physical,Available,Page,FreePage,Virtual,FreeVirtual,Extended; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus s);
    static readonly object memoryGate=new object();
    static long reserved;
    static readonly long budget=MemoryBudget();
    static long MemoryBudget(){
        var m=new MemoryStatus{Size=(uint)Marshal.SizeOf(typeof(MemoryStatus))};
        return GlobalMemoryStatusEx(ref m)?Math.Max(384L<<20,Math.Min((long)m.Available*2/3,(long)m.Physical/3)):1024L<<20;
    }
    static long Reserve(int w,int h,int tw,int th,bool wide,bool avif,bool splitDepth){
        long bytes=checked((long)w*h*(wide?14:6)+(long)tw*th*((wide?32:20)+(avif?80:0))+(48L<<20));
        if(splitDepth)bytes+=4L*((long)w*h+(long)tw*th);
        lock(memoryGate) {
            while(reserved>0 && bytes>budget-reserved)Monitor.Wait(memoryGate);
            reserved+=bytes;
        }
        return bytes;
    }
    // AVIF is always software-encoded with libaom, including after GPU resizing.
    // Encode from the same pixels as JPEGli. WIC writes 16-bit RGBA to
    // lossless PNG for libavif. Never use a compressed JPG as a bridge.
    static readonly SemaphoreSlim avifSlots=new SemaphoreSlim(2);
    static void EncodeAvif(Pixels p,string dest,int quality,int depth,byte[] profile){
        string dir=Path.GetDirectoryName(dest),png=dest+".png",icc=dest+".icc";
        bool ownProfile=false;
        avifSlots.Wait();
        try{
            var encoder=new PngBitmapEncoder();
            bool wide=p.Wide!=null;
            var bitmap=BitmapSource.Create(p.W,p.H,96,96,wide?PixelFormats.Rgba64:PixelFormats.Bgra32,null,
                                          wide?(Array)p.Wide:p.Data,p.W*(wide?8:4));
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var f=new FileStream(png,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,131072,FileOptions.DeleteOnClose)){
                encoder.Save(f);
                f.Position=24;
                if(f.ReadByte()!=(wide?16:8))throw new IOException(Lang.T("Ungültige PNG-Bittiefe."));
                f.Position=0;
                string args="--no-overwrite --codec aom -j 2 -s 6 -d "+depth+" -y 444 --qalpha 100 -q "+quality;
                if(profile!=null){
                    using(var s=new FileStream(icc,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        ownProfile=true;s.Write(profile,0,profile.Length);
                    }
                    args+=" --icc "+Path.GetFileName(icc);
                }
                Run(Path.Combine(Home,@"AVIF\avifenc.exe"),args+" --input-format png --stdin "+Path.GetFileName(dest),dir,s=>f.CopyTo(s,131072));
            }
        }finally{
            avifSlots.Release();
            if(ownProfile)File.Delete(icc);
        }
    }
    static void VerifyAvif(string path,int w,int h,int depth,byte[] profile){
        string report=Run(Path.Combine(Home,@"AVIF\avifdec.exe"),"--info -j 2 "+Path.GetFileName(path),Path.GetDirectoryName(path),s=>{});
        var fields=report.Split('\n').Select(x=>x.Trim().TrimStart('*',' ').Replace(" ","")).ToArray();
        if(!fields.Contains("Resolution:"+w+"x"+h)||!fields.Contains("BitDepth:"+depth)||!fields.Contains("Format:YUV444")||
           (profile!=null&&!fields.Contains("ICCProfile:Present("+profile.Length+"bytes)")))
            throw new IOException(Lang.T("AVIF-Prüfung fehlgeschlagen.")+" "+report);
    }
    static void EncodeJpeg(string path,string temp,int quality){
        using(var compressed=File.OpenRead(path))
            Run(Path.Combine(Home,"cjpegli.exe"),"- "+Path.GetFileName(temp)+" -q "+quality+" -p 2 --chroma_subsampling=444 --quiet",Path.GetDirectoryName(temp),
                s=>compressed.CopyTo(s,131072));
    }

    static byte[] Profile(BitmapFrame f) {
        if(f.ColorContexts==null || f.ColorContexts.Count==0) return null;
        using(var st=f.ColorContexts[0].OpenProfileStream())using(var mem=new MemoryStream()) {st.CopyTo(mem);return mem.ToArray();}
    }
    static bool HasJpegProfile(Stream input){
        // WIC may expose a built-in color context derived from EXIF ColorSpace.
        // Only an ICC APP2 segment can be copied to each output as a profile.
        try{
            input.Position=2;
            var r=new BinaryReader(input);
            while(input.Position+4<=input.Length&&r.ReadByte()==255){
                int kind=r.ReadByte();
                while(kind==255&&input.Position<input.Length)kind=r.ReadByte();
                if(kind==0xda||kind==0xd9||input.Position+2>input.Length)return false;
                int length=(r.ReadByte()<<8)|r.ReadByte();
                long next=input.Position+length-2;
                if(length<2||next>input.Length)return false;
                if(kind==0xe2&&length>=16&&Encoding.ASCII.GetString(r.ReadBytes(12))=="ICC_PROFILE\0")return true;
                input.Position=next;
            }
            return false;
        }finally{input.Position=0;}
    }
    static void Verify(string path,int w,int h,byte[] profile,bool fullDecode) {
        using(var fs=File.OpenRead(path)) {
            fs.Seek(-2,SeekOrigin.End);
            if(fs.ReadByte()!=255 || fs.ReadByte()!=217) throw new IOException(Lang.T("Unvollständiges JPEG."));
            fs.Position=0;
            var frame=new JpegBitmapDecoder(fs,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None).Frames[0];
            if(frame.PixelWidth!=w || frame.PixelHeight!=h) throw new IOException(Lang.T("Bildmaße stimmen nicht überein."));
            if(profile!=null){
                byte[] icc=Profile(frame);
                if(icc==null||!profile.SequenceEqual(icc))throw new IOException(Lang.T("ICC-Profil konnte nicht bestätigt werden."));
            }
            // Before replacing or removing a file always verify every pixel.
            if(!fullDecode)return;
            // Strict, full-resolution decode for larger images. The encoder's
            // temporary name is always ASCII, including in Unicode directories.
            string verifier=Path.Combine(Home,@"Verify\djpeg.exe");
            if((long)w*h>=4000000 && File.Exists(verifier)) {
                Run(verifier,"-strict -outfile NUL "+Path.GetFileName(path),Path.GetDirectoryName(path),s=>{});
                return;
            }
            int stride=(frame.Format.BitsPerPixel*w+7)/8;
            var block=new byte[stride*64];
            for(int y=0;y<h;y+=64) frame.CopyPixels(new Int32Rect(0,y,w,Math.Min(64,h-y)),block,stride,0);
        }
    }

    public static bool Supported(string path) {
        return new[]{".jpg",".jpeg",".tif",".tiff",".png",".webp"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);
    }
    public static string Drop(string file,int quality,string folder,string suffix,bool replace) {
        return ProcessFile(file,new Options{Q=quality},folder,suffix,replace,false,false)[0];
    }
    public static string Export(string file,int quality,bool cleanup){
        return ProcessFile(file,new Options{Q=quality},null,"",false,true,cleanup)[0];
    }
    public static string Target(string file,string folder,string suffix,bool replace) {
        return Targets(file,new Options(),folder,suffix,replace)[0];
    }
    public static string[] Targets(string file,Options o,string folder,string suffix,bool replace){
        var src=new FileInfo(file);
        if(suffix.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new IOException(Lang.T("Ungültiges Zeichen im Namenszusatz."));
        if(replace&&o.Folders)throw new IOException(Lang.T("Ersetzen ist mit Formatordnern nicht möglich."));
        if(replace && !String.IsNullOrEmpty(folder))throw new IOException(Lang.T("Ersetzen ist nur im Originalordner möglich."));
        string dest=String.IsNullOrEmpty(folder)?src.Directory.FullName:Path.GetFullPath(folder);
        string stem=Path.GetFileNameWithoutExtension(src.Name)+suffix;
        bool original=replace&&suffix.Length==0;
        Func<string,string,string> target=(name,ext)=>Path.Combine(o.Folders?Path.Combine(dest,name):dest,stem+ext);
        var list=new List<string>();
        if(o.Jpg)list.Add(original&&src.Extension.StartsWith(".j",StringComparison.OrdinalIgnoreCase)?src.FullName:target("JPG",".jpg"));
        if(o.Web)list.Add(original&&src.Extension.Equals(".webp",StringComparison.OrdinalIgnoreCase)?src.FullName:target("WebP",".webp"));
        if(o.Avif)list.Add(target("AVIF",".avif"));
        return list.ToArray();
    }
    static void Recycle(string path) {
        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
    }
    static bool Rotated(BitmapFrame f){
        try{
            var m=f.Metadata as BitmapMetadata;if(m==null)return false;
            foreach(string k in new[]{"/app1/ifd/{ushort=274}","/ifd/{ushort=274}","/eXIf/ifd/{ushort=274}"}){
                try{object x=m.GetQuery(k);if(x!=null){int v=Convert.ToInt32(x);return v>=5&&v<=8;}}catch{}
            }
        }catch{}
        return false;
    }
    static int CheckPng(Stream input){
        var r=new BinaryReader(input);
        input.Position=24;
        int depth=r.ReadByte();
        input.Position=8;
        while(input.Position+8<=input.Length){
            byte[] b=r.ReadBytes(4);
            long n=((long)b[0]<<24)+(b[1]<<16)+(b[2]<<8)+b[3];
            uint id=r.ReadUInt32();
            if(id==0x4c546361)throw new IOException(Lang.T("Animiertes PNG übersprungen."));
            if(id==0x54414449)break;
            input.Position+=n+4;
        }
        input.Position=0;
        return depth;
    }
    static bool HighDepth(PixelFormat format){
        return format==PixelFormats.Rgb48||format==PixelFormats.Rgba64||format==PixelFormats.Prgba64||format==PixelFormats.Gray16;
    }
    static void CheckFolders(string[] files,bool create){
        foreach(var file in files){
            var dir=new DirectoryInfo(Path.GetDirectoryName(file));
            if(create)dir.Create();
            dir.Refresh();
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new IOException(Lang.T("Bitte einen echten Formatordner ohne Verknüpfung verwenden.")+" "+dir.FullName);
        }
    }
    static readonly object publishGate=new object();
    static void Publish(string[] files,string[] temp,string source,bool replace){
        // Allocate the same suffix across formats. A failed move
        // never authorizes removing the input or overwriting another file.
        lock(publishGate){
            if(!replace){
                string[] stems=files.Select(p=>Path.Combine(Path.GetDirectoryName(p),Path.GetFileNameWithoutExtension(p))).ToArray();
                for(int n=1;files.Any(p=>File.Exists(p)||Directory.Exists(p));n++){
                    if(n>9999)throw new IOException(Lang.T("Kein freier Name im Zielordner."));
                    for(int i=0;i<files.Length;i++)files[i]=stems[i]+" ("+n+")"+Path.GetExtension(files[i]);
                }
            }
            for(int i=0;i<files.Length;i++)
                if(!replace||!files[i].Equals(source,StringComparison.OrdinalIgnoreCase))File.Move(temp[i],files[i]);
        }
    }
    public static string[] ProcessFile(string file,Options o,string folder,string suffix,bool replace,bool recipe,bool cleanup) {
        o.Validate();
        var src=new FileInfo(file);
        if(!src.Exists||!Supported(file))throw new IOException(Lang.T("Keine lesbare TIFF-, PNG-, WebP- oder JPEG-Datei."));
        string ext=src.Extension.ToLowerInvariant();
        bool jpeg=ext==".jpg"||ext==".jpeg",web=ext==".webp",png=ext==".png";
        if(recipe && ((ext!=".tif"&&ext!=".tiff")||src.Directory.Name!=Stage||src.Directory.Parent==null||
            (src.Attributes&FileAttributes.ReparsePoint)!=0||(src.Directory.Attributes&FileAttributes.ReparsePoint)!=0))
            throw new IOException(Lang.T("Nur TIFFs aus dem Rezeptordner ")+Stage+Lang.T(" werden verarbeitet."));
        if(recipe)folder=src.Directory.Parent.FullName;
        string[] files=Targets(src.FullName,o,folder,suffix,replace);
        int same=Array.FindIndex(files,s=>s.Equals(src.FullName,StringComparison.OrdinalIgnoreCase));
        if(replace){
            if((src.Attributes&(FileAttributes.ReadOnly|FileAttributes.ReparsePoint))!=0 || src.FullName.StartsWith(@"\\") ||
               new DriveInfo(Path.GetPathRoot(src.FullName)).DriveType!=DriveType.Fixed)
                throw new IOException(Lang.T("Ersetzen ist nur für beschreibbare Dateien auf lokalen Festplatten verfügbar."));
            for(int i=0;i<files.Length;i++)if(i!=same&&(File.Exists(files[i])||Directory.Exists(files[i])))
                throw new IOException(Lang.T("Ziel existiert bereits. Original bleibt erhalten."));
        }
        string dest=Path.GetDirectoryName(files[0]);
        string[] temp=files.Select(p=>Path.Combine(Path.GetDirectoryName(p),"c1jpegli-"+Guid.NewGuid().ToString("N")+Path.GetExtension(p).ToLowerInvariant())).ToArray();
        long length=src.Length; DateTime time=src.LastWriteTimeUtc;
        long memory=0;bool wide=false;int avifDepth=8;
        int gpuStart=GpuResize.Passes;
        slots.Wait();
        try{
            using(var input=new FileStream(src.FullName,FileMode.Open,FileAccess.Read,FileShare.Read)){
                int w,h,tw,th;byte[] profile;bool rotated,sourceWide=false;
                BitmapFrame frame=null;
                if(web)WebP.Read(input,out w,out h,out profile,out rotated);
                else{
                    int pngDepth=png?CheckPng(input):0;
                    bool readProfile=!jpeg||HasJpegProfile(input);
                    const BitmapCreateOptions flags=BitmapCreateOptions.PreservePixelFormat;
                    const BitmapCacheOption cache=BitmapCacheOption.None;
                    BitmapDecoder decoder;
                    if(jpeg)decoder=new JpegBitmapDecoder(input,flags,cache);
                    else if(png)decoder=new PngBitmapDecoder(input,flags,cache);
                    else decoder=new TiffBitmapDecoder(input,flags,cache);
                    if(decoder.Frames.Count!=1)throw new IOException(Lang.T("Mehrseitiges Bild übersprungen."));
                    frame=decoder.Frames[0];w=frame.PixelWidth;h=frame.PixelHeight;
                    sourceWide=png?pngDepth>8:HighDepth(frame.Format);
                    rotated=o.Resize&&Rotated(frame);profile=readProfile?Profile(frame):null;
                    if(frame.Format==PixelFormats.Cmyk32 || (profile!=null&&profile.Length>=20&&Encoding.ASCII.GetString(profile,16,4)!="RGB "))
                        throw new IOException(Lang.T("Bitte zuerst in sRGB umwandeln."));
                }
                o.Dimensions(w,h,rotated,out tw,out th);
                bool scale=w!=tw||h!=th,full=replace||cleanup;
                // The recipe owns the TIFF depth, independent of the app preference.
                wide=sourceWide&&(recipe||o.Bits==16);
                avifDepth=sourceWide?o.AvifDepth:8;
                bool avifWide=o.Avif&&(wide||avifDepth==10);
                bool separateAvif=avifWide&&!wide;
                memory=Reserve(w,h,tw,th,wide||avifWide,o.Avif,separateAvif&&(o.Jpg||o.Web));
                if(o.Folders)CheckFolders(files,true);
                Preload();
                Pixels pixels=null;
                if((!separateAvif||o.Jpg||o.Web)&&
                   (web||png||o.Web||o.Avif||scale||frame.Format==PixelFormats.Rgba64||frame.Format==PixelFormats.Prgba64||
                    frame.Format==PixelFormats.Bgra32||frame.Format==PixelFormats.Pbgra32||(wide&&frame.Format==PixelFormats.Gray16))){
                    pixels=web?WebP.Decode(input,w,h):new Pixels(frame,wide);
                    if(scale)pixels=GpuResize.Resize(pixels,tw,th,o.Gamma,o.GpuMode);
                }
                if(o.Jpg){
                    if(pixels==null&&jpeg&&(frame.Format==PixelFormats.Bgr24||frame.Format==PixelFormats.Rgb24))EncodeJpeg(src.FullName,temp[0],o.Q);
                    else Run(Path.Combine(Home,"cjpegli.exe"),"- "+Path.GetFileName(temp[0])+" -q "+o.Q+" -p 2 --chroma_subsampling=444 --quiet",dest,delegate(Stream s){
                        if(pixels!=null)pixels.Ppm(s);else WriteRgb(frame,s,wide);
                    });
                }
                if(o.Web)WebP.Write(pixels.ForWebP(),temp[o.Jpg?1:0],o);
                if(o.Avif){
                    if(separateAvif){
                        pixels=new Pixels(frame,true);
                        if(scale)pixels=GpuResize.Resize(pixels,tw,th,o.Gamma,o.GpuMode);
                    }
                    EncodeAvif(pixels,temp[temp.Length-1],o.AvifQuality,avifDepth,profile);
                }
                for(int i=0;i<temp.Length;i++){
                    string f=temp[i];
                    Metadata(src.FullName,f);
                    if(o.Jpg&&i==0)Verify(f,tw,th,profile,full);
                    else if(f.EndsWith(".avif"))VerifyAvif(f,tw,th,avifDepth,profile);
                    else WebP.Verify(f,tw,th,profile,full);
                    File.SetLastWriteTimeUtc(f,time);
                }
                if(o.Folders)CheckFolders(files,false);
                Publish(files,temp,src.FullName,replace);
            }
            if(replace){
                src.Refresh();
                if(!src.Exists||src.Length!=length||src.LastWriteTimeUtc!=time)throw new IOException(Lang.T("Quelldatei geändert. Ersetzen abgebrochen."));
                if(!files.All(File.Exists))throw new IOException(Lang.T("Ausgabe fehlt. Original bleibt erhalten."));
                if(same>=0){
                    string backup=Path.Combine(dest,Path.GetFileNameWithoutExtension(src.Name)+"-Original-"+Guid.NewGuid().ToString("N").Substring(0,10)+src.Extension);
                    File.Replace(temp[same],src.FullName,backup);
                    try{Recycle(backup);}catch(Exception e){throw new IOException(Lang.T("Sicherung prüfen: ")+backup,e);}
                }else Recycle(src.FullName);
            }
            if(recipe&&cleanup){
                src.Refresh();
                if(src.Exists&&src.Length==length&&src.LastWriteTimeUtc==time&&files.All(File.Exists))
                    try{src.Delete();}catch(Exception e){Log(Lang.T("TIFF bleibt erhalten: ")+e.Message);}
            }
            Log("OK "+(wide?"16 bit ":"8 bit ")+(o.Jpg?"JPG "+o.Q+" ":"")+(o.Web?"WebP "+(o.Lossless?"lossless":o.WebQuality.ToString())+" ":"")+(o.Avif?"AVIF "+avifDepth+" bit "+o.AvifQuality+" ":"")+"GPU passes "+(GpuResize.Passes-gpuStart)+" "+String.Join(" | ",files));
            return files;
        }finally{
            if(memory!=0)lock(memoryGate){reserved-=memory;Monitor.PulseAll(memoryGate);}
            slots.Release();
            foreach(string f in temp)try{if(File.Exists(f))File.Delete(f);}catch{}
        }
    }
}

