using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

internal static class Ux
{
    // Four explicit variants for new copy. Traditional Chinese follows the existing locale converter.
    public static string L(string zh,string en,string ja,string ko)
    {return Locale.Code=="ja"?ja:Locale.Code=="ko"?ko:Ui.T(zh,en);}
}

internal static class ProAccess
{
    static readonly object gate=new object();
#if RELAY_TESTS
    internal static bool Scenario=true;
    static readonly ActivationStore store=new ActivationStore(Path.Combine(Path.GetTempPath(),"mewrelay-lab-"+Guid.NewGuid().ToString("N")));
#else
    static readonly ActivationStore store=new ActivationStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".mewrelay"));
    static DateTime next;
    static bool allowed;
#endif
    public static bool Active
    {
        get
        {
#if RELAY_TESTS
            return Scenario;
#else
            lock(gate){
                if(DateTime.UtcNow>=next) {allowed=store.Active(); next=DateTime.UtcNow.AddSeconds(3);}
                return allowed;
            }
#endif
        }
    }
    internal static bool Recheck()
    {
#if RELAY_TESTS
        return Scenario;
#else
        lock(gate){next=DateTime.MinValue;return Active;}
#endif
    }
    internal static string Locked {get{return Ux.L("需激活 Pro","Activate Pro","Pro を有効化","Pro 활성화");}}
    internal static string Caption {get{return Ux.L("离线激活","Offline activation","オフライン認証","오프라인 인증");}}
    internal static bool Require(bool dark=false)
    {
        if(Active) return true;
        Show(dark);
        return Active;
    }
    internal static void Show(bool dark=false)
    {
        lock(gate)
        {
            if(open) return;
            open=true;
        }
        try {using(var f=new ActivationWindow(dark,store)) f.ShowDialog();}
        finally {lock(gate)open=false;}
    }
    static bool open;
}

internal sealed class ActivationWindow:Surface
{
    readonly Label title,copy,status,about;
    readonly TextBox value;
    readonly Font deviceFont;
    readonly Button load,done;
    readonly ActivationStore store;
    internal ActivationWindow(bool dark,ActivationStore source):base(dark,ProAccess.Caption,550,346,466,342)
    {
        store=source;
        title=LabelFor("MewRelay Pro");title.Font=heading;
        about=LabelFor(Ux.L("普通版基础功能与故障修复免费。高级功能和选装版后台收发需要授权。只把下方设备码发给发布者，再导入对方签发的文件。",
            "Basic tools and fixes are free. Pro unlocks advanced tools and optional background replies. Give the publisher only this device code, then import their file.",
            "基本機能と修正は無料です。高度な機能とバックグラウンド返信には認証が必要です。発行者にデバイスコードだけを伝え、受け取ったファイルを読み込みます。",
            "기본 기능과 오류 수정은 무료입니다. 고급 기능과 백그라운드 답장은 인증이 필요합니다. 발급자에게 기기 코드만 전달하고 발급된 파일을 가져오세요."));
        copy=LabelFor(Ux.L("本 Windows 用户的设备码 · 选中后可按 Ctrl+C","Windows profile code · Select and press Ctrl+C","端末コード · 選択して Ctrl+C","기기 코드 · 선택 후 Ctrl+C"));
        deviceFont=new Font(FontFamily.GenericMonospace,D(16),FontStyle.Regular,GraphicsUnit.Pixel);
        value=Attach(new TextBox{ReadOnly=true,BorderStyle=BorderStyle.FixedSingle,AccessibleName=copy.Text,Font=deviceFont});
        status=LabelFor("");status.ForeColor=accent;
        title.BackColor=about.BackColor=copy.BackColor=status.BackColor=BackColor;
        copy.ForeColor=muted;
        load=ButtonFor(Ux.L("导入授权文件","Import license","ライセンスを読込","인증 파일 가져오기"),Import);
        Primary(load);
        done=ButtonFor(Ux.L("关闭","Close","閉じる","닫기"),Close);
        Resize+=(s,e)=>Arrange();Arrange();
        try {
            var code=source.Code(true);
            value.Text=code.Substring(0,8)+"-"+code.Substring(8,8)+"-"+code.Substring(16,8)+"-"+code.Substring(24);
            value.SelectAll();
            RefreshState();
        }catch{load.Enabled=false;status.Text=Ux.L("无法读取设备码，请核对 Windows 用户。","Check access to this Windows profile.","端末コードを確認できません。","기기 코드를 읽지 못했습니다.");}
    }
    void RefreshState()
    {
        bool ok=ProAccess.Recheck();
        status.ForeColor=ok?accent:muted;
        status.Text=ok?Ux.L("Pro 已激活 · 两个版本通用","Pro active · Both editions","Pro 有効 · 両エディション共通","Pro 활성화 · 두 버전 공용"):
            Ux.L("未激活 · 无需登录，离线验证","Free tools · No sign-in or network required","未認証 · ログイン不要","미인증 · 로그인 불필요");
    }
    void Arrange()
    {
        Place(title,24,18,W-48,36);Place(about,24,54,W-48,84);
        Place(copy,24,143,W-48,30);Place(value,24,177,W-48,34);
        Place(status,24,219,W-48,H-293);Place(done,W-305,H-59,95,37);Place(load,W-199,H-59,175,37);
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing && deviceFont!=null)deviceFont.Dispose();
        base.Dispose(disposing);
    }
    void Import()
    {
        using(var d=new OpenFileDialog{Filter="MewRelay Pro (*.mewlicense)|*.mewlicense",Multiselect=false,CheckFileExists=true}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            if(store.Import(d.FileName)){RefreshState();return;}
            status.ForeColor=warning;
            status.Text=Ux.L("授权文件无效或设备码不匹配，未更改已有授权。","Invalid file or device code. Existing license unchanged.","ファイルまたは端末コードが無効です。変更はありません。","파일 또는 기기 코드가 잘못되었습니다. 기존 인증은 유지됩니다.");
        }
    }
}
