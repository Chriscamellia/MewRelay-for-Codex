using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

static class WorkMenu
{
    internal static readonly string[] Ids={"focus","changes","outbox","handoff","files","quota","connection"};
    internal static string Name(string id)
    {
        switch(id)
        {
            case "focus":return Ux.L("待我处理","Attention","要対応","처리 대기");
            case "outbox":return Ux.L("发送记录","Outbox","送信記録","전송 기록");
            case "changes":return Ux.L("离开后","Changes","前回以降","이후 변경");
            case "handoff":return Ux.L("准备换号","Handoff","引き継ぎ","계정 변경");
            case "files":return Ux.L("文件与子任务","Files & tasks","変更と子タスク","파일 및 작업");
            case "quota":return Ux.L("额度","Usage","利用上限","사용량");
            case "connection":return Ux.L("连接与更新","Connections","接続と更新","연결 및 업데이트");
            case "demo":return Ux.L("试一次中转","Try a handoff","転送を体験","전달 체험");
            default:return "MewRelay";
        }
    }
    internal static string Hint(string id)
    {
        switch(id)
        {
            case "focus":return Ux.L("优先看待答问题，查看任务依据或稍后提醒。","See pending questions first, inspect task status or snooze.","未回答の質問、状態の根拠、再通知。","대기 질문과 작업 상태를 보고 알림을 미룹니다.");
            case "changes":return Ux.L("按上次阅读位置查看新回复、文件和失败的检查。","Resume where you left off. Inspect replies, edits and failed checks.","前回の続きを読み、変更と失敗を確認。","이전 위치에서 응답, 파일 변경 및 실패를 확인합니다.");
            case "outbox":return Ux.L("查回执、找回未发草稿。只在本次运行保留，最长一小时。","Check receipts or recover drafts. In memory for up to one hour.","送信状況と下書きを最大1時間メモリに保持。","최대 1시간 동안 메모리에서 전송 결과와 초안을 확인합니다.");
            case "handoff":return Ux.L("勾选聊天生成交接。只写入暂存架，自己切换账号。","Select chats for a staged draft. Switch accounts yourself.","選んだ会話を下書きへ。アカウントは自分で切り替え。","선택한 채팅을 초안으로 준비하고 직접 계정을 전환하세요.");
            case "files":return Ux.L("按文件查找聊天，查看同一文件的改动和已记录的子任务。","Find work by file. Inspect overlapping edits and reported subtasks.","ファイル別に変更と子タスクを確認。","파일별 변경과 보고된 하위 작업을 확인하세요.");
            case "quota":return Ux.L("按需查询当前登录的额度，不会切号或自动重试。","Check current limits on demand. No switch or automatic retry.","現在の利用制限を確認。自動再送やアカウント変更はしません。","현재 계정의 사용량을 확인합니다. 자동 전환이나 재시도는 없습니다.");
            case "demo":return Ux.L("用两条虚构聊天练习两次拖动和回答问题，无需登录。","Practice both drags and a reply with fictional chats. No login.","架空の会話で転送と回答を練習。ログイン不要。","로그인 없이 가상 채팅으로 두 번의 드래그와 답변을 연습합니다.");
            default:return Ux.L("查看预览、任务信号、后台联动和本版本更新。","Check previews, task signals, the background link and this edition's updates.","プレビュー、実行状況、連携、更新を確認。","미리보기, 작업 신호, 연동 및 현재 버전 업데이트를 확인합니다.");
        }
    }
    internal static string ActiveLabel
    {
        get{return ProAccess.Active?"Pro":"Pro · "+Ux.L("需激活","Locked","要認証","인증 필요");}
    }
}

partial class Relay
{
    WorkPanel work;
    internal void Work(string page,ChatRef focus=null,string fileKey="")
    {
        if(!WorkMenu.Ids.Contains(page) || Preferences.Privacy || IsDisposed || Locked)return;
        if(page!="connection" && !ProAccess.Require(Dark))return;
        if(work==null || work.IsDisposed)work=new WorkPanel(this);
        work.SelectPage(page,focus,fileKey);
        ShowRequestedTool(work);
    }
    void AddWorkFeatures(FeatureSet set)
    {
        foreach(string k in WorkMenu.Ids)
        {
            var id=k;
            var group=id=="handoff"?Section.Transfer:id=="connection" || id=="quota"?Section.General:
                id=="changes" || id=="files"?Section.Preview:Section.Alerts;
            var feature=set.Add(group,id,WorkMenu.Name(id),WorkMenu.Hint(id),"Pro "+id+" "+WorkMenu.Name(id),()=>Work(id));
            Require(feature,PrivateReason,"privacy");
            feature.Shortcut=true;
            if(id!="connection")feature.Count=()=>WorkMenu.ActiveLabel;
            else {feature.Count=()=>Diagnostics.Version.ToString(3);feature.Detail=ConnectionSummary;}
        }
        set.Add(Section.General,"demo",WorkMenu.Name("demo"),WorkMenu.Hint("demo"),
            "入门 练习 开始 演示 教程 demo tutorial",ShowDemo).Shortcut=true;
        set.Add(Section.Privacy,"clearpositions",Ux.L("清空阅读位置","Clear reading positions","読書位置を削除","읽기 위치 삭제"),
            Ux.L("保留聊天、收藏和中转进度。","Keeps chats, favorites and transfer progress.","会話、お気に入り、転送履歴を保持。","채팅, 즐겨찾기 및 전달 기록은 유지됩니다."),
            "阅读位置 reading clear",()=>{
                if(Confirm(Ux.L("清空固定预览的阅读位置？","Clear all pinned reading positions?","固定プレビューの位置をすべて削除？","고정 미리보기 읽기 위치를 모두 삭제할까요?")) &&
                    !Library.ClearPositions())RecordError();
            }).Warn=true;
    }
    internal string ConnectionSummary()
    {
        string preview=Preferences.Privacy?Ui.T("隐私模式","Privacy mode"):
            tips!=null && tips.HoverEnabled?Ux.L("预览已开","Previews on","プレビュー有効","미리보기 켜짐"):
            Ux.L("预览已关","Previews off","プレビュー無効","미리보기 꺼짐");
        var link=Edition.Background?(Edition.Linked?Ux.L("后台已连接","Linked","連携中","연결됨"):
            Ux.L("后台未连接","Offline","未接続","연결 안 됨")):Ux.L("普通版","Standard","通常版","일반판");
        return preview+" · "+link+" · "+TaskIndex.SignalLabel+DeferredMark.Label;
    }
    internal void PinWork(BubbleInfo data,bool compose,Envelope letter=null)
    {
        if(!Ready || !ProAccess.Active || data==null || data.Reference==null || !Catalog.Valid(data.Reference,MayReadLocal))return;
        pins.Add(data);
        if(!compose)return;
        var card=pins.Find(data);
        if(card==null || !card.Visible)return;
        WritePrompt(data.OwnerKey,data.ChatId,card);
        if(letter==null)return;
        InlineComposer editor;
        if(!editors.TryGetValue(data.OwnerKey+"/"+data.ChatId,out editor) || !editor.Recover(letter))
            throw new InvalidOperationException(Ux.L("已有草稿或问题已变，未覆盖。","Draft or question changed. Nothing overwritten.","下書きや質問が変わったため上書きしません。","초안 또는 질문 변경. 덮어쓰지 않았습니다."));
    }
}
