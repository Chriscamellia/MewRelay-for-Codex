using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading;

// The task list and the pin use the same typed entries. Older previews
// never choose a delivery target on the basis of a displayed title.
internal sealed class WorkRow
{
    internal ChatRef Chat;
    internal TaskEntry Task;
    internal Envelope Letter;
    internal ReviewEvent Evidence;
    internal ShelfItem Staged;
    internal float Offset;
    internal string Title="",Tag="",Detail="",Key="",Turn="",Group="",Action="",Expansion="";
    internal bool PlainQuestion {get{return Actionable && Task.Pending.Key.StartsWith(Task.Key+"#reply-",StringComparison.Ordinal);}}
    internal bool Actionable {get{return Task!=null && Task.Waiting && Task.Pending.State==Ui.T("等你回复","Your turn");}}
    internal string Name {get{return Title!=""?Title:Chat==null?"":BubbleInfo.Clean(Chat.Title,120);}}
    public override string ToString(){return Tag+"  ·  "+Name;}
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
    internal static WorkRow From(TaskEntry e)
    {
        var r=new WorkRow{Chat=e.Row,Task=e,Tag=e.Badge,Key="t"+e.Key,Turn=e.Row.Turn,Detail=Reason(e)};
        if(e.Waiting)
        {
            r.Key+="/"+e.Pending.Key;
            var later=QuietRequest.Until(e.Row.Owner,e.Pending.Key);
            if(later>DateTime.UtcNow)r.Tag+=" · "+later.ToLocalTime().ToString("HH:mm");
        }
        if(!String.IsNullOrWhiteSpace(e.Activity))r.Detail+="\r\n"+Transcript.Abbreviate(e.Activity,200);
        if(e.Warning!="")r.Detail+="\r\n"+e.Warning+"  "+String.Join(", ",e.Overlap.Take(6));
        return r;
    }
    internal static WorkRow From(Envelope e)
    {
        return new WorkRow{Chat=e.Row,Key="d"+e.Id,Tag=e.At.ToLocalTime().ToString("HH:mm")+" · "+e.Description,
            Detail=e.Description+"\r\n"+(!e.Pending && !e.CanRecover && e.Step!=Envelope.Phase.Placed?"":e.Step==Envelope.Phase.Placed?Ux.L("仅交接到输入框。请在原聊天复核。","Draft only. Verify in the target chat.","下書きのみです。元のチャットで確認してください。","초안뿐입니다. 대상에서 확인하세요."):
            Ux.L("未确认时请先重新核对。不会自动重发。","Check the original first. No automatic retry.","未確認の際は先に確認してください。自動再送なし。","먼저 원본을 확인하세요. 자동 재전송 안 함.")),Letter=e,Turn=e.Turn};
    }
    internal static WorkRow From(ReviewEvent e,string tag)
    {
        return new WorkRow{Chat=e.Chat,Key=e.Chat.Id+"/"+e.Kind+"/"+e.Turn+"/"+e.Item+"/"+e.Id,Tag=tag,Title=e.Title,
            Evidence=e,Turn=e.Turn,Detail=BubbleInfo.Clean(e.Chat.Title,100)+"  ·  "+ReadPosition.When(e.At)+"\r\n"+e.Title};
    }
}

internal static class WorkRows
{
    internal static List<WorkRow> Load(string page,string owner,bool allow,ChatRef focus,int cap,CancellationToken cancel,out bool more,bool includeFinished=false,string relatedFile="")
    {
        var result=new List<WorkRow>(); more=false;
        if(!ProAccess.Active || Preferences.Privacy || String.IsNullOrEmpty(owner) || ChatData.Owner()!=owner)return result;
        if(page=="outbox" || page=="handoff")
        {
            var allowed=new HashSet<string>(Catalog.List(allow,owner).Select(r=>Library.Source(r)));
            foreach(var letter in Outbox.Read(owner,allow))
            {
                cancel.ThrowIfCancellationRequested();
                if(!allowed.Contains(Library.Source(letter.Row)))continue;
                if(page=="outbox" && (letter.Pending || letter.Receipt!=null || letter.Step==Envelope.Phase.Recorded))Outbox.Check(letter,allow);
                if(page=="outbox" || letter.CanRecover)result.Add(WorkRow.From(letter));
            }
            if(page=="outbox")return result;
        }
        var tasks=TaskIndex.Read(owner,allow,false,false,false);
        if(focus!=null && page=="files" && relatedFile!="")tasks=tasks.OrderByDescending(e=>Library.Source(e.Row)==Library.Source(focus)).ToList();
        else if(focus!=null && page!="handoff")tasks=tasks.Where(e=>Library.Source(e.Row)==Library.Source(focus)).ToList();
        cancel.ThrowIfCancellationRequested();
        if(page=="focus" || page=="handoff")
        {
            var selected=tasks.Where(x=>page=="handoff" && includeFinished && !String.IsNullOrEmpty(x.Row.Turn) || x.Waiting || x.Running || x.Unconfirmed || page=="focus" && (x.Paused || x.Category=="failed"));
            if(page=="handoff" && focus!=null) selected=tasks.Where(e=>Library.Source(e.Row)==Library.Source(focus)).Concat(selected).Distinct();
            result.InsertRange(0,selected.OrderBy(e=>e.Waiting && QuietRequest.Muted(owner,e.Pending.Key)?1:0)
                .ThenBy(e=>e.Rank).Select(WorkRow.From));
            return result;
        }
        if(page!="changes" && page!="files")return result;
        using(var db=new TipStore(ClientFiles.History))
        {
            var list=new List<ReviewEvent>();
            int perThread=Math.Max(200,cap/75*200);
            foreach(var t in tasks)
            {
                cancel.ThrowIfCancellationRequested();
                if(Preferences.Privacy || !ProAccess.Active)return new List<WorkRow>();
                var chat=t.Row;
                if(page=="changes")
                {
                    var past=SinceView.Read(db,chat,Library.Position(chat),t,cancel);
                    if(past==null)continue;
                    if(past.Resume!="")result.Add(new WorkRow{Key="b"+chat.Id,Chat=chat,Turn=past.Resume,Offset=past.Last.Offset,
                        Detail=ReadPosition.When(past.Last.Through)+"  ·  "+past.Caption,Tag=Ux.L("上次读到","Resume","続き","이어서 보기")+" · "+past.Caption});
                    foreach(var v in past.Rows)result.Add(WorkRow.From(v,BubbleInfo.Clean(chat.Title,36)+" · "+ReadPosition.When(v.At)));
                    more|=past.Partial;
                }
                else
                {
                    if(cap--<=0){more=true;break;}
                    var changes=ReviewIndex.Files(db,chat,"","",perThread+1).ToList();
                    if(changes.Count>perThread)more=true;
                    list.AddRange(changes.Take(perThread).Where(c=>relatedFile=="" || relatedFile==c.Key || relatedFile==c.MovedTo));
                    if(relatedFile!="")continue;
                    var kids=ReviewIndex.Children(db,chat);
                    if(kids.Count>0)
                    {
                        int n=kids.Count(k=>k.Running);
                        result.Add(new WorkRow{Key="children"+chat.Id,Chat=chat,Group="children"+chat.Id,Turn=kids[0].Turn,
                            Tag=String.Format(Ux.L("子任务 {0} · 运行 {1}","Subtasks {0} · Active {1}","子タスク {0} · 実行 {1}","하위 작업 {0} · 실행 {1}"),kids.Count,n),
                            Detail=Ux.L("只显示有明确来源的子任务。状态过旧时标为待核实。","Only explicit parent links are shown. Old signals are unconfirmed.","関連を確認したタスクのみ表示。古い状態は未確認。","출처가 확인된 작업만 표시합니다. 오래된 신호는 미확인입니다."),
                            Expansion=String.Join("\r\n",kids.Select(x=>x.Title+" · "+ReadPosition.When(x.At)))});
                    }
                }
            }
            // Group by full normalized identity, never just by the visible leaf name.
            foreach(var g in list.OrderByDescending(v=>v.At).GroupBy(v=>relatedFile==""?v.Key:relatedFile))
            {
                var distinct=g.GroupBy(c=>c.Chat.Id).Select(c=>c.First()).ToArray();
                var readers=distinct.Where(v=>tasks.Any(t=>t.Running && t.Row.Id==v.Chat.Id && t.Row.Turn==v.Turn)).ToArray();
                foreach(var f in distinct)
                {
                    var r=WorkRow.From(f,BubbleInfo.Clean(f.Chat.Title,38)+" · "+ReadPosition.When(f.At));
                    r.Group=g.Key;
                    if(distinct.Length>1)r.Tag=distinct.Length+" × "+r.Tag;
                    if(readers.Length>1 && readers.Contains(f))r.Detail=Ui.T("同文件操作","Shared file")+"\r\n"+r.Detail;
                    if(distinct.Length>1)r.Detail+="\r\n"+String.Join("\r\n",distinct.Select(x=>"· "+BubbleInfo.Clean(x.Chat.Title,70)+"  "+ReadPosition.When(x.At)));
                    result.Add(r);
                }
            }
        }
        return result;
    }
}
