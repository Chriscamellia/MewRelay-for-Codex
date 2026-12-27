using System;
using System.Text;

static partial class Suite
{
    static void OfflineChecks()
    {
        LicenseCases();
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
