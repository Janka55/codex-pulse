using System;
using System.Collections.Generic;
using System.Globalization;

namespace CodexFloat
{
    // Only generated strings go through this catalog. Never translate message content.
    internal static partial class Loc
    {
        internal static readonly string[] Codes={"en","zh-CN","zh-TW","ja","ko","ru"};
        static readonly string[] Names={"English","简体中文","繁體中文","日本語","한국어","Русский"};
        static readonly Dictionary<string,string[]> catalog=new Dictionary<string,string[]>(StringComparer.Ordinal);
        static volatile int current;
        [ThreadStatic] static int readLocale;
        static int Index {get{return readLocale>0?readLocale-1:current;}}
        internal static string Code { get {return Codes[Index];} }
        internal static string Name(string code)
        {
            int i=Array.IndexOf(Codes,code);
            return i<0?T("Follow Codex"):Names[i];
        }
        static Loc() { AddInterface();AddPreview();AddActions(); }
        static void Add(string en,string zh,string tw,string ja,string ko,string ru)
        {
            catalog.Add(en,new[]{en,zh,tw,ja,ko,ru});
        }
        internal static string Normalize(string code)
        {
            string value=(code??"").Trim().Replace('_','-').ToLowerInvariant();
            if(value=="" || value=="auto" || value=="system" || value=="default" || value=="os")
                value=CultureInfo.CurrentUICulture.Name.ToLowerInvariant();
            string[] tags=value.Split('-');
            switch(tags[0]) {
                case "zh":
                    if(Array.IndexOf(tags,"hans")>=0||Array.IndexOf(tags,"chs")>=0) return "zh-CN";
                    foreach(var tag in tags) if(tag=="hant"||tag=="tw"||tag=="hk"||tag=="mo"||tag=="cht") return "zh-TW";
                    return "zh-CN";
                case "ja":return "ja";
                case "ko":return "ko";
                case "ru":return "ru";
                default:return "en";
            }
        }
        internal static string Option(string code) {return Array.IndexOf(Codes,code)<0?"auto":code;}
        internal static bool Set(string code)
        {
            int next=Array.IndexOf(Codes,Normalize(code));
            if(next==current) return false;
            current=next;return true;
        }
        internal static bool Apply(string setting,string codex)
        {
            return Set(Option(setting)=="auto"?codex:setting);
        }
        // A background refresh must use a single language even during a menu switch.
        internal static T InLanguage<T>(string code,Func<T> read)
        {
            int old=readLocale;
            try {readLocale=Array.IndexOf(Codes,code)+1; return read();}
            finally {readLocale=old;}
        }
        internal static string T(string key,params object[] values)
        {
            string[] row;
            string fmt=catalog.TryGetValue(key,out row)?row[Index]:key;
            return values==null||values.Length==0?fmt:String.Format(CultureInfo.GetCultureInfo(Code),fmt,values);
        }
    }
}
