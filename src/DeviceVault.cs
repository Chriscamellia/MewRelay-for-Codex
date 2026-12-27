using System;
using System.IO;
using System.Security.Cryptography;

// One Windows profile, independent of the chat account, CODEX_HOME and the
// installation path. The server sees only a dedicated random public key.
internal static class DeviceVault
{
#if RELAY_TESTS
    internal static string TestName="";
    internal static string TestRoot="";
    static string Name {get {if(!TestName.StartsWith("MewRelay.Test.",StringComparison.Ordinal))throw new InvalidOperationException();return TestName;}}
    internal static string Root {get{if(String.IsNullOrEmpty(TestRoot))throw new InvalidOperationException();return TestRoot;}}
#else
    const string Name="MewRelay.Device.v2";
    internal static string Root {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MewRelay","License2");}}
#endif
    static readonly object Gate=new object();
    static CngKey Open(bool create)
    {
        lock(Gate)
        {
            var provider=CngProvider.MicrosoftSoftwareKeyStorageProvider;
            if(!CngKey.Exists(Name,provider))
            {
                if(!create)return null;
                var opt=new CngKeyCreationParameters{
                    Provider=provider,KeyUsage=CngKeyUsages.Signing,ExportPolicy=CngExportPolicies.None
                };
                try{using(CngKey.Create(CngAlgorithm.ECDsaP256,Name,opt)){}}
                catch(CryptographicException){if(!CngKey.Exists(Name,provider))throw;}
            }
            var k=CngKey.Open(Name,provider);
            if(k.IsMachineKey||k.KeySize!=256||k.AlgorithmGroup!=CngAlgorithmGroup.ECDsa||
                k.ExportPolicy!=CngExportPolicies.None||k.KeyUsage!=CngKeyUsages.Signing)
            {
                k.Dispose();throw new CryptographicException();
            }
            return k;
        }
    }
    static byte[] Raw(CngKey k)
    {
        var b=k.Export(CngKeyBlobFormat.EccPublicBlob);
        if(b.Length!=72||b[0]!=69||b[1]!=67||b[2]!=83||b[3]!=49||b[4]!=32)throw new CryptographicException();
        var raw=new byte[65];raw[0]=4;Buffer.BlockCopy(b,8,raw,1,64);return raw;
    }
    internal static string Device(bool create)
    {
        using(var k=Open(create))return k==null?"":LicenseWire.Digest(Raw(k));
    }
    internal static string Sign(string input,out string key)
    {
        using(var k=Open(false))
        {
            if(k==null)throw new LicenseError("unbound");
            key=Convert.ToBase64String(Raw(k));
            using(var ec=new ECDsaCng(k))
            {
                ec.HashAlgorithm=CngAlgorithm.Sha256;
                return Convert.ToBase64String(ec.SignData(LicenseWire.Utf(input)));
            }
        }
    }
    static bool Plain(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;}
    static string FilePath(string leaf,bool create)
    {
        if(String.IsNullOrWhiteSpace(leaf)||leaf!=Path.GetFileName(leaf)||leaf.Contains("..")||leaf.Contains(":"))throw new IOException();
        var root=Root;var parent=Path.GetDirectoryName(root);
        if(Directory.Exists(parent)&&!Plain(parent))throw new IOException();
        if(create)Directory.CreateDirectory(root);
        var path=Path.Combine(root,leaf);
        if(Directory.Exists(root)&&!Plain(root)||File.Exists(path)&&!Plain(path))throw new IOException();
        return path;
    }
    static byte[] Entropy(string leaf){return LicenseWire.Utf("MewRelay.License2."+leaf);}
    internal static bool Exists(string leaf){return File.Exists(FilePath(leaf,false));}
    internal static byte[] Load(string leaf,int max)
    {
        lock(Gate)
        {
            string file=FilePath(leaf,false);
            if(!File.Exists(file))return null;
            using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
            {
                if(stream.Length<16||stream.Length>max+32768)throw new InvalidDataException();
                byte[] blob=new byte[(int)stream.Length];
                for(int i=0;i<blob.Length;){int n=stream.Read(blob,i,blob.Length-i);if(n==0)throw new EndOfStreamException();i+=n;}
                byte[] data=ProtectedData.Unprotect(blob,Entropy(leaf),DataProtectionScope.CurrentUser);
                if(data.Length>max)throw new InvalidDataException();
                return data;
            }
        }
    }
    internal static void Save(string leaf,byte[] data)
    {
        if(data==null||data.Length==0)throw new ArgumentException();
        lock(Gate)
        {
            string file=FilePath(leaf,true),tmp=file+"."+LicenseWire.Nonce()+".tmp";
            byte[] blob=ProtectedData.Protect(data,Entropy(leaf),DataProtectionScope.CurrentUser);
            try
            {
                using(var s=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {s.Write(blob,0,blob.Length);s.Flush(true);}
                if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
            }
            finally{try{if(File.Exists(tmp)&&Plain(tmp))File.Delete(tmp);}catch{}}
        }
    }
}
