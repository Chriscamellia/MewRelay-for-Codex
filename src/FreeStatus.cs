// Detail for a single free task. No workspace or message store.
using System;

internal static class WorkRow
{
    internal static string Reason(TaskEntry e)
    {
        if(e==null)return "";
        if(e.Paused || e.Category=="failed" || e.Category=="done")return Ux.L("本轮记录","Turn record","ターン記録","차례 기록")+" · "+e.Badge;
        if(e.Waiting)return e.Pending.State+" · "+Transcript.Abbreviate(Transcript.Redact(e.Pending.Text),1400);
        if(e.Spinner==true)return Ux.L("侧栏刚刚仍在转圈","Spinner visible in sidebar","サイドバーで実行中","사이드바 실행 표시 확인");
        if(e.ServerActive)return Ux.L("刚收到活动信号","Recent live event","新しい実行通知","최근 실행 이벤트");
        if(e.SecondsQuiet<0)return Ux.L("缺少最新操作时间，待核对","No recent timestamp. Check the chat.","操作時刻不明。元の履歴を確認","최근 시간 없음. 원래 채팅 확인");
        return String.Format(Ux.L("{0} 秒前有本轮记录","Last event {0} seconds ago","{0} 秒前に記録","{0}초 전 기록"),e.SecondsQuiet)+
            (e.Unconfirmed?" · "+e.Badge:"");
    }
}
