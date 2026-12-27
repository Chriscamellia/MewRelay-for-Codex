using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

internal static class ComponentStore
{
    static string Leaf(string version,string channel)
    {
        if(!Regex.IsMatch(version??"", @"\A[1-9]\d{0,3}\.\d{1,4}\.\d{1,4}\z") ||
            (channel!="standard"&&channel!="linked"))throw new InvalidDataException();
        return "component-"+version+"-"+channel+".bin";
    }
    internal static bool Check(string version,string channel,byte[] data,string manifest,string proof)
    {
        return data!=null&&data.Length>=2048&&data.Length<=1800000&&data[0]==77&&data[1]==90&&
            manifest=="MRC2|"+version+"|"+channel+"|"+data.Length+"|"+LicenseWire.Digest(data)&&
            LicenseWire.PublisherProof(manifest,proof);
    }
    internal static void Stage(string version,string channel,byte[] data,string manifest,string proof)
    {
        if(!Check(version,channel,data,manifest,proof))throw new LicenseError("package");
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream,Encoding.UTF8))
        {
            w.Write(manifest);w.Write(proof);w.Write(data.Length);w.Write(data);w.Flush();
            DeviceVault.Save(Leaf(version,channel),stream.ToArray());
        }
    }
    internal static byte[] Load(string version,string channel)
    {
        var blob=DeviceVault.Load(Leaf(version,channel),1804096);
        if(blob==null)return null;
        using(var stream=new MemoryStream(blob))
        using(var r=new BinaryReader(stream,Encoding.UTF8))
        {
            string manifest=r.ReadString(),proof=r.ReadString();
            int size=r.ReadInt32();
            if(size<2048||size>1800000||size!=stream.Length-stream.Position)throw new InvalidDataException();
            byte[] data=r.ReadBytes(size);
            if(!Check(version,channel,data,manifest,proof))throw new LicenseError("package");
            return data;
        }
    }
    internal static bool Available(string version,string channel)
    {try{return Load(version,channel)!=null;}catch{return false;}}
}
