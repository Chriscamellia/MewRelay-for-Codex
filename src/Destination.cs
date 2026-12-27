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
    readonly TextBox query;
    readonly ListBox chats;
    readonly Button select,back;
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
        detail=LabelFor("");detail.ForeColor=accent;
        query=Attach(new TextBox{AccessibleName=Ui.T("快速搜索","Quick search"),MaxLength=140});
        chats=Attach(new ListBox{IntegralHeight=false,HorizontalScrollbar=true,BorderStyle=BorderStyle.None});
        select=ButtonFor("",SelectChat);Primary(select);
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
    void ExplainSelection()
    {
        var to=Current;
        string key=Destination.Key(source,to);
        bool any=false,old=false;
        try{any=key!="" && Library.Seen(key).Count>0;old=!any && Library.Seen(Library.Source(source)).Count>0;}
        catch{key="";}
        select.Enabled=key!="";
        origin.Text=source.Caption;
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
    void Arrange()
    {
        Place(headingText,20,12,W-40,35);Place(query,20,53,W-40,33);Place(chats,20,96,W-40,H-281);
        Place(origin,20,H-180,W-40,26);
        Place(context,20,H-151,W-40,26);Place(detail,20,H-123,W-40,55);
        Place(back,W-276,H-58,98,38);Place(select,W-168,H-58,148,38);
    }
    protected override void Dispose(bool disposing){if(disposing)guard.Dispose();base.Dispose(disposing);}
}
