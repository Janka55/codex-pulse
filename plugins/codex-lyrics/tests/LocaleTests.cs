using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CodexFloat
{
    internal static class LocaleTests
    {
        static int checks, failures;

        static void Check(bool ok, string name)
        {
            checks++;
            if (ok) return;
            failures++;
            Console.Error.WriteLine("FAIL " + name);
        }

        static void Aliases(string expected, params string[] values)
        {
            foreach (string input in values)
                Check(Loc.Normalize(input) == expected, "Normalize(" + input + ") -> " + expected);
        }

        static void Generated(string code, string name, string text)
        {
            string context = code + " " + name + " [" + text + "]";
            Check(!String.IsNullOrWhiteSpace(text), context);
            if (String.IsNullOrEmpty(text)) return;
            Check(!Regex.IsMatch(text, @"[\r\n]|\{\d+\}|private"), context + " must be a safe, final line");
            if (code == "en" || code == "ko" || code == "ru")
                Check(!Regex.IsMatch(text, @"[\u3400-\u9fff\uf900-\ufaff]"), context + " contains Han characters");
        }

        static void Verify(string code)
        {
            Loc.Set(code);
            Check(Loc.Code == code, code + " selected");
            var entry = new Entry();
            var statuses = new List<string>();
            foreach (Kind state in Enum.GetValues(typeof(Kind)))
            {
                entry.State = state;
                Check(entry.UsesRelativeTime == (state == Kind.Active || state==Kind.Retry), code + " time format " + state);
                Generated(code, state.ToString(), entry.Label);
                statuses.Add(entry.Label);
                if (state == Kind.Unread && code == "zh-CN")
                    Check(entry.Label == "已完成", "zh-CN unread");
            }
            entry.State = Kind.Active;
            entry.Thinking = true;
            Generated(code, "thinking", entry.Label);
            Generated(code, "compacting", Preview.Format("contextCompaction","{}",false));
            foreach(var key in new[]{"Compacting context","Processing your request","Loading local chats","Thinking","Replying","Can’t read chats. Retrying"})
                Check(!Loc.T(key).Contains("…") && !Loc.T(key).EndsWith("..."),code+" ellipsis-free "+key);
            Generated(code, "compacted", Preview.Format("contextCompaction","{}",true));
            Check(entry.UsesRelativeTime, code + " active thinking time");
            var midnight = new DateTimeOffset(new DateTime(2025,1,15,0,4,59,DateTimeKind.Local));
            Check(Clock.LocalTime(midnight.ToUnixTimeMilliseconds()) == "00:04", code + " padded local 24-hour time");
            Check(Clock.LocalTime(midnight.AddHours(17).ToUnixTimeMilliseconds()) == "17:04", code + " afternoon");
            Check(Clock.LocalTime(0) == "—" && Clock.LocalTime(long.MaxValue) == "—", code + " missing timestamp");
            string script = code == "ru" ? @"[\u0400-\u04ff]" : code == "ko" ? @"[\uac00-\ud7af]" :
                            code == "en" ? "[A-Za-z]" : @"[\u3040-\u30ff\u3400-\u9fff]";
            Check(Regex.IsMatch(String.Join(" ", statuses), script), code + " label script");

            Generated(code, "now", Clock.Ago(Clock.Now));
            Check(Clock.Duration(0)=="" && Clock.Duration(-1)=="" && Clock.Duration(long.MaxValue)=="",code+" invalid duration hidden");
            foreach(long ms in new long[]{1,17000,138000,3723000,90061000})
                Generated(code,"elapsed "+ms,Clock.Duration(ms));
            if(code=="zh-CN") Check(Clock.Duration(138000)=="用时 2 分 18 秒","completed turn duration");
            foreach (long unit in new long[] { 1000, 60000, 3600000, 86400000 })
            {
                string ago = Clock.Ago(Clock.Now - 5 * unit);
                Generated(code, "age " + unit, ago);
                Check(ago != null && ago.Length <= 16 && ago.Contains("5"), code + " compact age " + ago);
            }
            Generated(code, "search tool", Preview.Format("mcpToolCall",
                "{\"tool\":\"search\",\"status\":\"inProgress\",\"arguments\":{\"query\":\"WPF\"}}"));
            Generated(code, "failed tool", Preview.Format("dynamicToolCall", "{\"status\":\"failed\"}"));
            Generated(code, "command", Preview.Format("commandExecution",
                "{\"command\":\"pytest -q\",\"durationMs\":1500,\"status\":\"completed\"}"));
            Generated(code, "attachment", Preview.Format("attachment", "{}"));
            Generated(code, "image and file", Preview.Format("userMessage",
                "{\"content\":[{\"type\":\"localImage\",\"path\":\"private\"},{\"type\":\"input_file\",\"file\":\"private\"}]}"));
            Generated(code, "timeout", Preview.Format("error", "{\"message\":\"timeout\"}"));
            Generated(code, "quota", Preview.Error("{\"codexErrorInfo\":\"usageLimitExceeded\"}"));
            Generated(code, "approval", Preview.Waiting("item/commandExecution/requestApproval", "{}"));
            string files = Preview.Format("fileChange",
                "{\"changes\":[{\"path\":\"private/a.cs\",\"diff\":\"private\"},{}],\"status\":\"completed\"}");
            Generated(code, "files", files);
            Check(files != null && files.Contains("a.cs"), code + " file basename");

            // User content is never translated, even if it resembles a built-in label.
            Check(Preview.Format("agentMessage", "{\"text\":\"已完成\"}") == "已完成", code + " original message");
            Check(Preview.Format("userMessage", "{\"content\":[{\"type\":\"text\",\"text\":\"原文 Привет\"}]}") == "原文 Привет",
                code + " multilingual user text");
            Check(Preview.Format("mcpToolCall", "{\"arguments\":{\"title\":\"查看图片\"}}") == "查看图片", code + " original tool title");
            Check(Preview.Format("commandExecution","{\"command\":\"Get-Content src/Overlay.cs\",\"status\":\"completed\",\"durationMs\":4600}")=="Get-Content src/Overlay.cs",code+" command invariant");
            Check(Preview.Format("fileChange","{\"changes\":[{\"path\":\"src/Overlay.cs\",\"diff\":\"+a\\n-b\"}]}")=="Overlay.cs · +1 −1",code+" edit invariant");
            Check(Preview.Format("mcpToolCall","{\"title\":\"Vérifier l’affichage\",\"status\":\"failed\"}")=="Vérifier l’affichage",code+" no translated failure suffix");
            Check(Preview.Format("webSearch","{\"query\":\"API pagination\"}")=="API pagination",code+" no search prefix");
            Check(Preview.Format("userMessage","{\"content\":[{\"type\":\"localImage\",\"path\":\"x\"},{\"type\":\"text\",\"text\":\"日本語のテスト\"}]}")=="日本語のテスト",code+" caption invariant");
            string file = Preview.Format("attachment", "{\"filename\":\"private/已完成.pdf\"}");
            Check(file != null && file.Contains("已完成.pdf") && !file.Contains("private"), code + " original attachment basename");
        }

        [STAThread]
        static int Main()
        {
            Check(Loc.Code=="en" && Loc.Name("en")=="English","English bootstrap");
            Check(String.Join(",",Loc.Codes)=="en,zh-CN,zh-TW,ja,ko,ru","language order");
            Loc.Apply("auto","fr-FR");
            Check(Loc.Code=="en" && Loc.T("Working")=="Working","unsupported locale");
            Loc.Apply("auto","zh-Hant");
            Check(Loc.T("Working")=="進行中","follow Codex");
            Aliases("zh-CN", "zh", "zh-CN", "zh-Hans", "zh-Hans-CN");
            Aliases("zh-TW", "zh-TW", "zh_tw", "zh-Hant-HK", "zh-HK");
            Aliases("en", "en-GB", "en-US", "fr-FR", "zz-ZZ");
            Aliases("ja", "ja-JP");
            Aliases("ko", "ko-KR");
            Aliases("ru", "ru-RU");
            foreach (string code in new[] { "en", "zh-CN", "zh-TW", "ja", "ko", "ru", "en" })
                Verify(code);
            Console.WriteLine("Locale tests: {0} checks, {1} failures", checks, failures);
            return failures == 0 ? 0 : 1;
        }
    }
}
