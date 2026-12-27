internal static class Edition
{
    internal static bool Background {get{return true;}}
    internal static bool Linked {get{return false;}}
    internal static int Fresh {get{return 0;}}
    internal static void Poll(string owner,bool allow,System.Collections.Generic.IEnumerable<string> ids) {}
    internal static ServerPulse.Snapshot Pulse(string id,string turn) {return ServerPulse.Peek(id);}
    internal static string SendHint {get{return Ux.L("激活 Pro 后从专用入口启动","Activate Pro and use the linked shortcut","Pro 認証後に専用のショートカットで起動","Pro 인증 후 전용 바로 가기로 실행");}}
}
