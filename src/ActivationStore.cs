using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// A local Windows profile owns a random device code. No account ID, hardware
// fingerprint, login file, conversation or network service is used here.
internal sealed class ActivationStore
{
    internal const string PublicKey="BgIAAACkAABSU0ExAAwAAAEAAQC9ktNh8rUkbgthwSNOcXa/oQaQMYrSP01H3VGugoipPzpIo/3Gt29gvcekz1EkcTHOYCMnVoSU88qj5A4QzInn68EKGg6Pre9QTfskXU2ehtETqr7TBc6cnRGfAZVMU6JG1IOI19+jb7wEocJ2wSa8XnhnGlkrt+dm8gRD3GEsIftPHAJsUgA5PHgXlaNhcjJK95glcXWsZGqVPJ4LENIe4wERl+p1T9MRoOnocOfDqrfm3IBfm+7bMqX/CfVCsSpMioUmIC8uWaBGTEBgXWxfUx6UCPmT+G64bdKnpRMLsMVMlL7H5i/2ZBDD/m7aWUt6rOlTf65Gtu/YxHIETOKU1YsyjSWJDfag0X6XnAFPVxRhAr/QEFID7rp7AX1l7blGLaLF5yudMghasxOIqJ/nhGzko0tgNDzh0hlGqNywPuyttodZJIuJq7EWVHUHG/gNedmrTNKt6m0QZ/fT5kd2XjLKj/0tI1QEBjs0618qypXnd7jBkqUOv3ZoH0GDGMI=";
    static readonly byte[] context=Encoding.ASCII.GetBytes("MewRelay.Device.v1");
    static readonly object gate=new object();
    readonly string directory,device,license;
    internal ActivationStore(string folder)
    {
        directory=folder;
        device=Path.Combine(folder,"device.dpapi");
        license=Path.Combine(folder,"pro.mewlicense");
    }
    static byte[] Read(string file)
    {
        using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
        {
            if(f.Length<=0 || f.Length>4096) throw new InvalidDataException();
            using(var r=new BinaryReader(f))return r.ReadBytes((int)f.Length);
        }
    }
    internal string Code(bool create)
    {
        lock(gate)
        {
            if(create && !File.Exists(device)){
                Directory.CreateDirectory(directory);
                byte[] id=Guid.NewGuid().ToByteArray();
                var data=ProtectedData.Protect(id,context,DataProtectionScope.CurrentUser);
                try {using(var f=new FileStream(device,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    f.Write(data,0,data.Length);}
                catch(IOException){if(!File.Exists(device)) throw;}
            }
            var raw=ProtectedData.Unprotect(Read(device),context,DataProtectionScope.CurrentUser);
            if(raw.Length!=16 || new Guid(raw)==Guid.Empty) throw new InvalidDataException();
            return new Guid(raw).ToString("N").ToUpperInvariant();
        }
    }
    internal static bool Verify(string value,string code,string publicKey)
    {
        try {
            if(value==null || value.Length>4096 || code==null) return false;
            var fields=value.Split('|');
            if(fields.Length!=4 || fields[0]!="MewRelay.Pro.1" || fields[1]!=code ||
                !Regex.IsMatch(fields[1],@"\A[A-F0-9]{32}\z") ||
                !Regex.IsMatch(fields[2],@"\A[a-f0-9]{32}\z")) return false;
            byte[] signature=Convert.FromBase64String(fields[3]);
            if(Convert.ToBase64String(signature)!=fields[3]) return false;
            using(var rsa=new RSACryptoServiceProvider(new CspParameters(24){Flags=CspProviderFlags.CreateEphemeralKey}))
            {
                rsa.PersistKeyInCsp=false;
                rsa.ImportCspBlob(Convert.FromBase64String(publicKey));
                return rsa.PublicOnly && rsa.KeySize>=2048 && signature.Length==rsa.KeySize/8 &&
                    rsa.VerifyData(Encoding.ASCII.GetBytes(String.Join("|",fields,0,3)),"SHA256",signature);
            }
        }catch{return false;}
    }
    internal bool Active()
    {
        lock(gate)try {
            return File.Exists(license) && Verify(Encoding.ASCII.GetString(Read(license)),Code(false),PublicKey);
        }catch{return false;}
    }
    internal bool Import(string path)
    {
        lock(gate)try {
            var data=Read(path);
            if(!Verify(Encoding.ASCII.GetString(data),Code(false),PublicKey)) return false;
            string tmp=Path.Combine(directory,Guid.NewGuid().ToString("N")+".tmp");
            try {
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    f.Write(data,0,data.Length);
                if(File.Exists(license)) File.Replace(tmp,license,null);
                else File.Move(tmp,license);
                return Active();
            }finally {if(File.Exists(tmp)) File.Delete(tmp);}
        }catch{return false;}
    }
}
