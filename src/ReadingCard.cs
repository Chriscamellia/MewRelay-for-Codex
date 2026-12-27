using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed partial class TipCard
{
    internal SinceView ChangesSince;
    bool newer;
    long loadedAt,firstView,lastSeen;
    bool touched;
    ChatRef Tracked {get{return info==null || info.SharedTitle || !Interactive || !Pinned?null:DeskTarget??info.Reference;}}
    internal bool ShowTrail {get{return Tracked!=null && ProAccess.Active && !Editing;}}
    async void LoadTrail()
    {
        ChangesSince=null;newer=touched=false;
        firstView=loadedAt=ReadPosition.Now;
        lastSeen=0;
        var row=Tracked;
        if(row==null || !ProAccess.Active || Preferences.Privacy)return;
        var cookie=serial;
        var turn=info==null || info.History==null || info.History.Turns.Count==0?"":info.History.Turns.Last().Id;
        try
        {
            var snapshot=await Task.Run(()=>{
                var old=Library.Position(row);
                if(old==null || !Catalog.Valid(row,row.Local))return null;
                using(var db=new TipStore(ClientFiles.History))
                {
                    db.Query("BEGIN");
                    return SinceView.Read(db,row,old,TurnEvidence.Inspect(db,row,turn));
                }
            });
            if(row!=Tracked || cookie!=serial || IsDisposed || Preferences.Privacy || !ProAccess.Active || row.Owner!=ChatData.Owner() ||
                row.Local && (Relay.Current==null || !Relay.Current.MayReadLocal))return;
            ChangesSince=snapshot;
            if(snapshot!=null && Visible)Present(Location);
        }
        catch{}
    }
    // Never mark progress just because a hover happened, or while a background
    // window remained open under another application. Require explicit interaction.
    void Viewed()
    {
        if(!ShowTrail || !Visible || Preferences.Privacy || ShowingScene)return;
        touched=true;
        if(offset>=Limit-3)lastSeen=loadedAt;
    }
    void SaveTrail()
    {
        if(!touched || Tracked==null || !ProAccess.Active || Preferences.Privacy || ShowingScene || jumps.Count==0)return;
        touched=false;
        try
        {
            var row=Tracked;
            if(row.Owner!=ChatData.Owner() || row.Local && (Relay.Current==null || !Relay.Current.MayReadLocal))return;
            int i=Current();
            var cursor=info.History.Turns[i];
            var previous=ChangesSince==null?Library.Position(row):ChangesSince.Last;
            var through=lastSeen>0?lastSeen:previous!=null?previous.Through:firstView;
            var marker=ReadPosition.At(row,cursor,offset-jumps[i],through);
            if(marker!=null)Library.Remember(marker);
        }
        catch{}
    }
    async void ReadAgain()
    {
        var row=Tracked;
        var app=Relay.Current;
        if(row==null || app==null || Preferences.Privacy || !ProAccess.Active)return;
        var snapshot=ChangesSince;
        if(snapshot==null || snapshot.Rows.Count>0 || snapshot.Resume=="")
        {
            app.Work("changes",row);
            return;
        }
        int generation=serial;
        try
        {
            var msg=await Task.Run(()=>ReviewNavigation.Load(row,snapshot.Resume,app.MayReadLocal));
            if(msg!=null && Visible && !IsDisposed && generation==serial && Tracked==row && !Preferences.Privacy && Catalog.Valid(row,app.MayReadLocal))
            {
                msg.JumpOffset=snapshot.Last.Offset;SeekFrom(msg);
            }
        }
        catch{}
    }
}

static class ReviewNavigation
{
    internal static BubbleInfo Load(ChatRef row,string turn,bool allow)
    {
        if(row==null || !ProAccess.Active || Preferences.Privacy || !Catalog.Valid(row,allow))return null;
        var data=ChatData.Hover(row.Title,allow,false,true,row.Id);
        if(data==null || data.ChatId!=row.Id || data.OwnerKey!=row.Owner || data.History==null || data.History.Turns.Count==0)return null;
        if(!String.IsNullOrEmpty(turn) && !MiniHistory.Locate(data,turn,System.Threading.CancellationToken.None))return null;
        return !Preferences.Privacy && ProAccess.Active && Catalog.Valid(row,allow)?data:null;
    }
}
