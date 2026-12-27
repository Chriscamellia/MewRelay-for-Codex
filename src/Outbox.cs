using System;
using System.Collections.Generic;
using System.Linq;

// One editor's unsent text and one dispatch attempt are distinct records.
// Session only. Keep no history of bodies after a confirmed receipt.
internal sealed class Envelope
{
    internal readonly string Id=Guid.NewGuid().ToString("N");
    internal ChatRef Row;
    internal DateTime At;
    internal string Turn,Editor,Body="",Outcome="";
    internal bool Answer;
    internal string[] Values;
    internal ChatQuestion Question;
    internal DispatchReceipt Receipt;
    internal enum Phase { Draft,Checking,Unknown,Queued,Steered,Started,Closed,Recorded,Failed,Paused,Limit,Placed,NotSent }
    internal Phase Step;
    internal bool CanRecover {get{return Body!="" || Values!=null;}}
    internal bool Pending {get{return Step==Phase.Unknown || Step==Phase.Started || Step==Phase.Queued || Step==Phase.Steered || Step==Phase.Checking;}}
    internal bool Fits(PromptTarget target)
    {
        return target!=null && target.Row!=null && Row.Id==target.Row.Id && Row.Owner==target.Row.Owner &&
            Row.Workspace==target.Row.Workspace && Row.Local==target.Row.Local && (!Answer ||
            (Turn==target.Row.Turn && Question!=null && Question.Same(target.Question) && Values!=null && Values.Length==target.Question.Rows.Count));
    }
    internal string Description
    {
        get
        {
            switch(Step)
            {
                case Phase.Draft:return Ux.L("尚未发送","Unsent draft","未送信","보내지 않은 초안");
                case Phase.Checking:return Ux.L("等待回执","Awaiting receipt","応答待ち","확인 대기");
                case Phase.Queued:return Ux.L("排到下轮","Queued for the next turn","次のターンに予約","다음 차례 대기");
                case Phase.Started:return Ux.L("已启动新一轮，待核对","Turn started, verifying","ターン開始、確認中","새 차례 시작, 확인 중");
                case Phase.Steered:return Ux.L("已追加到本轮，待核对","Added to this turn, verifying","今のターンに追加、確認中","이번 차례에 추가, 확인 중");
                case Phase.Closed:return ClosedLabel;
                case Phase.Recorded:return Ui.T("原聊天已收到","Received in chat")+(Outcome==""?"":" · "+Outcome);
                case Phase.Failed:return Ux.L("已送达，本轮失败","Received, turn failed","受信済み、実行失敗","수신 완료, 실행 실패");
                case Phase.Paused:return Ux.L("已送达，本轮暂停","Received, turn paused","受信済み、一時停止","수신 완료, 일시 정지");
                case Phase.Limit:return Ux.L("已送达，额度不足","Received, usage limit","受信済み、利用上限","수신 완료, 사용 한도");
                case Phase.Placed:return Ux.L("已放入草稿，未发送","Placed in draft, not sent","下書きに追加、未送信","초안에 추가, 미전송");
                case Phase.NotSent:return Ux.L("发送未确认，草稿保留","Unconfirmed, draft kept","送信未確認、下書き保存","전송 미확인, 초안 유지");
                default:return Ux.L("待核对，请勿重复发送","Unconfirmed. Avoid resending.","未確認、再送に注意","미확인, 중복 전송 주의");
            }
        }
    }
    internal static string ClosedLabel {get{return Ux.L("问题已结束，采纳情况未知","Request closed, acceptance unknown","質問終了、採用は未確認","질문 종료, 채택 여부 미확인");}}
    internal void Forget()
    {
        Body="";Values=null;Question=null;Receipt=null;
    }
}

internal static class Outbox
{
    static readonly object gate=new object();
    static readonly List<Envelope> log=new List<Envelope>();
    static DateTime checkedAt;
    internal static void Prune(string owner,bool allow)
    {
        lock(gate)
        {
            var before=DateTime.UtcNow.AddMinutes(-60);
            bool disabled=Preferences.Privacy || String.IsNullOrEmpty(owner) || !ProAccess.Active;
            foreach(var r in log.Where(e=>disabled || e.At<before || e.Row.Owner!=owner || e.Row.Local && !allow).ToArray())
                Remove(r);
        }
    }
    static void Remove(Envelope e) {e.Forget();log.Remove(e);}
    internal static bool Live(Envelope e)
    {
        lock(gate) return e!=null && log.Contains(e) && !Preferences.Privacy && ProAccess.Active;
    }
    internal static void Housekeeping(bool allow)
    {
        if(!Preferences.Privacy && DateTime.UtcNow<checkedAt)return;
        checkedAt=DateTime.UtcNow.AddSeconds(2);
        string owner="";
        try {if(!Preferences.Privacy && ProAccess.Active)owner=ChatData.Owner();} catch{}
        Prune(owner,allow);
        QuietRequest.Scope(owner,allow);
    }
    internal static Envelope[] Read(string owner,bool allow)
    {
        if(Preferences.Privacy || !ProAccess.Active || String.IsNullOrEmpty(owner) || owner!=ChatData.Owner())return new Envelope[0];
        lock(gate) return log.Where(e=>e.Row.Owner==owner && (!e.Row.Local || allow) && e.At>DateTime.UtcNow.AddHours(-1)).ToArray();
    }
    static Envelope Put(ChatRef row,Envelope.Phase step)
    {
        if(row==null || Preferences.Privacy || !ProAccess.Active)return null;
        var e=new Envelope{Row=row,Turn=row.Turn,Step=step,At=DateTime.UtcNow};
        log.Insert(0,e);
        while(log.Count>80)Remove(log.Last());
        return e;
    }
    internal static void Placed(ChatRef to)
    {
        if(to!=null && !Preferences.Privacy && to.Owner==ChatData.Owner())lock(gate)Put(to,Envelope.Phase.Placed);
    }
    internal static Envelope Save(string editor,PromptTarget target,bool answer,string message,DispatchReceipt receipt=null)
    {
        lock(gate)
        {
            if(target==null || target.Row==null || String.IsNullOrEmpty(editor))return null;
            foreach(var line in log.Where(x=>x.Editor==editor && x.Step==Envelope.Phase.Draft && x.Answer==answer).ToArray())Remove(line);
            if(Preferences.Privacy || !ProAccess.Active)return null;
            var question=answer?target.Question:null;
            string[] values=question==null?null:question.Rows.Select(r=>r.Value).ToArray();
            if(answer?(values==null || values.All(String.IsNullOrWhiteSpace) || values.Sum(s=>s==null?0:s.Length)>65536):
                (String.IsNullOrWhiteSpace(message) || message.Length>65536))return null;
            var e=Put(target.Row,receipt==null?Envelope.Phase.Draft:Envelope.Phase.Checking);
            if(e==null)return null;
            e.Editor=editor;e.Answer=answer;e.Receipt=receipt;e.Body=answer?"":message;
            e.Question=question==null?null:question.Copy();e.Values=values;
            return e;
        }
    }
    internal static void Result(Envelope e,PromptDispatch.Result? outcome)
    {
        lock(gate)
        {
            if(!Live(e))return;
            switch(outcome)
            {
                case PromptDispatch.Result.Queued:e.Step=Envelope.Phase.Queued;break;
                case PromptDispatch.Result.Started:e.Step=Envelope.Phase.Started;break;
                case PromptDispatch.Result.Steered:e.Step=Envelope.Phase.Steered;break;
                // serverRequest/resolved can also mean cancellation by another client.
                case PromptDispatch.Result.Replied:e.Step=Envelope.Phase.Closed;e.Forget();break;
                case null:e.Step=Envelope.Phase.NotSent;break;
                default:e.Step=Envelope.Phase.Unknown;break;
            }
        }
    }
    internal static void Confirm(Envelope e,DispatchReceipt.State state)
    {
        lock(gate)
        {
            if(!Live(e) || state==DispatchReceipt.State.Waiting || !e.Pending && e.Step!=Envelope.Phase.NotSent)return;
            e.Step=state==DispatchReceipt.State.Paused?Envelope.Phase.Paused:
                state==DispatchReceipt.State.Limit?Envelope.Phase.Limit:
                state==DispatchReceipt.State.Failed?Envelope.Phase.Failed:Envelope.Phase.Recorded;
            if(e.Receipt!=null && !String.IsNullOrEmpty(e.Receipt.Found))e.Turn=e.Receipt.Found;
            e.Forget();
        }
    }
    internal static void Check(Envelope e,bool allow)
    {
        if(!Live(e) || e.Step==Envelope.Phase.Checking || !Catalog.Valid(e.Row,allow))return;
        var receipt=e.Receipt;
        if(receipt!=null)Confirm(e,receipt.Inspect());
        if(e.Step!=Envelope.Phase.Recorded || String.IsNullOrEmpty(e.Turn))return;
        try
        {
            using(var db=new TipStore(ClientFiles.History))
            {
                db.Query("BEGIN");
                var proof=TurnEvidence.Inspect(db,e.Row,e.Turn);
                if(proof==null || !Catalog.Valid(e.Row,allow))return;
                var step=proof.Paused?Envelope.Phase.Paused:proof.Category=="failed"?
                    (TurnEvidence.LimitReached(db,e.Row.Id,e.Turn)?Envelope.Phase.Limit:Envelope.Phase.Failed):Envelope.Phase.Recorded;
                lock(gate)
                {
                    if(!Live(e) || e.Step!=Envelope.Phase.Recorded)return;
                    e.Step=step;e.Outcome=proof.Badge;
                }
            }
        }
        catch { /* Keep the last confirmed receipt. This never resubmits a message. */ }
    }
    internal static void Discard(Envelope e){lock(gate)if(e!=null)Remove(e);}
}
