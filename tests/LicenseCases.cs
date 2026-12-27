using System;
using System.IO;
using System.Linq;

static partial class Suite
{
    static void LicenseCases()
    {
        Expect(LicenseWire.Host=="license.chriscamellia.us.ci" && LicenseWire.Origin=="https://"+LicenseWire.Host,"single licensed origin");
        Expect(LicenseWire.Input("renew","{}")!=LicenseWire.Input("activate","{}"),"signed messages are route specific");
        Expect(LicenseWire.Nonce().Length==32 && LicenseWire.Nonce()!=LicenseWire.Nonce(),"nonce");
        Expect(LicenseClient.Normal(" mr2-1234-5678-9012-3456-7890-1234-5678-9012 ")=="MR212345678901234567890123456789012","formatted code");
        foreach(var invalid in new[]{"","MR1","MR2-"+new string('O',32),"MR2-"+new string('0',31),"MR2-"+new string('0',33)})
        {
            bool rejected=false;
            try{LicenseClient.Normal(invalid);}catch(LicenseError){rejected=true;}
            Expect(rejected,"invalid activation format");
        }
        var binding=new string('7',64);var owner="MRO2|"+binding+"|lifetime";
        Expect(!LicenseWire.PublisherProof(owner,new string('A',512))&&!LicenseWire.ServerProof(owner,new string('A',88)),"unsigned tickets rejected");
        foreach(var ticket in new[]{owner,"MRL2|"+new string('a',32)+"|"+binding+"|trial|11|15|23|51|"+new string('b',32)})
        {
            bool invalid=false;
            try{LicenseClient.Validate(ticket,"",binding,null,null,12);}catch(InvalidDataException){invalid=true;}
            Expect(invalid,"valid structure cannot replace a signature");
        }
        var grant=new Grant{Id="test",Start=200,Refresh=300,Until=360,End=400};
        Expect(!grant.ValidAt(1)&&grant.ValidAt(250)&&!grant.ValidAt(360),"clock and expiry");
        grant.Denied="frozen";Expect(!grant.ValidAt(250),"freeze wins");
        Expect(!ComponentStore.Check("2.0.0","linked",new byte[2100],"",""),"no unchecked component");
        Expect(!ComponentStore.Available("../","linked")&&!ComponentStore.Available("2.0.0","x"),"channel and version path restriction");
#if !MEW_PRO
        foreach(string type in new[]{"Outbox","WorkPanel","WorkActions","ReadingCard","UsageReport","LinkedCodex","DesktopSession","PublisherKeys","ActivationStore"})
            Expect(typeof(Relay).Assembly.GetType(type)==null,"no private types in Free: "+type);
        Expect(!ProAccess.Active&&!ProAccess.Recheck(),"no Pro switch in Free");
#endif
    }
}
