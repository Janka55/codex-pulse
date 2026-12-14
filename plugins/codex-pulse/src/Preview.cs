using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace CodexFloat
{
    // The only source for colored counts is a parsed file change, never a display string.
    internal sealed class EditStats
    {
        internal readonly string Label;
        internal readonly int Added,Removed;
        internal EditStats(string label,int added,int removed)
        {
            Label=label;Added=added;Removed=removed;
        }
        internal string Text {get{return Label+" · +"+Added+" −"+Removed;}}
    }

    // Only use fields belonging to the current public item.
    internal static partial class Preview
    {
        const int MaxLine = 8388608;
        internal static string ApprovalHint { get { return Loc.T("Waiting for your approval"); } }
        static readonly object[] Empty = new object[0];

        static Map Parse(string json,int limit=MaxLine)
        {
            if (String.IsNullOrWhiteSpace(json) || json.Length > limit) return null;
            try
            {
                return new JavaScriptSerializer { RecursionLimit = 40, MaxJsonLength=limit }.DeserializeObject(json) as Map;
            }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }

        static object Get(Map d, string key)
        {
            object value;
            return d != null && d.TryGetValue(key, out value) ? value : null;
        }
        static string S(Map d, string key) { return Get(d, key) as string ?? ""; }
        static IList List(Map d, string key) { return Get(d, key) as IList ?? Empty; }
        static Map Obj(Map d, string key) { return Get(d, key) as Map; }
        static string Key(string value)
        {
            return (value ?? "").Replace("_", "").Replace("-", "").Replace("/", "").ToLowerInvariant();
        }
        static string Kind(string type, Map d)
        {
            return Key(String.IsNullOrWhiteSpace(type) ? S(d, "type") : type);
        }

        static string Clip(string s, int limit)
        {
            if (limit < 1) return "";
            if (s.Length <= limit) return s;
            int i = limit - 1;
            if (i > 0 && Char.IsHighSurrogate(s[i - 1])) i--;
            return s.Substring(0, i).TrimEnd() + "…";
        }
        // Keep source text intact for hover. The one-line view is laid out separately.
        public static string Clean(string text, int limit, bool original=false)
        {
            if(String.IsNullOrWhiteSpace(text) || limit<=0) return "";
            return Clip(text.Trim(),limit);
        }
        internal static string SingleLine(string text)
        {
            if(String.IsNullOrEmpty(text)) return "";
            return Regex.Replace(Clip(text,1024),@"[\r\n\t\u2028\u2029]+"," ").Trim();
        }
        static string MessageText(string text)
        {
            // Desktop attachments and quoted annotations precede the actual request.
            if(text!=null && (text.Contains("# Files mentioned by the user:") || text.Contains("<response-annotations>"))) {
                int pos=text.LastIndexOf("## My request:",StringComparison.Ordinal);
                if(pos>=0) text=text.Substring(pos+14);
            }
            if(text!=null && text.StartsWith("<environment_context>",StringComparison.Ordinal)) {
                int end=text.IndexOf("</environment_context>",StringComparison.Ordinal);
                if(end>=0) text=text.Substring(end+"</environment_context>".Length);
            }
            return Clean(text,MaxLine,true);
        }
        static string Message(Map d)
        {
            string text = MessageText(S(d, "text"));
            if (text.Length == 0) text = MessageText(S(d, "content"));
            if (text.Length != 0) return text;
            List<string> parts = new List<string>();
            int length = 0;
            string media = "";
            foreach (object part in List(d, "content"))
            {
                Map block = part as Map;
                string piece = "";
                switch (Key(S(block, "type")))
                {
                    case "text": case "inputtext": case "outputtext": case "refusal":
                        piece = MessageText(S(block, "text") + S(block, "refusal")); break;
                    case "image": case "localimage": case "imageurl": case "inputimage": case "outputimage":
                        if(media=="") media=Loc.T("[Image]"); break;
                    case "inputaudio": case "audio": case "localaudio": if(media=="") media=Loc.T("[Audio]"); break;
                    case "video": case "inputvideo": if(media=="") media=Loc.T("[Video]"); break;
                    case "file": case "inputfile": case "attachment": case "document":
                        string name = FileLabel(S(block, "filename"));
                        if (name == "") name = FileLabel(S(block, "name"));
                        if(media=="") media=name==""?Loc.T("[Attachment]"):name;
                        break;
                    case "skill": case "mention": piece = Clean(S(block, "name"), 40); break;
                    case "": piece = Clean(part as string, MaxLine,true); break;
                }
                if (piece.Length == 0) continue;
                parts.Add(piece);
                length += piece.Length + 1;
                if (length >= MaxLine) break;
            }
            return parts.Count==0?media:Clip(String.Join("\n", parts), MaxLine);
        }

        static bool Ended(string status)
        {
            switch (status)
            {
                case "completed": case "failed": case "cancelled": case "canceled": case "declined":
                case "interrupted": case "approved": case "denied": case "resolved": case "answered":
                case "rejected": case "success": case "succeeded": case "error": case "expired":
                    return true;
                default: return false;
            }
        }

        static string Pending(string type, Map d)
        {
            string status = Key(S(d, "status"));
            if (Ended(status) || Get(d, "answer") != null || Get(d, "response") != null ||
                Get(d, "completedAtMs") != null || Object.Equals(Get(d, "resolved"), true)) return null;
            string tool = Key(S(d, "tool"));
            if (type.Contains("requestapproval") || type.Contains("approvalrequest") ||
                type == "permissionrequest" || type == "requestpermissions" || type == "permissionsrequest" ||
                status == "awaitingapproval" || status == "waitingforapproval" || status == "pendingapproval")
                return ApprovalHint;
            Map args = Obj(d, "arguments");
            IList questions = List(d, "questions");
            if (questions.Count == 0) questions = List(args, "questions");
            bool request = type == "requestuserinput" || type == "userinputrequest" ||
                type == "toolrequestuserinput" || type == "elicitationrequest" ||
                type == "mcpserverelicitationrequest" || tool.EndsWith("requestuserinput") ||
                status == "waitingforinput" || status == "awaitinginput" || status == "waitingforuserinput";
            if (!request && !(type == "agentmessage" && questions.Count > 0)) return null;
            Map question = questions.Count > 0 ? questions[0] as Map : null;
            string label = S(question, "question");
            if (label == "") label = S(question, "title");
            if (label == "") label = S(d, "question");
            if (label == "") label = S(d, "message");
            if (label == "") label = S(d, "text");
            label = Clean(label, MaxLine,true);
            return label == "" ? Loc.T("Waiting for your input") : label;
        }
        public static string Waiting(string itemType, string json)
        {
            Map d = Parse(json);
            return Pending(Kind(itemType, d), d);
        }

        static string FileLabel(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Contains("://") || path.Length > 2048) return "";
            string name = path.Substring(Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\')) + 1);
            return name.Trim();
        }
        static string ChangeKind(Map file)
        {
            return Key(S(Obj(file, "kind"), "type") + S(file, "kind"));
        }
        static void CountLines(Map file, ref int added, ref int removed)
        {
            // Updates use unified hunks. Codex also stores creations and deletions as the
            // entire file, where a leading + or - may be ordinary source text.
            string diff = S(file, "diff"), kind = ChangeKind(file);
            if (diff.Length == 0) return;
            bool unified = diff.StartsWith("@@ ") || diff.StartsWith("diff ") ||
                (diff.StartsWith("--- ") && diff.Contains("\n+++ "));
            bool whole = kind == "add" || kind == "delete";
            using (var reader = new StringReader(diff))
            {
                string line;
                bool hunk = !unified;
                while ((line = reader.ReadLine()) != null)
                {
                    if (whole) { if (kind == "add") added++; else removed++; }
                    else if (line.StartsWith("@@ ")) hunk = true;
                    else if (line.StartsWith("diff ")) hunk = false;
                    else if (hunk && line.Length > 0)
                    {
                        if (line[0] == '+') added++;
                        if (line[0] == '-') removed++;
                    }
                }
            }
        }
        static string Files(Map d,out EditStats edit)
        {
            IList changes = List(d, "changes");
            int added = 0, removed = 0;
            var names = new List<string>();
            foreach (object entry in changes)
            {
                var file = entry as Map;
                CountLines(file, ref added, ref removed);
                if (names.Count == 2) continue;
                string name = FileLabel(S(file, "path"));
                if (name != "") names.Add(Clip(name, 35));
            }
            string label=EventTitle(d);
            if(label=="" && names.Count>0) {
                label=String.Join(", ",names);
                if(changes.Count>names.Count) label+=" ("+changes.Count+")";
                if(changes.Count==1) {
                    Map kind=Obj(changes[0] as Map,"kind");
                    string dest=FileLabel(S(kind,"movePath"));
                    if(dest=="") dest=FileLabel(S(kind,"move_path"));
                    if(dest!="") label+=" → "+dest;
                }
            }
            if(label=="") label=Loc.T("File changes");
            edit=added+removed>0?new EditStats(label,added,removed):null;
            return edit==null?label:edit.Text;
        }

        static string Command(Map d)
        {
            string command=S(d,"command");
            IList actions=List(d,"commandActions");
            // Desktop may put the unescaped script in commandActions even when
            // its type is unknown. Prefer it to the outer PowerShell launcher.
            if(actions.Count==1 && List(d,"command").Count==0) {
                string inner=S(actions[0] as Map,"command");
                if(!String.IsNullOrWhiteSpace(inner) &&
                    (String.IsNullOrWhiteSpace(command) ||
                    Regex.IsMatch(command,@"(?i)^(?:[""']?[^;\r\n]*[\\/])?(?:pwsh|powershell|cmd|bash|zsh|sh)(?:\.exe)?[""']?\s+[^;\r\n]*?(?:-command|-l?c|/c)\s+")))
                    return inner;
            }
            if(!String.IsNullOrWhiteSpace(command)) {
                var wrapped=Regex.Match(command,@"(?is)^(?:[""']?[^;\r\n]*[\\/])?(?:pwsh|powershell|cmd|bash|zsh|sh)(?:\.exe)?[""']?\s+(?:-\w+\s+)*(?:-command|-l?c|/c)\s+(.+)$");
                if(!wrapped.Success) return command;
                string body=wrapped.Groups[1].Value;
                return body.Length>2 && body[0]=='"' && body[body.Length-1]=='"'?body.Substring(1,body.Length-2):body;
            }
            var pieces=new List<string>();
            foreach(object obj in List(d,"command")) if(obj is string) pieces.Add((string)obj);
            if(pieces.Count>0) return String.Join(" ",pieces);
            foreach(object obj in actions) {
                var a=obj as Map;
                string text=S(a,"command");
                if(text=="") text=S(a,"path");
                if(text=="") text=S(a,"name");
                if(text!="") pieces.Add(text);
            }
            if(pieces.Count>0) return String.Join("\n",pieces);
            return S(d,"scriptPath")!=""?S(d,"scriptPath"):Loc.T("Command");
        }
    }
}
