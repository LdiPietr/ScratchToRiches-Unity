using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

/// <summary>
/// Localizes existing authored labels at the presentation boundary. Italian source text
/// is retained independently from the displayed value, so switching is reversible.
/// Stable IDs, prices, save keys, gameplay rules, sprites and telemetry are untouched.
/// </summary>
public static partial class ScratchLocalization
{
    private sealed class Binding
    {
        public string source, output;
        public bool symbolContext, renderedEnglish;
    }
    private static readonly Dictionary<TMP_Text, Binding> bindings = new Dictionary<TMP_Text, Binding>();
    private static Dictionary<string, string> table;
    private static Regex phrasePattern;
    private static bool initialized, english;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        bindings.Clear(); table=null; phrasePattern=null; initialized=false; english=false;
    }

    public static bool English
    {
        get
        {
            if(!initialized)
            {
                english=StartupUsesEnglish;
                initialized=true;
            }
            return english;
        }
    }

    internal static bool StartupUsesEnglish
    {
        get
        {
#if UNITY_EDITOR
            int saved=ScratchGameFeelPrefs.GetInt("STR_Options_Language",-1);
#else
            int saved=PlayerPrefs.GetInt("STR_Options_Language",-1);
#endif
            return ResolveStartupLanguage(saved,Application.systemLanguage)==1;
        }
    }

    private static int ResolveStartupLanguage(int saved,SystemLanguage systemLanguage) =>
        saved==0||saved==1 ? saved : systemLanguage==SystemLanguage.Italian ? 0 : 1;

    // Only the options controller changes the preference; this service displays it.
    public static void ApplyScene(Transform root, Transform excluded, bool useEnglish)
    {
        if(root==null)return;
        // Capture authored static texts, including labels on inactive pages.
        // Existing dynamic bindings already store the original Italian source.
        foreach(var label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if(excluded!=null && label.transform.IsChildOf(excluded))continue;
            if(!bindings.TryGetValue(label,out Binding binding))
                bindings[label]=new Binding{source=label.text,output=label.text,renderedEnglish=false};
            else if(label.text!=binding.output)
                binding.source=label.text;
        }
        english=useEnglish; initialized=true;
        foreach(var item in bindings.ToArray())
        {
            if(item.Key==null){bindings.Remove(item.Key);continue;}
            if(excluded!=null&&item.Key.transform.IsChildOf(excluded))continue;
            Render(item.Key,item.Value,true);
        }
    }

    public static string Source(TMP_Text label)
    {
        if(label==null)return string.Empty;
        return bindings.TryGetValue(label,out Binding value) ? value.source : label.text;
    }

    public static void Set(TMP_Text label,string italian,bool symbolContext=false)
    {
        if(label==null)return;
        italian=italian??string.Empty;
        if(!bindings.TryGetValue(label,out Binding value))
        {
            value=new Binding{source=italian,symbolContext=symbolContext};
            bindings.Add(label,value);
            Render(label,value,true);
            return;
        }
        bool changed=value.source!=italian||value.symbolContext!=symbolContext;
        value.source=italian; value.symbolContext=symbolContext;
        Render(label,value,changed);
    }

    public static void Append(TMP_Text label,string italian)
    {
        if(label!=null)Set(label,Source(label)+italian);
    }

    private static void Render(TMP_Text label,Binding value,bool changed)
    {
        bool useEnglish=English;
        if(changed||value.output==null||value.renderedEnglish!=useEnglish)
        {
            value.output=useEnglish?Translate(value.source,value.symbolContext):value.source;
            value.renderedEnglish=useEnglish;
        }
        if(label.text!=value.output)label.text=value.output;
    }

    public static string Translate(string italian,bool symbolContext=false)
    {
        if(string.IsNullOrEmpty(italian))return italian??string.Empty;
        EnsureTable();
        // Keep tag syntax, numeric values and markup untouched. Ticket tier names are
        // trademarks in both languages; the actual diamond symbol has its own context.
        string input=Regex.Replace(italian,@"(\d+) di (\d+) completati\b","$1 of $2 completed",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        if(symbolContext)
            input=Regex.Replace(input,@"\bDIAMANTE\b",m=>MatchCase(m.Value,"Diamond"),
                RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        return phrasePattern.Replace(input,m=>MatchCase(m.Value,table[m.Value]));
    }

    private static string MatchCase(string original,string translated)
    {
        // Preserve the deliberately capitalized game brands and approved skill names.
        if(string.Equals(original,translated,StringComparison.OrdinalIgnoreCase))return original;
        bool hasLetters=original.Any(char.IsLetter);
        if(hasLetters&&original.All(c=>!char.IsLetter(c)||char.IsUpper(c)))
            return translated.ToUpperInvariant();
        if(original.Length>0&&translated.Length>0&&char.IsUpper(original[0])&&char.IsLower(translated[0]))
            return char.ToUpperInvariant(translated[0])+translated.Substring(1);
        if(hasLetters&&original.All(c=>!char.IsLetter(c)||char.IsLower(c))&&
            translated.IndexOf("CLASSICO",StringComparison.Ordinal)<0&&
            translated.IndexOf("FORTUNATO",StringComparison.Ordinal)<0&&
            translated.IndexOf("DORATO",StringComparison.Ordinal)<0&&
            translated.IndexOf("DIAMANTE",StringComparison.Ordinal)<0)
            return translated.ToLowerInvariant();
        return translated;
    }

    private static void EnsureTable()
    {
        if(table!=null)return;
        table=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var row in Phrases)table[row[0]]=row[1];
        // Source is the real ScriptableObject, not a second Italian catalog.
        // Insert complete approved names/descriptions before generic fragments.
        foreach(var entry in ScratchSkillCatalogV2.All)
        {
            if(!SkillCopy.TryGetValue(entry.id,out string[] copy))continue;
            if(!string.IsNullOrEmpty(entry.title))
            {
                table[entry.title]=copy[0];
                // Compact authored labels split names across lines. Protect the
                // entire name (notably Golden Coppia and Golden Tris) from
                // matching the generic prize vocabulary.
                for(int pos=0;pos<entry.title.Length;pos++)
                    if(entry.title[pos]==' ' && string.Equals(entry.title,copy[0],StringComparison.OrdinalIgnoreCase))
                    {
                        string split=entry.title.Substring(0,pos)+"\n"+entry.title.Substring(pos+1);
                        table[split]=split;
                    }
            }
            if(!string.IsNullOrEmpty(entry.description))table[entry.description]=copy[1];
        }
        // Ticket names are Italian brand names in every locale. Reassert these
        // identities after catalog entries so future skill copy cannot override them.
        foreach(string ticketName in new[]{"CLASSICO","FORTUNATO","DORATO","DIAMANTE"})
            table[ticketName]=ticketName;
        // Longest match first. A single pass cannot translate its own output.
        var alternatives=table.Keys.OrderByDescending(k=>k.Length).Select(k=>
            (char.IsLetterOrDigit(k[0])?@"(?<![\p{L}\p{N}_])":"")+Regex.Escape(k)+
            (char.IsLetterOrDigit(k[k.Length-1])?@"(?![\p{L}\p{N}_])":""));
        phrasePattern=new Regex(string.Join("|",alternatives),
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }

    public static bool TryGetSkillEnglish(string id,out string title,out string description)
    {
        if(SkillCopy.TryGetValue(id,out string[] copy))
        {title=copy[0];description=copy[1];return true;}
        title=description=string.Empty;return false;
    }
}
