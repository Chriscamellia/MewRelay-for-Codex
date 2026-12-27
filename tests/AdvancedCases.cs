using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

static partial class Suite
{
    static void AdvancedCases()
    {
        var saved=Preferences.TestSettings;
        bool prior=Preferences.Privacy,locked=ProAccess.Scenario;
        try
        {
            Preferences.TestSettings=new Dictionary<string,object>();
            Preferences.Privacy=false;ProAccess.Scenario=true;
            using(var p=new Profile())
            {
                var owner=ChatData.Owner();
                var target=PromptTarget.Resolve(owner,p.Id,false);
                var row=target.Row;
                var watch=new Stopwatch();
                var timings=new List<double>();
                for(int i=0;i<=35;i++)
                {
                    watch.Restart();
                    var hit=ChatData.Hover(Profile.Example,false,false,true);
                    watch.Stop();
                    if(hit==null || hit.ChatId!=row.Id)throw new InvalidDataException("Hover identity changed.");
                    if(i>0)timings.Add(watch.Elapsed.TotalMilliseconds);
                }
                timings.Sort();
                Console.WriteLine("Synthetic hot hover n=35 median={0:0.0}ms p95={1:0.0}ms",timings[17],timings[33]);
                var no=CancellationToken.None;
                var json=new JavaScriptSerializer();
                var to=Catalog.List(true,owner).Single(c=>c.Id==p.OtherId);
                string brief=RelayDraft.Read(row,ShareKind.Handoff,false).Text;
                Expect(brief.Contains("[#1 · ") && brief.Contains("[#11 · ") && !brief.Contains("NO_DISPLAY"),"source turns and times in excerpts");
                Expect(TargetPicker.Preview(row,false).Contains("Background update") && !TargetPicker.Preview(row,false).Contains("NEVER_SHOW"),"last visible message, never tool details");
                Expect(RelayDraft.Read(row,ShareKind.Markdown,true,to).Restricted,"foreign destination restricts entire transfer");
                Expect(Destination.Key(row,to)!=Destination.Key(to,row),"checkpoints are directional");
                bool more;
                var summary=WorkRows.Load("handoff",owner,false,null,75,no,out more);
                var all=WorkRows.Load("handoff",owner,false,null,75,no,out more,true);
                Expect(all.Count>summary.Count && all.All(x=>x.Chat.Id!=p.OtherId),"include finished does not widen local access");
                var chosen=all.Where(x=>x.Chat.Id==p.Id).ToList();
                var picked=WorkPanel.BuildHandoff(chosen,false);
                Expect(picked.Source.Id==p.Id && !picked.Text.Contains("Other workspace"),"stage selected sources only");

                var mark=new ReadPosition{Key=ReadPosition.Identity(row),Ord=10,Turn=Library.Hash("r10"),Offset=17,Through=p.Now-14000};
                Expect(Library.Remember(mark),"save reading anchor");
                Library.Reload();
                Expect(Library.Position(row).Offset==17 && Library.Position(to)==null,"encrypted anchor survives reopening but is thread scoped");
                var entry=TaskIndex.Read(owner,false,false).Single(x=>x.Row.Id==p.Id);
                using(var db=new TipStore(ClientFiles.History))
                {
                    var past=SinceView.Read(db,row,mark,entry);
                    Expect(past.Resume=="r10" && past.Files==1 && past.Errors==1 && past.Messages==1 && !past.Partial,"what changed since last reading");
                    Expect(!past.Caption.Contains("NO_DISPLAY") && !past.Rows.Any(x=>x.Title.Contains("NEVER_SHOW")),"no commands or file diffs in reading summary");
                    var file=past.Rows.Single(x=>x.Kind=="fileChange");
                    Expect(ReviewIndex.Details(file,false).Contains("NEVER_SHOW"),"only explicit file detail reads the recorded diff");
                    file.Key="different";
                    Expect(ReviewIndex.Details(file,false)=="","refuse replaced edit");
                }
                Expect(Library.ClearMarks() && Library.Position(row)!=null,"clearing transfer progress leaves reading position");
                Expect(Library.ClearPositions() && Library.Position(row)==null,"clear reading positions independently");

                var sub=Guid.NewGuid().ToString("D");
                Func<string,string> child=id=>json.Serialize(new{senderThreadId=id,receiverThreadIds=new[]{sub},
                    agentsStates=new Dictionary<string,object>{{sub,new{status="running"}}}});
                p.Item("collabAgentToolCall",28,child(p.OtherId),p.Now);
                using(var db=new TipStore(ClientFiles.History))
                    Expect(ReviewIndex.Children(db,row).Count==0,"a different sender is never linked");
                p.Item("collabAgentToolCall",29,child(p.Id),p.Now);
                p.Item("collabAgentToolCall",30,child(p.Id),p.Now);
                using(var db=new TipStore(ClientFiles.History))
                    Expect(ReviewIndex.Children(db,row).Single().Running,"a repeated child is counted once");
                p.Item("collabAgentToolCall",31,child(p.Id).Replace("running","completed"),p.Now);
                using(var db=new TipStore(ClientFiles.History))
                    Expect(!ReviewIndex.Children(db,row).Single().Running,"the latest child status wins");

                string win=@"C:\Fictional\Workbench\中文\Folder\Report.cs";
                string otherPath=@"D:\Fictional\Workbench\中文\Folder\Report.cs";
                p.Item("fileChange",32,json.Serialize(new{status="completed",changes=new[]{new{path=otherPath}}}),p.Now);
                p.Item("fileChange",33,json.Serialize(new{status="completed",changes=new[]{new{path=@"C:\Fictional\Before.cs",kind=new{movePath=win}}}}),p.Now);
                var key=ReviewIndex.FileIdentity(row,win);
                var related=WorkRows.Load("files",owner,false,row,75,no,out more,false,key);
                Expect(related.Count==1 && related[0].Group==key && related[0].Evidence.Item=="item33","follow a rename without mixing the same leaf on a different drive");
                p.Item("fileChange",34,json.Serialize(new{status="completed",changes=new[]{new{path=win}}}),p.Now);
                p.Item("agentMessage",35,json.Serialize(new{text=win}),p.Now);
                Expect(QuickFind.Scan(owner,false,FindKind.File,win,no,false,0).Hits.Single().Text=="Report.cs","match full Windows path but show leaf name");
                Expect(QuickFind.Scan(owner,false,FindKind.Reply,win,no,false,0).Hits.Single().Turn=="r11","quoted separators decoded before matching");
                for(int i=0;i<16;i++)
                    p.Item("agentMessage",40+i,i%2==1?"{\"text\":\"\\u6817\\u5b50 "+i+"\"}":json.Serialize(new{text="栗子 "+i}),p.Now);
                var fast=QuickFind.Scan(owner,false,FindKind.All,"栗子",no,false,0);
                Expect(fast.Hits.Count==3 && fast.Limited,"fast all states three samples only");
                var exact=QuickFind.Scan(owner,false,FindKind.Reply,"栗子",no,true,0);
                var oneChat=QuickFind.Scan(owner,false,FindKind.Reply,"栗子",no,true,0,row);
                Expect(oneChat.Total==1 && oneChat.Hits.Count==16 && oneChat.Hits.All(h=>h.Row.Id==row.Id),"verify this chat only");
                Expect(QuickFind.Scan(owner,false,FindKind.Reply,"",no,true,0,to).Total==0,"per-chat verification never includes disallowed rows");
                Expect(exact.Hits.Count==16 && exact.Read==exact.Total && !exact.More && !exact.Limited && exact.Hits.All(x=>x.Turn=="r11"),"complete search finds both Chinese encodings");
                Expect(QuickFind.Scan(owner,false,FindKind.Reply,"栗子",no,true,12).Hits.Count==4,"verify continuation honors offset");
                bool stopped=false;
                try { QuickFind.Scan(owner,false,FindKind.Reply,"栗子",new CancellationToken(true),true,0); }
                catch(OperationCanceledException){stopped=true;}
                Expect(stopped,"deep scan can stop");
                p.Item("agentMessage",60,@"{""text"":""NOT_PUBLIC"",""questions"":[{""isSecret"":true,""title"":""NOT_PUBLIC""}]}",p.Now);
                Expect(QuickFind.Scan(owner,false,FindKind.Reply,"NOT_PUBLIC",no,true,0).Hits.Count==0 &&
                    !RelayDraft.Read(row,ShareKind.Markdown,false).Text.Contains("NOT_PUBLIC"),"secret questions are not search results or handoffs");
                using(var db=new TipStore(ClientFiles.History))
                    Expect(ChatData.Pending(db,new[]{p.Id,row.Title},"r11")==null,"secret prompts never appear in alerts");
                p.Item("agentMessage",61,"{\"text\":\""+new string('x',1048580)+"oversized\"}",p.Now);
                var big=QuickFind.Scan(owner,false,FindKind.Reply,"oversized",no,true,0);
                Expect(big.Long==1 && big.Hits.Count==0,"oversize content cannot look like an exhaustive search");
                p.Execute(Profile.History,"DELETE FROM thread_items WHERE item_id IN ('item60','item61')");

                var receipt=new DispatchReceipt();
                receipt.Begin(row,"fictitious-22","follow-up");
                receipt.ExpectTurn("r11");
                var sent=Outbox.Save("lab-editor",target,false,"follow-up",receipt);
                Outbox.Result(sent,PromptDispatch.Result.Steered);
                p.Item("userMessage",65,json.Serialize(new{clientUserMessageId="fictitious-22",content=new[]{new{type="text",text="follow-up"}}}),p.Now);
                Outbox.Check(sent,false);
                Expect(!sent.CanRecover && sent.Step==Envelope.Phase.Recorded && sent.Turn=="r11","verified receipt releases text");
                p.Execute(Profile.History,"UPDATE thread_turns SET status='interrupted' WHERE turn_id='r10'");
                Outbox.Check(sent,false);
                Expect(sent.Step==Envelope.Phase.Recorded,"an unrelated pause cannot change this result");
                p.Execute(Profile.History,"UPDATE thread_turns SET status='paused' WHERE turn_id='r11'");
                Outbox.Check(sent,false);
                Expect(sent.Step==Envelope.Phase.Paused,"show later pause on the exact turn");
                p.Execute(Profile.History,"UPDATE thread_turns SET status='completed' WHERE turn_id='r11'");
                p.Item("agentMessage",66,@"{""phase"":""final_answer"",""text"":""Could you choose the next step?""}",p.Now);
                var question=WorkRows.Load("focus",owner,false,null,75,no,out more).Single(r=>r.Chat.Id==p.Id);
                Expect(question.PlainQuestion && WorkPanel.RecheckTextQuestion(question),"ordinary follow-up can open the message editor without a request ID");
                p.Item("agentMessage",67,@"{""phase"":""final_answer"",""text"":""Recorded."" }",p.Now);
                Expect(!WorkPanel.RecheckTextQuestion(question),"an old question cannot be reused");
                var now=UsageReport.Seconds;
                Func<object,UsageReport> usage=x=>UsageReport.Parse(json.DeserializeObject(json.Serialize(x)),owner,now);
                var quota=usage(new{rateLimitsByLimitId=new{codex=new{limitId="codex",
                    primary=new{usedPercent=100,windowDurationMins=300,resetsAt=now+2400},
                    secondary=new{usedPercent=12,windowDurationMins=10080,resetsAt=now+160}}}});
                Expect(quota.Windows.Count==2 && quota.Due(owner,now)==now+2400,"a reset must apply to the exhausted window");
                Expect(quota.Due(owner,now+301)==0 && quota.Due("other-user",now)==0,"old or foreign results cannot schedule reminders");
                Expect(usage(new{rateLimits=new{primary=new{usedPercent=100,resetsAt=now*1000}}}).Due(owner,now)==0 &&
                    usage(new{rateLimits=new{limitId="not-codex",primary=new{usedPercent=100,resetsAt=now+120}}}).Windows.Count==0,
                    "no invented reset time or unrelated bucket");

                ProAccess.Scenario=false;
                Expect(QuickFind.Scan(owner,false,FindKind.Reply,"栗子",no,false,0).Hits.Count==12,"free search still decodes both encodings");
                bool blocked=false;
                try {QuickFind.Scan(owner,false,FindKind.Reply,"栗子",no,true,0);}catch(InvalidOperationException){blocked=true;}
                Expect(blocked && TargetPicker.Preview(row,false)=="" && !Library.Remember(mark) &&
                    WorkRows.Load("outbox",owner,false,null,75,no,out more).Count==0,"no unlocked Pro data paths in free mode");
                Expect(RelayDraft.Read(row,ShareKind.Link,false).Text==row.Link &&
                    RelayDraft.Read(row,ShareKind.Markdown,false).Text.Contains("栗子") &&
                    ChatData.Hover(Profile.Example,false,false,true).ChatId==row.Id,"ordinary transfer and hover remain usable without activation");
                ProAccess.Scenario=true;
                p.SetWorkspace("guest");
                Expect(QuickFind.Scan(owner,true,FindKind.All,"栗子",no,true,0).Hits.Count==0 && Outbox.Read(owner,true).Length==0,"account change invalidates in-flight results");
                DeferredCases(p);
            }
        }
        finally
        {
            ProAccess.Scenario=locked;Outbox.Prune("",false);Preferences.Privacy=prior;
            Preferences.TestSettings=saved;Library.Reload();
        }
    }

    static void DeferredCases(Profile profile)
    {
        string root=Path.Combine(profile.Root,"MewRelay"),folder=Path.Combine(root,"Updates");
        string ticket=Path.Combine(folder,Edition.Background?"linked.next":"standard.next");
        string file=Path.Combine(folder,"relay-"+Guid.NewGuid().ToString("N")+".exe");
        byte[] sample={0,1,2,3,4};
        string hash;
        using(var bytes=new MemoryStream(sample,false))hash=Upgrade.Digest(bytes);
        var next=new Version(7,1,0);
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllBytes(file,sample);
            Expect(!DeferredMark.Save(file,new Version(1,0,0),hash) && !DeferredMark.Save(file,next,new string('0',64)),"reject rollback and bad digest");
            Expect(DeferredMark.Save(file,next,hash) && DeferredMark.Pending && !DeferredMark.Broken && !DeferredMark.Run(false),"isolated ticket cannot launch the installer");
            Expect(!DeferredMark.Save(file,next,hash),"only one pending installer per channel");
            File.WriteAllText(file,"replacement");
            Expect(DeferredMark.Cancel() && File.Exists(file) && !DeferredMark.Pending,"cancellation leaves a replaced file alone");
            File.WriteAllBytes(ticket,sample);
            Expect(DeferredMark.Pending && DeferredMark.Broken && DeferredMark.Cancel(),"a corrupt ticket can be cleared safely");
            File.WriteAllBytes(file,sample);
            Expect(DeferredMark.Save(file,next,hash) && DeferredMark.Cancel() && !File.Exists(file),"cancel removes the exact verified payload");
        }
        finally
        {
            File.Delete(file);File.Delete(ticket);
            Directory.Delete(folder);Directory.Delete(root);
        }
    }
}
