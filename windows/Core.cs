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
                throw new Exception("Bitte die JPEGli-Qualität neu einstellen (1 bis 100).");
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
    static void Run(string program,string args,string wd,Action<Stream> feed) {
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
            }
        }
    }
    static void Encode(BitmapSource src,string temp,int q) {
        int w=src.PixelWidth,h=src.PixelHeight;
        bool wide=src.Format==PixelFormats.Rgb48;
        if(!wide && src.Format!=PixelFormats.Rgb24 && src.Format!=PixelFormats.Bgr24 &&
           src.Format!=PixelFormats.Bgr32 && src.Format!=PixelFormats.Gray8 && src.Format!=PixelFormats.Gray16)
            throw new Exception("Bitte ein RGB-Bild ohne Transparenz wählen. Format war "+src.Format);
        if(!wide && src.Format!=PixelFormats.Rgb24) src=new FormatConvertedBitmap(src,PixelFormats.Rgb24,null,0);
        Run(Path.Combine(Home,"cjpegli.exe"),"- "+Path.GetFileName(temp)+" -q "+q+" -p 2 --chroma_subsampling=444 --quiet",Path.GetDirectoryName(temp),delegate(Stream s) {
            var header=Encoding.ASCII.GetBytes("P6\n"+w+" "+h+"\n255\n");
            s.Write(header,0,header.Length);
            int stride=checked(w*(wide?6:3));
            byte[] data=new byte[stride*64];
            for(int y=0;y<h;y+=64) {
                int rows=Math.Min(64,h-y);
                src.CopyPixels(new Int32Rect(0,y,w,rows),data,stride,0);
                int count=stride*rows;
                if(wide) {
                    count/=2;
                    for(int i=0;i<count;i++) data[i]=(byte)((data[2*i]+256*data[2*i+1]+128)/257);
                }
                s.Write(data,0,count);
            }
        });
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
                    "\n-all:all\n-ICC_Profile\n-XMP\n-IPTC\n-EXIF:ExifImageWidth<ImageWidth\n-EXIF:ExifImageHeight<ImageHeight\n"+
                    temp+"\n-echo3\n"+status+"$"+"{status}\n-execute"+id+"\n");
                bool ok=false;
                for(;;){
                    string s=output.ReadLine();
                    if(s==null)throw new IOException("ExifTool wurde vorzeitig beendet.");
                    if(s==end)break;
                    if(s==status+"0")ok=true;
                }
                if(!ok)throw new IOException("ExifTool konnte die Metadaten nicht übernehmen.");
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
        if(!File.Exists(tool)) throw new FileNotFoundException("ExifTool fehlt.");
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
    static long Reserve(int w,int h){
        long bytes=checked((long)w*h*20+(48L<<20));
        lock(memoryGate) {
            while(reserved>0 && bytes>budget-reserved)Monitor.Wait(memoryGate);
            reserved+=bytes;
        }
        return bytes;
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
    static void Verify(string path,int w,int h,byte[] profile,bool fullDecode) {
        using(var fs=File.OpenRead(path)) {
            fs.Seek(-2,SeekOrigin.End);
            if(fs.ReadByte()!=255 || fs.ReadByte()!=217) throw new IOException("Unvollständiges JPEG.");
            fs.Position=0;
            var frame=new JpegBitmapDecoder(fs,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None).Frames[0];
            if(frame.PixelWidth!=w || frame.PixelHeight!=h) throw new IOException("Bildmaße stimmen nicht überein.");
            byte[] icc=Profile(frame);
            if(profile!=null && (icc==null || !profile.SequenceEqual(icc))) throw new IOException("ICC-Profil konnte nicht bestätigt werden.");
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
        return new[]{".jpg",".jpeg",".tif",".tiff"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase);
    }
    public static string Drop(string file,int quality,string folder,string suffix,bool replace) {
        return ConvertImage(file,quality,false,false,folder,suffix,replace);
    }
    public static string Export(string file,int quality,bool cleanup) { return ConvertImage(file,quality,true,cleanup,null,"",false); }
    public static string Target(string file,string folder,string suffix,bool replace) {
        var src=new FileInfo(file);
        if(suffix.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new IOException("Ungültiges Zeichen im Namenszusatz.");
        if(replace && !String.IsNullOrEmpty(folder))throw new IOException("Ersetzen ist nur im Originalordner möglich.");
        if(replace && suffix.Length==0 && src.Extension.StartsWith(".j",StringComparison.OrdinalIgnoreCase))return src.FullName;
        return Path.Combine(String.IsNullOrEmpty(folder)?src.Directory.FullName:Path.GetFullPath(folder),Path.GetFileNameWithoutExtension(src.Name)+suffix+".jpg");
    }
    static void Recycle(string path) {
        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin,Microsoft.VisualBasic.FileIO.UICancelOption.ThrowException);
    }
    static string ConvertImage(string file,int quality,bool recipe,bool cleanup,string folder,string suffix,bool replace) {
        var src=new FileInfo(file);
        if(!src.Exists || !Supported(file))throw new IOException("Keine lesbare TIFF- oder JPEG-Datei.");
        bool jpeg=src.Extension.StartsWith(".j",StringComparison.OrdinalIgnoreCase);
        if(recipe && (jpeg || src.Directory.Name!=Stage || src.Directory.Parent==null ||
            (src.Attributes&FileAttributes.ReparsePoint)!=0 || (src.Directory.Attributes&FileAttributes.ReparsePoint)!=0))
            throw new IOException("Nur TIFFs aus dem Rezeptordner "+Stage+" werden verarbeitet.");
        if(recipe) folder=src.Directory.Parent.FullName;
        string result=Target(file,folder,suffix,replace);
        bool same=String.Equals(result,src.FullName,StringComparison.OrdinalIgnoreCase);
        if(replace) {
            if((src.Attributes&(FileAttributes.ReadOnly|FileAttributes.ReparsePoint))!=0 || src.FullName.StartsWith(@"\\") ||
               new DriveInfo(Path.GetPathRoot(src.FullName)).DriveType!=DriveType.Fixed)
                throw new IOException("Ersetzen ist nur für beschreibbare Dateien auf lokalen Festplatten verfügbar.");
            if(!same && File.Exists(result))throw new IOException("Ziel existiert bereits. Original bleibt erhalten.");
        }
        string dest=Path.GetDirectoryName(result);
        string stem=Path.GetFileNameWithoutExtension(result);
        string temp=Path.Combine(dest,"c1jpegli-"+Guid.NewGuid().ToString("N")+".jpg");
        long length=src.Length; DateTime time=src.LastWriteTimeUtc;
        long memory=0;
        slots.Wait();
        try {
            using(var input=new FileStream(src.FullName,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                BitmapDecoder decoder=jpeg?(BitmapDecoder)new JpegBitmapDecoder(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None):
                    new TiffBitmapDecoder(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None);
                if(decoder.Frames.Count!=1) throw new Exception("Mehrseitiges TIFF übersprungen.");
                var frame=decoder.Frames[0];
                memory=Reserve(frame.PixelWidth,frame.PixelHeight);
                var profile=Profile(frame);
                if(profile!=null && (frame.Format==PixelFormats.Gray8 || frame.Format==PixelFormats.Gray16))
                    throw new Exception("Graustufenbild mit ICC-Profil bitte zuerst in sRGB umwandeln.");
                Preload();
                if(jpeg && (frame.Format==PixelFormats.Bgr24 || frame.Format==PixelFormats.Rgb24))EncodeJpeg(src.FullName,temp,quality);else Encode(frame,temp,quality);
                Metadata(src.FullName,temp);
                Verify(temp,frame.PixelWidth,frame.PixelHeight,profile,replace||cleanup);
                File.SetLastWriteTimeUtc(temp,time);
                if(!replace || !same)for(int n=1;;n++){
                    try { File.Move(temp,result);break; }
                    catch(IOException){if(replace||!File.Exists(result)||n>9999)throw;result=Path.Combine(dest,stem+" ("+n+").jpg");}
                }
            }
            if(replace) {
                src.Refresh();
                if(!src.Exists || src.Length!=length || src.LastWriteTimeUtc!=time)throw new IOException("Quelldatei geändert. Ersetzen abgebrochen.");
                if(same) {
                    string backup=Path.Combine(dest,stem+"-Original-"+Guid.NewGuid().ToString("N").Substring(0,10)+src.Extension);
                    File.Replace(temp,src.FullName,backup);
                    try{Recycle(backup);}catch(Exception e){throw new IOException("JPG erstellt, Sicherung prüfen: "+backup,e);}
                } else {
                    if(!File.Exists(result))throw new IOException("Ausgabe fehlt. Original bleibt erhalten.");
                    Recycle(src.FullName);
                }
            }
            if(recipe && cleanup) {
                src.Refresh();
                if(src.Exists && src.Length==length && src.LastWriteTimeUtc==time && File.Exists(result))
                    try {src.Delete();} catch(Exception e){Log("TIFF bleibt erhalten: "+e.Message);}
            }
            Log("OK Q"+quality+"  "+result);
            return result;
        } finally {
            if(memory!=0)lock(memoryGate){reserved-=memory;Monitor.PulseAll(memoryGate);}
            slots.Release();
            try {if(File.Exists(temp))File.Delete(temp);}catch{}
        }
    }
}

