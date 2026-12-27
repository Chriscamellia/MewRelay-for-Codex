using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

// The release tag, two asset digests and a separate checksum file must all
// agree. This protects transport integrity, not a compromised maintainer
// account. The user confirms twice and no network operation runs at startup.
static class Upgrade
{
    internal const string Installer="MewRelay-Background-Setup-x64.exe",ListName="SHA256SUMS.txt";
    const string Source="https://github.com/Chriscamellia/MewRelay-for-Codex/releases/download/";
    const int MaxSetup=32*1024*1024,MaxList=16384;

    [DataContract] internal sealed class Asset
    {
        [DataMember] public string name {get;set;}
        [DataMember] public string digest {get;set;}
        [DataMember] public string state {get;set;}
        [DataMember] public string browser_download_url {get;set;}
        [DataMember] public int size {get;set;}
    }
    [DataContract] sealed class Metadata
    {
        [DataMember(IsRequired=true)] public string tag_name {get;set;}
        [DataMember(IsRequired=true)] public string html_url {get;set;}
        [DataMember(IsRequired=true)] public bool draft {get;set;}
        [DataMember(IsRequired=true)] public bool prerelease {get;set;}
        [DataMember(IsRequired=true)] public Asset[] assets {get;set;}
    }
    internal static string Url(Version version,string name) {return Source+ChannelRelease.Tag(version)+"/"+name;}
    internal static Asset[] Assets(byte[] data,Version version)
    {
        if(data==null || data.Length>131072 || version==null) throw new InvalidDataException();
        Metadata info;
        using(var stream=new MemoryStream(data,false))
            info=(Metadata)new DataContractJsonSerializer(typeof(Metadata)).ReadObject(stream);
        if(info==null || info.prerelease!=Edition.Background || info.draft || info.tag_name!=ChannelRelease.Tag(version) ||
            !String.Equals(info.html_url,ChannelRelease.Address(version),StringComparison.OrdinalIgnoreCase) || info.assets==null) throw new InvalidDataException();
        var list=new List<Asset>();
        foreach(string name in new[]{ListName,Installer})
        {
            var candidates=info.assets.Where(a=>a!=null && a.name==name).ToList();
            if(candidates.Count!=1) throw new InvalidDataException();
            var asset=candidates[0];
            if(asset.state!="uploaded" || asset.size<=0 || asset.size>(name==Installer?MaxSetup:MaxList) ||
                !String.Equals(asset.browser_download_url,Url(version,name),StringComparison.OrdinalIgnoreCase) ||
                !Regex.IsMatch(asset.digest??"",@"\Asha256:[0-9a-fA-F]{64}\z")) throw new InvalidDataException();
            list.Add(asset);
        }
        return list.ToArray();
    }
    internal static bool Redirect(string location)
    {
        Uri u;
        return Uri.TryCreate(location,UriKind.Absolute,out u) && u.Scheme=="https" && u.IsDefaultPort &&
            u.UserInfo=="" && u.Fragment=="" && u.Host=="release-assets.githubusercontent.com" &&
            u.AbsolutePath.StartsWith("/github-production-release-asset/",StringComparison.Ordinal);
    }
    internal static string Digest(Stream data)
    {
        using(var hash=SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant();
    }
    internal static bool Matches(byte[] bytes,Asset asset)
    {
        if(bytes==null || asset==null || bytes.Length!=asset.size) return false;
        using(var stream=new MemoryStream(bytes,false))
            return String.Equals("sha256:"+Digest(stream),asset.digest,StringComparison.OrdinalIgnoreCase);
    }
    internal static bool CheckList(byte[] data,Asset asset)
    {
        if(data==null || data.Length>MaxList || asset==null || asset.name!=Installer) return false;
        var lines=Encoding.ASCII.GetString(data).Split('\n').Select(x=>x.TrimEnd('\r'))
            .Where(x=>x.EndsWith("  "+Installer,StringComparison.Ordinal)).ToArray();
        return lines.Length==1 && lines[0].Length==66+Installer.Length &&
            String.Equals("sha256:"+lines[0].Substring(0,64),asset.digest,StringComparison.OrdinalIgnoreCase);
    }

    internal static byte[] Read(HttpWebRequest request,int limit,int redirects)
    {
        using(var response=(HttpWebResponse)request.GetResponse())
        {
            int code=(int)response.StatusCode;
            if((code==302 || code==307 || code==303 || code==301) && redirects>0)
            {
                var next=response.Headers["Location"];
                if(!Redirect(next)) throw new InvalidDataException();
                response.Close();
                return Read(Download(next),limit,redirects-1);
            }
            if(code!=200 || response.ContentLength>limit) throw new InvalidDataException();
            using(var source=response.GetResponseStream())
            using(var buffer=new MemoryStream())
            {
                var block=new byte[32768];
                var timer=Stopwatch.StartNew();
                int count;
                while((count=source.Read(block,0,block.Length))>0)
                {
                    if(buffer.Length+count>limit || timer.ElapsedMilliseconds>90000) throw new InvalidDataException();
                    buffer.Write(block,0,count);
                }
                return buffer.ToArray();
            }
        }
    }
    static HttpWebRequest Download(string url)
    {
        var request=(HttpWebRequest)WebRequest.Create(url);
        request.Method="GET";request.Accept="application/octet-stream";
        request.UserAgent="MewRelay/"+Diagnostics.Version.ToString(3);
        request.Proxy=WebRequest.GetSystemWebProxy();
        request.AllowAutoRedirect=false;
        request.UseDefaultCredentials=false;
        request.Timeout=16000;request.ReadWriteTimeout=16000;
        request.KeepAlive=false;
        request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        return request;
    }

    // Public release rows expose the same SHA-256 metadata when GitHub's
    // anonymous API is unavailable. Do not follow links taken from the HTML.
    internal static Asset[] Published(byte[] data,Version version)
    {
        if(data==null || data.Length>262144 || version==null) throw new InvalidDataException();
        var rows=Encoding.UTF8.GetString(data).Split(new[]{"</li>"},StringSplitOptions.None);
        var files=new List<Asset>();
        foreach(string name in new[]{ListName,Installer})
        {
            string anchor="<a href=\""+new Uri(Url(version,name)).AbsolutePath+"\"";
            var match=rows.Where(x=>x.IndexOf(anchor,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            if(match.Length!=1 || match[0].IndexOf("<li ",StringComparison.Ordinal)<0) throw new InvalidDataException();
            var digests=Regex.Matches(match[0],@">(?<hash>sha256:[a-fA-F0-9]{64})</span>",
                RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200));
            if(digests.Count!=1 || digests[0].Index<match[0].IndexOf(anchor,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            files.Add(new Asset{name=name,state="uploaded",digest=digests[0].Groups["hash"].Value,
                browser_download_url=Url(version,name)});
        }
        return files.ToArray();
    }
    static Asset[] Manifest(Version version)
    {
        try {return Assets(Read(ChannelRelease.Request(version),131072,0),version);}
        catch(WebException ex)
        {
            var response=ex.Response as HttpWebResponse;
            if(response!=null)
            {
                int status=(int)response.StatusCode;response.Dispose();
                if(status!=403 && status!=429 && status<500) throw;
            }
            else if(ex.Status==WebExceptionStatus.TrustFailure || ex.Status==WebExceptionStatus.SecureChannelFailure) throw;
        }
        var request=Download("https://github.com/Chriscamellia/MewRelay-for-Codex/releases/expanded_assets/"+ChannelRelease.Tag(version));
        request.Accept="text/html";
        return Published(Read(request,262144,0),version);
    }
    internal static byte[] Fetch(Version version)
    {
        var files=Manifest(version);
        var hashes=Read(Download(Url(version,ListName)),files[0].size==0?MaxList:files[0].size,1);
        if(files[0].size==0) files[0].size=hashes.Length;
        if(!Matches(hashes,files[0]) || !CheckList(hashes,files[1])) throw new InvalidDataException();
        var signature=System.Text.Encoding.ASCII.GetString(Read(Download(Url(version,ListName+".sig")),1024,1)).Trim();
        if(!LicenseWire.PublisherProof("MRU2|"+ChannelRelease.Tag(version)+"|"+LicenseWire.Digest(hashes),signature))
            throw new InvalidDataException();
        var exe=Read(Download(Url(version,Installer)),files[1].size==0?MaxSetup:files[1].size,1);
        if(files[1].size==0) files[1].size=exe.Length;
        if(!Matches(exe,files[1])) throw new InvalidDataException();
        return exe;
    }

    internal static string Folder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MewRelay","Updates");}}
    static bool Plain(string path)
    {
        return (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
    }
    internal static bool Installed()
    {
        var location=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","MewRelay");
        string actual=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\MewRelay",
            "InstallLocation","") as string;
        return String.Equals(Application.ExecutablePath,Path.Combine(location,"MewRelay.exe"),StringComparison.OrdinalIgnoreCase)
            && String.Equals(location,actual,StringComparison.OrdinalIgnoreCase) && Plain(location) && Plain(Application.ExecutablePath);
    }
    internal static bool Expected(string path,Version version)
    {
        var info=FileVersionInfo.GetVersionInfo(path);
        return info.ProductName=="MewRelay for Codex" && info.FileDescription=="MewRelay for Codex · Windows x64" &&
            info.ProductVersion==version.ToString(3) && info.FileVersion==version.ToString(3) &&
            info.ProductMajorPart==version.Major && info.ProductMinorPart==version.Minor && info.ProductBuildPart==version.Build;
    }
    static void Remove(string path)
    {
        try {if(File.Exists(path) && Plain(path)) File.Delete(path);} catch {}
    }
    internal static bool IsUpdateNotice(string arg)
    {
        return Regex.IsMatch(arg??"",@"\A--updated=relay-[a-f0-9]{32}\.exe\z");
    }
    internal static void CleanRestart(string arg)
    {
        if(!IsUpdateNotice(arg)) return;
        DeferredMark.Complete(arg);
        Task.Run(async()=>
        {
            try
            {
                string path=Path.Combine(Folder,arg.Substring(10));
                for(int i=0;i<10;i++)
                {
                    await Task.Delay(700);
                    if(!File.Exists(path) || !Plain(Folder) || !Plain(Path.GetDirectoryName(Folder)) ||
                        !Plain(path) || !Expected(path,Diagnostics.Version)) return;
                    Remove(path);
                }
            }
            catch {}
        });
    }
    internal static void Browser()
    {
        if(MessageBox.Show(Ui.T("打开项目的 GitHub 发布页？","Open the project's GitHub releases page?"),
            "MewRelay",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
            Process.Start(new ProcessStartInfo(ChannelRelease.Page){UseShellExecute=true});
    }

    internal static async Task Offer(Version version,Relay item)
    {
        if(version==null || version<=new Version(Diagnostics.Version.ToString(3)) || item.IsDisposed)return;
        if(!Installed()){Browser();return;}
        if(DeferredMark.Pending)
        {
            MessageBox.Show(Ux.L("已有待更新安装包。可从「连接与更新」取消。","An update is staged. Cancel it from Connections.","更新準備済みです。接続と更新から取り消せます。","업데이트가 준비됐습니다. 연결 및 업데이트에서 취소하세요."),"MewRelay");
            return;
        }
        if(MessageBox.Show(Ui.T("发现新版，下载并校验安装包？","Download and verify the new installer?")+
            "\n\nMewRelay  "+ChannelRelease.Tag(version)+"\nGitHub  ·  Chriscamellia/MewRelay-for-Codex","MewRelay",MessageBoxButtons.YesNo,
            MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        string path=null;
        try
        {
            item.UpdateMessage=Ui.T("正在下载并校验…","Downloading and verifying…");
            byte[] installer=await Task.Run(()=>Fetch(version));
            if(item.IsDisposed || Relay.Current==null)return;
            var parent=Directory.CreateDirectory(Path.GetDirectoryName(Folder));
            if(!Plain(parent.FullName) || !Plain(Directory.CreateDirectory(Folder).FullName))throw new InvalidDataException();
            path=Path.Combine(Folder,"relay-"+Guid.NewGuid().ToString("N")+".exe");
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(installer,0,installer.Length);
            using(var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var original=new MemoryStream(installer,false))
            {
                string hash=Digest(original);
                if(Digest(file)!=hash || !Expected(path,version))throw new InvalidDataException();
                if(MessageBox.Show(Ux.L("已核对版本和 SHA-256。下次完全退出再手动打开喵传时安装？当前任务会继续。可在「连接与更新」取消。",
                    "Version and SHA-256 match. Install on the next manual launch after quitting MewRelay? Tasks continue. Cancel in Connections.",
                    "検証済みです。終了後、次の手動起動時に更新しますか？接続と更新で解除できます。",
                    "검증 완료. 종료 후 다음 수동 실행 때 설치할까요? 작업은 계속됩니다. 연결에서 취소할 수 있습니다.")+
                    "\n\nMewRelay  "+ChannelRelease.Tag(version)+"\nSHA-256  "+hash,"MewRelay",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                if(item.IsDisposed || !Installed() || !DeferredMark.Save(path,version,hash))throw new InvalidDataException();
                path=null;
            }
        }
        catch
        {
            if(!item.IsDisposed)
            {
                MessageBox.Show(Ui.T("下载、校验或启动失败。没有继续升级，请在发布页核对。",
                    "Download, verification or launch failed. Check the release page."),"MewRelay",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                Browser();
            }
        }
        finally {if(path!=null)Remove(path);}
    }
}

#if RELAY_TESTS
partial class Relay
{
    internal void ExitForUpdate() {dismiss=true;Close();}
}
#endif
