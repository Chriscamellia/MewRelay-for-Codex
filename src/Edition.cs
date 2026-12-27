internal static class Edition
{
    internal static bool Background {get{return true;}}
    internal static bool Linked {get{return DesktopChannel.Ready;}}
    internal static int Fresh {get{return LinkedEvents.Fresh;}}
    internal static void Poll(string owner,bool allow,System.Collections.Generic.IEnumerable<string> ids) {LinkedEvents.Poll(owner,allow,ids);}
    internal static ServerPulse.Snapshot Pulse(string id,string turn) {return LinkedEvents.Peek(id,turn)??ServerPulse.Peek(id);}
    internal static string SendHint {get{return Ux.L("启动后台版以在最小化时回复","Start linked Codex for background replies","連携起動でバックグラウンド返信","연동 실행으로 백그라운드 답장");}}
}
