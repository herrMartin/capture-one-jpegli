// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;

internal static class WebP {
    // Use absolute paths and limit dependency lookup to the DLL directory
    // and System32, including when hosted inside Capture One.
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr LoadLibraryEx(string path,IntPtr file,int flags);
    [DllImport("kernel32",CharSet=CharSet.Ansi,ExactSpelling=true)]
    static extern IntPtr GetProcAddress(IntPtr lib,string symbol);
    static readonly IntPtr library;
    static T Api<T>(string name){
        var p=GetProcAddress(library,name);
        if(p==IntPtr.Zero)throw new EntryPointNotFoundException(name);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(p,typeof(T));
    }
    delegate UIntPtr EncodeFn(byte[] src,int w,int h,int stride,float q,out IntPtr output);
    delegate UIntPtr LosslessFn(byte[] src,int w,int h,int stride,out IntPtr output);
    delegate int InfoFn(byte[] data,UIntPtr len,out int w,out int h);
    delegate IntPtr DecodeFn(byte[] data,UIntPtr len,[Out] byte[] pixels,UIntPtr size,int stride);
    delegate void FreeFn(IntPtr p);
    static readonly EncodeFn encode;
    static readonly LosslessFn lossless;
    static readonly InfoFn info;
    static readonly DecodeFn decode;
    static readonly FreeFn free;
    static WebP(){
        if(!Environment.Is64BitProcess)throw new PlatformNotSupportedException(Lang.T("WebP benötigt einen 64-Bit-Prozess."));
        library=LoadLibraryEx(Path.Combine(Jpegli.Home,@"WebP\libwebp-7.dll"),IntPtr.Zero,0x900);
        if(library==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
        encode=Api<EncodeFn>("WebPEncodeBGRA");lossless=Api<LosslessFn>("WebPEncodeLosslessBGRA");
        info=Api<InfoFn>("WebPGetInfo");decode=Api<DecodeFn>("WebPDecodeBGRAInto");free=Api<FreeFn>("WebPFree");
    }
    public static void Write(Pixels p,string dest,Options o){
        IntPtr output=IntPtr.Zero;
        try{
            ulong n=(o.Lossless?lossless(p.Data,p.W,p.H,4*p.W,out output):
                encode(p.Data,p.W,p.H,4*p.W,o.WebQuality,out output)).ToUInt64();
            if(n==0||output==IntPtr.Zero)throw new IOException(Lang.T("WebP konnte nicht erstellt werden."));
            using(var f=new FileStream(dest,FileMode.CreateNew,FileAccess.Write)){
                byte[] block=new byte[131072];
                for(int pos=0;pos<checked((int)n);){
                    int len=Math.Min(block.Length,(int)n-pos);
                    Marshal.Copy(IntPtr.Add(output,pos),block,0,len);f.Write(block,0,len);pos+=len;
                }
            }
        }finally{if(output!=IntPtr.Zero)free(output);}
    }
    public static void Read(Stream file,out int w,out int h,out byte[] profile,out bool rotated){
        profile=null;rotated=false;
        var r=new BinaryReader(file);
        if(r.ReadUInt32()!=0x46464952||r.ReadUInt32()+8L!=file.Length||r.ReadUInt32()!=0x50424557)
            throw new IOException(Lang.T("Unvollständige WebP-Datei."));
        while(file.Position<file.Length){
            uint id=r.ReadUInt32(),n=r.ReadUInt32();
            long end=file.Position+n+(n&1);
            if(end>file.Length)throw new IOException(Lang.T("Ungültiger WebP-Block."));
            if(id==0x4d494e41||id==0x464d4e41)throw new IOException(Lang.T("Animiertes WebP übersprungen."));
            if(id==0x50434349){if(n>16777216)throw new IOException(Lang.T("ICC-Profil zu groß."));profile=r.ReadBytes((int)n);}
            if(id==0x46495845)rotated=ExifRotated(r.ReadBytes((int)Math.Min(n,65536u)));
            file.Position=end;
        }
        file.Position=0;byte[] first=r.ReadBytes(64);file.Position=0;
        if(info(first,(UIntPtr)first.Length,out w,out h)==0)throw new IOException(Lang.T("Ungültige WebP-Datei."));
    }
    static bool ExifRotated(byte[] b){
        int start=b.Length>=6&&b[0]==69&&b[1]==120?6:0;
        if(b.Length<start+8)return false;
        bool le=b[start]==73;
        Func<int,int> u=i=>le?b[i]+256*b[i+1]:b[i+1]+256*b[i];
        long offset=le?u(start+4)+65536L*u(start+6):u(start+6)+65536L*u(start+4);
        if(start+offset+2>b.Length)return false;
        int pos=start+(int)offset,count=u(pos);pos+=2;
        for(int i=0;i<count&&pos+12<=b.Length;i++,pos+=12)
            if(u(pos)==274)return u(pos+8)>=5&&u(pos+8)<=8;
        return false;
    }
    public static Pixels Decode(Stream file,int w,int h){
        file.Position=0;
        if(file.Length>536870912)throw new IOException(Lang.T("WebP-Datei zu groß."));
        var data=new BinaryReader(file).ReadBytes((int)file.Length);
        var p=new Pixels(w,h);
        if(decode(data,(UIntPtr)data.Length,p.Data,(UIntPtr)p.Data.Length,4*w)==IntPtr.Zero)
            throw new IOException(Lang.T("Fehler beim Dekodieren der WebP-Datei."));
        return p;
    }
    public static void Verify(string dest,int w,int h,byte[] profile,bool full){
        using(var f=File.OpenRead(dest)){
            int a,b;byte[] icc;bool rotated;Read(f,out a,out b,out icc,out rotated);
            if(w!=a||h!=b)throw new IOException(Lang.T("Unerwartete WebP-Bildmaße."));
            if(profile!=null&&(icc==null||!profile.SequenceEqual(icc)))throw new IOException(Lang.T("WebP-ICC-Profil fehlt oder ist verändert."));
            if(full)Decode(f,w,h);
        }
    }
}
