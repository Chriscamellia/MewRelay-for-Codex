using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

static partial class Suite
{
    static void WorkCases()
    {
        var saved=Preferences.TestSettings;
        var prior=Preferences.Privacy;
        try
        {
            Preferences.TestSettings=new Dictionary<string,object>();
            Preferences.Privacy=false;
            using(var p=new Profile())
            {
                string owner=ChatData.Owner();
                var target=PromptTarget.Resolve(owner,p.Id,false);
                var remote=PromptTarget.Resolve(owner,p.OtherId,true);
                var row=target.Row;
                var receipt=new DispatchReceipt();
                var json=new JavaScriptSerializer();
                Func<string,string> message=s=>json.Serialize(new{content=new[]{new {type="text",text=s}}});
                Outbox.Prune("",false);
                ProAccess.Scenario=false;
                Expect(Outbox.Save("empty",target,false,"plain")==null,"free mode has no Pro draft log");
                ProAccess.Scenario=true;
                var draft=Outbox.Save("writer",target,false,"first");
                Expect(draft.Fits(target) && !draft.Fits(remote),"draft cannot move to another thread");
                Outbox.Save("writer",target,false,"updated");
                Expect(!Outbox.Live(draft) && !draft.CanRecover && Outbox.Read(owner,true).Single().Body=="updated","draft updated in memory");
                receipt.BeginDesktop(row,"updated",false);
                var entry=Outbox.Save("writer",target,false,"updated",receipt);
                Outbox.Result(entry,PromptDispatch.Result.Queued);
                Expect(Outbox.Read(owner,true).Single().Step==Envelope.Phase.Queued && entry.CanRecover,"closed editor keeps queue reference");
                for(int i=0;i<72;i++)p.Item("userMessage",200+i,message(i==12?"updated":"other"),p.Now);
                Expect(receipt.Observed(),"desktop receipt may be the thirteenth new message");
                p.Item("userMessage",400,message("updated"),p.Now);
                Outbox.Check(entry,false);
                Expect(!receipt.Observed() && entry.Step==Envelope.Phase.Queued,"ambiguity on later pages never confirms receipt");
                p.Execute(Profile.History,"DELETE FROM thread_items WHERE item_id='item400'");
                Outbox.Check(entry,false);
                Expect(entry.Step==Envelope.Phase.Recorded && entry.Turn==row.Turn && !entry.CanRecover,"recheck recognizes one delivery and releases body");
                receipt=new DispatchReceipt();
                receipt.BeginDesktop(row,"late",false);
                var late=Outbox.Save("writer",target,false,"late",receipt);
                Outbox.Result(late,PromptDispatch.Result.Unknown);
                Outbox.Check(late,false);
                Expect(late.Pending && late.CanRecover,"disconnect does not imply delivery");
                p.Item("userMessage",401,message("late"),p.Now);
                Outbox.Check(late,false);
                Expect(late.Step==Envelope.Phase.Recorded,"late receipt verified without resubmission");
                target.Question=new ChatQuestion{Chat=p.Id,Turn=row.Turn,Item="ask",RequestId=12};
                target.Question.Rows.Add(new Choice{Id="one",Title="Choose a label",Value="Mint"});
                target.Question.Rows.Add(new Choice{Id="two",Title="Write a label",Value="Stream"});
                var answer=Outbox.Save("writer",target,true,"",new DispatchReceipt());
                Expect(answer.Fits(target) && answer.Values[1]=="Stream","original question and custom answer");
                target.Question.RequestId=15;
                Expect(!answer.Fits(target),"a replacement question cannot receive answers");
                Outbox.Result(answer,PromptDispatch.Result.Replied);
                Expect(answer.Step==Envelope.Phase.Closed && !answer.CanRecover,"a resolved request is not proof of acceptance");
                var second=Outbox.Save("other",remote,false,"Second account");
                Outbox.Prune(owner,false);
                Expect(!second.CanRecover && !Outbox.Live(second),"revoking history drops local drafts");
                var one=new List<TaskEntry>();
                for(int n=0;n<5;n++)one.Add(new TaskEntry{Row=new ChatRef{Owner=owner,Id="chat"+n,Turn="turn",State="inProgress"},
                    Pending=n<2?new BubbleInfo{Key="q"+n,ChatId="chat"+n,OwnerKey=owner,State="Pending",Text="Question"}:null});
                var clock=new DeskTracker();
                var inbox=new AttentionBook();
                for(int i=1;i<=20;i++)
                {
                    var v=clock.Read(owner,one,true,true,i);
                    Expect(v.Waiting==2 && v.Running==3 && v.Phase==DeskPhase.Waiting && v.Announce==(i==1) && v.Label.Contains("2") && v.Label.Contains("3"),"mixed task state, poll "+i);
                }
                inbox.Reconcile(owner,one,true);
                Expect(inbox.Waiting==2,"separate requests");
                inbox.MarkShown("q0");inbox.MarkShown("q1");
                inbox.Reconcile(owner,new List<TaskEntry>(),true);
                clock.Read(owner,new List<TaskEntry>(),true,true,21);
                inbox.Reconcile(owner,one,true);
                Expect(!clock.Read(owner,one,true,true,22).Announce && inbox.Waiting==0,"reconnect does not reannounce questions");
                var now=DateTime.UtcNow;
                Expect(QuietRequest.Later(one[0],now) && QuietRequest.Until(owner,"q0")==now.AddMinutes(10) && inbox.Waiting==0,"snooze only one request");
                QuietRequest.TestNow=now.AddMinutes(11);
                Expect(inbox.Waiting==1 && inbox.Next().Key=="q0","becomes due once");
                inbox.MarkShown("q0");
                one.RemoveAt(0);
                var oneLeft=clock.Read(owner,one,true,true,23);
                Expect(oneLeft.Waiting==1 && oneLeft.Running==3 && oneLeft.Phase==DeskPhase.Waiting,"one remains after the first answer");
                var last=Outbox.Save("new",target,false,"discard");
                Preferences.Privacy=true;
                Outbox.Prune(owner,true);
                Expect(!last.CanRecover && Outbox.Read(owner,true).Length==0,"privacy purges plaintext draft data");
            }
        }
        finally
        {
            QuietRequest.TestNow=null;ProAccess.Scenario=true;QuietRequest.Scope("",false);
            Outbox.Prune("",false);Preferences.Privacy=prior;Preferences.TestSettings=saved;
        }
    }
}
