using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static partial class Suite
{
    // Match the two-literal calls used by Ui.T and its local T wrappers.
    // Treat comments, character literals and strings as single tokens so that
    // examples in comments or messages never become required labels.
    static readonly Regex SourceToken = new Regex(
        @"//[^\r\n]*|/\*[\s\S]*?\*/|'(?:\\.|[^'\\])*'|@""(?:[^""]|"""")*""|""(?:\\.|[^""\\])*""|\w+|\S");

    static IEnumerable<string> TranslationKeys(string source)
    {
        var tokens = SourceToken.Matches(source).Cast<Match>().Select(m => m.Value)
            .Where(s => !s.StartsWith("//", StringComparison.Ordinal) && !s.StartsWith("/*", StringComparison.Ordinal))
            .ToArray();
        for (int i = 0; i + 5 < tokens.Length; i++)
        {
            if (tokens[i] != "T" || tokens[i+1] != "(" || tokens[i+3] != "," || tokens[i+5] != ")")
                continue;
            string zh = tokens[i+2], en = tokens[i+4];
            if (zh[0] != '"' && !zh.StartsWith("@\"", StringComparison.Ordinal)) continue;
            if (en[0] == '"') yield return Regex.Unescape(en.Substring(1, en.Length - 2));
            else if (en.StartsWith("@\"", StringComparison.Ordinal))
                yield return en.Substring(2, en.Length - 3).Replace("\"\"", "\"");
        }
    }

    static void InlineTranslations(string folder)
    {
        int checkedCalls=0;
        foreach(string path in Directory.GetFiles(folder,"*.cs"))
        {
            var t=SourceToken.Matches(File.ReadAllText(path)).Cast<Match>().Select(m=>m.Value)
                .Where(v=>!v.StartsWith("//") && !v.StartsWith("/*")).ToArray();
            for(int i=0;i+9<t.Length;i++)
            {
                if(t[i]!="L" || t[i+1]!="(" || t[i+3]!="," || t[i+5]!="," || t[i+7]!="," || t[i+9]!=")")continue;
                var line=new[]{t[i+2],t[i+4],t[i+6],t[i+8]};
                if(line.Any(s=>s[0]!='"'))continue;
                string placeholders=null;
                foreach(string literal in line)
                {
                    var text=Regex.Unescape(literal.Substring(1,literal.Length-2));
                    var keys=String.Join(" ",Regex.Matches(text,@"\{\d+[^}]*\}").Cast<Match>().Select(m=>m.Value).OrderBy(k=>k));
                    if(String.IsNullOrWhiteSpace(text) || placeholders!=null && keys!=placeholders)
                        throw new InvalidDataException("Missing language or placeholder: "+Path.GetFileName(path)+" "+line[1]);
                    placeholders=keys;
                }
                checkedCalls++;
            }
        }
        Expect(checkedCalls>=100,"inline labels were scanned");
        Console.WriteLine("Checked "+checkedCalls+" inline multilingual strings");
    }

    static void TranslationCoverage()
    {
        const string sample = "// Ui.T(\"a\", \"skip\")\nUi.T(\"甲\", /* note */ \"A\\\"B\");\n"
            + "T(\"乙\",\n @\"C\"\"D\"); OtherT(\"a\", \"skip\");";
        Expect(TranslationKeys(sample).SequenceEqual(new[] { "A\"B", "C\"D" }), "translation call parser");

        string src = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "src");
        InlineTranslations(src);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (string file in Directory.GetFiles(src, "*.cs"))
        {
            foreach (string key in TranslationKeys(File.ReadAllText(file)))
            {
                // An empty fragment is deliberately empty in every language.
                if (key.Length == 0 || !keys.Add(key)) continue;
                string[] pair;
                if (!Locale.Labels.TryGetValue(key, out pair) || pair == null || pair.Length != 2 ||
                    pair.Any(String.IsNullOrWhiteSpace))
                    missing.Add(Path.GetFileName(file) + " — " + key);
            }
        }
        Expect(keys.Count > 0, "no UI translation keys scanned");
        Expect(missing.Count == 0, "missing Japanese/Korean labels:\n" + String.Join("\n", missing));
        Console.WriteLine("Checked " + keys.Count + " Japanese/Korean UI keys");
    }
}
