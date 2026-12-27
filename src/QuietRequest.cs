using System;
using System.Collections.Generic;
using System.Linq;

internal static class QuietRequest
{
    // Do not remove the underlying pending question. A snooze affects prompts only.
    sealed class Pause {internal DateTime Until;internal bool Local;}
    static readonly Dictionary<string,Pause> times=new Dictionary<string,Pause>();
    static readonly object gate=new object();
    static string scope="";
#if RELAY_TESTS
    internal static DateTime? TestNow;
    internal static DateTime Now {get{return TestNow??DateTime.UtcNow;}}
#else
    internal static DateTime Now {get{return DateTime.UtcNow;}}
#endif
    static string Key(string owner,string key) {return Library.Hash(owner+"|"+key);}
    internal static void Scope(string owner,bool allow)
    {
        lock(gate)
        {
            if(Preferences.Privacy || !ProAccess.Active || scope!=owner)times.Clear();
            scope=owner;
            foreach(var k in times.Where(p=>p.Value.Local && !allow || p.Value.Until<DateTime.UtcNow.AddDays(-1)).Select(p=>p.Key).ToArray())times.Remove(k);
        }
    }
    internal static bool Later(TaskEntry e,DateTime now)
    {
        if(!ProAccess.Active || Preferences.Privacy || e==null || !e.Waiting || String.IsNullOrEmpty(e.Pending.Key) ||
            String.IsNullOrEmpty(e.Row.Owner) || e.Row.Owner!=ChatData.Owner())return false;
        lock(gate)
        {
            if(scope!=e.Row.Owner){times.Clear();scope=e.Row.Owner;}
            if(times.Count>=256)times.Remove(times.OrderBy(p=>p.Value.Until).First().Key);
            times[Key(scope,e.Pending.Key)]=new Pause{Until=now.AddMinutes(10),Local=e.Row.Local};
            return true;
        }
    }
    internal static DateTime Until(string owner,string key)
    {
        lock(gate)
        {
            Pause p;
            if(scope!=owner || !ProAccess.Active || !times.TryGetValue(Key(owner,key),out p))return DateTime.MinValue;
            return p.Until;
        }
    }
    internal static bool Muted(string owner,string key) {return Until(owner,key)>Now;}
}
