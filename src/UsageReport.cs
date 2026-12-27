using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

// No quota is inferred from a failed command or from another account.
// Only an explicit refresh can make a read-only app-server request.
internal sealed class UsageWindow
{
    internal int Percent,Minutes;
    internal long Reset;
    internal string Describe()
    {
        var label=Minutes>0?Minutes.ToString(CultureInfo.CurrentCulture)+" min":"Codex";
        return label+"  ·  "+Ux.L("已用","Used","使用済み","사용")+" "+Percent+"%  ·  "+
            (Reset>0?Ux.L("重置","Reset","リセット","초기화")+" "+ReadPosition.When(Reset*1000):
            Ux.L("重置时间未知","Reset time unknown","リセット時刻不明","초기화 시각 미확인"));
    }
}

sealed class UsageReport
{
    internal string Owner;
    internal long Checked;
    internal readonly List<UsageWindow> Windows=new List<UsageWindow>();
    internal static long Seconds {get{return DateTimeOffset.UtcNow.ToUnixTimeSeconds();}}
    static long Number(object o)
    {
        if(o is int)return (int)o;
        if(o is long)return (long)o;
        return -1;
    }
    internal static UsageReport Parse(object data,string owner,long now)
    {
        var list=new UsageReport{Owner=owner,Checked=now};
        var many=Wire.Field(data,"rateLimitsByLimitId");
        var bucket=many!=null?Wire.Field(many,"codex"):Wire.Field(data,"rateLimits");
        var id=Wire.Get(bucket,"limitId");
        if(id!="" && !String.Equals(id,"codex",StringComparison.OrdinalIgnoreCase))return list;
        foreach(var k in new[]{"primary","secondary"})
        {
            var win=Wire.Field(bucket,k);
            long pct=Number(Wire.Field(win,"usedPercent")),mins=Number(Wire.Field(win,"windowDurationMins")),time=Number(Wire.Field(win,"resetsAt"));
            if(pct<0 || pct>100)continue;
            if(time<=now || time>now+366L*86400)time=0;
            list.Windows.Add(new UsageWindow{Percent=(int)pct,Minutes=mins>0 && mins<530000?(int)mins:0,Reset=time});
        }
        return list;
    }
    internal long Due(string owner,long now)
    {
        if(owner!=Owner || String.IsNullOrEmpty(owner) || now<Checked || now-Checked>300)return 0;
        return Windows.Where(w=>w.Percent==100 && w.Reset>now).Select(w=>w.Reset).DefaultIfEmpty(0).Min();
    }
    internal static async Task<UsageReport> Read(string owner)
    {
        if(!ProAccess.Recheck() || Preferences.Privacy || owner==null || owner.Length!=64 || owner!=ChatData.Owner())return null;
        using(var client=new CodexPipe())
        {
            await client.Connect(owner);
            var data=await client.Call("account/rateLimits/read",new{});
            await client.Verify(owner);
            if(!ProAccess.Active || Preferences.Privacy || ChatData.Owner()!=owner)return null;
            return Parse(data,owner,Seconds);
        }
    }
}

partial class Relay
{
    long nextUsage;
    string usageOwner="";
    internal bool HasUsageNotice {get{return nextUsage>0;}}
    internal void CancelUsage(){nextUsage=0;usageOwner="";}
    internal bool Remind(UsageReport report)
    {
        string current=ChatData.Owner();
        if(report==null || !ProAccess.Active || Preferences.Privacy || current!=report.Owner)return false;
        long due=report.Due(current,UsageReport.Seconds);
        if(due==0)return false;
        nextUsage=due;usageOwner=current;return true;
    }
    void UsageTick()
    {
        if(nextUsage==0)return;
        try
        {
            if(!ProAccess.Active || Preferences.Privacy || ChatData.Owner()!=usageOwner || UsageReport.Seconds-nextUsage>3600)
            {CancelUsage();return;}
            if(UsageReport.Seconds<nextUsage || AttentionBook.Muted() || !DeskWindow.AllowDesktop())return;
            CancelUsage();
            tray.ShowBalloonTip(8000,"MewRelay",Ux.L("已到原定的额度重置时间。请先核对当前额度。","Scheduled reset time reached. Check usage before retrying.","予定リセット時刻です。利用状況を確認してください。","예정한 초기화 시각입니다. 사용량을 확인하세요."),ToolTipIcon.Info);
        }
        catch{CancelUsage();}
    }
}
