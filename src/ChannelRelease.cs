using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Xml;
using System.Text.RegularExpressions;

internal static class ChannelRelease
{
    const string Root="https://github.com/Chriscamellia/MewRelay-for-Codex/releases";
    const string Api="https://api.github.com/repos/Chriscamellia/MewRelay-for-Codex/releases";
    internal static string Page {get{return Edition.Background?Root:Root+"/latest";}}
    internal static string Tag(Version v) {return "v"+v+(Edition.Background?"-background.1":"");}
    internal static string Address(Version v) {return Root+"/tag/"+Tag(v);}
    internal static HttpWebRequest Request(Version v)
    {
        return ReleaseCheck.Make(Api+"/tags/"+Tag(v),true);
    }
    [DataContract] sealed class Candidate
    {
        [DataMember(IsRequired=true)] public string tag_name {get;set;}
        [DataMember(IsRequired=true)] public string html_url {get;set;}
        [DataMember(IsRequired=true)] public bool prerelease {get;set;}
        [DataMember(IsRequired=true)] public bool draft {get;set;}
    }
    internal static Version BackgroundTag(string url)
    {
        if(String.IsNullOrEmpty(url) || url.Length>180 || !url.StartsWith(Root+"/tag/",StringComparison.OrdinalIgnoreCase))return null;
        var m=Regex.Match(url.Substring(Root.Length+5),@"\Av([0-9]+\.[0-9]+\.[0-9]+)-background\.1\z",RegexOptions.CultureInvariant);
        Version version;
        return m.Success && Version.TryParse(m.Groups[1].Value,out version) && version.ToString()==m.Groups[1].Value?version:null;
    }
    internal static Version ReadBackground(byte[] data,bool api)
    {
        if(data==null || data.Length>1024*1024)return null;
        Version best=null;
        using(var stream=new MemoryStream(data,false))
        {
            if(api)
            {
                var batch=(Candidate[])new DataContractJsonSerializer(typeof(Candidate[])).ReadObject(stream);
                if(batch==null)return null;
                foreach(var r in batch.Where(x=>x!=null && !x.draft && x.prerelease))
                {
                    var v=BackgroundTag(r.html_url);
                    if(v!=null && r.tag_name=="v"+v+"-background.1" && (best==null || best<v))best=v;
                }
            }
            else
            {
                // The feed only locates a version. Installer URLs are always constructed locally.
                using(var xr=XmlReader.Create(stream,new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,
                    MaxCharactersInDocument=1024*1024,MaxCharactersFromEntities=512}))
                {
                    while(xr.Read())
                    {
                        if(xr.NodeType!=XmlNodeType.Element || xr.LocalName!="link" || xr.NamespaceURI!="http://www.w3.org/2005/Atom" ||
                            xr.GetAttribute("rel")!="alternate")continue;
                        var v=BackgroundTag(xr.GetAttribute("href"));
                        if(v!=null && (best==null || v>best))best=v;
                    }
                }
            }
        }
        return best;
    }
    internal static Version Background(bool fallback)
    {
        bool api=!fallback;
        var request=ReleaseCheck.Make(api?Api+"?per_page=30":Root+".atom",api);
        if(!api)request.Accept="application/atom+xml";
        try{return ReadBackground(Upgrade.Read(request,1024*1024,0),api);}
        catch(SerializationException){return null;}
        catch(InvalidDataException){return null;}
        catch(XmlException){return null;}
    }
}
