using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Map = System.Collections.Generic.Dictionary<string,object>;

internal sealed class Grant
{
    internal string Id="", Plan="", Proof="", Denied="";
    internal long Start,Refresh,Until,End;
    internal bool Owner;
    internal bool ValidAt(long now)
    {
        return Owner || Denied=="" && Id!="" && now>=Start-120 && now<Until && (End==0 || now<End);
    }
    internal bool Valid{get{return ValidAt(LicenseWire.Now);}}
}

internal static class LicenseClient
{
    internal const string Leaf="entitlement.bin";
    static readonly object Sync=new object();
    static string Join(string text,string sig){return text+"\n"+sig;}
    internal static void Save(string text,string sig)
    {
        DeviceVault.Save(Leaf,LicenseWire.Utf(Join(text,sig)));
    }
    static bool Id(string s){return Regex.IsMatch(s??"",@"\A[0-9a-f]{32}\z");}
    static long Stamp(string s)
    {
        long n;
        if(!Int64.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out n)||n<0||n>253402300799L)throw new InvalidDataException();
        return n;
    }
    internal static Grant Validate(string text,string sig,string device,string nonce,string expected,long now)
    {
        if(!Regex.IsMatch(device??"",@"\A[a-f0-9]{64}\z")||String.IsNullOrEmpty(text)||text.Length>512)throw new InvalidDataException();
        string[] f=text.Split('|');
        if(nonce==null && text=="MRO2|"+device+"|lifetime" && LicenseWire.PublisherProof(text,sig))
            return new Grant{Owner=true,Plan="lifetime",Proof=sig};
        if(!LicenseWire.ServerProof(text,sig)||f.Length<6||!Id(f[1])||f[2]!=device||
            !String.IsNullOrEmpty(expected)&&expected!=f[1])throw new InvalidDataException();
        bool online=nonce!=null;
        if(f[0]=="MRD2" && f.Length==6 && Id(f[3]) && (!online||f[3]==nonce&&Math.Abs(now-Stamp(f[5]))<=180) &&
            Regex.IsMatch(f[4],@"\A(invalid|blocked|unbound|frozen|expired)\z"))
            return new Grant{Id=f[1],Denied=f[4]};
        if(f[0]!="MRL2" || f.Length!=9 || !Id(f[8]) || online&&f[8]!=nonce ||
            !Regex.IsMatch(f[3],@"\A(trial|month|year|lifetime)\z"))throw new InvalidDataException();
        var g=new Grant{Id=f[1],Plan=f[3],Start=Stamp(f[4]),Refresh=Stamp(f[5]),Until=Stamp(f[6]),End=Stamp(f[7])};
        if(g.Start<=0||g.Refresh<g.Start||g.Refresh>g.Until||g.Until<=g.Start||g.Until-g.Start>(g.Plan=="trial"?86400:604800)||
            (g.End==0)!=(g.Plan=="lifetime") || g.End!=0&&g.End<g.Until ||
            online&&(Math.Abs(now-g.Start)>180||!g.ValidAt(now)))throw new InvalidDataException();
        return g;
    }
    internal static Grant Current()
    {
        try
        {
            byte[] data=DeviceVault.Load(Leaf,4096);
            if(data==null)return null;
            string[] f=new UTF8Encoding(false,true).GetString(data).Split('\n');
            return f.Length==2?Validate(f[0],f[1],DeviceVault.Device(false),null,null,LicenseWire.Now):null;
        }
        catch{return null;}
    }
    internal static string Normal(string code)
    {
        string s=Regex.Replace(code??"","[ \t\r\n-]","").ToUpperInvariant();
        if(!Regex.IsMatch(s,@"\AMR2[0-9A-HJKMNP-TV-Z]{32}\z"))throw new LicenseError("format");
        return s;
    }
    static LicenseWire.Result Call(string op,Map fields)
    {
        fields["ts"]=LicenseWire.Now;fields["nonce"]=LicenseWire.Nonce();
        string payload=LicenseWire.Json(fields),key;
        string signature=DeviceVault.Sign(LicenseWire.Input(op,payload),out key);
        return LicenseWire.Post(op,new Map{{"message",payload},{"key",key},{"signature",signature}});
    }
    static Grant Exchange(Grant old,string code)
    {
        bool fresh=!String.IsNullOrEmpty(code);
        if(old!=null&&old.Owner)return old;
        if(!fresh&&old==null)throw new LicenseError("format");
        var fields=new Map();
        if(fresh)fields["code"]=LicenseWire.Digest(LicenseWire.Utf(Normal(code)));
        else fields["id"]=old.Id;
        string device=DeviceVault.Device(fresh);
        var response=Call(fresh?"activate":"renew",fields).Fields();
        var text=LicenseWire.Get(response,"text");var sig=LicenseWire.Get(response,"signature");
        Grant grant=Validate(text,sig,device,(string)fields["nonce"],fresh?null:old.Id,LicenseWire.Now);
        if(fresh && grant.Denied!="")throw new LicenseError(grant.Denied);
        Save(text,sig);
        if(grant.Denied!="")throw new LicenseError(grant.Denied);
        return grant;
    }
    internal static void Update(string code,string version,string channel,bool automatic)
    {
        lock(Sync)
        using(var mutex=new Mutex(false,@"Local\MewRelay.Entitlement.2"))
        {
            bool acquired=false;
            try
            {
                try{acquired=mutex.WaitOne(automatic?0:1500);}catch(AbandonedMutexException){acquired=true;}
                if(!acquired)throw new LicenseError("busy");
                var grant=Current();
                if(automatic && (grant==null||grant.Owner||grant.Denied!=""&&grant.Denied!="frozen"))return;
                if(!automatic || LicenseWire.Now>=grant.Refresh)
                    grant=Exchange(grant,code);
                if(grant==null||!grant.Valid)return;
                if(ComponentStore.Available(version,channel))return;
                var fields=new Map{{"version",version},{"channel",channel}};
                if(grant.Owner)fields["owner"]=grant.Proof;
                else fields["id"]=grant.Id;
                var pkg=Call("component",fields);
                ComponentStore.Stage(version,channel,pkg.Data,pkg.Manifest,pkg.Proof);
            }
            finally{if(acquired)mutex.ReleaseMutex();}
        }
    }
}
