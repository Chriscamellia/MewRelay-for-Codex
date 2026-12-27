using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed partial class WorkPanel
{
    List<WorkRow> ConnectionRows()
    {
        string installed=Edition.Background?Ux.L("选装后台版","Background edition","連携版","백그라운드판"):
            Ux.L("普通版","Standard","通常版","일반판");
        string stamp=Diagnostics.Version.ToString(3);
        var state=Edition.Linked?Ux.L("已连接","Connected","接続済み","연결됨"):Edition.SendHint;
        return new List<WorkRow>{
            new WorkRow{Title=Ui.T("悬停预览","Hover previews"),Tag=app.Features["hover"].Value==1 && owner!=""?
                Ux.L("已开启 · 已识别登录","On · Login detected","有効 · ログイン確認","사용 · 로그인 확인"):Ux.L("请检查登录与开关","Check login and setting","ログインと設定を確認","로그인과 설정 확인"),
                Detail=Diagnostics.Report(),Action=Ui.T("兼容性检查","Compatibility check"),Key="diagnose"},
            new WorkRow{Title=Ux.L("后台回复","Background replies","バックグラウンド返信","백그라운드 답장"),Tag=state,
                Detail=installed+" v"+stamp+"\r\n"+(ProAccess.Active?state:ProAccess.Locked)+"\r\n"+
                    Ux.L("已连接的聊天才有实时事件。不会自动重开 Codex。","Only connected threads have live events. Codex never restarts automatically.","接続中の会話のみ通知を取得。自動再起動しません。","연결된 채팅에서만 이벤트를 받습니다. 자동 재시작 안 함."),
                Action=ProAccess.Caption,Key="activate"},
            new WorkRow{Title=Ux.L("任务信号","Task signals","実行状態","작업 신호"),Tag=TaskIndex.SignalLabel,Key="tasks",Action=Ui.T("任务中心","Activity"),
                Detail=Ux.L("后台已核对轮次的实时信号","Linked events with verified turns","ターン検証済み通知","차례가 확인된 연동 이벤트")+" · "+Edition.Fresh+
                    "\r\nApp Server  ·  "+(ServerPulse.Online?Ui.T("已连接","Connected"):Ui.T("未开启","Off"))+"\r\n"+TaskIndex.SignalLabel},
            new WorkRow{Title=installed+"  v"+stamp,Tag=DeferredMark.Pending?DeferredMark.Label:Ui.T("检查更新","Check for updates"),
                Key="update",Action=Ui.T("检查更新","Check for updates"),Detail=DeferredMark.Pending?DeferredMark.Label:
                Ux.L("仅检查当前安装渠道。不会关闭正在运行的任务。","Check this edition only. Running tasks stay open.","この版のみ確認。実行中のタスクは終了しません。","현재 버전만 확인합니다. 실행 중인 작업은 닫지 않습니다.")}};
    }
    List<WorkRow> QuotaRows()
    {
        var q=new List<WorkRow>();
        if(report!=null && report.Owner==owner && report.Checked<=UsageReport.Seconds)
        foreach(var w in report.Windows)
        {
            string detailLine=w.Describe();
            q.Add(new WorkRow{Title=detailLine.Split('·')[0],Tag=detailLine.Substring(detailLine.IndexOf('·')+1).Trim(),Key="window"+q.Count,
                Detail=detailLine+"\r\n\r\nCodex  ·  account/rateLimits/read\r\n"+ReadPosition.When(report.Checked*1000)+"  ·  "+
                Ux.L("本地时间。额度以 Codex 最新回复为准。","Local time. Check Codex for current availability.","現地時刻です。最新の情報は Codex で確認。","현지 시각입니다. 최신 정보는 Codex에서 확인하세요.")});
        }
        if(q.Count==0)q.Add(new WorkRow{Title=Ux.L("额度未知","Usage unknown","上限は不明","사용량 미확인"),Tag=Ux.L("点刷新读取当前登录的额度","Refresh for this login","更新で現在の利用状況を取得","새로 고침으로 사용량 확인"),
            Detail=Ux.L("仅在你刷新时向本机 Codex 查询。没有可靠时间时不设提醒。","Queries local Codex when refreshed. Reminders require a confirmed reset time.","更新時のみ Codex に問い合わせます。時刻不明の場合は通知しません。","새로 고칠 때만 조회합니다. 초기화 시각이 없으면 알리지 않습니다."),Key="usage"});
        return q;
    }
    void SetAction(Button b,string caption,bool enabled=true)
    {
        b.Text=b.AccessibleName=caption??"";
        b.Visible=b.Text!="";
        b.Enabled=enabled && !working && b.Text!="";
        Explain(b,b.Text);
    }
    void Describe()
    {
        var item=Selected;
        string pin=Ui.T("固定预览","Pin preview");
        string first=item==null?"":pin,second="",last="";
        string text=item==null?WorkMenu.Hint(page):item.Detail;
        if(item!=null && item.Chat!=null)
            text=Destination.Label(item.Chat)+"\r\n\r\n"+text;
        bool enabled=true;
        if(page=="focus" && item!=null)
        {
            if(item.Task.Waiting)
            {
                first=item.Actionable?Ux.L("回答这个问题","Answer question","この質問に回答","질문에 답하기"):Ux.L("去原聊天核对","Review in Codex","元の会話で確認","원래 채팅에서 확인");
                second=Ux.L("10 分钟后提醒","Snooze 10 min","10分後に再通知","10분 후 알림");
                last=pin;
            }
            else {second=WorkMenu.Name("files");last=WorkMenu.Name("handoff");}
        }
        if(page=="outbox" && item!=null)
        {
            if(item.Letter.CanRecover)second=Ux.L("找回草稿","Recover draft","下書きを復元","초안 복구");
            if(item.Letter.Receipt!=null || item.Letter.Step==Envelope.Phase.Recorded)last=Ux.L("重新核对","Verify receipt","受信を確認","다시 확인");
        }
        if(page=="changes" && item!=null)
        {
            first=Ux.L("查看这一轮","View turn","この回を表示","해당 차례 보기");
            if(item.Evidence!=null && item.Evidence.Kind=="fileChange")second=Ux.L("路径与差异","Path and diff","パスと差分","경로 및 변경");
        }
        if(page=="files" && item!=null && item.Expansion!="")second=Ux.L("展开子任务","Show subtasks","子タスクを表示","하위 작업 펼치기");
        if(page=="files" && item!=null && item.Evidence!=null)
        {
            second=Ux.L("路径与差异","Path and diff","パスと差分","경로 및 변경");
            last=group==""?Ux.L("只看此文件","Only this file","このファイルのみ","이 파일만"):Ux.L("全部文件","All files","全ファイル","모든 파일");
        }
        if(page=="handoff")
        {
            if(item!=null && item.Staged!=null){first=Ui.T("暂存架","Shelf");}
            else if(item!=null && item.Letter!=null){first=WorkMenu.Name("outbox");}
            else
            {
                first=Ux.L("让 AI 接着做","Continue with AI","続きを依頼","AI로 이어가기");
                second=Ux.L("补上次之后","Add changes","前回以降のみ","이후 변경만");
                last=Ux.L("只打开原聊","Link only","リンクのみ","링크만");
                enabled=chosen.Count>0;
                text+="\r\n\r\n"+Ux.L("先勾选来源。增量和链接每次选一个。链接不授予访问权限。","Check sources first. For changes or a link, select one chat. Links do not grant access.","転送元を選択。差分とリンクは1件ずつ。リンクだけではアクセスできません。","출처를 선택하세요. 변경 및 링크는 하나씩. 링크는 권한을 제공하지 않습니다.");
            }
        }
        if(page=="quota")
        {
            first=app.HasUsageNotice?Ux.L("取消提醒","Cancel reminder","通知を解除","알림 취소"):Ux.L("重置时提醒","Remind at reset","リセット時に通知","초기화 알림");
            enabled=app.HasUsageNotice || report!=null && report.Due(owner,UsageReport.Seconds)>0;
            second=WorkMenu.Name("handoff");
            if(app.HasUsageNotice)text+="\r\n"+Ux.L("提醒只在本次运行和本次登录有效。","Reminder is for this session and login.","通知は現在の起動とログインのみ有効。","현재 실행 및 로그인에만 알림이 적용됩니다.");
        }
        if(page=="connection" && item!=null)
        {
            first=item.Action;
            if(DeferredMark.Pending && item.Key=="update")second=Ux.L("取消待更新","Cancel staged update","更新予約を解除","예정 업데이트 취소");
        }
        if(detail.Text!=text)detail.Text=text;
        SetAction(primary,first,enabled);
        SetAction(other,second,page!="handoff" || chosen.Count==1);
        SetAction(third,last,page!="handoff" || chosen.Count==1);
    }
    async void Act(int action)
    {
        var item=Selected;
        if(working || !Authorized() || item==null || !app.Ready)return;
        if(page=="connection")
        {
            if(action==2 && item.Key=="update" && DeferredMark.Pending){DeferredMark.Cancel();Fetch();return;}
            if(item.Key=="tasks")app.Features["tasks"].Run();
            if(item.Key=="activate")ProAccess.Show(night);
            if(item.Key=="diagnose")Diagnostics.Show();
            if(item.Key=="update")Diagnostics.CheckUpdate(app);
            return;
        }
        if(!ProAccess.Recheck())return;
        if(page=="quota")
        {
            if(action==2){SelectPage("handoff");return;}
            if(app.HasUsageNotice)app.CancelUsage();else app.Remind(report);
            Describe();return;
        }
        if(page=="focus" && item.Task.Waiting && action==2){QuietRequest.Later(item.Task,DateTime.UtcNow);Fetch();return;}
        if(page=="focus" && !item.Task.Waiting && action>1){SelectPage(action==2?"files":"handoff",item.Chat);return;}
        if(page=="files" && action==2 && item.Expansion!="")
        {
            if(detail.Text.EndsWith(item.Expansion,StringComparison.Ordinal))Describe();
            else
            {
                detail.Text=Destination.Label(item.Chat)+"\r\n\r\n"+item.Tag+"\r\n"+item.Expansion;
                other.Text=other.AccessibleName=Ux.L("收起子任务","Hide subtasks","閉じる","하위 작업 접기");
            }
            return;
        }
        if(page=="files" && action==3)
        {
            if(related!="" || filter!=null)SelectPage("files",group==""?item.Chat:null,group==""?item.Group:"");
            else {group=group==""?item.Group:"";Bind();}
            return;
        }
        if(page=="handoff" && item.Staged!=null){if(app.shelf.Has(item.Staged))app.ShowShelf(item.Staged);return;}
        if(page=="handoff" && item.Letter!=null){SelectPage("outbox");return;}
        CancelRead();working=true;Describe();
        bool refreshAfter=false,viewing=false;
        try
        {
            if(page=="handoff")
            {
                var picked=rows.Items.OfType<WorkRow>().Where(x=>chosen.Contains(x.Key) && Selectable(x)).ToList();
                if(picked.Count==0 || action>1 && picked.Count!=1)return;
                if(action>1)
                {
                    var source=picked[0].Chat;
                    if(!Catalog.Valid(source,allow))throw new InvalidOperationException();
                    app.StageRow(source,action==2?ShareKind.Delta:ShareKind.Link);
                    return;
                }
                var draft=await Task.Run(()=>BuildHandoff(picked,allow));
                if(!Authorized() || !app.Ready || !ProAccess.Recheck() || picked.Any(x=>!Catalog.Valid(x.Chat,allow)))return;
                var added=app.StageDraft(draft,null);
                app.ShowShelf(added);chosen.Clear();refreshAfter=true;
                return;
            }
            if(item.Chat==null || !Catalog.Valid(item.Chat,allow))throw new InvalidOperationException();
            if((page=="files" || page=="changes") && action==2 && item.Evidence!=null)
            {
                var extra=await Task.Run(()=>ReviewIndex.Details(item.Evidence,allow));
                if(Authorized() && Selected==item && extra!=""){detail.Text=extra;viewing=true;}
                return;
            }
            if(page=="outbox" && action==3)
            {
                await Task.Run(()=>Outbox.Check(item.Letter,allow));
                refreshAfter=true;return;
            }
            if(page=="focus" && action==1 && item.Task.Waiting && !item.Actionable)
            {
                // Approval is deliberately only possible in the source client.
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(item.Chat.Link){UseShellExecute=true});
                return;
            }
            bool recover=page=="outbox" && action==2;
            if(recover)
            {
                await Task.Run(()=>Outbox.Check(item.Letter,allow));
                if(!Authorized() || !Outbox.Live(item.Letter) || !item.Letter.CanRecover){refreshAfter=true;return;}
                if(item.Letter.Step!=Envelope.Phase.Draft && MessageBox.Show(this,
                    Ux.L("这条可能仍在处理。确认已经核对原聊天，只找回草稿？","This may still arrive. Have you checked the original and want just the draft?","受信する可能性があります。元の履歴を確認して下書きのみ復元しますか？","수신될 수 있습니다. 원래 채팅 확인 후 초안만 복원할까요?"),
                    Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            }
            bool answer=page=="focus" && action==1 && item.Actionable;
            var message=await Task.Run(()=>ReviewNavigation.Load(item.Chat,recover || answer?"":item.Turn,allow));
            if(!Authorized() || item!=Selected || !app.Ready)return;
            if(message==null)throw new InvalidOperationException();
            message.JumpOffset=item.Offset;
            if(answer)
            {
                var current=await Task.Run(()=>PromptTarget.Resolve(owner,item.Chat.Id,allow));
                if(!Authorized() || current==null || current.Row.Turn!=item.Turn) {refreshAfter=true;return;}
                if(item.PlainQuestion)
                {
                    if(current.Question!=null || !RecheckTextQuestion(item)){refreshAfter=true;return;}
                }
                else if(current.Question==null ||
                    (item.Task.Pending.Key!=item.Chat.Id+"#"+current.Question.Item && !item.Task.Pending.Key.StartsWith(item.Chat.Id+"#server-",StringComparison.Ordinal)))
                {refreshAfter=true;return;}
            }
            app.PinWork(message,recover || answer,recover?item.Letter:null);
        }
        catch(Exception)
        {
            if(!IsDisposed)note.Text=Ux.L("来源或状态已变。请刷新，原草稿保留。","Source or status changed. Refresh. Drafts stay intact.","状態が変わりました。下書きを保持して更新してください。","출처 또는 상태 변경. 새로 고치세요. 초안은 유지됩니다.");
        }
        finally
        {
            working=false;
            if(!IsDisposed){if(refreshAfter)Fetch();else{string value=detail.Text;Describe();if(viewing)detail.Text=value;}}
        }
    }
    internal static bool RecheckTextQuestion(WorkRow item)
    {
        if(item==null || !item.PlainQuestion || Preferences.Privacy || !ProAccess.Active)return false;
        using(var db=new TipStore(ClientFiles.History))
        {
            var proof=TurnEvidence.Inspect(db,item.Chat,item.Turn);
            return proof!=null && proof.Waiting && proof.Pending.Key==item.Task.Pending.Key;
        }
    }
    internal static RelayDraft BuildHandoff(IList<WorkRow> selected,bool allow)
    {
        if(!ProAccess.Active || Preferences.Privacy || selected.Count<1 || selected.Count>40 || selected.Any(x=>x.Task==null || x.Chat==null ||
            x.Chat!=x.Task.Row || x.Turn!=x.Chat.Turn || !Catalog.Valid(x.Chat,allow)))throw new InvalidOperationException();
        var parts=new List<RelayDraft>();
        foreach(var line in selected)
        {
            if(!ProAccess.Active || Preferences.Privacy || !Catalog.Valid(line.Chat,allow))throw new InvalidOperationException();
            var draft=RelayDraft.Read(line.Chat,ShareKind.Handoff,allow);
            parts.Add(draft);
            if(parts.Sum(p=>(long)p.Text.Length+12)>RelayDraft.Max)throw new InvalidOperationException();
        }
        if(parts.Count==1)return parts[0];
        return new RelayDraft{Kind=ShareKind.Handoff,Title=WorkMenu.Name("handoff")+" · "+parts.Count,
            Text=String.Join("\r\n\r\n---\r\n\r\n",parts.Select(p=>p.Text)),Context=parts.Select(p=>p.Source).FirstOrDefault(c=>c.Local)};
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){guard.Dispose();CancelRead();items.Clear();report=null;}
        base.Dispose(disposing);
    }
}
