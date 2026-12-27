using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

// A single on-demand view, with no timers after close.
internal sealed partial class WorkPanel:Surface
{
    readonly Relay app;
    readonly Label title,note,status,empty;
    readonly ListBox rows;
    readonly TextBox detail,query;
    readonly Button[] tabs=new Button[WorkMenu.Ids.Length];
    readonly Button primary,other,third,reload,scope,clear;
    readonly Timer guard=new Timer{Interval=700};
    readonly HashSet<string> chosen=new HashSet<string>();
    readonly List<WorkRow> items=new List<WorkRow>();
    string owner="",page="",group="",related="";
    bool allow,working,loading,rebinding,more,waitingOnly,includeFinished,pickFocus;
    ChatRef filter;
    int version,cap;
    long next;
    CancellationTokenSource cancel;
    UsageReport report;
    WorkRow Selected {get{return rows.SelectedItem as WorkRow;}}
    internal WorkPanel(Relay relay):base(relay.Dark,"MewRelay",920,590,690,460)
    {
        app=relay;
        title=LabelFor("");title.Font=heading;title.BackColor=BackColor;
        note=LabelFor("");note.BackColor=BackColor;note.ForeColor=muted;
        status=LabelFor("");status.BackColor=BackColor;status.ForeColor=muted;status.Font=small;
        empty=LabelFor("");empty.ForeColor=muted;empty.TextAlign=ContentAlignment.MiddleCenter;
        for(int i=0;i<tabs.Length;i++)
        {
            var id=WorkMenu.Ids[i];
            tabs[i]=ButtonFor(WorkMenu.Name(id),()=>SelectPage(id));
            Explain(tabs[i],WorkMenu.Hint(id));
        }
        query=Attach(new TextBox{AccessibleName=Ui.T("快速搜索","Quick search"),MaxLength=150});
        query.TextChanged+=(s,e)=>{if(!rebinding)Bind();};
        clear=ButtonFor("×",()=>{query.Clear();group=related="";if(filter!=null) {filter=null;Fetch();}else Bind();});
        Explain(clear,Ux.L("清除筛选","Clear filters","絞り込み解除","필터 해제"));
        scope=ButtonFor("",ScopeClick);
        reload=ButtonFor(Ux.L("刷新","Refresh","更新","새로 고침"),()=>{if(!loading)Fetch(true);else CancelRead();});
        rows=Attach(new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,
            ItemHeight=D(61),AccessibleName=Ui.T("聊天列表","Chats")});
        rows.DrawItem+=DrawRow;
        rows.SelectedIndexChanged+=(s,e)=>{if(!rebinding)Describe();};
        rows.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left && e.X<D(38) && page=="handoff")Toggle(rows.IndexFromPoint(e.Location));};
        rows.KeyDown+=(s,e)=>{if(page=="handoff" && e.KeyCode==Keys.Space){Toggle(rows.SelectedIndex);e.Handled=true;}};
        rows.DoubleClick+=(s,e)=>{if(page!="handoff" && !working)Act(1);};
        detail=Attach(new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,
            AccessibleName=Ux.L("详情","Details","詳細","세부 정보")});
        primary=ButtonFor("",()=>Act(1));Primary(primary);
        other=ButtonFor("",()=>Act(2));
        third=ButtonFor("",()=>Act(3));
        guard.Tick+=Tick;
        Shown+=(s,e)=>guard.Start();
        Resize+=(s,e)=>Arrange();
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
        Arrange();
    }
    void Arrange()
    {
        int pad=19,wide=W-2*pad,gap=6;
        Place(title,pad,10,wide-225,31);Place(status,W-235,11,216,30);status.TextAlign=ContentAlignment.MiddleRight;
        Place(note,pad,43,wide,26);
        int i=0;
        foreach(var b in tabs)
        {
            int left=wide*i/tabs.Length;
            int width=wide*(i+1)/tabs.Length-left;
            Place(b,pad+left,77,width-(i==tabs.Length-1?0:4),35);i++;
        }
        Place(query,pad,128,wide-326,30);Place(clear,W-pad-322,124,33,33);
        Place(scope,W-pad-282,124,178,33);Place(reload,W-pad-98,124,98,33);
        int split=(int)(wide*.48);
        Place(rows,pad,170,split,H-250);Place(empty,pad,170,split,H-250);
        Place(detail,pad+split+gap+13,183,wide-split-gap-26,H-276);
        int unit=(wide-2*gap)/3;
        Place(third,pad,H-60,unit,40);
        Place(other,pad+unit+gap,H-60,unit,40);
        Place(primary,pad+2*(unit+gap),H-60,wide-2*(unit+gap),40);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if(detail!=null)using(var b=new SolidBrush(card))e.Graphics.FillRectangle(b,detail.Left-D(13),detail.Top-D(13),detail.Width+D(26),detail.Height+D(26));
    }
    bool Authorized()
    {
        try {return !IsDisposed && !app.IsDisposed && !Preferences.Privacy && !ScreenGuard.Locked && allow==app.MayReadLocal &&
            (page=="connection" || ProAccess.Active) && owner==ChatData.Owner();}
        catch{return false;}
    }
    internal void SelectPage(string id,ChatRef focus=null,string fileKey="")
    {
        if(working || !WorkMenu.Ids.Contains(id) || Preferences.Privacy || id!="connection" && !ProAccess.Require(night))return;
        CancelRead();chosen.Clear();items.Clear();group="";cap=75;report=null;more=false;
        page=id;allow=app.MayReadLocal;
        if(id=="files")group=related=fileKey;else related="";
        try{owner=ChatData.Owner();}catch{owner="";}
        filter=focus;waitingOnly=includeFinished=false;pickFocus=page=="handoff" && focus!=null;
        Text="MewRelay   ·   "+WorkMenu.Name(page);
        title.Text=WorkMenu.Name(page);
        note.Text=WorkMenu.Hint(page);Explain(note,note.Text);
        for(int i=0;i<tabs.Length;i++)Tab(tabs[i],WorkMenu.Ids[i]==id);
        rebinding=true;query.Clear();rebinding=false;
        query.Enabled=clear.Enabled=page!="quota" && page!="connection";
        Bind();Fetch();
    }
    void Tick(object sender,EventArgs e)
    {
        if(!Authorized()){Close();return;}
        if(!working && !loading && ReadPosition.Now>=next && (page=="focus" || page=="outbox" || page=="connection"))Fetch();
    }
    void CancelRead()
    {
        version++;
        if(cancel!=null){cancel.Cancel();cancel.Dispose();cancel=null;}
        loading=false;next=ReadPosition.Now+3600;
        reload.Text=Ux.L("刷新","Refresh","更新","새로 고침");
    }
    async void Fetch(bool explicitAction=false)
    {
        if(working || IsDisposed)return;
        CancelRead();int generation=version;
        cancel=new CancellationTokenSource();
        var token=cancel.Token;
        string id=page,scopeOwner=owner;
        var specific=filter;
        var key=related;
        bool permit=allow,bounded=false,allSources=includeFinished;
        try
        {
            if(!Authorized()){Close();return;}
            loading=true;
            status.Text=Ux.L("读取中…","Reading…","読込中…","읽는 중…");
            reload.Text=Ux.L("取消","Cancel","キャンセル","취소");
            List<WorkRow> snapshot;
            if(id=="connection")snapshot=ConnectionRows();
            else if(id=="quota")
            {
                if(explicitAction && scopeOwner!="")
                {
                    var fresh=await Task.Run(()=>UsageReport.Read(scopeOwner));
                    if(token.IsCancellationRequested || !Authorized())return;
                    report=fresh;
                }
                snapshot=QuotaRows();
            }
            else snapshot=await Task.Run(()=>WorkRows.Load(id,scopeOwner,permit,specific,cap,token,out bounded,allSources,key));
            if(token.IsCancellationRequested || generation!=version || !Authorized())return;
            if(id=="handoff")foreach(var piece in app.shelf.List)
            {
                if(piece.Expires<=DateTime.UtcNow || piece.Draft.Restricted && !allow)continue;
                snapshot.Add(new WorkRow{Staged=piece,Title=piece.Draft.Title,Key="s"+piece.Expires.Ticks+"-"+piece.GetHashCode(),
                    Tag=Ui.T("暂存架","Shelf")+"  ·  "+piece.Expires.ToLocalTime().ToString("HH:mm"),
                    Detail=Ux.L("到期时间","Expires","有効期限","만료")+"  "+piece.Expires.ToLocalTime().ToString("HH:mm:ss")+"\r\n"+piece.Caption});
            }
            more=bounded;
            items.Clear();items.AddRange(snapshot);
            if(pickFocus && filter!=null)
            {
                var entry=items.FirstOrDefault(x=>Selectable(x) && Library.Source(x.Chat)==Library.Source(filter));
                if(entry!=null)chosen.Add(entry.Key);
                pickFocus=false;
            }
            chosen.RemoveWhere(k=>!items.Any(x=>x.Key==k && Selectable(x)));
            Bind();
        }
        catch(OperationCanceledException){}
        catch
        {
            if(generation!=version || IsDisposed)return;
            items.Clear();report=null;
            if(id=="quota")items.AddRange(QuotaRows());
            Bind();
            note.Text=Ux.L("暂时无法核实，请检查登录和本机连接。","Unable to verify. Check login and local connection.","確認できません。ログインと接続を確認。","확인 불가. 로그인과 연결을 확인하세요.");
        }
        finally {if(!IsDisposed && generation==version)CancelRead();}
    }
    void ScopeClick()
    {
        if(working)return;
        if(page=="focus"){waitingOnly=!waitingOnly;Bind();}
        else if(page=="files" && more){cap+=75;Fetch();}
        else if(page=="handoff")
        {
            if(chosen.Count>0){chosen.Clear();Bind();}
            else {includeFinished=!includeFinished;Fetch();}
        }
        else if(page=="connection")ProAccess.Show(night);
        else if(page=="changes" && filter!=null){filter=null;Fetch();}
        else if(page=="outbox" && items.Count>0)
        {
            if(MessageBox.Show(this,Ux.L("清空本次运行的发送记录和找回副本？输入框保持原样。","Clear this session's outbox and recovery copies? Editors stay intact.","送信記録と復元用の下書きを削除しますか？","전송 및 복구 기록을 지울까요? 입력창은 유지됩니다."),
                Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){Outbox.Prune("",false);Fetch();}
        }
    }
    void Bind()
    {
        if(IsDisposed)return;
        var old=Selected;
        var key=old==null?"":old.Key;
        int start=rows.TopIndex;
        string find=query.Text.Trim();
        var visible=items.Where(r=>(!waitingOnly || r.Task!=null && r.Task.Waiting) && (group=="" || r.Group==group) &&
            (find=="" || (r.Name+" "+r.Tag+" "+(r.Chat==null?"":Destination.Label(r.Chat))).IndexOf(find,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
        if(page=="handoff")chosen.RemoveWhere(k=>!visible.Any(x=>x.Key==k && Selectable(x)));
        rebinding=true;
        rows.BeginUpdate();
        try
        {
            rows.Items.Clear();rows.Items.AddRange(visible);
            var pick=Array.FindIndex(visible,x=>x.Key==key);
            if(pick<0 && page=="handoff")pick=Array.FindIndex(visible,x=>chosen.Contains(x.Key));
            if(visible.Length>0)rows.SelectedIndex=pick>=0?pick:0;
            if(pick>=0 && start>=0 && start<visible.Length)rows.TopIndex=start;
        }
        finally {rows.EndUpdate();rebinding=false;}
        bool no=visible.Length==0;
        empty.Visible=no;rows.Visible=!no;
        empty.Text=page=="changes"?Ux.L("在固定预览里阅读后，再来查看变化。","Read a pinned chat to start tracking changes.","固定プレビューを読んでから確認してください。","고정 미리보기를 읽으면 변경이 표시됩니다."):
            page=="outbox"?Ux.L("暂无发送记录或草稿","No recent deliveries or drafts","送信記録と下書きなし","최근 전송 또는 초안 없음"):
            Ux.L("当前范围没有匹配记录","Nothing in this scope","該当する記録なし","일치하는 기록 없음");
        status.Text=page=="handoff"?Ux.L("已选","Selected","選択","선택")+" "+chosen.Count+" / "+visible.Length:
            visible.Length+(more?" +":"")+"   ·   "+DateTime.Now.ToString("HH:mm:ss");
        scope.Text=page=="focus"?(waitingOnly?Ux.L("显示全部","Show all","すべて見る","모두 표시"):Ux.L("只看待答","Pending only","要回答のみ","답변 대기만")):
            page=="handoff"?HandoffScope():
            page=="outbox"?Ux.L("清空记录","Clear history","記録を消去","기록 지우기"):
            page=="files" && more?Ux.L("更多聊天","More chats","さらに表示","채팅 더 보기"):
            page=="connection"?ProAccess.Caption:page=="changes" && filter!=null?Ux.L("全部聊天","All chats","全チャット","모든 채팅"):"";
        scope.Visible=scope.Text!="";
        note.Text=WorkMenu.Hint(page);
        if(more)note.Text=Ux.L("仅核对部分记录。按聊天查看详情或继续读取。","Partial results. Inspect a chat or load more.","一部の記録です。会話を開くか、続きを読み込みます。","일부 기록입니다. 채팅을 확인하거나 더 불러오세요.");
        Describe();
    }
    string HandoffScope()
    {
        if(chosen.Count>0)return Ux.L("取消勾选","Clear selection","選択を解除","선택 해제");
        return includeFinished?Ux.L("仅进行中与待办","Active and pending","実行中・要対応","진행 및 대기"):Ux.L("含已结束聊天","Include finished","終了分を含む","종료된 채팅 포함");
    }
    bool Selectable(WorkRow r){return r!=null && r.Task!=null && r.Chat!=null && r.Letter==null && r.Staged==null;}
    void Toggle(int index)
    {
        if(working || index<0 || index>=rows.Items.Count)return;
        var r=rows.Items[index] as WorkRow;
        if(!Selectable(r))return;
        if(!chosen.Add(r.Key))chosen.Remove(r.Key);
        rows.SelectedIndex=index;rows.Invalidate();scope.Text=HandoffScope();
        status.Text=Ux.L("已选","Selected","選択","선택")+" "+chosen.Count+" / "+rows.Items.Count;
        Describe();
    }
    void DrawRow(object sender,DrawItemEventArgs e)
    {
        if(e.Index<0 || e.Index>=rows.Items.Count)return;
        var box=e.Bounds;
        var item=(WorkRow)rows.Items[e.Index];
        bool check=page=="handoff" && Selectable(item);
        using(var fill=new SolidBrush((e.State&DrawItemState.Selected)!=0?tint:card))e.Graphics.FillRectangle(fill,box);
        if(check)Line(e.Graphics,chosen.Contains(item.Key)?"☑":"☐",heading,accent,D(11),box.Y,D(29),box.Height);
        int x=D(check?40:14);
        Line(e.Graphics,item.Name,strong,ink,x,box.Y+D(7),box.Width-x-D(9),D(23));
        Line(e.Graphics,item.Tag,small,item.Task!=null && item.Task.Waiting?warning:accent,x,box.Y+D(31),box.Width-x-D(9),D(21));
        using(var pen=new Pen(Color.FromArgb(38,muted)))e.Graphics.DrawLine(pen,x,box.Bottom-1,box.Right-D(13),box.Bottom-1);
    }
}
