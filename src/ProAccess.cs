using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Threading.Tasks;

internal static class Ux
{
    public static string L(string zh,string en,string ja,string ko)
    {return Locale.Code=="ja"?ja:Locale.Code=="ko"?ko:Ui.T(zh,en);}
}

static class ProAccess
{
    internal static string Version{get{return typeof(ProAccess).Assembly.GetName().Version.ToString(3);}}
    internal static string Channel{get{return Edition.Background?"linked":"standard";}}
    internal static string Locked{get{return Ux.L("需要激活 Pro","Activate Pro first","Pro の認証が必要です","Pro 인증 필요");}}
    internal static string Caption{get{return Active?Ux.L("管理 Pro 授权","Manage Pro","Pro ライセンス","Pro 관리"):Ux.L("激活 Pro","Activate Pro","Pro を認証","Pro 인증");}}
#if RELAY_TESTS
#if MEW_PRO
    internal static bool Scenario=true;
    internal static bool Active{get{return Scenario;}}
#else
    internal static bool Active{get{return false;}}
#endif
    internal static bool Recheck(){return Active;}
    internal static void Watch(){}
#else
    static System.Threading.Timer timer;
    static int checking;
#if MEW_PRO
    static readonly object gate=new object();
    static Grant cached;
    static long next;
    internal static bool Active
    {
        get
        {
            lock(gate)
            {
                var now=LicenseWire.Now;
                if(now>=next||next-now>20)return Recheck();
                return cached!=null&&cached.Valid;
            }
        }
    }
    internal static bool Recheck()
    {
        lock(gate){cached=LicenseClient.Current();next=LicenseWire.Now+20;return cached!=null&&cached.Valid;}
    }
#else
    // The open host contains no privileged implementation.
    internal static bool Active{get{return false;}}
    internal static bool Recheck(){return false;}
#endif
    internal static void Watch()
    {
        if(timer!=null)return;
        var grant=LicenseClient.Current();
        if(grant==null||grant.Owner)return;
        timer=new System.Threading.Timer(delegate
        {
            if(Interlocked.Exchange(ref checking,1)!=0)return;
            try
            {
                var current=LicenseClient.Current();
                if(current!=null && !current.Owner && (current.Refresh<=LicenseWire.Now ||
                    current.Valid&&!ComponentStore.Available(Version,Channel)))
                    LicenseClient.Update(null,Version,Channel,true);
            }
            catch{}
            finally{Recheck();Interlocked.Exchange(ref checking,0);}
        },null,6000,30*60*1000);
    }
#endif
    internal static bool Require(bool dark=false){if(Active)return true;Show(dark);return Recheck();}
    internal static void Show(bool dark=false)
    {
#if !RELAY_TESTS
        using(var window=new ActivationWindow(dark))window.ShowDialog();
#endif
    }
}

internal sealed class ActivationWindow:Surface
{
    readonly Label title,edition,state,note,privacy;
    readonly TextBox code;
    readonly Button submit,refresh,done;
    readonly Font mono;
    bool busy,compact;
    static string L(string zh,string en,string ja,string ko){return Ux.L(zh,en,ja,ko);}
    internal ActivationWindow(bool dark):base(dark,"Pro",560,416,506,406)
    {
        title=LabelFor("MewRelay Pro");title.Font=heading;title.BackColor=BackColor;
        edition=LabelFor(Edition.Background?L("选装后台版","Background edition","連携版","백그라운드 버전"):L("普通版","Standard","標準版","일반 버전"));
        edition.BackColor=tint;edition.ForeColor=accent;edition.Font=strong;edition.TextAlign=ContentAlignment.MiddleCenter;
        state=LabelFor("");state.Font=strong;state.Padding=new Padding(D(14),0,D(12),0);
        note=LabelFor("");note.BackColor=BackColor;note.ForeColor=muted;
        mono=new Font("Consolas",D(15),FontStyle.Regular,GraphicsUnit.Pixel);
        code=Attach(new TextBox{Font=mono,MaxLength=74,BorderStyle=BorderStyle.FixedSingle,UseSystemPasswordChar=true,
            AccessibleName=L("激活码","Activation code","認証コード","인증 코드")});
        code.AutoSize=false;
        code.TextChanged+=(s,e)=>submit.Enabled=!busy&&code.Text.Trim().Length>0;
        submit=ButtonFor(L("激活并安装","Activate & install","認証して導入","인증 및 설치"),()=>Start(true));Primary(submit);
        refresh=ButtonFor(L("刷新授权","Refresh license","認証を更新","인증 갱신"),()=>Start(false));
        done=ButtonFor(L("关闭","Close","閉じる","닫기"),Close);
        privacy=LabelFor(L("只发送激活码校验值、随机设备公钥和版本信息。聊天内容留在本机。激活后下载对应版本的签名组件。",
            "Activation sends a code digest, a random device public key and version details. Chats stay local. A signed component downloads for this edition.",
            "認証にはコードの照合値、端末用の公開鍵、版情報を送信します。会話は端末に残り、署名済みの該当版を取得します。",
            "코드 확인값, 임의 기기 공개 키와 버전 정보만 전송합니다. 대화는 기기에 유지하며 해당 버전의 서명된 구성 요소를 받습니다."));
        privacy.Font=small;privacy.ForeColor=muted;privacy.BackColor=BackColor;
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
        AcceptButton=submit;
        Resize+=(s,e)=>LayoutFields();LayoutFields();Render("");
    }
    void LayoutFields()
    {
        Place(title,24,12,W-236,42);Place(edition,W-204,16,180,32);
        Place(state,24,66,W-48,56);Place(note,24,129,W-48,58);
        if(compact){Place(privacy,24,193,W-48,57);Place(refresh,24,H-54,180,36);Place(done,W-150,H-54,126,36);return;}
        Place(code,24,193,W-48,32);
        Place(submit,24,237,(W-60)/2,42);Place(refresh,36+(W-60)/2,237,(W-60)/2,42);
        Place(privacy,24,288,W-48,57);Place(done,W-150,H-52,126,36);
    }
    static string Failure(string kind)
    {
        switch(kind)
        {
            case "format":case "invalid":return L("请核对 MR2 激活码和系统时间。","Check your MR2 code and system clock.","MR2 コードと時刻を確認してください。","MR2 코드와 시스템 시간을 확인하세요.");
            case "frozen":return L("授权已冻结，请联系签发人。","License frozen. Contact the issuer.","認証は一時停止中です。発行者にご連絡ください。","인증이 일시 정지되었습니다. 발급자에게 문의하세요.");
            case "blocked":return L("激活码已停用。","This code has been revoked.","コードは無効です。","코드가 해지되었습니다.");
            case "expired":return L("授权已到期。","License expired.","有効期限が切れました。","인증 기간이 만료되었습니다.");
            case "unbound":return L("本机已解绑，请重新激活。","Device unbound. Activate again.","端末の登録が解除されました。再認証してください。","기기 연결이 해제됐습니다. 다시 인증하세요.");
            case "limit":return L("设备已满，请先解绑旧设备。","Device limit reached. Unbind an old device first.","端末の上限です。以前の登録を解除してください。","기기 한도입니다. 기존 기기를 해제하세요.");
            case "trial":return L("此设备已使用过试用码。","This device already used a trial.","この端末では試用済みです。","이 기기는 체험판을 사용했습니다.");
            case "rate":case "busy":return L("稍后再试。","Try again shortly.","しばらくして再試行してください。","잠시 후 다시 시도하세요.");
            case "unavailable":case "package":return L("此版组件未就绪或验证未通过，请稍后刷新。","Component missing or unverified. Refresh later.","取得または検証に失敗しました。後で更新してください。","구성 요소를 확인하지 못했습니다. 나중에 갱신하세요.");
            default:return L("未能完成校验，请检查网络与系统时间后重试。","Check the connection and system clock, then retry.","通信環境と時刻を確認し、再試行してください。","네트워크와 시스템 시간을 확인한 뒤 다시 시도하세요.");
        }
    }
    static string Plan(string key)
    {
        if(key=="trial")return L("试用","Trial","体験版","체험판");
        if(key=="month")return L("30 天","30 days","30 日","30일");
        if(key=="year")return L("365 天","365 days","365 日","365일");
        return L("永久","Lifetime","無期限","영구");
    }
    void Render(string failure)
    {
        var g=LicenseClient.Current();
        bool active=g!=null&&g.Valid,owner=active&&g.Owner,ready=active&&ComponentStore.Available(ProAccess.Version,ProAccess.Channel);
        state.Text=active?"Pro  ·  "+Plan(g.Plan)+(g.End>0?"  ·  "+DateTimeOffset.FromUnixTimeSeconds(g.End).ToLocalTime().ToString("yyyy-MM-dd HH:mm"):""):"MewRelay Free";
        state.ForeColor=active?accent:ink;
        if(String.IsNullOrEmpty(failure)&&g!=null&&g.Denied!="")failure=g.Denied;
        note.ForeColor=failure==""?muted:warning;
        note.Text=failure!=""?Failure(failure):
            ready&&!ProAccess.Active?L("安装完成。任务结束后完全退出喵传和联动的 Codex，再按原入口重开。","Installed. After tasks finish, exit MewRelay and linked Codex, then reopen from the usual shortcut.","導入完了。作業後に本アプリと連携中の Codex を終了し、再起動してください。","설치 완료. 작업 후 앱과 연동된 Codex를 종료하고 다시 여세요."):
            owner&&ready?L("本机永久授权已验证。无需联网续期。","This PC has a permanent offline license.","この端末は無期限のオフライン認証済みです。","이 기기는 영구 오프라인 인증 상태입니다."):
            active&&!ready?L("已激活。点「刷新授权」安装本版组件。","Activated. Refresh to install the component.","認証済み。更新してこの版を導入できます。","인증 완료. 갱신을 눌러 구성 요소를 설치하세요."):
            active?L("下次离线校验截止","Offline access until","オフライン期限","오프라인 사용 기한")+"  "+DateTimeOffset.FromUnixTimeSeconds(g.Until).ToLocalTime().ToString("yyyy-MM-dd HH:mm"):
            g!=null?L("请联网刷新，或输入新激活码。","Refresh online or enter another code.","オンラインで更新するか、新しいコードを入力してください。","온라인으로 갱신하거나 새 코드를 입력하세요."):
            L("输入 MR2 开头的激活码。一次激活可用于同一台电脑上的普通版与选装后台版。","Enter your MR2 code. One activation covers both editions on this Windows profile.","MR2 で始まるコードを入力します。同じ Windows ユーザーの両版で利用できます。","MR2로 시작하는 코드를 입력하세요. 같은 Windows 사용자라면 두 버전 모두 사용 가능합니다.");
        code.Enabled=!owner&&!busy;submit.Enabled=code.Enabled&&code.Text.Trim().Length>0;
        refresh.Enabled=!busy&&g!=null&&(!owner||!ready);
        if(owner){compact=true;code.Visible=false;submit.Visible=false;refresh.Visible=!ready;MinimumSize=SizeFromClientSize(new Size(D(506),D(310)));ClientSize=new Size(ClientSize.Width,D(312));LayoutFields();privacy.Text=L("设备签名与授权分开保存。仅此 Windows 用户可以使用该本机授权。","This offline license is bound to the current Windows profile.","このライセンスは現在の Windows ユーザー専用です。","현재 Windows 사용자에게만 바인딩된 라이선스입니다.");}
    }
    async void Start(bool fresh)
    {
        if(busy)return;
        string input=fresh?code.Text.Trim():"";
        if(fresh&&input.Length==0)return;
        busy=true;code.Enabled=submit.Enabled=refresh.Enabled=false;
        note.ForeColor=muted;note.Text=L("正在验证签名和安装组件…","Verifying signatures and installing…","署名の検証と導入中…","서명 확인 및 설치 중…");
        string failure="";
        try
        {
#if !RELAY_TESTS
            await Task.Run(()=>LicenseClient.Update(input,ProAccess.Version,ProAccess.Channel,false));
#else
            await Task.Yield();
#endif
        }
        catch(LicenseError ex){failure=ex.Message;}catch{failure="network";}
        finally{input="";busy=false;ProAccess.Recheck();}
        if(IsDisposed||Disposing)return;
        code.Clear();Render(failure);
    }
    protected override void Dispose(bool disposing)
    {if(disposing&&mono!=null)mono.Dispose();base.Dispose(disposing);}
}
