// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// One immutable snapshot is shared by the batch. The output folder, suffix
// and replace permission are deliberately never saved with these settings.
internal sealed class Options {
    public const int MaxSize=65535, DefaultSliderMax=8192, MinZoom=75, MaxZoom=150;
    public int AvifQuality=80, Bits=16, Q=90, WebQuality=72, Size=1080, Direction=0;
    public int GpuMode=0; // 0 automatic, 1 prefer GPU, 2 CPU only
    public int Axis=0, SliderMax=DefaultSliderMax, AvifDepth=10, Zoom=100;
    public bool Avif, Jpg=true, Web, Resize, Gamma, Lossless, Folders;
    public bool Height { get{return Axis==1;} set{Axis=value?1:0;} }
    public string Formats { get{return String.Join(" + ",Array.FindAll(new[]{Jpg?"JPG":null,Web?"WebP":null,Avif?"AVIF":null},x=>x!=null));} }
    static string Config { get{return Path.Combine(Jpegli.Home,"Export-v2.txt");} }
    public void Validate(){
        if(!Jpg&&!Web&&!Avif)throw new IOException(Lang.T("Bitte JPG, WebP oder AVIF wählen."));
        if(GpuMode<0||GpuMode>2||AvifQuality<0||AvifQuality>100||(AvifDepth!=8&&AvifDepth!=10)||(Bits!=8&&Bits!=16)||Q<1||Q>100||
           WebQuality<0||WebQuality>100||Size<1||Size>MaxSize||Direction<0||Direction>2||Axis<0||Axis>3||
           SliderMax<1||SliderMax>MaxSize||Zoom<MinZoom||Zoom>MaxZoom)
            throw new IOException(Lang.T("Ungültige Einstellungen. Bitte die Werte in der App neu speichern."));
    }
    public void Save(){
        Validate();Jpegli.Quality=Q;
        string tmp=Config+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp,String.Join("|",Jpg,Web,WebQuality,Lossless,Resize,Height,Size,Direction,Gamma,Bits,Avif,AvifQuality,
            Axis,SliderMax,AvifDepth,Folders,Zoom,GpuMode));
        if(File.Exists(Config))File.Replace(tmp,Config,null);else File.Move(tmp,Config);
    }
    public static Options Load(){
        var o=new Options{Q=Jpegli.Quality};
        if(File.Exists(Config)){
            string[] a=File.ReadAllText(Config).Split('|');
            o.Jpg=bool.Parse(a[0]);o.Web=bool.Parse(a[1]);o.WebQuality=int.Parse(a[2]);o.Lossless=bool.Parse(a[3]);
            o.Resize=bool.Parse(a[4]);o.Height=bool.Parse(a[5]);o.Size=int.Parse(a[6]);o.Direction=int.Parse(a[7]);o.Gamma=bool.Parse(a[8]);
            if(a.Length>9)o.Bits=int.Parse(a[9]);
            if(a.Length>10)o.Avif=bool.Parse(a[10]);
            if(a.Length>11)o.AvifQuality=int.Parse(a[11]);
            if(a.Length>12)o.Axis=int.Parse(a[12]);
            o.SliderMax=a.Length>13?int.Parse(a[13]):Math.Max(DefaultSliderMax,o.Size);
            if(a.Length>14)o.AvifDepth=int.Parse(a[14]);
            if(a.Length>15)o.Folders=bool.Parse(a[15]);
            if(a.Length>16)o.Zoom=int.Parse(a[16]);
            int mode;
            if(a.Length>17&&int.TryParse(a[17],out mode)&&mode>=0&&mode<=2)o.GpuMode=mode;
        }
        o.Validate();return o;
    }
    public void Dimensions(int w,int h,bool rotated,out int tw,out int th){
        Validate();
        int visualWidth=rotated?h:w,visualHeight=rotated?w:h;
        int basis=visualWidth;
        switch(Axis){
            case 1:basis=visualHeight;break;
            case 2:basis=Math.Max(w,h);break;
            case 3:basis=Math.Min(w,h);break;
        }
        double scale=Resize?(double)Size/basis:1;
        if(Direction==0)scale=Math.Min(1,scale);
        if(Direction==1)scale=Math.Max(1,scale);
        int max=Web||Avif?16383:MaxSize;
        double x=Math.Max(1,Math.Floor(w*scale+.5)),y=Math.Max(1,Math.Floor(h*scale+.5));
        if(x>max||y>max||x*y>160000000L || (long)w*h>160000000L)
            throw new IOException(Lang.T("Bild zu groß. Maximal ")+max+Lang.T(" px pro Ausgabeseite und 160 MP pro Bild."));
        tw=(int)x;th=(int)y;
    }
}

internal sealed class Pixels {
    public readonly int W,H;
    public readonly byte[] Data;     // BGRA, straight alpha
    public readonly ushort[] Wide;  // RGBA, straight alpha, native endian
    public Pixels(int w,int h,bool wide=false){
        W=w;H=h;
        int n=checked(w*h*4);
        if(wide)Wide=new ushort[n];else Data=new byte[n];
    }
    public Pixels(BitmapSource frame,bool wide=false):this(frame.PixelWidth,frame.PixelHeight,wide){
        var format=wide?PixelFormats.Rgba64:PixelFormats.Bgra32;
        if(frame.Format!=format)frame=new FormatConvertedBitmap(frame,format,null,0);
        if(wide)frame.CopyPixels(Wide,8*W,0);
        else frame.CopyPixels(Data,4*W,0);
    }
    public Pixels ForWebP(){
        if(Wide==null)return this;
        var dst=new Pixels(W,H);
        for(int i=0;i<Wide.Length;i+=4){
            for(int c=0;c<3;c++)dst.Data[i+c]=(byte)((Wide[i+2-c]+128)/257);
            dst.Data[i+3]=(byte)((Wide[i+3]+128)/257);
        }
        return dst;
    }
    internal static void Header(Stream stream,int w,int h,bool wide){
        var head=System.Text.Encoding.ASCII.GetBytes("P6\n"+w+" "+h+(wide?"\n65535\n":"\n255\n"));
        stream.Write(head,0,head.Length);
    }
    void Ppm16(Stream stream){
        // P6 stores the high byte first. The unsigned product fits in 32 bits.
        byte[] block=new byte[W*6*Math.Min(H,64)];
        for(int i=0;i<Wide.Length;){
            int end=Math.Min(Wide.Length,i+block.Length/6*4),k=0;
            for(;i<end;i+=4){
                uint a=Wide[i+3];
                for(int c=0;c<3;c++){
                    uint v=65535u-((65535u-Wide[i+c])*a+32767u)/65535u;
                    block[k++]=(byte)(v>>8);block[k++]=(byte)v;
                }
            }
            stream.Write(block,0,k);
        }
    }
    // Straight alpha for WebP. JPEG has no alpha, so composite on white.
    public void Ppm(Stream stream){
        Header(stream,W,H,Wide!=null);
        if(Wide!=null){Ppm16(stream);return;}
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
    internal sealed class Axis {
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
    internal static readonly float[] linear=new float[256];
    internal static readonly float[] linear16=new float[65536];
    static readonly byte[] srgb=new byte[65536];
    static readonly float[] srgb16=new float[65536];
    const double LinearCutoff=.0031308*65535.0;
    static Lanczos(){
        for(int i=0;i<256;i++){
            double c=i/255.0;
            linear[i]=(float)(255*(c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4)));
        }
        for(int i=0;i<65536;i++){
            double c=i/65535.0;
            linear16[i]=(float)(65535*(c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4)));
            double encoded=c<=.0031308?12.92*c:1.055*Math.Pow(c,1/2.4)-.055;
            srgb[i]=(byte)Math.Round(255*encoded);
            srgb16[i]=(float)(65535*encoded);
        }
    }
    static byte Byte(float f){return (byte)(f>=255?255:f<=0?0:(int)(f+.5f));}
    static byte Color(float f,bool gamma){return gamma?srgb[Math.Max(0,Math.Min(65535,(int)(257*f+.5f)))]:Byte(f);}
    static ushort Word(double f){return (ushort)(f>=65535?65535:f<=0?0:(int)(f+.5));}
    static ushort Color16(double f,bool gamma){
        if(!gamma)return Word(f);
        if(f<=LinearCutoff)return Word(65535*(f/65535.0*12.92));
        if(f>=65535)return 65535;
        // The LUT interval straddling the two slopes needs the exact curve.
        if(f<206)return Word(65535*(1.055*Math.Pow(f/65535.0,1/2.4)-.055));
        int low=(int)f;
        double value=srgb16[low]+(f-low)*(srgb16[low+1]-srgb16[low]);
        double shifted=value+.5;
        int rounded=(int)shifted;
        // The table's interpolation and storage error is under .01 of one
        // output level. Use the exact curve near a rounding boundary.
        double fraction=shifted-rounded;
        if(fraction<.01 || fraction>.99)
            return Word(65535*(1.055*Math.Pow(f/65535.0,1/2.4)-.055));
        return (ushort)rounded;
    }
    // The CPU and GPU paths share final unpremultiplication and exact output rounding.
    internal static void Finish(Pixels dst,float[] sums,int start,int output,int count,bool gamma){
        int end=start+count;
        for(int k=start;k<end;k+=4,output+=4){
            float alpha=sums[k+3];if(alpha<.5f)continue;
            if(dst.Wide!=null){
                dst.Wide[output+3]=Word(alpha);
                dst.Wide[output]=Color16(sums[k]/(double)alpha,gamma);
                dst.Wide[output+1]=Color16(sums[k+1]/(double)alpha,gamma);
                dst.Wide[output+2]=Color16(sums[k+2]/(double)alpha,gamma);
                continue;
            }
            dst.Data[output+3]=Byte(alpha);
            float factor=1/alpha;
            for(int c=0;c<3;c++)dst.Data[output+c]=Color(sums[k+c]*factor,gamma);
        }
    }
    public static Pixels Resize(Pixels src,int w,int h,bool gamma){
        if(src.W==w && src.H==h)return src;
        var wide=src.Wide;
        var dst=new Pixels(w,h,wide!=null);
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
                if(wide!=null){
                    for(int i=0;i<row.Length;i+=4,pos+=4){
                        float a=wide[pos+3];
                        row[i]=(gamma?linear16[wide[pos]]:wide[pos])*a;
                        row[i+1]=(gamma?linear16[wide[pos+1]]:wide[pos+1])*a;
                        row[i+2]=(gamma?linear16[wide[pos+2]]:wide[pos+2])*a;
                        row[i+3]=a;
                    }
                }else for(int i=0;i<row.Length;i+=4,pos+=4){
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
            Finish(dst,sums,0,y*w*4,w*4,gamma);
        }
        return dst;
    }
}
