using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading;
[assembly:AssemblyTitle("PowerFlow 安装程序")]
[assembly:AssemblyVersion("1.8.0.0")]
[assembly:AssemblyFileVersion("1.8.0.0")]
class Setup {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string text);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out int id);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr window,int message,IntPtr w,IntPtr l);
    static bool StopRunning(){
        IntPtr hwnd=FindWindow(null,"PowerFlow.Controller.8E522CB9");
        if(hwnd==IntPtr.Zero)return false;
        int pid;GetWindowThreadProcessId(hwnd,out pid);
        try{
            using(var previous=Process.GetProcessById(pid)){
                if(!String.Equals(previous.ProcessName,"PowerFlow",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("发现同名窗口。请先从托盘退出 PowerFlow。");
                if(!PostMessage(hwnd,0x8012,new IntPtr(5),IntPtr.Zero)||!previous.WaitForExit(6500))
                    throw new InvalidOperationException("旧版仍在运行。请从托盘退出 PowerFlow，再打开此更新程序。");
            }
        }catch(ArgumentException){return false;}
        return true;
    }
    static void Shortcut(dynamic shell,string dir,string app){
        Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,"PowerFlow.lnk");
        dynamic link=shell.CreateShortcut(path);
        if(File.Exists(path)&&String.Equals((string)link.TargetPath,app,StringComparison.OrdinalIgnoreCase))return;
        link.TargetPath=app;link.Arguments="--panel";link.WorkingDirectory=Path.GetDirectoryName(app);
        link.IconLocation=app+",0";link.Description="PowerFlow 电源管理";link.Save();
    }
    static void Start(string app,string args){Process.Start(new ProcessStartInfo(app,args){WorkingDirectory=Path.GetDirectoryName(app),UseShellExecute=false});}
    [STAThread]static int Main(string[] args){
        bool silent=args.Length==1&&args[0]=="--silent";
        bool reopen=false,installed=false;
        string dest=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","PowerFlow");
        string app=Path.Combine(dest,"PowerFlow.exe"),stage=app+"."+Guid.NewGuid().ToString("N")+".new";
        try{
            if(!silent&&MessageBox.Show("更新或安装 PowerFlow 1.8？\r\n\r\n将正常退出旧版，保留电池历史与偏好设置，安装后打开应用耗电实测。实测记录仅保存在本机。","PowerFlow 1.8",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 0;
            Directory.CreateDirectory(dest);
            byte[] bytes;
            using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("PowerFlow.exe"))
            using(var contents=new MemoryStream()){data.CopyTo(contents);bytes=contents.ToArray();}
            if(!File.Exists(app)||!Enumerable.SequenceEqual(File.ReadAllBytes(app),bytes)){
                using(var f=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
                if(!Enumerable.SequenceEqual(File.ReadAllBytes(stage),bytes))throw new IOException("程序文件校验失败。");
                reopen=StopRunning();
                if(File.Exists(app))File.Replace(stage,app,Path.Combine(dest,"PowerFlow.previous-1.7.exe"),true);
                else File.Move(stage,app);
            }
            else if(!silent)reopen=StopRunning();
            installed=true;
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            foreach(var dir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Internet Explorer\Quick Launch")})
                Shortcut(shell,dir,app);
            if(!silent||reopen)Start(app,"--lab");
            return 0;
        }catch(Exception err){
            if(reopen&&File.Exists(app))try{Start(app,installed?"--lab":"");}catch{}
            if(!silent)MessageBox.Show(err.Message,"PowerFlow",MessageBoxButtons.OK,MessageBoxIcon.Warning);else Console.Error.WriteLine(err.Message);
            return 1;
        }finally{if(File.Exists(stage))try{File.Delete(stage);}catch{}}
    }
}


