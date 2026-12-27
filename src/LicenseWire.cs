using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

// Shared transport has no signing key or administrator endpoint. Only the pinned
// HTTPS authority may receive requests. No redirects, credentials or cookies.
internal sealed class LicenseError : Exception
{
    internal LicenseError(string kind):base(kind) {}
}
internal static class LicenseWire
{
    internal const string Host="license.chriscamellia.us.ci";
    internal const string Origin="https://"+Host;
    internal static long Now { get {return DateTimeOffset.UtcNow.ToUnixTimeSeconds();} }
    internal static byte[] Utf(string s){return Encoding.UTF8.GetBytes(s);}
    internal static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
    internal static string Digest(byte[] b){using(var sha=SHA256.Create())return Hex(sha.ComputeHash(b));}
    internal static string Nonce()
    {
        var b=new byte[16];
        using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);
        return Hex(b);
    }
    internal static string Json(object value)
    {return new JavaScriptSerializer{MaxJsonLength=131072, RecursionLimit=12}.Serialize(value);}
    internal static Map Parse(string json)
    {return new JavaScriptSerializer{MaxJsonLength=131072, RecursionLimit=12}.Deserialize<Map>(json);}
    internal static string Get(Map m,string key)
    {object v;return m!=null&&m.TryGetValue(key,out v)?Convert.ToString(v,CultureInfo.InvariantCulture):"";}
    internal static string Input(string op,string payload){return "MewRelay2\n"+Host+"\n/v2/"+op+"\n"+payload;}
    internal static bool PublisherProof(string manifest,string signature)
    {
        try
        {
            var key=Convert.FromBase64String(LicensePins.Release.Replace('-','+').Replace('_','/'));
            if(key.Length!=384||signature==null||signature.Length!=512)return false;
            using(var rsa=new RSACng())
            {
                rsa.ImportParameters(new RSAParameters{Modulus=key,Exponent=new byte[]{1,0,1}});
                return rsa.VerifyData(Utf(manifest),Convert.FromBase64String(signature),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
            }
        }catch{return false;}
    }
    internal static bool ServerProof(string text,string signature)
    {
        try
        {
            var raw=Convert.FromBase64String(LicensePins.Online);
            if(raw.Length!=65||raw[0]!=4||String.IsNullOrEmpty(signature))return false;
            byte[] key=new byte[72];key[0]=69;key[1]=67;key[2]=83;key[3]=49;key[4]=32;
            Buffer.BlockCopy(raw,1,key,8,64);
            var sig=Convert.FromBase64String(signature);
            if(sig.Length!=64)return false;
            using(var cng=CngKey.Import(key,CngKeyBlobFormat.EccPublicBlob))
            using(var ec=new ECDsaCng(cng))
            {
                ec.HashAlgorithm=CngAlgorithm.Sha256;
                return ec.VerifyData(Utf(text),sig);
            }
        }catch{return false;}
    }
    internal sealed class Result
    {
        internal byte[] Data;
        internal string Manifest,Proof;
        internal Map Fields(){return Parse(new UTF8Encoding(false,true).GetString(Data));}
    }
    static byte[] Read(Stream s,int limit)
    {
        using(var buffer=new MemoryStream())
        {
            var block=new byte[32768];int n;
            while((n=s.Read(block,0,block.Length))>0)
            {
                if(buffer.Length+n>limit)throw new InvalidDataException();
                buffer.Write(block,0,n);
            }
            return buffer.ToArray();
        }
    }
    internal static Result Post(string op,Map envelope,byte[] binary=null)
    {
        var url=new Uri(Origin+"/v2/"+op);
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.AllowAutoRedirect=false;req.Method="POST";req.Timeout=23000;req.ReadWriteTimeout=23000;
        req.KeepAlive=false;req.UseDefaultCredentials=false;req.PreAuthenticate=false;req.Credentials=null;
        req.AutomaticDecompression=DecompressionMethods.None;
        req.ContentType=binary==null?"application/json":"application/octet-stream";
        req.UserAgent="MewRelay/2";req.Accept=op=="component"?"application/octet-stream":"application/json";
        req.ServicePoint.Expect100Continue=false;
        var json=Utf(Json(envelope));var body=binary??json;
        if(binary!=null)req.Headers.Add("X-MewRelay-Publish",Convert.ToBase64String(json));
        req.ContentLength=body.Length;
        try
        {
            using(var stream=req.GetRequestStream())stream.Write(body,0,body.Length);
            using(var resp=(HttpWebResponse)req.GetResponse())
            {
                if(resp.StatusCode!=HttpStatusCode.OK||resp.ResponseUri!=url||
                    !resp.ContentType.StartsWith(req.Accept,StringComparison.OrdinalIgnoreCase))throw new LicenseError("network");
                using(var stream=resp.GetResponseStream())
                    return new Result{Data=Read(stream,op=="component"?1800000:131072),
                        Manifest=resp.Headers["X-MewRelay-Manifest"],Proof=resp.Headers["X-MewRelay-Signature"]};
            }
        }
        catch(WebException ex)
        {
            string reason="network";
            using(var response=ex.Response as HttpWebResponse)if(response!=null)
            {
                try
                {
                    using(var s=response.GetResponseStream())
                    {
                        var failure=Parse(Encoding.UTF8.GetString(Read(s,2048)));
                        switch(Get(failure,"error"))
                        {
                            case "invalid":case "expired":case "unbound":case "limit":case "trial":
                            case "blocked":case "frozen":case "rate":case "duplicate":case "missing":
                            case "unavailable": case "immutable":case "replayed":reason=Get(failure,"error");break;
                        }
                    }
                }catch{}
            }
            throw new LicenseError(reason);
        }
    }
}
