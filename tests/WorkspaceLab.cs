using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

// Optional native WinForms layout lab. Only synthetic data, no global input,
// no real desktop client, no quota reads and no system clipboard operations.
static partial class Suite
{
    internal static void LayoutCheck(bool ok,string area){Expect(ok,"Workspace lab: "+area);}
    internal static void CheckForm(Form form,string section)
    {
        var visible=form.Controls.Cast<Control>().Where(x=>x.Visible).ToList();
        foreach(var c in visible)
        {
            if(!form.ClientRectangle.Contains(c.Bounds))throw new InvalidDataException(section+" outside "+c.GetType().Name+" "+c.Bounds+" in "+form.ClientSize);
            foreach(var other in visible)
                if(c!=other && c.Bounds.IntersectsWith(other.Bounds))throw new InvalidDataException(section+" overlap "+c.GetType().Name+" "+c.Bounds+" / "+other.GetType().Name+" "+other.Bounds);
        }
        LayoutCheck(visible.Count>0,section);
    }
    internal static void Shot(Form form,string name,string dir)
    {
        if(dir==null)return;
        using(var bmp=new Bitmap(form.Width,form.Height))
        {
            form.DrawToBitmap(bmp,form.ClientRectangle.Size==form.Size?form.ClientRectangle:new Rectangle(Point.Empty,form.Size));
            using(var file=new FileStream(Path.Combine(dir,name+".png"),FileMode.CreateNew,FileAccess.Write))
                bmp.Save(file,ImageFormat.Png);
        }
    }
    static int WorkspaceLab()
    {
        string path=Environment.GetEnvironmentVariable("MR_SHOTS");
        if(!String.IsNullOrEmpty(path))
        {
            if(Directory.Exists(path) || !Path.IsPathRooted(path))throw new IOException("Use a fresh absolute output folder.");
            Directory.CreateDirectory(path);
        }
        else path=null;
        int layouts=0;
        foreach(string lang in new[]{"zh","en","ja","ko","zh-TW"})
        foreach(float scale in new[]{1f,1.25f,1.5f,2f})
        {
            bool dark=(scale==1.25f || scale==2f) ^ (lang=="en" || lang=="ko");
            Surface.TestZoom=scale;
            string output=scale==1f?path:null;
            try
            {
                using(var p=new Profile())
                    Relay.WorkspaceTest(p,lang,dark,output);
            }
            finally {Surface.TestZoom=0;Library.Reload();}
            layouts++;
        }
        Console.WriteLine("PASS "+checks+" layout and practice checks in "+layouts+" configurations");
        return 0;
    }
}

partial class Relay
{
    internal static void WorkspaceTest(Profile p,string language,bool dark,string output)
    {
        var app=TestCenter(language,dark);
        try
        {
            // No publisher material or operator profile is involved. The device
            // is disposable. Do not include even the synthetic code in captures.
            try
            {
                using(var grant=new ActivationWindow(dark,new ActivationStore(p.Root)))
                {
                    grant.Show();Application.DoEvents();Suite.CheckForm(grant,"activation");
                    var code=grant.Controls.OfType<TextBox>().Single();
                    Suite.LayoutCheck(code.ReadOnly && System.Text.RegularExpressions.Regex.IsMatch(code.Text,@"\A[A-F0-9]{8}(-[A-F0-9]{8}){3}\z"),"offline code");
                    grant.Size=grant.MinimumSize;Application.DoEvents();Suite.CheckForm(grant,"activation min");
                    // Use native edit-control coordinates. GDI's generic text measurement
                    // can apply a different DPI than the actual fixed-pitch Windows edit.
                    int first=code.GetPositionFromCharIndex(0).X,last=code.GetPositionFromCharIndex(code.TextLength-1).X;
                    int cell=code.GetPositionFromCharIndex(1).X-first;
                    Suite.LayoutCheck(first>=0 && cell>0 && last-first==cell*(code.TextLength-1) && last+cell<=code.ClientSize.Width,
                        "device code fits "+language+" "+first+".."+(last+cell)+"/"+code.ClientSize.Width);
                    foreach(var line in grant.Controls.OfType<Label>())
                    {
                        var text=line.GetPreferredSize(new Size(line.ClientSize.Width,0));
                        Suite.LayoutCheck(text.Height<=line.ClientSize.Height,"activation text fits "+language+" "+text.Height+"/"+line.ClientSize.Height);
                    }
                }
            }
            finally {File.Delete(Path.Combine(p.Root,"device.dpapi"));}
            using(var demo=new PracticeDesk(dark))
            {
                demo.Show();Application.DoEvents();Suite.CheckForm(demo,"practice");
                Suite.LayoutCheck(!demo.StartAt(new PointF(1,1)) && demo.StartAt(new PointF(123,227)),"capture only A");
                demo.DropAt(new PointF(6,9));
                Suite.LayoutCheck(demo.Step==0,"cancelled drag");
                demo.StartAt(new PointF(103,217));demo.DropAt(new PointF(401,255));
                Suite.LayoutCheck(demo.Step==1,"first drag");
                demo.Advance();
                Suite.LayoutCheck(demo.StartAt(new PointF(411,239)),"switch target");
                demo.DropAt(new PointF(680,210));
                Suite.LayoutCheck(demo.Step==3,"second drag produces a draft");
                demo.Advance();demo.Advance();
                Suite.LayoutCheck(demo.Step==4,"no implicit answer");
                demo.Choose(2);demo.Advance();
                Suite.LayoutCheck(demo.Step==5,"chosen reply");
                demo.ResetPractice();
                Suite.Shot(demo,language+"-practice",output);
                if(output!=null && (language=="zh" || language=="en"))
                {
                    for(int i=0;i<200;i++)
                    {
                        demo.Frame(i*100);
                        using(var frame=new Bitmap(844,400))
                        using(var g=Graphics.FromImage(frame))
                        {
                            g.Clear(demo.BackColor);demo.DrawPractice(g);
                            using(var stream=new FileStream(Path.Combine(output,language+"-"+i.ToString("000")+".png"),FileMode.CreateNew,FileAccess.Write))
                                frame.Save(stream,ImageFormat.Png);
                        }
                    }
                }
                demo.Close();
            }
            string owner=ChatData.Owner();
            p.Execute(Profile.Index,"UPDATE threads SET updated_at="+(p.Now/1000));
            var rows=Catalog.List(false,owner);
            var source=rows.Single(x=>x.Id==p.Id);
            var hint=rows.First(x=>x.Id=="fresh");
            using(var picker=TargetPicker.Build(dark,source,false,false,hint))
            {
                picker.Show();Application.DoEvents();Suite.CheckForm(picker,"picker");
                picker.CheckDirection(hint);Suite.Shot(picker,language+"-picker",output);
                picker.Close();
            }
            var target=PromptTarget.Resolve(owner,p.Id,false);
            Outbox.Save("test-writer",target,false,"The map is a draft.");
            p.Item("agentMessage",50,@"{""questions"":[{""title"":""Which map should I use?"",""options"":[""Color"",""Mono""]}]}",p.Now);
            using(var panel=new WorkPanel(app))
            {
                panel.Show();Application.DoEvents();
                panel.CheckWorkspace(language,output,source);
                panel.Close();
            }
        }
        finally {Outbox.Prune("",false);app.FinishCenterTest();}
    }
}

internal sealed partial class TargetPicker
{
    internal void CheckDirection(ChatRef hint)
    {
        var old=Source;
        Suite.LayoutCheck(Current==hint || Current!=null && Current.Id==hint.Id,"suggested target");
        Swap();
        Suite.LayoutCheck(Chosen==null && Source.Id==hint.Id && Current.Id==old.Id,"reverse requires a new explicit confirmation");
        var clock=Stopwatch.StartNew();
        while(!origin.Text.Contains("  ") && clock.ElapsedMilliseconds<1000){Application.DoEvents();Thread.Sleep(10);}
        while(!context.Text.Contains("Background update") && clock.ElapsedMilliseconds<1500){Application.DoEvents();Thread.Sleep(5);}
        Suite.LayoutCheck(context.Text.Contains("Background update"),"latest from both chats after reversing");
    }
}

internal sealed partial class WorkPanel
{
    internal void CheckWorkspace(string language,string output,ChatRef source)
    {
        foreach(var id in WorkMenu.Ids)
        {
            SelectPage(id,id=="handoff"?source:null);
            var timer=Stopwatch.StartNew();
            while(loading && timer.ElapsedMilliseconds<5000){Application.DoEvents();Thread.Sleep(5);}
            Application.DoEvents();
            Suite.LayoutCheck(!IsDisposed && !loading && page==id && (items.Count>0 || id=="changes"),language+" "+id+" loaded");
            Suite.CheckForm(this,language+" "+id);
            if(id=="handoff")
            {
                Suite.LayoutCheck(chosen.Count==1 && primary.Enabled && other.Enabled,"explicit source checked");
                query.Text="NO_RESULT_EXPECTED";
                Suite.LayoutCheck(chosen.Count==0 && !primary.Enabled,"hidden rows do not remain in the handoff");
                query.Clear();Toggle(0);
            }
            if(language=="zh" || language=="en" || id=="handoff")Suite.Shot(this,language+"-"+id,output);
            var standard=Size;
            Size=MinimumSize;Application.DoEvents();Suite.CheckForm(this,language+" min "+id);
            if(id=="connection" || id=="handoff")Suite.Shot(this,language+"-small-"+id,output);
            Size=standard;
        }
    }
}
