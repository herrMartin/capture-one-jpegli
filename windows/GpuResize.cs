// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

// Only resizing is eligible. The encoders never see the device or a GPU
// surface. Concurrent jobs may use the CPU instead of waiting for a GPU.
internal static class GpuResize {
    const int Auto=0,Prefer=1;
    static readonly object gate=new object();
    static DirectCompute device;
    static volatile bool disabled;
    static volatile string name="";
    [ThreadStatic] static string status;
    [ThreadStatic] static int gpuPasses;
    // ProcessFile is synchronous. Keep counts local to each parallel worker.
    internal static int Passes {get{return gpuPasses;}}
    static readonly Dictionary<string,Timing> decisions=new Dictionary<string,Timing>();
    sealed class Timing {
        public long CpuTicks;
        public bool Faster;
        public int SlowRuns;
        public int Remaining=32;
    }
    static GpuResize(){
        AppDomain.CurrentDomain.DomainUnload+=Shutdown;
        AppDomain.CurrentDomain.ProcessExit+=Shutdown;
    }
    static void Shutdown(object sender,EventArgs args){
        lock(gate){disabled=true;Release();}
    }
    static void Release(){
        if(device!=null){device.Dispose();device=null;}
        decisions.Clear();
    }
    static void Disable(string reason){
        disabled=true;
        status=Lang.English?"CPU (GPU unavailable)":"CPU (GPU nicht verfügbar)";
        Jpegli.Log("DirectCompute -> CPU: "+reason);
        Release();
    }
    static bool Available(){
        if(disabled)return false;
        if(device==null){
            try{
                device=new DirectCompute();
                name=device.Name;
            }catch(Exception e){Disable(e.GetType().Name+" "+e.Message);return false;}
        }
        return true;
    }
    public static string DeviceName {
        get{
            if(disabled||name.Length>0)return name;
            lock(gate){Available();return name;}
        }
    }
    public static string Status {get{return status??"CPU";}}
    internal static bool Eligible(int sw,int sh,int w,int h,bool wide){
        // Keep buffer sizes within D3D11 limits and avoid extra memory
        // pressure for panoramas, pathological ratios and very large files.
        if(sw<1||sh<1||w<1||h<1||Math.Max(Math.Max(sw,sh),Math.Max(w,h))>65535)return false;
        long source=(long)sw*sh*(wide?8:4),temp=16L*w*sh,result=16L*w*h;
        return sw<=32L*w && sh<=32L*h && source<=(512L<<20) && temp<=(512L<<20) &&
               result<=(256L<<20) && source+temp+result*2<=(1024L<<20);
    }
    internal static bool Same(Pixels a,Pixels b){
        if(a.W!=b.W||a.H!=b.H||(a.Wide==null)!=(b.Wide==null))return false;
        if(a.Wide!=null){
            for(int i=0;i<a.Wide.Length;i++)if(a.Wide[i]!=b.Wide[i])return false;
        }else for(int i=0;i<a.Data.Length;i++)if(a.Data[i]!=b.Data[i])return false;
        return true;
    }
    // Require a margin above timer jitter. Prefer GPU bypasses only the speed
    // decision, never the pixel comparison or hardware/memory constraints.
    internal static bool Wins(long cpu,long gpu){return cpu>0 && gpu>0 && gpu<cpu*.95;}
    static Pixels TryResize(Pixels src,int w,int h,bool gamma,int mode){
        if(!Available())return null;
        string key=src.W+"x"+src.H+"->"+w+"x"+h+(src.Wide!=null?" 16":" 8")+(gamma?" linear":"");
        Timing timing;
        bool probe=!decisions.TryGetValue(key,out timing)||--timing.Remaining<=0;
        if(!probe && mode==Auto && !timing.Faster)return null;
        Pixels reference=null;
        if(probe){
            timing=new Timing();
            var cpu=Stopwatch.StartNew();
            reference=Lanczos.Resize(src,w,h,gamma);
            cpu.Stop();timing.CpuTicks=cpu.ElapsedTicks;
        }
        try{
            device.Prepare(); // Compile once. Transfers and output rounding are timed.
            var timer=Stopwatch.StartNew();
            var result=device.Resize(src,w,h,gamma);
            timer.Stop();
            if(probe){
                if(!Same(reference,result)){
                    Disable("pixel mismatch "+key);
                    return reference;
                }
                timing.Faster=Wins(timing.CpuTicks,timer.ElapsedTicks);
                if(decisions.Count>=96)decisions.Clear();
                decisions[key]=timing;
                Jpegli.Log(String.Format("DirectCompute {0} {1} verified CPU {2:F1} ms GPU {3:F1} ms Auto={4}",
                    name,key,1000.0*timing.CpuTicks/Stopwatch.Frequency,timer.Elapsed.TotalMilliseconds,
                    timing.Faster?"GPU":"CPU"));
                if(mode==Auto&&!timing.Faster)return reference;
            }else{
                if(timer.ElapsedTicks>timing.CpuTicks)timing.SlowRuns++;
                else timing.SlowRuns=0;
                if(timing.SlowRuns>=2){timing.Faster=false;timing.Remaining=8;}
            }
            gpuPasses++;
            status="GPU · "+name;
            return result;
        }catch(Exception e){
            Disable(e.GetType().Name+" "+e.Message);
            return reference;
        }
    }
    public static Pixels Resize(Pixels src,int w,int h,bool gamma,int mode){
        if(src.W==w&&src.H==h)return src;
        status="CPU";
        bool wide=src.Wide!=null;
        if((mode==Prefer||mode==Auto)&&!disabled&&Eligible(src.W,src.H,w,h,wide)
            &&(mode==Prefer||(long)src.W*src.H>=512*512)&&Monitor.TryEnter(gate)){
            try{
                var result=TryResize(src,w,h,gamma,mode);
                if(result!=null)return result;
            }finally{Monitor.Exit(gate);}
        }
        return Lanczos.Resize(src,w,h,gamma);
    }
}
