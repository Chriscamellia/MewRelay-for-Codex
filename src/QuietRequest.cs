using System;

internal static class QuietRequest
{
    internal static DateTime Now {get{return DateTime.UtcNow;}}
    internal static DateTime Until(string owner,string question) {return DateTime.MinValue;}
    internal static bool Muted(string owner,string key) {return false;}
}
