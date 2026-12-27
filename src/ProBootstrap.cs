using System;
using System.Reflection;
using System.Windows.Forms;

// The entry point is always the public executable. A verified, edition-specific
// component runs in the same process. No DLL search paths and no shell commands.
internal static class ProBootstrap
{
    internal static bool TryRun(string[] args)
    {
#if RELAY_TESTS || MEW_PRO
        return false;
#else
        Guid previous;
        bool bridge=Edition.Background&&Guid.TryParseExact(Environment.GetEnvironmentVariable("MEWRELAY_DESKTOP_SESSION"),"N",out previous)&&previous!=Guid.Empty;
        bool link=Edition.Background&&(args.Length==1||args.Length==2)&&args[0]=="--linked-codex";
        MethodInfo entry=null;
        try
        {
            var grant=LicenseClient.Current();
            if(bridge||grant!=null&&grant.Valid)
            {
                byte[] verified=ComponentStore.Load(ProAccess.Version,ProAccess.Channel);
                if(verified!=null)
                {
                    var image=Assembly.Load(verified);
                    if(image.GetName().Version.ToString(3)==ProAccess.Version && image.EntryPoint!=null &&
                        image.EntryPoint.DeclaringType.Name=="Relay")entry=image.EntryPoint;
                }
            }
        }
        catch{entry=null;}
        if(entry!=null)
        {
            // Never repeat an entry point after an exception: a handoff could be in flight.
            try { entry.Invoke(null,new object[]{args}); }
            catch {Environment.ExitCode=1;}
            return true;
        }
        // An inherited service must never display a form. Existing native work
        // stays with its own host, even when an entitlement has just expired.
        if(bridge){Environment.ExitCode=1;return true;}
        if(link)
        {
            Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            ProAccess.Show();
            return true;
        }
        return false;
#endif
    }
}
