using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

enum FindKind { All,Title,Reply,Code,File,Favorite,Message }

sealed class Hit
{
    internal ChatRef Row;
    internal string Turn="";
    internal FindKind Kind;
    internal string Title="",Text="",Sample="",Clip="";
    internal string Caption
    {
        get
        {
            switch(Kind)
            {
                case FindKind.Code: return Ui.T("代码","Code");
                case FindKind.File: return Ui.T("文件","File");
                case FindKind.Reply: return Ui.T("回复","Reply");
                case FindKind.Message: return Ui.T("提问","Prompt");
                case FindKind.Favorite: return Ui.T("收藏","Saved");
                default: return Ui.T("聊天","Chat");
            }
        }
    }
}

static class QuickFind
{
    internal const int Limit=80;
    static bool Has(string value,string term) {return (value??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;}
    static string Snip(string value,string term)
    {
        int start=Math.Max(0,value.IndexOf(term,StringComparison.OrdinalIgnoreCase)-24);
        if(start>0 && Char.IsLowSurrogate(value[start])) start--;
        return (start==0?"":"…")+BubbleInfo.Clean(value.Substring(start,Math.Min(value.Length-start,350)),200);
    }
    static IEnumerable<string> Code(string message)
    {
        string marker="";
        int start=0,offset=0;
        foreach(var line in message.Split('\n'))
        {
            var s=line.TrimStart();
            if(marker=="")
            {
                if(s.StartsWith("```") || s.StartsWith("~~~"))
                {
                    marker=s.Substring(0,3);
                    start=offset+line.Length+1;
                }
            }
            else if(s.StartsWith(marker))
            {
                if(offset>start) yield return message.Substring(start,offset-start).TrimEnd();
                marker="";
            }
            offset+=line.Length+1;
        }
    }

    internal static List<Hit> Read(string owner,bool local,FindKind kind,string term,CancellationToken token)
    {
        return Scan(owner,local,kind,term,token,false,0).Hits;
    }

    internal sealed class Coverage
    {
        internal readonly List<Hit> Hits=new List<Hit>();
        internal int Read,Total,Long;
        internal bool More,Limited;
    }
    // Fast results are examples per chat. Verify mode walks all allowed rows
    // in bounded pages and can be cancelled without publishing partial results.
    internal static Coverage Scan(string owner,bool local,FindKind kind,string term,CancellationToken token,bool full,int skip,ChatRef within=null)
    {
        var scan=new Coverage();
        term=(term??"").Trim();
        if(Preferences.Privacy || String.IsNullOrEmpty(owner) || owner!=ChatData.Owner())return scan;
        if(full && !ProAccess.Active)throw new InvalidOperationException(ProAccess.Locked);
        bool all=kind==FindKind.All;
        var rows=Catalog.List(local,owner);
        if(within!=null)
        {
            if(!full || !Catalog.Valid(within,local))return scan;
            rows=rows.Where(r=>Library.Source(r)==Library.Source(within)).ToList();
        }
        scan.Total=rows.Count;
        int remaining=Math.Max(0,skip);
        Func<Hit,bool> give=h=>{
            if(remaining>0){remaining--;return true;}
            if(scan.Hits.Count==Limit){scan.More=true;return false;}
            scan.Hits.Add(h);return true;
        };
        if(all || kind==FindKind.Title)
        {
            int count=0;
            foreach(var r in rows.Where(r=>Has(r.Title,term)||Has(r.Project,term)||(term.Length>=4&&Has(r.Id,term))))
            {
                token.ThrowIfCancellationRequested();
                if(!full && all && count++>=16){scan.Limited=true;break;}
                if(!give(new Hit{Row=r,Kind=FindKind.Title,Title=BubbleInfo.Clean(r.Title,120),Sample=r.Caption}))break;
            }
        }
        if(within==null && !scan.More && (all || kind==FindKind.Favorite))
        {
            List<Clip> clips;
            try {clips=Library.Saved();}catch{if(!all)throw;clips=new List<Clip>();scan.Limited=true;}
            int count=0;
            foreach(var clip in clips.Where(c=>Has(c.Text,term)||Has(c.Title,term)))
            {
                if(!full && all && count++>=12){scan.Limited=true;break;}
                if(!give(new Hit{Kind=FindKind.Favorite,Clip=clip.Id,Text=clip.Text,
                    Title=BubbleInfo.Clean(clip.Title,120),Sample=Snip(clip.Text,term)}))break;
            }
        }
        if(!scan.More && (term!="" || !all || within!=null) && kind!=FindKind.Title && kind!=FindKind.Favorite)
        using(var db=new TipStore(ClientFiles.History))
        {
            foreach(var row in rows)
            {
                token.ThrowIfCancellationRequested();
                if(scan.More)break;
                string label=BubbleInfo.Clean(row.Title,120);
                if(kind==FindKind.File || all)
                {
                    var names=db.Query(@"SELECT json_extract(j.value,'$.path'),json_extract(j.value,'$.kind.move_path'),
                        json_extract(j.value,'$.kind.movePath'),i.turn_id FROM thread_items i, json_each(i.item_json,'$.changes') j
                        WHERE i.thread_id=? AND item_type='fileChange' AND json_valid(item_json) AND j.type='object'
                        ORDER BY i.rollout_ordinal DESC",row.Id);
                    var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach(var f in names)
                    {
                        token.ThrowIfCancellationRequested();
                        foreach(var path in f.Take(3).Where(x=>!String.IsNullOrEmpty(x) && Has(x,term)))
                        {
                            var name=ActivityFeed.Leaf(path);
                            if(String.IsNullOrEmpty(name) || !seen.Add(path))continue;
                            if(!full && seen.Count>(all?3:15)){scan.Limited=true;break;}
                            if(!give(new Hit{Kind=FindKind.File,Title=label,Sample=name,Text=name,Row=row,Turn=f[3]}))break;
                        }
                        if(scan.More || !full && seen.Count>(all?3:15))break;
                    }
                    if(!all){if(!scan.More)scan.Read++;continue;}
                }
                int matches=0;
                long cursor=0;
                // Filter on decoded text. A raw JSON match loses escaped Chinese,
                // quotes and Windows paths. Recheck sanitized text before display.
                while(!scan.More)
                {
                    token.ThrowIfCancellationRequested();
                    if(Preferences.Privacy) return new Coverage();
                    var page=db.Query(@"SELECT item_type,substr(body,1,1048577),turn_id FROM
                        (SELECT item_type,"+Transcript.Body+@" AS body,turn_id,rollout_ordinal,item_id FROM thread_items
                         WHERE thread_id=?1 AND item_type IN ('agentMessage','userMessage') AND json_valid(item_json))
                        WHERE ?2='' OR instr(lower(body),lower(?2))>0
                        ORDER BY rollout_ordinal DESC,item_id DESC LIMIT 24 OFFSET CAST(?3 AS INTEGER)",
                        row.Id,full?"":term,cursor.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    foreach(var item in page)
                    {
                        token.ThrowIfCancellationRequested();
                        if(item[1].Length>1048576){scan.Long++;continue;}
                        bool assistant=item[0]=="agentMessage";
                        if(kind==FindKind.Reply && !assistant || kind==FindKind.Message && assistant)continue;
                        string text=Transcript.Visible(item[1]);
                        if(text=="" || !Has(text,term)) continue;
                        var k=assistant?FindKind.Reply:FindKind.Message;
                        var part=kind==FindKind.Code || all?Code(text).FirstOrDefault(v=>Has(v,term)):null;
                        if(part!=null){k=FindKind.Code;text=part;}
                        else if(kind==FindKind.Code)continue;
                        if(!full && ++matches>(all?3:12)){scan.Limited=true;break;}
                        if(!give(new Hit{Row=row,Turn=item[2],Kind=k,Title=label,Sample=Snip(text,term),Text=text}))break;
                    }
                    if(page.Count<24 || !full && matches>(all?3:12))break;
                    cursor+=page.Count;
                    if(!full && cursor>=144){scan.Limited=true;break;}
                }
                if(!scan.More)scan.Read++;
            }
        }
        else if(!scan.More)scan.Read=scan.Total;
        token.ThrowIfCancellationRequested();
        return !Preferences.Privacy && ChatData.Owner()==owner && (!full || ProAccess.Active)?scan:new Coverage();
    }
}

sealed class QuickWindow : Surface
{
    readonly Relay app;
    readonly TextBox input;
    readonly ComboBox kind;
    readonly ListBox matches;
    readonly Label info;
    readonly Button pin,stage,verify,backPage,nextPage,oneChat;
    ChatRef within;
    CancellationTokenSource openingHit;
    bool complete;
    int position;
    readonly System.Windows.Forms.Timer delay=new System.Windows.Forms.Timer{Interval=220};
    readonly System.Windows.Forms.Timer guard=new System.Windows.Forms.Timer{Interval=1100};
    CancellationTokenSource lookup;
    string scope="";
    bool dragging,down,opening,local;
    Point start;
    Hit Pick {get{return matches.SelectedItem as Hit;}}

    internal QuickWindow(Relay relay,bool? dark=null):base(dark??relay.Dark,Ui.T("快速搜索","Quick search"),675,488,520,340)
    {
        app=relay;
        input=Attach(new TextBox{BorderStyle=BorderStyle.FixedSingle,Font=heading,MaxLength=200,
            AccessibleName=T("搜索本机聊天和收藏","Search local history and favorites")});
        kind=Attach(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat});
        kind.Items.AddRange(new[]{T("全部","All"),T("聊天","Chats"),T("历史回复","Replies"),T("代码块","Code blocks"),
            T("文件名","Files"),T("收藏","Favorites")});
        kind.SelectedIndex=0;
        matches=Attach(new ListBox{DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=D(57),
            IntegralHeight=false,BorderStyle=BorderStyle.None,AccessibleName=T("搜索结果","Results")});
        info=LabelFor("");info.BackColor=BackColor;info.ForeColor=muted;info.Font=small;
        pin=ButtonFor(T("固定预览","Pin preview"),()=>Act(true,false));
        stage=ButtonFor(T("放入暂存架","Stage"),()=>Act(false,false));
        verify=ButtonFor("",()=>Browse(0));
        oneChat=ButtonFor("",ScopeSearch);
        backPage=ButtonFor("‹",()=>Browse(-1));nextPage=ButtonFor("›",()=>Browse(1));
        StateCaption(new QuickFind.Coverage());
        Primary(stage);
        matches.DrawItem+=Draw;
        matches.SelectedIndexChanged+=(s,e)=>Buttons();
        matches.DoubleClick+=(s,e)=>Act(false,false);
        matches.MouseDown+=(s,e)=>{down=e.Button==MouseButtons.Left && matches.IndexFromPoint(e.Location)>=0;start=e.Location;};
        matches.MouseUp+=(s,e)=>down=false;
        matches.MouseMove+=(s,e)=>{
            if(!down || e.Button!=MouseButtons.Left || Native.CloseTo(start,e.Location)) return;
            down=false;matches.Capture=false;Act(false,true);
        };
        Shown+=(s,e)=>{input.Focus();BeginSearch();guard.Start();};
        Resize+=(s,e)=>Arrange();
        input.TextChanged+=(s,e)=>Changed();kind.SelectedIndexChanged+=(s,e)=>Changed();
        delay.Tick+=(s,e)=>{delay.Stop();BeginSearch();};
        guard.Tick+=(s,e)=>{
            if(scope=="" || dragging) return;
            try {if(Preferences.Privacy || local!=app.MayReadLocal || scope!=ChatData.Owner()) Close();}
            catch {Close();}
        };
        KeyDown+=(s,e)=>{
            if(kind.DroppedDown) return;
            if(e.KeyCode==Keys.Escape) Close();
            else if(e.KeyCode==Keys.Enter) Act(e.Shift,false);
            else if(input.Focused && (e.KeyCode==Keys.Up || e.KeyCode==Keys.Down) && matches.Items.Count>0)
                matches.SelectedIndex=Math.Max(0,Math.Min(matches.Items.Count-1,matches.SelectedIndex+(e.KeyCode==Keys.Up?-1:1)));
            else return;
            e.SuppressKeyPress=true;
        };
        Arrange();Buttons();
    }
    void Arrange()
    {
        Place(input,17,17,W-161,35);
        Place(kind,W-132,20,115,31);
        Place(matches,17,61,W-34,H-164);
        Place(info,17,H-97,W-190,33);Place(oneChat,W-162,H-96,145,31);
        Place(verify,17,H-52,Math.Min(150,W-350),35);
        Place(backPage,Math.Min(173,W-328),H-52,34,35);
        Place(nextPage,Math.Min(212,W-289),H-52,34,35);
        Place(pin,W-244,H-52,107,35);
        Place(stage,W-129,H-52,112,35);
    }
    void Buttons()
    {
        pin.Enabled=Pick!=null && Pick.Row!=null;
        oneChat.Text=oneChat.AccessibleName=within!=null?Ux.L("返回全部聊天","All chats","全会話へ戻る","전체 채팅으로"):
            Ux.L("核对这条聊天","This chat only","この会話のみ","이 채팅만")+(ProAccess.Active?"":" · Pro");
        oneChat.Enabled=within!=null || Pick!=null && Pick.Row!=null && kind.SelectedIndex!=(int)FindKind.Title;
        pin.Text=Pick!=null && Pick.Turn!="" && ProAccess.Active?Ux.L("看这轮","View turn","この回へ","해당 턴"):T("固定预览","Pin preview");
        stage.Enabled=Pick!=null;
        stage.Text=Pick!=null && Pick.Kind==FindKind.Title?T("中转正文","Stage chat"):T("暂存片段","Stage text");
    }
    void Draw(object sender,DrawItemEventArgs e)
    {
        if(e.Index<0 || e.Index>=matches.Items.Count) return;
        var hit=(Hit)matches.Items[e.Index];
        var r=e.Bounds;
        using(var fill=new SolidBrush((e.State&DrawItemState.Selected)!=0?tint:card)) e.Graphics.FillRectangle(fill,r);
        Line(e.Graphics,hit.Caption,strong,accent,D(12),r.Y+D(6),D(59),D(20));
        Line(e.Graphics,hit.Title,strong,ink,D(78),r.Y+D(6),r.Width-D(174),D(20));
        string mark=hit.Row==null?"★":hit.Row.Local?T("其他工作区","Local"):T("当前","Current");
        Line(e.Graphics,mark,small,muted,r.Width-D(96),r.Y+D(6),D(82),D(20),true);
        Line(e.Graphics,hit.Sample,normal,muted,D(12),r.Y+D(27),r.Width-D(26),D(23));
    }
    void ScopeSearch()
    {
        if(within!=null){Changed();return;}
        var selected=Pick;
        if(selected==null || selected.Row==null || !ProAccess.Require(night) || !Catalog.Valid(selected.Row,app.MayReadLocal))return;
        within=selected.Row;complete=true;position=0;delay.Stop();BeginSearch();
    }
    void Browse(int direction)
    {
        if(direction==0 && lookup!=null && complete)
        {
            lookup.Cancel();complete=false;position=0;Changed();return;
        }
        if(direction==0 && !complete && !ProAccess.Require(night))return;
        if(direction==0){complete=!complete;position=0;within=null;}
        else position=Math.Max(0,position+direction*QuickFind.Limit);
        delay.Stop();
        BeginSearch();
    }

    internal void SearchFor(string title)
    {
        kind.SelectedIndex=1;
        input.Text=title;
        Changed();
    }

    void StateCaption(QuickFind.Coverage result)
    {
        string prefix=within!=null?Ux.L("本聊天","This chat","この会話","이 채팅"):complete?Ux.L("已核对","Checked","確認済み","확인"):
            Ux.L("快查","Quick","簡易","빠른 검색");
        verify.Text=complete?Ux.L("返回快查","Quick","簡易へ","빠른 검색"):
            Ux.L("核对全部","Verify all","全件確認","전체 확인")+(ProAccess.Active?"":" · Pro");
        backPage.Enabled=complete && position>0;
        nextPage.Enabled=result.More && complete;
        info.Text=prefix+" "+result.Read+"/"+result.Total+"  ·  "+(position>0?(position+1)+"–":"")+
            (position+result.Hits.Count)+(result.More||result.Limited?"+":"")+
            (!complete && result.Limited?"  ·  "+Ux.L("还有未核对内容","Partial results","一部のみ","일부 결과"):"")+
            (result.Long>0?"  ·  "+Ux.L("超长未查","Long items skipped","長文除外","긴 항목 제외")+" "+result.Long:"");
        Explain(info,result.Limited || result.More?Ux.L("仅列出部分匹配，请核对全部或翻页。","More matches may exist. Verify or change pages.","一部のみ表示中です。全件確認または次のページへ。","일부 결과입니다. 전체 확인 또는 다음 페이지를 이용하세요."):
            Ux.L("范围只包含已允许查看的本机记录。","Only authorized local records are searched.","許可したローカル履歴のみです。","허용된 로컬 기록만 검색합니다."));
    }

    void Changed()
    {
        within=null;
        if(openingHit!=null)openingHit.Cancel();
        complete=false;position=0;
        if(lookup!=null) lookup.Cancel();
        matches.Items.Clear();Buttons();
        delay.Stop();delay.Start();
        info.Text=T("正在搜索…","Searching…");
    }
    internal async void BeginSearch()
    {
        if(lookup!=null) lookup.Cancel();
        var source=lookup=new CancellationTokenSource();
        var token=source.Token;
        string term=input.Text;
        bool thorough=complete;int startAt=position;
        var filter=within;
        if(thorough)verify.Text=Ux.L("取消核对","Cancel","中止","취소");
        nextPage.Enabled=backPage.Enabled=false;
        bool permit=app.MayReadLocal;
        var type=(FindKind)kind.SelectedIndex;
        try
        {
            string owner=await Task.Run(()=>ChatData.Owner(),token);
            token.ThrowIfCancellationRequested();
            if(IsDisposed || owner=="" || scope!="" && owner!=scope || Preferences.Privacy || permit!=app.MayReadLocal)
            {if(!IsDisposed) Close();return;}
            scope=owner;local=permit;
            var result=await Task.Run(()=>QuickFind.Scan(owner,permit,type,term,token,thorough,startAt,filter),token);
            var found=result.Hits;
            token.ThrowIfCancellationRequested();
            if(IsDisposed || permit!=app.MayReadLocal || Preferences.Privacy || owner!=ChatData.Owner()) return;
            matches.BeginUpdate();
            matches.Items.Clear();
            foreach(var item in found) matches.Items.Add(item);
            if(found.Count>0) matches.SelectedIndex=0;
            matches.EndUpdate();
            Buttons();
            StateCaption(result);
        }
        catch(OperationCanceledException){}
        catch {if(!IsDisposed && !token.IsCancellationRequested) info.Text=T("读取失败，请检查本机权限","Check local access");}
        finally {if(lookup==source) lookup=null;source.Dispose();}
    }
    async void Act(bool preview,bool drag)
    {
        var hit=Pick;
        if(!app.Ready || hit==null || dragging || opening || preview && hit.Row==null) return;
        opening=true;dragging=drag;
        try
        {
            if(scope!=ChatData.Owner() || hit.Row!=null && !Catalog.Valid(hit.Row,app.MayReadLocal) ||
               hit.Clip!="" && !Library.Saved().Any(c=>c.Id==hit.Clip)) {Close();return;}
            if(preview)
            {
                openingHit=new CancellationTokenSource();
                var cancel=openingHit.Token;
                var infoCard=await Task.Run(()=>{
                    var cardInfo=ChatData.Hover(hit.Row.Title,local,false,true,hit.Row.Id);
                    if(ProAccess.Active && hit.Turn!="" && !MiniHistory.Locate(cardInfo,hit.Turn,cancel))return null;
                    return cardInfo;
                });
                if(IsDisposed || cancel.IsCancellationRequested || Pick!=hit || Preferences.Privacy || !app.Ready || !Catalog.Valid(hit.Row,app.MayReadLocal)) return;
                if(infoCard==null || infoCard.History==null || infoCard.History.Turns.Count==0)
                {info.Text=T("没有可读的聊天记录","No readable messages");return;}
                app.PinQuick(infoCard);Close();return;
            }
            if(hit.Kind==FindKind.Title)
            {
                if(!drag) {app.StageRow(hit.Row,ShareKind.Markdown);Close();return;}
                var transcript=await Task.Run(()=>RelayDraft.Read(hit.Row,ShareKind.Markdown,local));
                if(!IsDisposed && app.Ready && Catalog.Valid(hit.Row,app.MayReadLocal)) await app.Direct(matches,transcript,true);
            }
            else
            {
                var draft=RelayDraft.Snippet(hit.Title,hit.Text);
                draft.Context=hit.Row;
                await app.Direct(matches,draft,drag);
                if(!drag && !IsDisposed) Close();
            }
        }
        catch(OperationCanceledException){}
        catch {if(!IsDisposed) info.Text=T("暂时无法使用这条记录","This record is unavailable");}
        finally {dragging=opening=false;if(openingHit!=null){openingHit.Dispose();openingHit=null;}}
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing) {delay.Dispose();guard.Dispose();if(lookup!=null) lookup.Cancel();if(openingHit!=null)openingHit.Cancel();}
        base.Dispose(disposing);
    }
}

partial class Relay
{
    const int FindKey=0x526;
    [DllImport("user32.dll", SetLastError=true)]
    static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr window,int id);
    QuickWindow finder;
    bool hotkey;
    internal void PinQuick(BubbleInfo info) {pins.Add(info);}
    void OpenQuick()
    {
        if(!Ready) return;
        if(finder==null || finder.IsDisposed) finder=new QuickWindow(this);
        ShowRequestedTool(finder);
    }
    internal void PickTitle(string title)
    {
        OpenQuick();if(finder!=null && !finder.IsDisposed) finder.SearchFor(title);
    }
    void ClearKey()
    {
#if !RELAY_TESTS
        if(hotkey && IsHandleCreated) UnregisterHotKey(Handle,FindKey);
#endif
        hotkey=false;
    }
    bool SetKey(bool enabled)
    {
        ClearKey();
        if(!enabled) return true;
#if RELAY_TESTS
        hotkey=true;
#else
        hotkey=RegisterHotKey(Handle,FindKey,0x4003,(uint)Keys.Space);
#endif
        return hotkey;
    }
    void SetQuickKey(bool on)
    {
        if(!SetKey(on))
            MessageBox.Show(Ui.T("快捷键已被占用，仍可从托盘打开快速搜索。","Shortcut in use. Quick search is still available from the tray."),"MewRelay");
        Preferences.Set("QuickKey",hotkey);
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0x0312 && (int)m.WParam==FindKey && hotkey)
        {
            if(!IsDisposed && !Preferences.Privacy && !menu.Visible) OpenQuick();
            return;
        }
        base.WndProc(ref m);
    }
}
