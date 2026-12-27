using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading;

[DataContract]
sealed class ReadPosition
{
    [DataMember] internal string Key,Turn;
    [DataMember] internal long Ord,Through;
    [DataMember] internal float Offset;
    internal static string Identity(ChatRef row)
    {
        return row==null || String.IsNullOrEmpty(row.Id) || String.IsNullOrEmpty(row.Workspace) || String.IsNullOrEmpty(row.Owner)?
            "":Library.Hash("reading-v1|"+row.Owner+"|"+Library.Source(row));
    }
    internal static ReadPosition At(ChatRef row,MiniHistory.Round point,float offset,long stamp)
    {
        if(Identity(row)=="" || point==null || String.IsNullOrEmpty(point.Id))return null;
        return new ReadPosition{Key=Identity(row),Ord=point.Ord,Turn=Library.Hash(point.Id),Offset=Math.Max(0,offset),Through=stamp};
    }
    internal string Resolve(TipStore db,ChatRef row)
    {
        if(!ProAccess.Active || Preferences.Privacy || Key!=Identity(row))return "";
        var result=db.Query("SELECT turn_id FROM thread_turns WHERE thread_id=? AND rollout_ordinal=CAST(? AS INTEGER) LIMIT 2",
            row.Id,Ord.ToString(CultureInfo.InvariantCulture));
        return result.Count==1 && Library.Hash(result[0][0])==Turn?result[0][0]:"";
    }
    internal static long Now {get{return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}}
    internal static string When(long ms)
    {
        return ms>0 && ms<253402300800000L?DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime().ToString("MM/dd HH:mm"):"—";
    }
}

sealed class ReviewEvent
{
    internal ChatRef Chat;
    internal string Turn="",Kind="",Title="",Key="",Id="",Item="",MovedTo="";
    internal long At;
    internal bool Running;
}

sealed class SinceView
{
    internal ReadPosition Last;
    internal string Resume="";
    internal bool Partial;
    internal int Files,Errors,Questions,Messages;
    internal readonly List<ReviewEvent> Rows=new List<ReviewEvent>();
    internal string Caption
    {
        get
        {
            var bits=new List<string>();
            if(Files>0)bits.Add(Ux.L("改动","Files","変更","파일")+" "+Files);
            if(Errors>0)bits.Add(Ux.L("失败","Failed","失敗","실패")+" "+Errors);
            if(Questions>0)bits.Add(Ux.L("待答","Pending","待ち","대기")+" "+Questions);
            if(Messages>0 && bits.Count==0)bits.Add(Ux.L("新消息","New","新着","새 메시지")+" "+Messages);
            if(bits.Count==0)bits.Add(Ux.L("上次读到","Resume","続き","이어서 보기")+" "+ReadPosition.When(Last==null?0:Last.Through));
            return String.Join(" · ",bits)+(Partial?" +":"")+"  ›";
        }
    }
    static readonly Regex test=new Regex(@"(?:^|[ /\\.""'-])(?:test|tests|pytest|vitest|jest|build|check|lint|测试|构建)(?:$|[ .""'/\\-])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(70));
    internal static SinceView Read(TipStore db,ChatRef row,ReadPosition marker,TaskEntry task=null,CancellationToken token=default(CancellationToken))
    {
        if(marker==null || !ProAccess.Active || Preferences.Privacy || ReadPosition.Identity(row)!=marker.Key || marker.Through<=0)return null;
        var result=new SinceView{Last=marker,Resume=marker.Resolve(db,row)};
        if(result.Resume=="")result.Partial=true;
        var files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string from=marker.Through.ToString(CultureInfo.InvariantCulture);
        string moment="coalesce(nullif(completed_at_ms,0),nullif(started_at_ms,0),created_at_ms,0)";
        var items=db.Query(@"SELECT item_type,turn_id,item_id,"+moment+@",json_extract(item_json,'$.status'),
            json_extract(item_json,'$.exitCode'),CASE WHEN item_type='commandExecution' THEN substr(json_extract(item_json,'$.command'),1,1024) END,
            CASE WHEN item_type='agentMessage' THEN substr("+Transcript.Body+@",1,2048) END FROM thread_items
            WHERE thread_id=? AND "+moment+@">CAST(? AS INTEGER) AND item_type IN ('fileChange','commandExecution','agentMessage')
            AND json_valid(item_json) ORDER BY rollout_ordinal DESC LIMIT 301",row.Id,from);
        result.Partial|=items.Count>300;
        var turns=new HashSet<string>();
        foreach(var item in items.Take(300))
        {
            token.ThrowIfCancellationRequested();
            long at;
            if(!Int64.TryParse(item[3],out at) || at>ReadPosition.Now+60000){result.Partial=true;continue;}
            var entry=new ReviewEvent{Chat=row,Turn=item[1],At=at,Kind=item[0],Item=item[2]};
            if(item[0]=="fileChange" && item[4]=="completed")
            {
                var edits=ReviewIndex.Files(db,row,item[1],item[2]).ToList();
                if(edits.Count>200)result.Partial=true;
                foreach(var f in edits.Take(200))
                {
                    if(!files.Add(f.Key))continue;
                    result.Files++;
                    result.Rows.Add(f);
                }
                continue;
            }
            if(item[0]=="commandExecution" && (item[4]=="failed" || item[5]!="" && item[5]!="0") && test.IsMatch(item[6]))
            {
                entry.Title=Ux.L("检查失败","Failed check","チェック失敗","확인 실패")+
                    (item[5]!=""?" · "+Ux.L("退出码","exit","終了コード","종료 코드")+" "+BubbleInfo.Clean(item[5],10):"");
                result.Errors++;
            }
            else if(item[0]=="agentMessage" && Transcript.Visible(item[7])!="")
            {
                result.Messages++;
                if(!turns.Add(item[1]))continue;
                entry.Title=BubbleInfo.Clean(Transcript.Visible(item[7]),88);
            }
            else continue;
            result.Rows.Add(entry);
        }
        if(task!=null && task.Waiting && task.Row.Id==row.Id)
        {
            result.Questions=1;
            result.Rows.Insert(0,new ReviewEvent{Chat=row,Turn=task.Row.Turn,Kind="question",Title=task.Badge+" · "+BubbleInfo.Clean(Transcript.Redact(task.Pending.Text),110)});
        }
        return result;
    }
}

static class ReviewIndex
{
    internal static string FileIdentity(ChatRef row,string path)
    {
        if(String.IsNullOrWhiteSpace(path))return "";
        var key=Change.Identity(row.Folder,path);
        return key==""?Library.Hash(Library.Source(row)+"\n"+path):key;
    }
    internal static IEnumerable<ReviewEvent> Files(TipStore db,ChatRef row,string turn="",string id="",int limit=201)
    {
        if(Preferences.Privacy || !ProAccess.Active)yield break;
        var rows=db.Query(@"SELECT i.turn_id,i.item_id,coalesce(nullif(i.completed_at_ms,0),i.created_at_ms),
            json_extract(i.item_json,'$.status'),c.key,json_extract(c.value,'$.path'),
            coalesce(json_extract(c.value,'$.kind.move_path'),json_extract(c.value,'$.kind.movePath'))
            FROM thread_items i, json_each(i.item_json,'$.changes') c
            WHERE i.thread_id=?1 AND i.item_type='fileChange' AND json_valid(i.item_json) AND c.type='object'
            AND (?2='' OR (i.turn_id=?2 AND i.item_id=?3)) AND json_extract(i.item_json,'$.status') IN ('completed','inProgress')
            ORDER BY i.rollout_ordinal DESC,c.key LIMIT CAST(?4 AS INTEGER)",row.Id,turn,id,Math.Max(1,limit).ToString(CultureInfo.InvariantCulture));
        foreach(var r in rows)
        {
            long stamp;Int64.TryParse(r[2],out stamp);
            var leaf=ActivityFeed.Leaf(r[5]);
            if(leaf=="")continue;
            var name=leaf;
            if(r[6]!="" && ActivityFeed.Leaf(r[6])!="")name+=" → "+ActivityFeed.Leaf(r[6]);
            string key=FileIdentity(row,r[5]);
            yield return new ReviewEvent{Chat=row,Turn=r[0],Item=r[1],Id=r[4],Title=name,Key=key,MovedTo=FileIdentity(row,r[6]),Kind="fileChange",At=stamp,
                Running=r[3]=="inProgress" && row.Turn==r[0] && row.State=="inProgress"};
        }
    }
    // This explicit details action reads only the named recorded edit, never the live file.
    internal static string Details(ReviewEvent e,bool allow)
    {
        if(!ProAccess.Active || e==null || e.Kind!="fileChange" || Preferences.Privacy || !Catalog.Valid(e.Chat,allow))return "";
        using(var db=new TipStore(ClientFiles.History))
        {
            var f=db.Query(@"SELECT json_extract(c.value,'$.path'),substr(json_extract(c.value,'$.diff'),1,8096)
                FROM thread_items i,json_each(i.item_json,'$.changes') c WHERE i.thread_id=? AND i.turn_id=? AND i.item_id=?
                AND CAST(c.key AS TEXT)=? AND i.item_type='fileChange' AND json_valid(i.item_json) LIMIT 2",e.Chat.Id,e.Turn,e.Item,e.Id);
            if(f.Count!=1 || Preferences.Privacy || !Catalog.Valid(e.Chat,allow))return "";
            var k=FileIdentity(e.Chat,f[0][0]);
            if(k!=e.Key)return "";
            return Transcript.Redact(f[0][0]+"\r\n\r\n"+f[0][1]+(f[0][1].Length>=8096?"\r\n…":""));
        }
    }

    internal static List<ReviewEvent> Children(TipStore db,ChatRef row)
    {
        var known=new Dictionary<string,ReviewEvent>();
        if(!ProAccess.Active || Preferences.Privacy)return known.Values.ToList();
        // Only explicit, self-identified parent calls with a receiver and a reported state.
        var a=db.Query(@"SELECT i.turn_id,i.item_id,coalesce(i.completed_at_ms,i.created_at_ms),
            recv.value,coalesce(json_extract(st.value,'$.status.type'),json_extract(st.value,'$.status'),json_extract(st.value,'$.type'))
            FROM thread_items i,json_each(i.item_json,'$.receiverThreadIds') recv, json_each(i.item_json,'$.agentsStates') st
            WHERE i.thread_id=?1 AND i.item_type='collabAgentToolCall' AND json_valid(i.item_json)
            AND json_extract(i.item_json,'$.senderThreadId')=?1 AND recv.type='text' AND st.type='object' AND st.key=recv.value
            ORDER BY i.rollout_ordinal DESC LIMIT 256",row.Id);
        foreach(var r in a)
        {
            Guid id;long stamp;
            if(!Guid.TryParseExact(r[3],"D",out id) || id==Guid.Empty || r[3]==row.Id || known.ContainsKey(r[3]))continue;
            if(!Int64.TryParse(r[2],out stamp))stamp=0;
            bool running=r[4]=="running" && row.State=="inProgress" && row.Turn==r[0] && Math.Abs((double)ReadPosition.Now-stamp)<=900000;
            string state=running?Ui.T("进行中","Running"):r[4]=="completed"?Ui.T("已完成","Done"):
                r[4]=="errored"||r[4]=="failed"?Ui.T("失败","Failed"):r[4]=="shutdown"?Ui.T("已暂停","Paused"):
                Ux.L("待核实","Unconfirmed","未確認","미확인");
            known.Add(r[3],new ReviewEvent{Chat=row,Turn=r[0],Item=r[1],Kind="child",Title="…"+r[3].Substring(30)+" · "+state,Running=running,At=stamp});
        }
        return known.Values.OrderByDescending(v=>v.At).ToList();
    }
}
