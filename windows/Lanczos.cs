using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// One immutable snapshot is shared by the batch. The output folder, suffix
// and replace permission are deliberately never saved with these settings.
internal sealed class Options {
    public int Q=90, WebQuality=72, Size=1080, Direction=0;
    public bool Jpg=true, Web, Resize, Height, Gamma, Lossless;
    public string Formats { get{return Jpg?(Web?"JPG + WebP":"JPG"):"WebP";} }
    static string Config { get{return Path.Combine(Jpegli.Home,"Export-v2.txt");} }
    public void Validate(){
        if(!Jpg&&!Web)throw new IOException(Lang.T("Bitte JPG oder WebP wählen."));
        if(Q<1||Q>100||WebQuality<0||WebQuality>100||Size<1||Size>65535||Direction<0||Direction>2)
            throw new IOException(Lang.T("Ungültige Einstellungen. Bitte die Werte in der App neu speichern."));
    }
    public void Save(){
        Validate();Jpegli.Quality=Q;
        string tmp=Config+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp,String.Join("|",Jpg,Web,WebQuality,Lossless,Resize,Height,Size,Direction,Gamma));
        if(File.Exists(Config))File.Replace(tmp,Config,null);else File.Move(tmp,Config);
    }
    public static Options Load(){
        var o=new Options{Q=Jpegli.Quality};
        if(File.Exists(Config)){
            string[] a=File.ReadAllText(Config).Split('|');
            o.Jpg=bool.Parse(a[0]);o.Web=bool.Parse(a[1]);o.WebQuality=int.Parse(a[2]);o.Lossless=bool.Parse(a[3]);
            o.Resize=bool.Parse(a[4]);o.Height=bool.Parse(a[5]);o.Size=int.Parse(a[6]);o.Direction=int.Parse(a[7]);o.Gamma=bool.Parse(a[8]);
        }
        o.Validate();return o;
    }
    public void Dimensions(int w,int h,bool rotated,out int tw,out int th){
        Validate();
        int basis=(Height^rotated)?h:w;
        double scale=Resize?(double)Size/basis:1;
        if(Direction==0)scale=Math.Min(1,scale);
        if(Direction==1)scale=Math.Max(1,scale);
        int max=Web?16383:65535;
        double x=Math.Max(1,Math.Floor(w*scale+.5)),y=Math.Max(1,Math.Floor(h*scale+.5));
        if(x>max||y>max||x*y>160000000L || (long)w*h>160000000L)
            throw new IOException(Lang.T("Bild zu groß. Maximal ")+max+Lang.T(" px pro Ausgabeseite und 160 MP pro Bild."));
        tw=(int)x;th=(int)y;
    }
}

internal sealed class Pixels {
    public readonly int W,H;
    public readonly byte[] Data;
    public Pixels(int w,int h){W=w;H=h;Data=new byte[checked(w*h*4)];}
    public Pixels(BitmapSource frame):this(frame.PixelWidth,frame.PixelHeight){
        if(frame.Format!=PixelFormats.Bgra32)frame=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
        frame.CopyPixels(Data,4*W,0);
    }
    // Straight alpha for WebP. JPEG has no alpha, so composite on white.
    public void Ppm(Stream stream){
        var head=System.Text.Encoding.ASCII.GetBytes("P6\n"+W+" "+H+"\n255\n");
        stream.Write(head,0,head.Length);
        byte[] block=new byte[W*3*Math.Min(H,64)];
        for(int i=0;i<Data.Length;){
            int end=Math.Min(Data.Length,i+block.Length/3*4),k=0;
            for(;i<end;i+=4){
                int a=Data[i+3];
                if(a==255){block[k++]=Data[i+2];block[k++]=Data[i+1];block[k++]=Data[i];}
                else for(int c=2;c>=0;c--)block[k++]=(byte)(255-((255-Data[i+c])*a+127)/255);
            }
            stream.Write(block,0,k);
        }
    }
}

// Separable Lanczos-3, centre-aligned. Widen the kernel for downsampling
// to suppress aliasing. Normalize truncated kernels at image boundaries.
internal static class Lanczos {
    sealed class Axis {
        internal readonly int[] Start;
        internal readonly float[][] Taps;
        internal readonly int Span;
        static double Kernel(double x){
            if(Math.Abs(x)<1e-10)return 1;
            if(Math.Abs(x)>=3)return 0;
            x*=Math.PI;
            return 3*Math.Sin(x)*Math.Sin(x/3)/(x*x);
        }
        public Axis(int src,int dst){
            double step=(double)src/dst,filter=Math.Max(1,step);
            Start=new int[dst];Taps=new float[dst][];
            for(int i=0;i<dst;i++){
                double mid=(i+.5)*step-.5;
                int low=Math.Max(0,(int)Math.Ceiling(mid-3*filter));
                int high=Math.Min(src-1,(int)Math.Floor(mid+3*filter));
                Start[i]=low;
                float[] t=Taps[i]=new float[high-low+1];
                Span=Math.Max(Span,t.Length);
                double sum=0;
                for(int j=0;j<t.Length;j++)sum+=(t[j]=(float)Kernel((low+j-mid)/filter));
                for(int j=0;j<t.Length;j++)t[j]=(float)(t[j]/sum);
            }
        }
    }
    static readonly float[] linear=new float[256];
    static readonly byte[] srgb=new byte[65536];
    static Lanczos(){
        for(int i=0;i<256;i++){
            double c=i/255.0;
            linear[i]=(float)(255*(c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4)));
        }
        for(int i=0;i<65536;i++){
            double c=i/65535.0;
            srgb[i]=(byte)Math.Round(255*(c<=.0031308?12.92*c:1.055*Math.Pow(c,1/2.4)-.055));
        }
    }
    static byte Byte(float f){return (byte)(f>=255?255:f<=0?0:(int)(f+.5f));}
    static byte Color(float f,bool gamma){return gamma?srgb[Math.Max(0,Math.Min(65535,(int)(257*f+.5f)))]:Byte(f);}
    public static Pixels Resize(Pixels src,int w,int h,bool gamma){
        if(src.W==w && src.H==h)return src;
        var dst=new Pixels(w,h);
        var xs=new Axis(src.W,w);var ys=new Axis(src.H,h);
        // Keep only the horizontal rows required by the current vertical pass.
        var ring=new float[ys.Span][];
        int next=0;
        var row=new float[4*src.W];var sums=new float[4*w];
        var bytes=src.Data;
        for(int y=0;y<h;y++){
            var yt=ys.Taps[y];
            int top=ys.Start[y];
            for(;next<top+yt.Length;next++){
                int slot=next%ring.Length;
                var line=ring[slot]??(ring[slot]=new float[w*4]);
                int pos=4*next*src.W;
                // Filter premultiplied samples, avoiding dark transparent edges.
                for(int i=0;i<row.Length;i+=4,pos+=4){
                    float a=bytes[pos+3];
                    row[i]=(gamma?linear[bytes[pos]]:bytes[pos])*a;
                    row[i+1]=(gamma?linear[bytes[pos+1]]:bytes[pos+1])*a;
                    row[i+2]=(gamma?linear[bytes[pos+2]]:bytes[pos+2])*a;
                    row[i+3]=a;
                }
                for(int x=0;x<w;x++){
                    var xt=xs.Taps[x];int s=xs.Start[x]*4;
                    float b=0,g=0,r=0,a=0;
                    for(int j=0;j<xt.Length;j++,s+=4){
                        float t=xt[j];b+=t*row[s];g+=t*row[s+1];r+=t*row[s+2];a+=t*row[s+3];
                    }
                    int p=4*x;line[p]=b;line[p+1]=g;line[p+2]=r;line[p+3]=a;
                }
            }
            Array.Clear(sums,0,sums.Length);
            for(int j=0;j<yt.Length;j++){
                var line=ring[(top+j)%ring.Length];float t=yt[j];
                for(int k=0;k<sums.Length;k++)sums[k]+=line[k]*t;
            }
            int output=y*w*4;
            for(int k=0;k<sums.Length;k+=4,output+=4){
                float alpha=sums[k+3];if(alpha<.5f)continue;
                dst.Data[output+3]=Byte(alpha);
                float factor=1/alpha;
                for(int c=0;c<3;c++)dst.Data[output+c]=Color(sums[k+c]*factor,gamma);
            }
        }
        return dst;
    }
}
