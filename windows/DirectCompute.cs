// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using P=System.IntPtr;

// One hardware D3D11 device per app domain. The caller serializes access to
// its immediate context. No dependency on a vendor SDK or the WPF device.
internal sealed class DirectCompute : IDisposable {
    [DllImport("d3d11.dll",ExactSpelling=true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int D3D11CreateDevice(P adapter,int type,P module,uint flags,int[] levels,uint count,uint sdk,out P device,out uint level,out P ctx);
    [DllImport("d3dcompiler_47.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    static extern int D3DCompile(byte[] code,P length,string name,P defines,P include,string entry,string target,uint flags,uint flags2,out P blob,out P error);

    // COM ABI slots from d3d11.h, d3dcommon.h and dxgi.h, including IUnknown.
    static T Method<T>(P self,int slot) where T:class {
        var address=Marshal.ReadIntPtr(Marshal.ReadIntPtr(self),slot*P.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(address,typeof(T));
    }
    delegate P Address(P self);
    delegate int MakeShader(P d,P bytes,P length,P linkage,out P shader);
    delegate int MakeBuffer(P d,int[] desc,P data,out P buf);
    delegate int MakeView(P d,P buf,P desc,out P view);
    delegate void SetBuffers(P context,int start,int count,P[] pointers);
    delegate void SetUav(P context,int start,int count,P[] pointers,P counts);
    delegate void SetShader(P context,P shader,P classList,int count);
    delegate void Dispatch(P context,int x,int y,int z);
    delegate void Clear(P context);
    delegate void Copy(P context,P dest,P src);
    delegate int Map(P context,P res,int index,int type,int flags,out MapResult mapped);
    [StructLayout(LayoutKind.Sequential)]struct MapResult { internal P data; internal int row,slice; }
    delegate void Unmap(P context,P res,int index);
    delegate int AdapterOut(P dx,out P adapter);
    delegate int AdapterInfo(P adapter,[Out]byte[] desc);
    static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
    static void Release(ref P ptr){if(ptr!=P.Zero){Marshal.Release(ptr);ptr=P.Zero;}}

    P device,context;
    readonly P[] shaders=new P[2];
    public readonly string Name;
    public DirectCompute(){
        P dx=P.Zero,adapter=P.Zero;
        try{
            uint level;
            // Hardware only, feature level 11.0, D3D11_SDK_VERSION 7.
            Check(D3D11CreateDevice(P.Zero,1,P.Zero,0,new[]{0xb000},1,7,out device,out level,out context));
            var iid=new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c"); // IDXGIDevice
            Check(Marshal.QueryInterface(device,ref iid,out dx));
            Check(Method<AdapterOut>(dx,7)(dx,out adapter));
            var desc=new byte[512]; // DXGI_ADAPTER_DESC begins with WCHAR Description[128].
            Check(Method<AdapterInfo>(adapter,8)(adapter,desc));
            Name=Encoding.Unicode.GetString(desc,0,256).TrimEnd((char)0);
            if(String.IsNullOrWhiteSpace(Name))throw new NotSupportedException();
        }catch{Dispose();throw;}
        finally{Release(ref adapter);Release(ref dx);}
    }
    public void Prepare(){
        if(shaders[1]!=P.Zero)return;
        byte[] source;
        using(var stream=typeof(DirectCompute).Assembly.GetManifestResourceStream("Resize.hlsl"))
        using(var reader=new StreamReader(stream))source=Encoding.UTF8.GetBytes(reader.ReadToEnd());
        for(int i=0;i<2;i++){
            P binary=P.Zero,error=P.Zero;
            try{
                const uint strict=0x2000,optimized=0x8000;
                Check(D3DCompile(source,(P)source.Length,"Resize.hlsl",P.Zero,P.Zero,i==0?"horizontal":"vertical",
                                 "cs_5_0",strict|optimized,0,out binary,out error));
                Check(Method<MakeShader>(device,18)(device,Method<Address>(binary,3)(binary),
                    Method<Address>(binary,4)(binary),P.Zero,out shaders[i]));
            }finally{Release(ref binary);Release(ref error);}
        }
    }

    const int Constant=4,Input=8,Output=128;
    P Create(int bytes,int stride,int flags,Array data){
        // D3D11_BUFFER_DESC with immutable input, default GPU storage or a
        // read-only staging buffer. Only use pinned data during CreateBuffer.
        const int staging=3,immutable=1,cpuRead=0x20000,structured=0x40;
        int[] desc={bytes,flags==0?staging:data==null?0:immutable,flags,flags==0?cpuRead:0,stride==0?0:structured,stride};
        P buffer;
        GCHandle pin=new GCHandle(),initial=new GCHandle();
        try{
            if(data!=null){
                if(Buffer.ByteLength(data)!=bytes)throw new ArgumentException("GPU buffer size");
                pin=GCHandle.Alloc(data,GCHandleType.Pinned);
                initial=GCHandle.Alloc(new[]{pin.AddrOfPinnedObject(),P.Zero,P.Zero},GCHandleType.Pinned);
            }
            Check(Method<MakeBuffer>(device,3)(device,desc,data==null?P.Zero:initial.AddrOfPinnedObject(),out buffer));
            return buffer;
        }finally{
            if(initial.IsAllocated)initial.Free();
            if(pin.IsAllocated)pin.Free();
        }
    }

    // Row (or column) = start, number of coefficients, then normalized
    // coefficients from the exact same kernel as Lanczos.Resize.
    static float[] Table(Lanczos.Axis axis){
        int pitch=axis.Span+2;
        var table=new float[checked(axis.Start.Length*pitch)];
        for(int i=0;i<axis.Start.Length;i++){
            table[i*pitch]=axis.Start[i];
            table[i*pitch+1]=axis.Taps[i].Length;
            axis.Taps[i].CopyTo(table,i*pitch+2);
        }
        return table;
    }

    public Pixels Resize(Pixels src,int w,int h,bool gamma){
        bool wide=src.Wide!=null;
        var x=new Lanczos.Axis(src.W,w);
        var y=new Lanczos.Axis(src.H,h);
        Array[] input={wide?(Array)src.Wide:src.Data,wide?Lanczos.linear16:Lanczos.linear,Table(x),Table(y)};
        int[] dims={src.W,src.H,w,h,x.Span+2,y.Span+2,wide?1:0,gamma?1:0};
        var sums=new float[checked(w*h*4)];
        int bytes=Buffer.ByteLength(sums);
        P[] buffers=new P[8],reads=new P[5],writes=new P[2];
        try{
            for(int i=0;i<4;i++)buffers[i]=Create(Buffer.ByteLength(input[i]),4,Input,input[i]);
            buffers[4]=Create(checked(16*w*src.H),16,Input|Output,null);
            buffers[5]=Create(bytes,16,Output,null);
            buffers[6]=Create(32,0,Constant,dims);
            buffers[7]=Create(bytes,0,0,null);
            for(int i=0;i<5;i++)Check(Method<MakeView>(device,7)(device,buffers[i],P.Zero,out reads[i]));
            for(int i=0;i<2;i++)Check(Method<MakeView>(device,8)(device,buffers[i+4],P.Zero,out writes[i]));
            Method<SetBuffers>(context,71)(context,0,1,new[]{buffers[6]});
            for(int i=0;i<2;i++){
                Method<SetShader>(context,69)(context,shaders[i],P.Zero,0);
                // Unbind previous output before using it as a shader input.
                Method<SetUav>(context,68)(context,0,1,new[]{writes[i]},P.Zero);
                Method<SetBuffers>(context,67)(context,0,4+i,reads);
                Method<Dispatch>(context,41)(context,(w+15)/16,((i==0?src.H:h)+15)/16,1);
            }
            Method<Copy>(context,47)(context,buffers[7],buffers[5]);
            MapResult result;
            Check(Method<Map>(context,14)(context,buffers[7],0,1,0,out result));
            try{Marshal.Copy(result.data,sums,0,sums.Length);}
            finally{Method<Unmap>(context,15)(context,buffers[7],0);}
        }finally{
            Method<Clear>(context,110)(context);
            foreach(var list in new[]{writes,reads,buffers})
                for(int i=0;i<list.Length;i++)Release(ref list[i]);
        }
        var dst=new Pixels(w,h,wide);
        Lanczos.Finish(dst,sums,0,0,sums.Length,gamma);
        return dst;
    }
    public void Dispose(){
        for(int i=0;i<shaders.Length;i++)Release(ref shaders[i]);
        Release(ref context);
        Release(ref device);
    }
}
