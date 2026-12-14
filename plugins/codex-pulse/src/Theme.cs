using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace CodexFloat
{
    internal static class Theme
    {
        public static string Root;
        public static string Locale { get; private set; }
        public static bool Light {get; private set;}
        static double scale=1;
        public static double Scale {get{return scale;}}
        static string surface,foreground,accent;
        static DateTime seen=DateTime.MinValue;
        static string mode="system", appearance="auto", fingerprint;
        public static string Option(string value)
        {
            return value=="dark" || value=="light" ? value : "auto";
        }
        public static bool SetAppearance(string value)
        {
            appearance=Option(value);
            return Refresh();
        }
        static Dictionary<string,string> fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,string> dark=new Dictionary<string,string>{
            {"#1B2633","#222222"},{"#10141D","#1B1B1B"},{"#18212E","#222222"},
            {"#364453","#404040"},{"#394759","#424242"},{"#374355","#464646"},
            {"#F3F6FD","#F2F2F2"},{"#A0AABC","#AFAFAF"},{"#B5C1D6","#C5C5C5"},
            {"#8694AA","#A1A1A1"},{"#455164","#484848"},{"#304053","#383838"},
            {"#101923","#161616"},{"#354457","#414141"},{"#314454","#383838"},
            {"#445469","#494949"},{"#60E6CE","#62DAAD"},{"#ACFFEF","#94EBCB"}
        };
        static readonly Dictionary<string,string> light=new Dictionary<string,string>{
            {"#1B2633","#FFFFFF"},{"#10141D","#F8F8F8"},{"#18212E","#FFFFFF"},
            {"#364453","#D8D8D8"},{"#394759","#DEDEDE"},{"#374355","#DADADA"},
            {"#F3F6FD","#202020"},{"#A0AABC","#555555"},{"#B5C1D6","#585858"},
            {"#8694AA","#676767"},{"#455164","#D3D3D3"},{"#304053","#E4E4E4"},
            {"#101923","#F4F4F4"},{"#354457","#DDDDDD"},{"#314454","#E3E5E5"},
            {"#445469","#DBDBDB"},{"#60E6CE","#087958"},{"#ACFFEF","#0E9067"},
            {"#FFCA77","#A36100"},{"#FF8A93","#C7374A"},{"#93B9FF","#285EC3"},
            {"#DEB0FC","#8C44A7"},{"#CBD3DC","#383838"},{"#DDE7FF","#0D0D0D"},
            {"#DBE8FF","#222222"},{"#305E62","#B9E6DB"}
        };

        // Accept only display settings, never persist or forward configuration contents.
        static void Read(string path)
        {
            var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            string section=null;
            using(var f=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var input=new StreamReader(f,Encoding.UTF8)) {
                string line;
                while((line=input.ReadLine())!=null) {
                    line=line.Trim();
                    if(line.StartsWith("[")) {
                        var header=Regex.Match(line,@"^\[desktop(?:\.(?<key>(?:appearance)?(?:dark|light)Theme))?\]",RegexOptions.IgnoreCase);
                        section=header.Success?header.Groups["key"].Value:null;
                        continue;
                    }
                    if(section==null) continue;
                    var match=Regex.Match(line,@"^([a-zA-Z.]+)\s*=\s*[""']?([#\w.\-]+)",RegexOptions.CultureInvariant);
                    if(!match.Success) continue;
                    string key=(section.Length==0?"":section+".")+match.Groups[1].Value;
                    if(Regex.IsMatch(key,@"^(appearanceTheme|localeOverride|sansFontSize|(?:appearance)?(dark|light)Theme\.(surface|foreground|accent))$",RegexOptions.IgnoreCase))
                        result[key]=match.Groups[2].Value;
                }
            }
            fields=result;
            string language;
            Locale=fields.TryGetValue("localeOverride",out language)?language:null;
            if(!fields.TryGetValue("appearanceTheme",out mode)) mode="system";
            mode=mode.ToLowerInvariant();
        }
        static string Custom(string name)
        {
            string k=(Light?"lightTheme.":"darkTheme.")+name;
            string v;
            if((fields.TryGetValue(k,out v)||fields.TryGetValue("appearance"+k,out v)) &&
                Regex.IsMatch(v,@"^#[A-Fa-f0-9]{6}$")) return v;
            return null;
        }
        static bool WindowsLight()
        {
            try {return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",1))!=0;}catch{return false;}
        }
        public static bool Refresh()
        {
            if(Root!=null) {
                string path=Path.Combine(Root,"config.toml");
                try {
                    var stamp=File.GetLastWriteTimeUtc(path);
                    if(stamp!=seen && File.Exists(path)) {Read(path); seen=stamp;}
                } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
            string effective=appearance=="auto"?mode:appearance;
            Light=effective=="light" || (effective!="dark" && WindowsLight());
            string size; double px;
            scale=fields.TryGetValue("sansFontSize",out size)&&Double.TryParse(size,NumberStyles.Float,CultureInfo.InvariantCulture,out px)
                ? Math.Min(1.25, Math.Max(0.86,px/14.0)):1;
            surface=Custom("surface");foreground=Custom("foreground");accent=Custom("accent");
            string key=Loc.Normalize(Locale)+"|"+Light+"|"+scale+"|"+surface+"|"+foreground+"|"+accent;
            if(key==fingerprint) return false;
            fingerprint=key;return true;
        }
        public static string Color(string value)
        {
            string alpha=value.Length==9?value.Substring(1,2):"";
            string rgb=alpha==""?value:"#"+value.Substring(3);
            string v;
            if(!(Light?light:dark).TryGetValue(rgb,out v)) v=rgb;
            if((rgb=="#1B2633"||rgb=="#10141D"||rgb=="#18212E")&&surface!=null) v=surface;
            if(rgb=="#F3F6FD" && foreground!=null) v=foreground;
            if(rgb=="#60E6CE" && accent!=null) v=accent;
            return "#"+alpha+v.Substring(1);
        }
        public static string Markup(string markup)
        {
            return Regex.Replace(markup,@"#[0-9A-Fa-f]{6}(?:[0-9A-Fa-f]{2})?\b",m=>Color(m.Value));
        }
    }
}
