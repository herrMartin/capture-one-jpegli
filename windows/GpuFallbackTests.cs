// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;

// test.ps1 builds a separate binary with a deliberately incorrect shader.
// Keep the application, the plug-in, and installed user data isolated.
static class GpuFallbackTests {
    public static int Main(){
        try{
            var input=new Pixels(789,533,true);
            for(int i=0;i<input.Wide.Length;i++)
                input.Wide[i]=(ushort)((i%4==3)?65535:i*41);
            var expected=Lanczos.Resize(input,403,271,true);
            var preferred=GpuResize.Resize(input,403,271,true,1);
            var automatic=GpuResize.Resize(input,403,271,true,0);
            if(!GpuResize.Same(preferred,expected)||!GpuResize.Same(automatic,expected)||GpuResize.Passes!=0)
                throw new Exception("Invalid GPU output escaped the verification gate");
            string log=File.ReadAllText(Path.Combine(Jpegli.Home,"Export.log"));
            if(!log.Contains("DirectCompute -> CPU: pixel mismatch 789x533->403x271"))
                throw new Exception("GPU fault injection did not reach the verification gate");
            Console.WriteLine("Deliberately incorrect GPU shader rejected, CPU fallback byte-exact");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
