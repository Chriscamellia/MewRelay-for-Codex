using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

static partial class Suite
{
    // Generate a disposable fixture in the test process. No production license
    // or private material is needed to test the public validation path.
    static void OfflineChecks()
    {
        var id=Guid.NewGuid().ToString("N").ToUpperInvariant();
        using(var rsa=new RSACryptoServiceProvider(2048,new CspParameters(24){Flags=CspProviderFlags.CreateEphemeralKey}))
        {
            rsa.PersistKeyInCsp=false;
            string testKey=Convert.ToBase64String(rsa.ExportCspBlob(false));
            string text="MewRelay.Pro.1|"+id+"|"+Guid.NewGuid().ToString("N");
            var sig=rsa.SignData(Encoding.ASCII.GetBytes(text),"SHA256");
            var grant=text+"|"+Convert.ToBase64String(sig);
            Expect(ActivationStore.Verify(grant,id,testKey),"test public verification key");
            Expect(!ActivationStore.Verify(grant,id,ActivationStore.PublicKey),"a test grant has no value in release builds");
            Expect(!ActivationStore.Verify(grant,Guid.NewGuid().ToString("N").ToUpperInvariant(),testKey),"device mismatch");
            Expect(!ActivationStore.Verify(grant.Replace(".1|",".2|"),id,testKey) && !ActivationStore.Verify(grant+" ",id,testKey),"only canonical grant format");
            sig[8]^=1;
            Expect(!ActivationStore.Verify(text+"|"+Convert.ToBase64String(sig),id,testKey),"modified grant rejected");
            using(var profile=new Profile())
            {
                var folder=Path.Combine(profile.Root,"synthetic-device");
                string bad=Path.Combine(profile.Root,"invalid.mewlicense");
                var store=new ActivationStore(folder);
                try
                {
                    Expect(!store.Active() && !Directory.Exists(folder),"free use doesn't initialize a device");
                    string code=store.Code(true);
                    Expect(code.Length==32 && new ActivationStore(folder).Code(false)==code,"protected device survives restart");
                    File.WriteAllText(bad,grant);
                    Expect(!store.Import(bad) && !store.Active(),"wrong license cannot activate");
                    File.WriteAllText(bad,new string('x',4097));
                    Expect(!store.Import(bad) && !File.Exists(Path.Combine(folder,"pro.mewlicense")),"reject oversized files without persistence");
                }
                finally
                {
                    File.Delete(bad);
                    if(Directory.Exists(folder))
                    {
                        File.Delete(Path.Combine(folder,"device.dpapi"));
                        File.Delete(Path.Combine(folder,"pro.mewlicense"));
                        Directory.Delete(folder);
                    }
                }
            }
        }
        const string start="https://github.com/Chriscamellia/MewRelay-for-Codex/releases/tag/";
        Func<string,string,string> tag=(suffix,flags)=>"{\"html_url\":\""+start+suffix+"\",\"tag_name\":\""+suffix+"\",\"draft\":"+flags+"}";
        var response="["+tag("v1.3.1-background.1","false,\"prerelease\":true")+","+
            tag("v3.2.1","false,\"prerelease\":false")+","+tag("v7.2.3-background.1","true,\"prerelease\":true")+"]";
        Expect(ChannelRelease.ReadBackground(Encoding.UTF8.GetBytes(response),true)==new Version(1,3,1),"optional channel excludes both stable and draft releases");
        var feed="<feed xmlns=\"http://www.w3.org/2005/Atom\"><link rel=\"alternate\" href=\""+start+"v1.3.1-background.1\"/></feed>";
        Expect(ChannelRelease.ReadBackground(Encoding.UTF8.GetBytes(feed),false)==new Version(1,3,1),"public feed fallback");
        Expect(ChannelRelease.ReadBackground(Encoding.UTF8.GetBytes(feed.Replace("github.com","example.org")),false)==null,"unrelated feed URLs ignored");
        Expect(ReleaseCheck.ReleaseTag(start+"v1.3.1-background.1")==null && ChannelRelease.BackgroundTag(start+"v1.3.1")==null,
            "install channels do not promote each other");
    }
}
