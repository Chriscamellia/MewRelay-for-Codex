using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

// Opt-in, process-scoped launch. This never changes the installed client,
// the account, the Windows environment, or an already running desktop.
static class LinkedCodex
{
    internal const string Argument="--linked-codex";
    internal const string Marker="MEWRELAY_DESKTOP_SESSION";
    internal const string Cli="CODEX_CLI_PATH";
    internal const string InUse=@"Local\MewRelay.LinkedDesktop.v1";
    internal static string Image { get {return Assembly.GetEntryAssembly().Location;} }
    static string T(string cn,string en) {return Ui.T(cn,en);}
    internal static bool SessionInUse
    {
        get
        {
            try {using(var session=Mutex.OpenExisting(InUse))return true;}
            catch(WaitHandleCannotBeOpenedException){return false;}
            catch{return true;}
        }
    }
    internal static bool LaunchedByDesktop
    {
        get
        {
            Guid value;
            return Guid.TryParseExact(Environment.GetEnvironmentVariable(Marker),"N",out value) && value!=Guid.Empty;
        }
    }

    internal static string Quote(string arg)
    {
        if(!String.IsNullOrEmpty(arg) && arg.IndexOfAny(new[]{' ','\t','\r','\n','"'})<0) return arg;
        var s=new StringBuilder("\"");
        int n=0;
        foreach(char c in arg??"")
        {
            if(c=='\\'){n++;continue;}
            s.Append('\\',c=='"'?n*2+1:n).Append(c);
            n=0;
        }
        return s.Append('\\',n*2).Append('"').ToString();
    }

    internal static bool StandardServer(string[] args)
    {
        int i=0;
        while(i<args.Length && (args[i]=="-c" || args[i]=="--config" || args[i]=="--enable" ||
            args[i]=="--disable" || args[i]=="--log-dir")) i+=2;
        if(i>=args.Length || args[i++]!="app-server") return false;
        if(i<args.Length && !args[i].StartsWith("-",StringComparison.Ordinal)) return false;
        for(;i<args.Length;i++)
        {
            var arg=args[i];
            if(arg=="--listen" && ++i<args.Length && args[i]=="stdio://") continue;
            if(arg=="--listen=stdio://") continue;
            if(arg.StartsWith("--listen",StringComparison.Ordinal) || arg=="--startup-oauth" ||
                arg=="--print-startup-config" || arg=="--help" || arg=="-h") return false;
        }
        return true;
    }

    static bool Running()
    {
        using(var current=Process.GetCurrentProcess())
            foreach(var name in new[]{"ChatGPT","Codex"})
                foreach(var p in Process.GetProcessesByName(name)) using(p)
                {
                    try
                    {
                        if(p.SessionId!=current.SessionId || p.HasExited) continue;
                        string exe=p.MainModule.FileName;
                        if(name=="ChatGPT" || exe.IndexOf(@"\WindowsApps\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0 &&
                            exe.EndsWith(@"\app\Codex.exe",StringComparison.OrdinalIgnoreCase)) return true;
                    }
                    catch(InvalidOperationException) {}
                }
        return false;
    }

    // Directly creating ChatGPT.exe skips MSIX identity (15700), so the
    // desktop cannot activate Skydive. Use the package-specific AppExecLink
    // with CreateProcess to keep both package identity and our private env.
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,
        uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll")]
    static extern bool DeviceIoControl(SafeFileHandle file,uint code,IntPtr input,int inputSize,
        [Out] byte[] output,int capacity,out int size,IntPtr overlapped);

    internal static bool IsDesktopLink(byte[] data,int size,string desktop)
    {
        const uint AppExecLink=0x8000001b;
        if(size<14 || size>data.Length || size%2!=0 || BitConverter.ToUInt32(data,0)!=AppExecLink ||
            BitConverter.ToUInt16(data,4)!=size-8) return false;
        // Skip the reparse header and version. Validate family, app ID and
        // the image from Windows package registration before using the link.
        string[] fields=Encoding.Unicode.GetString(data,12,size-12).Split('\0');
        return fields.Length>=4 && fields[0]==DesktopBridge.Family &&
            fields[1]==DesktopBridge.Family+"!App" &&
            String.Equals(fields[2],desktop,StringComparison.OrdinalIgnoreCase);
    }

    static string DesktopEntry(string app)
    {
        string desktop=Path.Combine(app,"ChatGPT.exe");
        string legacy=Path.Combine(app,"Codex.exe");
        if(!File.Exists(desktop) && File.Exists(legacy)) return legacy;
        string alias=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WindowsApps",DesktopBridge.Family,"chatgpt-desktop.exe");
        const uint OpenReparsePoint=0x00200000,GetReparsePoint=0x000900a8;
        using(var file=CreateFile(alias,0,7,IntPtr.Zero,3,OpenReparsePoint,IntPtr.Zero))
        {
            int size;
            var data=new byte[16384];
            if(!file.IsInvalid && DeviceIoControl(file,GetReparsePoint,IntPtr.Zero,0,data,data.Length,
                out size,IntPtr.Zero) && IsDesktopLink(data,size,desktop)) return alias;
        }
        throw new InvalidOperationException(T("无法验证 ChatGPT 的 Windows 启动入口。请检查应用执行别名 chatgpt-desktop.exe 或更新 ChatGPT。",
            "Cannot verify the ChatGPT launch entry. Check the chatgpt-desktop.exe execution alias or update ChatGPT."));
    }

    internal static ProcessStartInfo LaunchInfo(string packaged)
    {
        string app=Path.GetDirectoryName(Path.GetDirectoryName(packaged));
        string exe=DesktopEntry(app);
        var info=new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=app};
        if(!String.IsNullOrWhiteSpace(info.EnvironmentVariables[Cli]) ||
            !String.IsNullOrWhiteSpace(info.EnvironmentVariables["CODEX_APP_SERVER_WS_URL"]))
            throw new InvalidOperationException(T("已配置自定义 Codex 服务。为避免覆盖它，本次未启动。",
                "A custom Codex connection is already set. Nothing was changed."));
        info.EnvironmentVariables[Cli]=Image;
        info.EnvironmentVariables[Marker]=Guid.NewGuid().ToString("N");
        return info;
    }

    internal static string Description()
    {
        if(!ProAccess.Active)return ProAccess.Locked+Ux.L(" · 后台发送与回答问题"," · Background replies"," · バックグラウンド返信"," · 백그라운드 답장");
        return DesktopChannel.Ready?
            T("后台已连接。最小化或查看其他聊天时，照常在气泡里发送和答题。","Connected. Send and answer while minimized or viewing another chat."):
            T("先完全退出 Codex，再从这里启动。喵传在本机转发消息，切换聊天或最小化后也能回复。",
                "Quit Codex first. Launch here to relay messages locally while minimized or viewing another chat.");
    }

    internal static void Open()
    {
        if(!ProAccess.Require())return;
        string message;
        try
        {
            if(DesktopChannel.Ready) message=Description();
            else if(Running()) message=T("Codex 正在运行。先保存工作，等任务结束后从系统托盘完全退出，再点「用喵传启动 Codex」。当前窗口和任务会保持原样。",
                "Codex is already running. When your work is saved, quit it fully from the tray and choose Start Codex with MewRelay. Your windows and tasks were left alone.");
            else
            {
                var info=LaunchInfo(DesktopBridge.Executable());
                using(var process=Process.Start(info))
                {
                    if(process==null) throw new IOException();
                }
                return;
            }
        }
        catch(InvalidOperationException e) {message=e.Message;}
        catch {message=T("无法启动 Windows 版 Codex。原入口仍可使用。","Could not start Codex for Windows. Its original shortcut still works.");}
        MessageBox.Show(message,"MewRelay for Codex",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }

    // Other CLI uses (including version checks) are passed to the registered
    // package unchanged and do not expose a local messaging endpoint.
    internal static int Serve(string[] args)
    {
        try
        {
            string binary=DesktopBridge.Executable();
            var info=new ProcessStartInfo(binary,String.Join(" ",args.Select(Quote))){
                UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
            info.EnvironmentVariables.Remove(Marker);
            info.EnvironmentVariables.Remove(Cli);
            using(var busy=new Mutex(false,InUse))
            using(var process=Process.Start(info))
                return DesktopSession.Forward(process,StandardServer(args) && ProAccess.Recheck());
        }
        catch {return 1;}
    }
}
