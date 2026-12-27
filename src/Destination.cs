using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

// Never bind an incremental handoff to the signed-in reader or a title.
// A destination must be a verified thread in its original workspace.
internal static class Destination
{
    internal static string Key(ChatRef from,ChatRef to)
    {
        if(from==null || to==null || String.IsNullOrWhiteSpace(from.Id) || String.IsNullOrWhiteSpace(to.Id) ||
           String.IsNullOrWhiteSpace(from.Workspace) || String.IsNullOrWhiteSpace(to.Workspace) || from.Id==to.Id)return "";
        return "dst2."+Library.Hash(Library.Source(from)+"|"+Library.Source(to));
    }
    internal static ChatRef Current(bool permit)
    {
        if(Preferences.Privacy)return null;
        try {
            string owner=ChatData.Owner();
            if(owner.Length!=64)return null;
            string route;
            using(var db=new TipStore(ClientFiles.Owner))
            {
                var match=db.Query(@"SELECT coalesce(json_extract(value,'$.route'),json_extract(value,'$'))
                     FROM settings WHERE scope=? AND key='desktop-last-route-v1' AND json_valid(value) LIMIT 2",
                     "electron-owner-atoms:"+owner);
                if(match.Count!=1)return null;
                route=match[0][0];
            }
            if(!route.StartsWith("/local/",StringComparison.Ordinal))return null;
            var row=Catalog.List(permit,owner).SingleOrDefault(r=>r.Id==route.Substring(7));
            return row!=null && DesktopDelivery.VisibleTarget(row)?row:null;
        } catch {return null;}
    }
    internal static string Label(ChatRef row)
    {
        return row==null?"":BubbleInfo.Clean(row.Title,52)+"  ·  "+row.Caption;
    }
    internal static bool Permitted(IList<ShelfItem> items,ChatRef to)
    {
        return items.All(item=>item.Draft.Mark==null ||
            (Key(item.Draft.Source,to)!="" && (item.Draft.Recipient==null ||
             Library.Source(item.Draft.Recipient)==Library.Source(to))));
    }
}

internal sealed partial class TargetPicker:Surface
{
    readonly Label headingText,detail,context,origin;
    int revision;
    readonly TextBox query;
    readonly ListBox chats;
    readonly Button select,back,undo,swap;
    readonly List<ChatRef> targets;
    ChatRef source;
    internal ChatRef Source {get{return source;}}
    readonly string owner;
    readonly bool permit,confirm;
    readonly Timer guard=new Timer{Interval=700};
    internal ChatRef Chosen;
    internal ShareKind Kind=ShareKind.Delta;
    internal TargetPicker(bool dark,ChatRef from,bool allow,bool confirming,List<ChatRef> choices,ChatRef hint)
      :base(dark,Ux.L("核对接收聊天","Check destination","送信先を確認","대상 채팅 확인"),674,523,535,450)
    {
        source=from;targets=choices;owner=ChatData.Owner();permit=allow;confirm=confirming;
        headingText=LabelFor(BubbleInfo.Clean(from.Title,56)+"   →");headingText.Font=heading;
        context=LabelFor("");context.ForeColor=muted;
        origin=LabelFor("");origin.ForeColor=muted;
        context.UseMnemonic=origin.UseMnemonic=headingText.UseMnemonic=false;
        swap=ButtonFor(Ux.L("换方向","Reverse","入れ替え","방향 전환")+" · Pro",Swap);swap.Visible=!confirm;
        detail=LabelFor("");detail.ForeColor=accent;
        query=Attach(new TextBox{AccessibleName=Ui.T("快速搜索","Quick search"),MaxLength=140});
        chats=Attach(new ListBox{IntegralHeight=false,HorizontalScrollbar=true,BorderStyle=BorderStyle.None});
        select=ButtonFor("",SelectChat);Primary(select);
        undo=ButtonFor(Ux.L("撤回进度","Undo progress","記録を戻す","진행 취소")+" · Pro",Undo);
        back=ButtonFor(Ux.L("取消","Cancel","キャンセル","취소"),Close);
        query.TextChanged+=(s,e)=>LoadRows(null);chats.SelectedIndexChanged+=(s,e)=>ExplainSelection();
        guard.Tick+=(s,e)=>{try{if(Preferences.Privacy || owner!=ChatData.Owner() || permit && !Preferences.Flag("LocalPreview"))Close();}catch{Close();}};
        Resize+=(s,e)=>Arrange();
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
        Shown+=(s,e)=>{guard.Start();ExplainSelection();};
        Arrange();LoadRows(hint);
    }
    internal static TargetPicker Build(bool dark,ChatRef from,bool permit,bool confirm,ChatRef hint)
    {
        string owner=ChatData.Owner();
        if(Preferences.Privacy || owner=="" || from==null)throw new InvalidOperationException();
        var available=Catalog.List(permit,owner).Where(x=>x.Id!=from.Id).ToList();
        return new TargetPicker(dark,from,permit,confirm,available,hint);
    }
    sealed class Item
    {
        internal ChatRef Chat;
        public override string ToString(){return Destination.Label(Chat);}
    }
    ChatRef Current {get{var it=chats.SelectedItem as Item;return it==null?null:it.Chat;}}
    void LoadRows(ChatRef previous)
    {
        chats.BeginUpdate();chats.Items.Clear();
        foreach(var r in targets.Where(r=>Destination.Label(r).IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0))
        {
            int i=chats.Items.Add(new Item{Chat=r});
            if(previous!=null && Library.Source(previous)==Library.Source(r))chats.SelectedIndex=i;
        }
        chats.EndUpdate();ExplainSelection();
    }
    internal static string Preview(ChatRef row,bool allow)
    {
        if(!ProAccess.Active || Preferences.Privacy || !Catalog.Valid(row,allow))return "";
        using(var db=new TipStore(ClientFiles.History))
        {
            // Only sample the latest turn. Never attribute an earlier reply to it.
            var turns=db.Query(@"SELECT turn_id,started_at FROM thread_turns WHERE thread_id=? ORDER BY rollout_ordinal DESC LIMIT 1",row.Id);
            if(turns.Count!=1)return "";
            long seconds;
            string stamp=Int64.TryParse(turns[0][1],out seconds) && seconds>0 && seconds<=253402300799L?ReadPosition.When(seconds*1000):"—";
            var parts=db.Query(@"SELECT substr("+Transcript.Body+@",1,8192) FROM thread_items
                WHERE thread_id=? AND turn_id=? AND item_type IN ('userMessage','agentMessage') AND json_valid(item_json)
                ORDER BY rollout_ordinal DESC,item_id DESC LIMIT 8",row.Id,turns[0][0]);
            var text=parts.Select(p=>BubbleInfo.Clean(Transcript.Visible(p[0]),100)).FirstOrDefault(s=>s!="");
            return !Preferences.Privacy && Catalog.Valid(row,allow)?stamp+"   "+(text??"…"):"";
        }
    }
    async void Compare(ChatRef from,ChatRef to,int ticket)
    {
        try
        {
            await System.Threading.Tasks.Task.Delay(110);
            if(ticket!=revision || IsDisposed || !Visible || Preferences.Privacy || !ProAccess.Active)return;
            var pair=await System.Threading.Tasks.Task.Run(()=>new[]{Preview(from,permit),Preview(to,permit)});
            if(ticket!=revision || IsDisposed || !Visible || Preferences.Privacy || !ProAccess.Active ||
                owner!=ChatData.Owner() || permit && !Preferences.Flag("LocalPreview") ||
                !Catalog.Valid(from,permit) || !Catalog.Valid(to,permit))return;
            origin.Text=Ux.L("来源","From","送信元","출발")+"  "+pair[0];
            context.Text=Ux.L("接收","To","宛先","대상")+"  "+pair[1];
        }
        catch { /* Keep the explicitly selected chat labels if history is unavailable. */ }
    }
    void Swap()
    {
        var to=Current;
        if(confirm || to==null || !ProAccess.Require(night) || Preferences.Privacy || owner!=ChatData.Owner() ||
            !Catalog.Valid(source,permit) || !Catalog.Valid(to,permit))return;
        var before=source;
        targets.Remove(to);targets.Insert(0,before);
        source=to;
        headingText.Text=BubbleInfo.Clean(source.Title,56)+"   →";
        query.Clear();LoadRows(before);
    }
    void ExplainSelection()
    {
        var to=Current;
        string key=Destination.Key(source,to);
        bool any=false,old=false;
        try{any=key!="" && Library.Seen(key).Count>0;old=!any && Library.Seen(Library.Source(source)).Count>0;}
        catch{key="";}
        select.Enabled=key!="";undo.Enabled=any;swap.Enabled=key!="";
        int ticket=++revision;origin.Text=source.Caption;
        if(to!=null && ProAccess.Active)Compare(source,to,ticket);
        Kind=any?ShareKind.Delta:ShareKind.Markdown;
        context.Text=to==null?Ux.L("按标题、项目、日期或末尾编号筛选接收方","Filter by destination, project, date or short ID","タイトル・プロジェクト・日付・IDで絞り込み","제목, 프로젝트, 날짜 또는 ID로 필터"):to.Caption;
        detail.Text=confirm?Ux.L("请先确认草稿确实放入此聊天。此操作只记进度，不发送消息。","Confirm only after checking the draft. This does not send it.","下書きを確認してから進捗のみを記録します。送信はしません。","초안을 확인하세요. 진행만 기록하며 전송하지 않습니다."):
          any?Ux.L("此目标有记录，仅补上次确认之后的变化。","Add only changes since this destination's last checkpoint.","この宛先の前回の記録以降の変更のみ。","이 대상에 마지막으로 전달한 이후의 변경만 포함합니다."):
          old?Ux.L("旧记录未区分目标。请选择是否首次带全文。","Legacy progress has no destination. Choose whether to stage full text.","旧記録は宛先不明です。全文転送を選択してください。","기존 기록은 대상이 없습니다. 전체 전달 여부를 선택하세요."):
          Ux.L("新目标还没有全文。首次请选择全文，或取消后改选摘要。","No earlier full text here. Choose full text or cancel and use a brief.","初回は全文を選ぶか、キャンセルして要約を選べます。","첫 전달입니다. 전체를 선택하거나 취소하고 요약을 쓰세요.");
        select.Text=confirm?Ux.L("已放入草稿","Draft checked","下書き確認","초안 확인"):
            any?Handoff.Label(ShareKind.Delta):Ux.L("首次带全文","Stage full text","全文を準備","전체 준비");
    }
    void SelectChat()
    {
        var to=Current;
        if(to==null || Preferences.Privacy || owner!=ChatData.Owner() || !Catalog.Valid(to,permit) || !confirm && !Catalog.Valid(source,permit))return;
        Chosen=to;DialogResult=DialogResult.OK;Close();
    }
    void Undo()
    {
        var to=Current;
        if(to==null || !ProAccess.Require(night) || Preferences.Privacy || owner!=ChatData.Owner() || !Catalog.Valid(to,permit))return;
        if(MessageBox.Show(this,Ux.L("只撤回这对聊天上次记录的进度，不改动任何聊天。继续吗？","Undo the last checkpoint for this pair? Both chats stay intact.","この組み合わせの前回の記録のみ取り消しますか？","두 채팅의 마지막 진행 기록만 취소할까요?"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        if(Library.Undo(Destination.Key(source,to)))ExplainSelection();
        else detail.Text=Ux.L("没有更早的可撤回记录","No earlier checkpoint","以前の記録はありません","이전 기록 없음");
    }
    void Arrange()
    {
        Place(headingText,20,12,W-(confirm?40:180),35);Place(swap,W-157,12,137,35);Place(query,20,53,W-40,33);Place(chats,20,96,W-40,H-281);
        Place(origin,20,H-180,W-40,26);
        Place(context,20,H-151,W-40,26);Place(detail,20,H-123,W-40,55);
        Place(undo,20,H-58,165,38);Place(back,W-276,H-58,98,38);Place(select,W-168,H-58,148,38);
    }
    protected override void Dispose(bool disposing){if(disposing)guard.Dispose();base.Dispose(disposing);}
}
