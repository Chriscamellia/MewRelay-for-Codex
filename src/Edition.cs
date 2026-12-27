internal static class Edition
{
    internal static bool Background {get{return false;}}
    internal static bool Linked {get{return false;}}
    internal static int Fresh {get{return 0;}}
    internal static void Poll(string owner,bool allow,System.Collections.Generic.IEnumerable<string> ids) {}
    internal static ServerPulse.Snapshot Pulse(string id,string turn) {return ServerPulse.Peek(id);}
    internal static string SendHint {get{return Ux.L("请在原聊天中操作，后台联动需另行安装","Open the original chat. Background integration is a separate download.","元のチャットを開いてください。連携版は別途ダウンロードします。","원래 채팅을 여세요. 연동 버전은 별도로 설치합니다.");}}
}
