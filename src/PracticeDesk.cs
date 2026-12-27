using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;

// No chat, network, clipboard, OLE drop, account or dispatch references.
// Everything that moves stays inside this fictional practice surface.
internal sealed class PracticeDesk:Surface
{
    readonly Button next,again,play;
    readonly Timer ticker=new Timer{Interval=32};
    readonly Stopwatch playback=new Stopwatch();
    int step,drag;
    PointF point;
    bool automatic;
    int choice;
    internal int Step {get{return step;}}
    string L(string zh,string en,string ja,string ko){return Ux.L(zh,en,ja,ko);}
    internal PracticeDesk(bool nightMode):base(nightMode,WorkMenu.Name("demo"),844,474,645,365)
    {
        FormBorderStyle=FormBorderStyle.FixedDialog;
        again=ButtonFor(L("重新开始","Start over","リセット","처음부터"),ResetPractice);
        play=ButtonFor("",Play);
        next=ButtonFor("",Advance);Primary(next);
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();
            if(e.KeyCode==Keys.D1 || e.KeyCode==Keys.NumPad1)Choose(1);
            if(e.KeyCode==Keys.D2 || e.KeyCode==Keys.NumPad2)Choose(2);};
        Resize+=(s,e)=>Arrange();
        ticker.Tick+=(s,e)=>{if(playback.ElapsedMilliseconds>=20000){Stop();Set(5);}else Frame(playback.ElapsedMilliseconds);};
        Arrange();ResetPractice();
    }
    void Arrange()
    {
        Place(again,21,H-57,134,37);Place(play,163,H-57,158,37);
        Place(next,W-274,H-57,253,37);
    }
    internal void ResetPractice(){Stop();choice=0;Set(0);}
    internal void Advance()
    {
        if(automatic)return;
        if(step==5){ResetPractice();return;}
        if(step==4 && choice==0)return;
        Set(step+1);
    }
    internal void Choose(int number)
    {
        if(automatic || step!=4 || number<1 || number>2)return;
        choice=number;next.Enabled=true;Invalidate();
    }
    void Play()
    {
        if(automatic){Stop();Set(step);return;}
        automatic=true;playback.Restart();ticker.Start();Frame(0);
    }
    void Stop(){ticker.Stop();playback.Reset();automatic=false;drag=0;Capture=false;}
    void Set(int at)
    {
        step=at;
        var captions=new[]{L("暂存 A","Stage A","A を保存","A 준비"),L("切换到 B","Switch to B","B に切替","B로 전환"),
            L("放进 B 的草稿","Drop into draft B","B の下書きへ","B 초안에 놓기"),L("核对草稿","Review draft","下書きを確認","초안 확인"),
            L("模拟回答","Simulate reply","回答を試す","답변 연습"),L("再试一次","Try again","もう一度","다시 연습")};
        next.Text=next.AccessibleName=captions[at];
        next.Enabled=!automatic && (at!=4 || choice!=0);
        play.Text=play.AccessibleName=automatic?L("暂停演示","Pause","一時停止","일시 정지"):L("播放 20 秒","Play 20 s","20秒再生","20초 재생");
        AccessibleDescription=Instruction(at);
        Invalidate();
    }
    string Instruction(int at)
    {
        return new[]{
            L("把左边的 A 拖进中转区","Drag A onto the shelf","A を中央のトレイへドラッグ","A를 가운데 보관함으로 드래그"),
            L("已暂存。切换到另一个账号","Now switch to account B","保存しました。B に切り替え","저장 완료. 계정 B로 전환"),
            L("把中转区的卡片拖进 B","Drag the card into B","カードを B へドラッグ","카드를 B로 드래그"),
            L("正文已放进草稿。先核对，再决定是否发送","It's a draft. Read it before sending.","下書きを確認してから送信","초안입니다. 전송 전에 확인"),
            L("有新问题。选择一个答案试试","Choose a reply to the question","質問への回答を選択","질문의 답변을 선택하세요"),
            L("练习完成。没有发送任何消息","Done. No messages were sent.","練習完了。送信はありません。","연습 완료. 메시지를 보내지 않았습니다.")
        }[at];
    }
    static float Smooth(float f){f=Math.Max(0,Math.Min(1,f));return f*f*(3-2*f);}
    internal void Frame(long ms)
    {
        int at=ms<4000?0:ms<6600?1:ms<10000?2:ms<12900?3:ms<16900?4:5;
        drag=0;choice=ms>=15000?2:0;
        if(ms>=1800 && ms<4000){drag=1;float p=Smooth((ms-1800)/1850f);point=new PointF(154+271*p,239-28*(float)Math.Sin(p*Math.PI));}
        if(ms>=7610 && ms<10000){drag=2;float p=Smooth((ms-7610)/1950f);point=new PointF(425+264*p,244+18*p-28*(float)Math.Sin(p*Math.PI));}
        if(step!=at || ms==0)Set(at);else Invalidate();
    }
    float fit {get{return Math.Min(ClientSize.Width/844f,(ClientSize.Height-D(68))/400f);}}
    float left {get{return (ClientSize.Width-fit*844)/2;}}
    PointF Logical(Point p){return new PointF((p.X-left)/fit,p.Y/fit);}
    internal bool StartAt(PointF p)
    {
        if(automatic)return false;
        drag=step==0 && new RectangleF(36,181,220,141).Contains(p)?1:
            step==2 && new RectangleF(312,181,222,141).Contains(p)?2:0;
        point=p;return drag>0;
    }
    internal void DropAt(PointF p)
    {
        int previous=drag;drag=0;
        if(previous==1 && step==0 && new RectangleF(294,126,255,226).Contains(p))Set(1);
        else if(previous==2 && step==2 && new RectangleF(565,126,255,226).Contains(p))Set(3);
        else Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left || automatic)return;
        var p=Logical(e.Location);
        if(StartAt(p)){Capture=true;Invalidate();return;}
        if(step==1 && p.X>560 && p.Y>126 && p.Y<350)Advance();
        else if(step==4 && p.Y>=245 && p.Y<305 && p.X>=584 && p.X<797)
        {Choose(p.X<690?1:2);}
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(automatic)return;
        if(drag!=0){point=Logical(e.Location);Invalidate();}
        Cursor=step==5?Cursors.Default:Cursors.Hand;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if(e.Button==MouseButtons.Left && !automatic) {DropAt(Logical(e.Location));Capture=false;}
        base.OnMouseUp(e);
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if(!automatic && !Capture)drag=0;
        base.OnMouseCaptureChanged(e);
    }
    void TextLine(Graphics g,string s,float px,bool bold,Color color,float x,float y,float width,float height,bool center=false)
    {
        using(var font=new Font(Ui.FontFamily,px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var f=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,
            Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.LineLimit})
            g.DrawString(s,font,b,new RectangleF(x,y,width,height),f);
    }
    void Tile(Graphics g,int x,int y,int w,int h,int r,Color c,Color border)
    {ControlArt.Round(g,new Rectangle(x,y,w,h),r,c,border);}
    internal void DrawPractice(Graphics g)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        Color soft=night?Color.FromArgb(29,36,41):Color.FromArgb(239,245,246);
        Color stroke=Color.FromArgb(48,muted);
        Color deep=Color.FromArgb(0,108,93);
        Brand.Draw(g,26,19,40,1);
        TextLine(g,"MewRelay",20,true,ink,78,18,155,40);
        Tile(g,504,21,314,34,17,tint,Color.Transparent);
        TextLine(g,L("模拟练习  ·  无需登录  ·  不会发送","Practice  ·  No login  ·  No sending","練習用  ·  ログイン不要  ·  送信なし","연습  ·  로그인 불필요  ·  전송 없음"),14,true,accent,508,21,306,34,true);
        TextLine(g,Instruction(step),24,true,ink,26,70,779,45);
        int[] pos={25,297,569};
        string[] headers={L("账号 A","Account A","アカウント A","계정 A"),L("中转区","Shelf","トレイ","보관함"),L("账号 B","Account B","アカウント B","계정 B")};
        for(int i=0;i<3;i++)
        {
            int x=pos[i];
            bool active=step==0?i==0:step==2?i==1:i==2;
            Tile(g,x,129,249,219,21,card,active?accent:stroke);
            TextLine(g,headers[i],16,true,active?accent:ink,x+17,138,183,35);
            using(var pn=new Pen(stroke))g.DrawLine(pn,x+15,178,x+234,178);
            if(i<2)TextLine(g,"›",24,true,muted,x+247,215,26,45,true);
        }
        string title=L("雨天散步指南","Rainy day guide","雨の日の散歩","비 오는 날 산책");
        string content=L("路线已定。\n请加一张车站地图。","Route ready.\nAdd a station map.","ルート決定。駅の地図を追加。","경로 확정. 역 지도를 추가하세요.");
        Tile(g,39,195,221,120,14,step==0?tint:soft,Color.Transparent);
        TextLine(g,title,16,true,ink,52,199,193,42);
        TextLine(g,content,14,false,muted,52,234,190,63);
        if(step==0 || step>=3)
        {
            Tile(g,311,195,221,120,14,soft,stroke);
            TextLine(g,step==0?L("拖到这里 ↓","Drop here ↓","ここへ ↓","여기에 놓기 ↓"):L("✓ 已放入草稿","✓ Draft staged","✓ 下書きに追加","✓ 초안 추가"),16,true,accent,314,208,216,84,true);
        }
        else
        {
            Tile(g,311,195,221,120,14,tint,Color.Transparent);
            TextLine(g,L("交接摘要","Handoff brief","引き継ぎ要約","전달 요약"),16,true,accent,325,198,190,44);
            TextLine(g,title,15,false,ink,325,238,191,28);
            TextLine(g,"Markdown  ·  1",12,false,muted,325,270,180,25);
        }
        if(step<3)
        {
            Tile(g,584,195,218,120,14,step==1?tint:soft,stroke);
            TextLine(g,step==1?L("切换到 B →","Switch to B →","B へ切替 →","B로 전환 →"):step==2?
                L("拖入草稿 ↓","Drop a draft ↓","下書きへ ↓","초안으로 ↓"):L("新聊天","New chat","新しい会話","새 채팅"),16,true,step==0?muted:accent,587,206,212,97,true);
        }
        else if(step==3)
        {
            TextLine(g,L("草稿 · 尚未发送","Draft · Not sent","下書き · 未送信","초안 · 미전송"),16,true,accent,587,193,211,33);
            TextLine(g,content,15,false,ink,587,227,210,68);
        }
        else
        {
            TextLine(g,L("地图用哪种？","Which map?","どの地図にしますか？","어떤 지도인가요?"),16,true,ink,587,193,210,45);
            for(int j=1;j<=2;j++)
            {
                int x=j==1?585:695;
                Tile(g,x,250,102,39,19,choice==j?deep:soft,Color.Transparent);
                TextLine(g,j==1?L("彩色","Color","カラー","컬러"):L("黑白","Mono","白黒","흑백"),14,true,choice==j?Color.White:ink,x,250,102,39,true);
            }
            TextLine(g,step==4?choice==0?L("单击或按 1 / 2","Choose or press 1 / 2","クリックか 1 / 2","선택 또는 1 / 2"):L("已选择，点模拟回答","Ready to simulate","回答を試せます","답변 연습 준비"):L("✓ 模拟回答完成","✓ Reply simulated","✓ 模擬回答完了","✓ 답변 연습 완료"),13,false,muted,587,296,210,32);
        }
        for(int i=0;i<6;i++)Tile(g,25+i*133,374,126,6,3,i<=step?accent:stroke,Color.Transparent);
        if(drag>0)
        {
            int x=(int)point.X-82,y=(int)point.Y-24;
            Tile(g,x+2,y+5,168,50,16,Color.FromArgb(32,Color.Black),Color.Transparent);
            Tile(g,x,y,168,50,16,deep,Color.Transparent);
            TextLine(g,drag==1?title:"Markdown   →",14,true,Color.White,x+5,y,158,50,true);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if(next==null || fit<=0)return;
        var state=e.Graphics.Save();e.Graphics.TranslateTransform(left,0);e.Graphics.ScaleTransform(fit,fit);
        DrawPractice(e.Graphics);e.Graphics.Restore(state);
    }
    protected override void Dispose(bool disposing){if(disposing)ticker.Dispose();base.Dispose(disposing);}
}
partial class Relay
{
    PracticeDesk practice;
    void ShowDemo()
    {
        if(practice==null || practice.IsDisposed)practice=new PracticeDesk(Dark);
        ShowRequestedTool(practice);
    }
}
