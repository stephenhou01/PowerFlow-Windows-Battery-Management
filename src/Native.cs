using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace PowerFlow {
internal static class Native {
    [StructLayout(LayoutKind.Sequential)]
    struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Power { public byte AC,Flags,Percent,Saver; public int Life,FullLife; }
    [DllImport("kernel32.dll")] internal static extern bool GetSystemPowerStatus(out Power status);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid id, string enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set,IntPtr device,ref Guid id,int i,ref InterfaceData d);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)]
    static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set,ref InterfaceData d,IntPtr detail,int size,out int needed,IntPtr data);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string file,uint access,uint share,IntPtr sa,int disposition,int flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool DeviceIoControl(SafeFileHandle device,int control,[In]int[] input,int size,[Out]int[] output,int max,out int got,IntPtr overlapped);
    internal static List<SafeFileHandle> Open(){
        Guid id=new Guid("72631e54-78a4-11d0-bcf7-00aa00b7b32a");
        var handles=new List<SafeFileHandle>();
        var set=SetupDiGetClassDevs(ref id,null,IntPtr.Zero,18);
        if(set==new IntPtr(-1)) return handles;
        try {
            InterfaceData d=new InterfaceData(); d.Size=Marshal.SizeOf(d);
            for(int i=0;i<32 && SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref id,i,ref d);i++){
                int n;
                SetupDiGetDeviceInterfaceDetail(set,ref d,IntPtr.Zero,0,out n,IntPtr.Zero);
                if(n<8 || n>65536)continue;
                IntPtr buffer=Marshal.AllocHGlobal(n);
                try {
                    Marshal.WriteInt32(buffer,IntPtr.Size==8?8:6);
                    if(!SetupDiGetDeviceInterfaceDetail(set,ref d,buffer,n,out n,IntPtr.Zero)) continue;
                    var h=CreateFile(Marshal.PtrToStringUni(buffer+4),0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
                    if(h.IsInvalid) h.Dispose(); else handles.Add(h);
                }finally{ Marshal.FreeHGlobal(buffer); }
            }
        }finally{ SetupDiDestroyDeviceInfoList(set); }
        return handles;
    }
    // Query-only battery IOCTLs. Zero timeout for both tag and status.
    static int[] Query(SafeFileHandle h,int code,int[] input,int count){
        int got; int[] data=new int[count];
        return DeviceIoControl(h,code,input,input.Length*4,data,count*4,out got,IntPtr.Zero)&&got>=4*count ? data:null;
    }
    // Only a digest, never the manufacturer's raw identifier, enters the history.
    internal static string PackKey(SafeFileHandle h,int tag){
        try{
            int got;int[] data=new int[256];
            if(!DeviceIoControl(h,0x294044,new[]{tag,7,0},12,data,1024,out got,IntPtr.Zero)||got<2||got>1024)return null;
            byte[] raw=new byte[got];Buffer.BlockCopy(data,0,raw,0,got);
            while(got>1 && raw[got-1]==0 && raw[got-2]==0)got-=2;
            if(got<2)return null;
            using(var sha=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(raw,0,got),0,16).Replace("-","");
        }catch{return null;}
    }
    internal static int Tag(SafeFileHandle h){var v=Query(h,0x294040,new int[]{0},1);return v==null?0:v[0];}
    internal static int[] Info(SafeFileHandle h,int tag,int level){return Query(h,0x294044,new int[]{tag,level,0},level==0?9:1);}
    internal static int[] Status(SafeFileHandle h,int tag){return Query(h,0x29404C,new int[]{tag,0,15,-1,-1},4);}
}
}
