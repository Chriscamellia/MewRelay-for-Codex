using System;
using Microsoft.Win32;

internal static class ScreenGuard
{
    internal static volatile bool Locked=false;
    internal static void Listen()
    {
#if !RELAY_TESTS
        try {SystemEvents.SessionSwitch+=Change;}catch{}
#endif
    }
    internal static void Stop()
    {
#if !RELAY_TESTS
        try {SystemEvents.SessionSwitch-=Change;}catch{}
#endif
    }
    static void Change(object sender,SessionSwitchEventArgs args)
    {
        if(args.Reason==SessionSwitchReason.SessionUnlock || args.Reason==SessionSwitchReason.RemoteConnect || args.Reason==SessionSwitchReason.ConsoleConnect){Locked=false;return;}
        if(args.Reason!=SessionSwitchReason.SessionLock && args.Reason!=SessionSwitchReason.RemoteDisconnect && args.Reason!=SessionSwitchReason.ConsoleDisconnect)return;
        Locked=true;
        try {var app=Relay.Current;if(app!=null && !app.IsDisposed)app.BeginInvoke(new Action(app.SuspendDisplay));}catch{}
    }
}
partial class Relay
{
    internal void SuspendDisplay()
    {
        Hide();
        if(tips!=null)tips.ResetPreview();
        if(pins!=null)pins.Clear();
        if(hub!=null && !hub.IsDisposed)hub.Close();
        CloseWorkspaces();
        CancelUsage();
        Outbox.Prune("",false);QuietRequest.Scope("",false);
    }
}
