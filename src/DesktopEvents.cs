using System;
using System.Collections.Generic;
using System.Linq;

// Passive metadata only. Do not subscribe to other chats, resume turns,
// record event JSON, publish paths, or transfer status across logins.
sealed class DesktopEvents
{
    sealed class Signal
    {
        internal string Turn,Flag="",Op="",Item="";
        internal DateTime At;
    }
    readonly object gate=new object();
    readonly Dictionary<string,Signal> map=new Dictionary<string,Signal>();
    HashSet<string> requested=new HashSet<string>();
    string owner="";
    DateTime until;
    internal bool Watching
    {
        get {lock(gate)return requested.Count>0 && until>DateTime.UtcNow;}
    }
    internal void Clear() {lock(gate){map.Clear();requested.Clear();owner="";until=DateTime.MinValue;}}
    internal DesktopReply Poll(DesktopMessage msg)
    {
        if(!ProAccess.Active || msg==null || msg.Action!="pulse" || msg.Answers==null || msg.Answers.Length>160 ||
           msg.Owner==null || msg.Owner.Length!=64 || Preferences.Flag("Privacy") || msg.Local && !Preferences.Flag("LocalPreview") ||
           msg.Owner!=ChatData.Owner()) {Clear();return DesktopReply.Result("changed");}
        var visible=new HashSet<string>(Catalog.List(msg.Local,msg.Owner).Select(c=>c.Id));
        visible.IntersectWith(msg.Answers);
        if(msg.Owner!=ChatData.Owner() || Preferences.Flag("Privacy") || msg.Local && !Preferences.Flag("LocalPreview"))
        {Clear();return DesktopReply.Result("changed");}
        lock(gate)
        {
            var now=DateTime.UtcNow;
            if(msg.Owner!=owner || until<=now)map.Clear();
            owner=msg.Owner;requested=visible;
            until=now.AddSeconds(10);
            foreach(var p in map.Where(x=>!visible.Contains(x.Key) || (now-x.Value.At).TotalSeconds>12 || now<x.Value.At).ToArray())map.Remove(p.Key);
            var entries=map.Select(p=>new[]{p.Key,p.Value.Turn,p.Value.Flag,p.Value.Op,
                p.Value.At.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)}).ToArray();
            return new DesktopReply{Code="pulse",Options=entries};
        }
    }
    internal void Observe(string method,object data)
    {
        if(method=="account/updated") {Clear();return;}
        if(!Watching)return;
        string chat=Wire.Get(data,"threadId");
        lock(gate)
        {
            if(!requested.Contains(chat))return;
            string turn=Wire.Get(data,"turnId");
            if(turn=="")turn=Wire.Get(data,"turn","id");
            if(turn.Length>160)return;
            Signal s;
            bool has=map.TryGetValue(chat,out s);
            if(method=="thread/closed" || method=="turn/completed" && has && s.Turn==turn)
            {map.Remove(chat);return;}
            if(method=="thread/status/changed")
            {
                // A thread-level event alone does not identify a turn.
                if(!has || turn!="" && turn!=s.Turn || (DateTime.UtcNow-s.At).TotalSeconds>12)return;
                if(Wire.Get(data,"status","type")!="active"){map.Remove(chat);return;}
                var flags=Wire.List(data,"status","activeFlags");
                s.Flag=flags.Contains("waitingOnApproval")?"approval":flags.Contains("waitingOnUserInput")?"input":"";
                s.At=DateTime.UtcNow;
                return;
            }
            if(turn=="" || method!="turn/started" && method!="item/started" && method!="item/completed")return;
            if(method=="turn/started" || !has && method=="item/started")map[chat]=s=new Signal{Turn=turn};
            if(s==null || s.Turn!=turn)return;
            s.At=DateTime.UtcNow;
            if(method=="item/started")
            {
                s.Flag="";
                string name=Wire.Get(data,"item","type");
                s.Op=name=="commandExecution" || name=="fileChange" || name=="mcpToolCall" || name=="webSearch"?name:"";
                string id=Wire.Get(data,"item","id");
                s.Item=id.Length>160?"":id;
            }
            if(method=="item/completed" && s.Item==Wire.Get(data,"item","id"))s.Op="";
        }
    }
}

static class LinkedEvents
{
    static readonly object gate=new object();
    static readonly Dictionary<string,string[]> values=new Dictionary<string,string[]>();
    static string scope="";
    static DateTime next;
    static bool busy;
    internal static int Fresh
    {
        get {lock(gate)return values.Values.Count(x=>Recent(x));}
    }
    static bool Recent(string[] data)
    {
        long ticks;
        if(data==null || data.Length!=5 || !long.TryParse(data[4],out ticks) || ticks<=0)return false;
        long age=DateTime.UtcNow.Ticks-ticks;
        return age>=0 && age<=12*TimeSpan.TicksPerSecond;
    }
    internal static void Poll(string owner,bool permit,IEnumerable<string> threads)
    {
        lock(gate)
        {
            if(scope!=owner || !DesktopChannel.Ready || Preferences.Privacy)
            {scope=owner;values.Clear();next=DateTime.MinValue;}
            if(busy || owner==null || owner.Length!=64 || Preferences.Privacy || !DesktopChannel.Ready || DateTime.UtcNow<next)return;
            busy=true;next=DateTime.UtcNow.AddMilliseconds(900);
        }
        try
        {
            var allowed=new HashSet<string>(threads.Take(160));
            var reply=DesktopChannel.Exchange(new DesktopMessage{Action="pulse",Owner=owner,Local=permit,Answers=allowed.ToArray()});
            lock(gate)
            {
                values.Clear();
                if(reply.Code!="pulse" || reply.Options==null || scope!=owner || Preferences.Privacy ||
                    permit && !Preferences.Flag("LocalPreview") || owner!=ChatData.Owner())return;
                foreach(var v in reply.Options)if(Recent(v) && allowed.Contains(v[0]))values[v[0]]=v;
            }
        }
        catch {lock(gate)values.Clear();}
        finally {lock(gate)busy=false;}
    }
    internal static ServerPulse.Snapshot Peek(string id,string turn)
    {
        lock(gate)
        {
            string[] v;
            if(Preferences.Privacy || !ProAccess.Active || scope=="" || String.IsNullOrEmpty(id) || String.IsNullOrEmpty(turn) ||
                !values.TryGetValue(id,out v) || v[1]!=turn || !Recent(v) || !DesktopChannel.Ready || scope!=ChatData.Owner())return null;
            string label=v[3]=="fileChange"?Ux.L("编辑文件","Edit file","ファイル編集","파일 편집"):
                v[3]=="commandExecution"?Ux.L("执行命令","Run command","コマンド実行","명령 실행"):
                v[3]=="webSearch"?Ui.T("搜索网页","Search the web"):v[3]=="mcpToolCall"?Ui.T("调用工具","Use tool"):"";
            return new ServerPulse.Snapshot{State="active",Operations=label==""?new string[0]:new[]{label},
                Waiting=v[2]=="approval"?Ui.T("权限确认","Permission"):v[2]=="input"?Ui.T("等你回复","Your turn"):""};
        }
    }
}
