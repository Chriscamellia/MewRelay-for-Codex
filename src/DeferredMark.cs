using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Security.Cryptography;
using System.Windows.Forms;

// Only the current installed edition can resume its own explicit, verified
// download. A ticket contains no executable path or user-controlled arguments.
static class DeferredMark
{
    internal sealed class Ticket {internal Version Version;internal string File,Hash;}
    static readonly object gate=new object();
    static string Folder
    {
        get
        {
#if RELAY_TESTS
            return Path.Combine(ClientFiles.Home,"MewRelay","Updates");
#else
            return Upgrade.Folder;
#endif
        }
    }
    static string Marker {get{return Path.Combine(Folder,Edition.Background?"linked.next":"standard.next");}}
    static byte[] Entropy {get{return Encoding.ASCII.GetBytes("MewRelay.Next.v1."+(Edition.Background?"background":"standard"));}}
    static bool Plain(string name){return (File.GetAttributes(name)&FileAttributes.ReparsePoint)==0;}
    static bool SafeFolder()
    {
        return Directory.Exists(Folder) && Plain(Path.GetDirectoryName(Folder)) && Plain(Folder);
    }
    static bool SafeName(string name){return Upgrade.IsUpdateNotice("--updated="+name);}
    static Ticket Read()
    {
        if(!SafeFolder() || !File.Exists(Marker) || !Plain(Marker) || new FileInfo(Marker).Length>4096)return null;
        var fields=Encoding.ASCII.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Marker),Entropy,DataProtectionScope.CurrentUser)).Split('|');
        Version v;
        if(fields.Length!=3 || !SafeName(fields[0]) || !Version.TryParse(fields[1],out v) || v.Build<0 || v.Revision!=-1 ||
            !Regex.IsMatch(fields[2],@"\A[a-f0-9]{64}\z"))return null;
        string file=Path.Combine(Folder,fields[0]);
        if(!File.Exists(file) || !Plain(file))return null;
        return new Ticket{File=file,Version=v,Hash=fields[2]};
    }
    static Ticket TicketOrNull()
    {
        try{return Read();}catch(CryptographicException){return null;}catch(FormatException){return null;}
    }
    internal static bool Pending
    {
        get {try {lock(gate)return SafeFolder() && File.Exists(Marker) && Plain(Marker);}catch{return false;}}
    }
    internal static bool Broken {get{try{lock(gate)return Pending && TicketOrNull()==null;}catch{return true;}}}
    internal static string Label {get{return Broken?" · "+Ux.L("更新无效，请取消","Invalid update. Cancel it.","更新無効。解除してください","잘못된 업데이트. 취소하세요"):Pending?" · "+Ux.L("下次重开生效","On next launch","次回起動時","다음 실행 시 적용"):"";}}
    internal static bool Save(string file,Version version,string hash)
    {
        lock(gate)
        {
            if(!SafeFolder() || File.Exists(Marker) || !SafeName(Path.GetFileName(file)) || !Plain(file) ||
                !String.Equals(Path.GetFullPath(Path.GetDirectoryName(file)),Path.GetFullPath(Folder),StringComparison.OrdinalIgnoreCase) ||
                version==null || version.Revision!=-1 || version.Build<0 || version<=new Version(Diagnostics.Version.ToString(3)) ||
                !Regex.IsMatch(hash??"",@"\A[a-f0-9]{64}\z"))return false;
            using(var data=File.OpenRead(file))if(!String.Equals(Upgrade.Digest(data),hash,StringComparison.Ordinal))return false;
#if !RELAY_TESTS
            if(!Upgrade.Expected(file,version) || !Upgrade.Installed())return false;
#endif
            var bytes=Encoding.ASCII.GetBytes(Path.GetFileName(file)+"|"+version+"|"+hash);
            string tmp=Marker+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    var blob=ProtectedData.Protect(bytes,Entropy,DataProtectionScope.CurrentUser);
                    stream.Write(blob,0,blob.Length);stream.Flush(true);
                }
                File.Move(tmp,Marker);
                return true;
            }
            finally {try{if(File.Exists(tmp) && Plain(tmp))File.Delete(tmp);}catch{}}
        }
    }
    internal static void Complete(string notice)
    {
        if(!Upgrade.IsUpdateNotice(notice))return;
        lock(gate)try
        {
            var t=Read();
            if(t!=null && t.Version==new Version(Diagnostics.Version.ToString(3)) &&
                "--updated="+Path.GetFileName(t.File)==notice)File.Delete(Marker);
        }catch{}
    }
    internal static bool Cancel()
    {
        lock(gate)try
        {
            if(!SafeFolder() || !File.Exists(Marker) || !Plain(Marker))return false;
            var ticket=TicketOrNull();
            if(ticket!=null)
            {
                // Cancelling a corrupt ticket must never delete an unrecognized replacement.
                bool original;
                using(var stream=File.OpenRead(ticket.File))original=stream.Length<=32*1024*1024 && Upgrade.Digest(stream)==ticket.Hash;
                if(original)File.Delete(ticket.File);
            }
            File.Delete(Marker);
            return true;
        }
        catch{return false;}
    }
    internal static bool Busy()
    {
        try {using(var m=Mutex.OpenExisting(@"Local\MewRelay.LinkedDesktop.v1"))return true;}
        catch(WaitHandleCannotBeOpenedException){return false;}
        catch{return true;}
    }
    internal static bool Run(bool linked)
    {
#if RELAY_TESTS
        return false;
#else
        lock(gate)try
        {
            var ticket=Read();
            if(ticket==null || !Upgrade.Installed() || Busy() || linked && !Edition.Background)return false;
            if(ticket.Version<=new Version(Diagnostics.Version.ToString(3))){Cancel();return false;}
            using(var file=File.Open(ticket.File,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(file.Length>32*1024*1024 || Upgrade.Digest(file)!=ticket.Hash || !Upgrade.Expected(ticket.File,ticket.Version))return false;
                string args="/S /RELAYUPDATE=1"+(linked?" /DEFERLINK=1":" /DEFEROPEN=1");
                // Called only on a fresh user launch while holding the singleton.
                // The installer waits for this bootstrap process to exit.
                using(var child=Process.Start(new ProcessStartInfo(ticket.File,args){UseShellExecute=false,WorkingDirectory=Folder,
                    CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden}))
                    return child!=null && !child.WaitForExit(220);
            }
        }
        catch{return false;}
#endif
    }
}
