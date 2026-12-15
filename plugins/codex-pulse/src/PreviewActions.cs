using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace CodexFloat
{
    // Prefer public message and action text before falling back to display labels.
    internal static partial class Preview
    {
        static bool Hidden(Map d)
        {
            Map moderation=Obj(d,"moderation");
            return moderation!=null && S(Obj(moderation,"display"),"mode")!="show" &&
                (Obj(moderation,"display")!=null || Object.Equals(Get(moderation,"moderated"),true));
        }
        static string Description(string value, int length)
        {
            return Clean(value, MaxLine);
        }
        static string Plan(Map d)
        {
            string text=Message(d);
            if(text!="") return text;
            IList steps = List(d, "plan");
            if (steps.Count == 0) steps = List(d,"steps");
            string todo = "", current = "";
            string last="";
            foreach (object step in steps)
            {
                Map row = step as Map;
                string label = S(row,"step");
                if (label == "") label = S(row,"text");
                string state = Key(S(row,"status"));
                if (state == "inprogress" || state == "running") current = label;
                else if (state == "completed" || state == "done") last=label;
                else if (todo == "") todo = label;
            }
            return Clean(current!=""?current:todo!=""?todo:last,MaxLine,true);
        }
        static string EventTitle(Map d)
        {
            foreach(string text in new[]{S(d,"progressTitle"),S(Obj(d,"progress"),"title"),S(Obj(d,"progress"),"message"),
                S(d,"title"),S(d,"displayName"),S(d,"statusText"),S(d,"statusMessage"),
                S(Obj(d,"_meta"),"openai/toolInvocation/invoking")}) {
                string title=Description(text,MaxLine);
                if(title!="") return title;
            }
            return "";
        }
        static string ToolTitle(Map d)
        {
            Map args = Obj(d,"arguments") ?? Obj(d,"input");
            if (args == null) args = Parse(S(d,"arguments"));
            string title=EventTitle(d);
            if(title=="") title=S(args,"title");
            if(title!="" && title!=S(d,"tool") && title!=S(d,"name")) return title;
            if(Key(S(d,"tool")).EndsWith("updateplan") && List(args,"plan").Count!=0) return Plan(args);
            foreach(var field in new[]{"command","cmd","query","code","script","input","path","url","pattern","text","message","description","search","sql","file","filePath","expression","content"}) {
                string value=S(args,field);
                if(!String.IsNullOrWhiteSpace(value)) return value;
            }
            if(args==null && S(d,"arguments")!="") return S(d,"arguments");
            if(S(d,"input")!="") return S(d,"input");
            return title;
        }
        static string Tool(Map d)
        {
            string raw=S(d,"tool")!=""?S(d,"tool"):S(d,"name");
            return raw!=""?raw:Loc.T("Tool");
        }
        static string Web(Map d)
        {
            Map action = Obj(d,"action");
            string kind = Key(S(action,"type"));
            string location = S(action,"url");
            if (location == "") location = S(d,"url");
            if (kind=="openpage" || kind=="open") return location!=""?location:Loc.T("Open web page");
            if (kind == "findinpage" || kind == "find")
            {
                string pattern = Description(S(action,"pattern"),55);
                if(pattern=="") return location==""?Loc.T("Open web page"):location;
                return pattern;
            }
            string query = S(action,"query");
            if (query == "") query = S(d,"query");
            if (query == "" && List(action,"queries").Count > 0) query = List(action,"queries")[0] as string;
            query = Description(query,105);
            return query == "" ? Loc.T("Search the web") : query;
        }
        static string Action(string type, Map d)
        {
            switch (type)
            {
                case "commandexecution": case "shellexecution": case "execcommand": return Command(d);
                case "dynamictoolcall": case "mcptoolcall": case "toolcall": case "functioncall": case "customtoolcall": return Tool(d);
                case "collabagenttoolcall": return S(d,"tool")==""?Loc.T("Subtask"):Tool(d);
                case "imageview": case "viewimage":
                    string file = FileLabel(S(d,"path"));
                    return !Regex.IsMatch(file,@"(?i)\.(?:png|jpe?g|bmp|webp|gif|svg|avif)$") ? Loc.T("View image") : file;
                case "imagegeneration": case "imagegenerationcall": case "imagegen": return Loc.T("Generate image");
                case "websearch": case "websearchcall": return Web(d);
                case "contextcompaction": case "compaction": return Loc.T("Compact context");
                case "fileupload": case "attachment": case "fileattachment":
                    string attachment = FileLabel(S(d,"filename"));
                    if (attachment == "") attachment = FileLabel(S(d,"name"));
                    return attachment == "" ? Loc.T("Process attachment") : attachment;
                case "audio": case "transcription": return Loc.T("Transcribe audio");
                case "videogeneration": return Loc.T("Generate video");
                case "sleep": return Loc.T("Wait for next check");
                default: return null;
            }
        }

        public static string Format(string itemType, string json, bool? finished=null)
        {
            string question,outcome;EditStats edit;
            return Format(itemType,json,finished,out question,out outcome,out edit);
        }
        internal static string Format(string itemType, string json, bool? finished, out string pending,out string outcome,out EditStats edit)
        {
            pending=null;outcome=null;edit=null;
            if (Key(itemType) == "reasoning") return null;
            Map d = Parse(json);
            string type = Kind(itemType, d);
            if (type == "reasoning" || type == "functioncalloutput" || type=="hookprompt") return null;
            if(Hidden(d)) return Loc.T("[Hidden]");
            string state=Key(S(d,"status"));
            if(type=="dynamictoolcall" && Object.Equals(Get(d,"success"),false)) state="failed";
            switch(state) {
                case "error": case "failed": outcome=Loc.T("Action failed");break;
                case "cancelled": case "canceled": case "interrupted": outcome=Loc.T("Action interrupted");break;
                case "declined": case "denied": case "rejected": outcome=Loc.T("Action declined");break;
            }
            pending = Pending(type, d);
            if (pending != null) {
                if(type=="agentmessage" || type=="assistantmessage") {
                    string original=Message(d);
                    if(original!="") return original;
                }
                return pending;
            }
            if(
               type=="websearch" || type=="websearchcall" || type=="imageview" || type=="imagegeneration" ||
               type=="subagentactivity" || type=="collabagenttoolcall" || type=="plan" || type=="planupdate") {
                string original=EventTitle(d);
                if(original!="") return original;
            }
            switch (type)
            {
                case "plan": case "planupdate": case "updateplan":
                    string plan = Plan(d);
                    return plan == "" ? null : plan;
                case "agentmessagedelta": case "plandelta": case "outputtextdelta": return S(d,"delta");
                case "usermessage": case "agentmessage": case "assistantmessage": case "message":
                    if (type == "message" && S(d, "role") != "assistant" && S(d, "role") != "user") return null;
                    string message = Message(d);
                    return message == "" ? null : message;
                case "subagentactivity":
                    switch (Key(S(d, "kind")))
                    {
                        case "completed": return Loc.T("Subtask complete");
                        case "interrupted": return Loc.T("Subtask interrupted");
                        case "started": return Loc.T("Subtask started");
                        case "interacted": return Loc.T("New subtask message");
                        case "failed": return Loc.T("Subtask failed");
                        default: return Loc.T("Subtask updated");
                    }
                case "enteredreviewmode": return Loc.T("Reviewing code");
                case "exitedreviewmode": return Loc.T("Code review complete");
                case "streamerror": case "error": case "retry": case "reconnecting":
                    return QuotaDetail(d,json)??(Retrying(type,json)?Loc.T("Connection lost · Retrying"):Error(json));
                case "mcptoolcallprogress": case "toolprogress": case "progress":
                    return S(d,"message")!=""?S(d,"message"):S(d,"text")!=""?S(d,"text"):EventTitle(d);
                case "commandexecutionoutputdelta": case "filechangeoutputdelta": return S(d,"delta");
            }
            if(type=="commandexecution" && finished==false && !Ended(state)) {
                string output=S(d,"latestOutput");
                if(output=="") output=S(d,"aggregatedOutput");
                if(!String.IsNullOrWhiteSpace(output)) {
                    output=output.TrimEnd();
                    int start=output.LastIndexOfAny(new[]{'\n','\r'})+1;
                    if(start>0 || output.Length<2048) return output.Substring(start);
                    return "…"+output.Substring(1);
                }
            }
            if(type=="sleep" && state=="" && finished.HasValue) state=finished.Value?"completed":"running";
            if(type=="contextcompaction" || type=="compaction")
            {
                switch(state)
                {
                    case "completed": case "success": case "succeeded": return Loc.T("Context compacted");
                    case "inprogress": case "running": case "started": return Loc.T("Compacting context");
                    case "":
                        if(finished.HasValue) return Loc.T(finished.Value?"Context compacted":"Compacting context");
                        break;
                }
            }
            if (type == "dynamictoolcall" || type == "mcptoolcall" || type == "toolcall" ||
                type == "functioncall" || type == "customtoolcall")
            {
                string title = ToolTitle(d);
                if(title!="") return title;
            }
            if(type=="sleep" && Ended(state)) return Loc.T("Wait finished");
            if((type=="contextcompaction" || type=="compaction") && (state=="failed" || state=="error"))
                return Loc.T("Failed · {0}",Loc.T("Compact context"));
            if(type=="filechange" || type=="applypatch") return Files(d,out edit);
            string action=Action(type,d);
            if(!String.IsNullOrWhiteSpace(action)) return action;
            return null;
        }

        static string ErrorKey(string errorJson)
        {
            Map d = Parse(errorJson);
            Map e = Obj(d, "error") ?? d;
            string reason = Key(S(e, "codexErrorInfo") + " " + S(e, "code") + " " + S(e, "message"));
            var info=Obj(e,"codexErrorInfo");
            if(info!=null) foreach(var k in info.Keys) reason+=" "+Key(k);
            if (e == null && errorJson != null) reason = Key(errorJson.Substring(0, Math.Min(2048, errorJson.Length)));
            return reason;
        }
        static bool QuotaCode(string code)
        {
            switch(Key(code)) {
                case "usagelimitexceeded": case "usagelimitreached": case "insufficientquota":
                case "quotaexceeded": case "quotaexhausted": case "billinghardlimitreached":
                case "creditsexhausted": case "insufficientcredits": return true;
                default: return false;
            }
        }
        // Only call for turn errors and error events. Rate limits can mention quota too.
        public static string QuotaDetail(string json)
        {
            return String.IsNullOrWhiteSpace(json)?null:QuotaDetail(Parse(json),json);
        }
        static string QuotaDetail(Map data,string json)
        {
            var error=Obj(data,"error")??data;
            string code=S(error,"codexErrorInfo");
            if(code=="") code=S(error,"codex_error_info");
            var info=Obj(error,"codexErrorInfo")??Obj(error,"codex_error_info");
            bool quota=QuotaCode(code) || QuotaCode(S(error,"code")) || QuotaCode(S(error,"type"));
            if(info!=null) foreach(string key in info.Keys) quota|=QuotaCode(key);
            string original=S(error,"message");
            if(!quota) {
                if(Key(code)=="ratelimitexceeded" || Key(S(error,"code"))=="ratelimitexceeded") return null;
                string message=(error==null?Clip(json??"",2048):original).ToLowerInvariant();
                quota=message.Contains("hit your usage limit") || message.Contains("usage limit reached") ||
                    message.Contains("usage limit has been reached") || message.Contains("reached your usage limit") ||
                    message.Contains("exceeded your current quota") || message.Contains("insufficient credits") ||
                    message.Contains("额度已耗尽") || message.Contains("额度已用完") || message.Contains("已达到使用上限");
            }
            return quota?Loc.T("Usage limit reached"):null;
        }
        public static bool Retrying(string type,string json)
        {
            Map d=Parse(json);
            if(Get(d,"willRetry")!=null) return Object.Equals(Get(d,"willRetry"),true);
            string k=Key(type);
            return k=="retry" || k=="reconnecting" || k=="streamerror";
        }
        public static bool ConnectionError(string json)
        {
            string r=ErrorKey(json);
            return r.Contains("connectionfailed") || r.Contains("streamdisconnected") || r.Contains("stream disconnected") ||
                r.Contains("network") || r.Contains("connection reset") || r.Contains("responsetoomanyfailedattempts") ||
                r.Contains("connection refused") || r.Contains("failed to connect") || r.Contains("websocket");
        }
        public static string Error(string errorJson)
        {
            var data=Parse(errorJson);
            string original=S(Obj(data,"error")??data,"message");
            if(!String.IsNullOrWhiteSpace(original)) return original;
            if(!String.IsNullOrWhiteSpace(errorJson) && QuotaDetail(data,errorJson)!=null) return Loc.T("Usage limit reached");
            string reason=ErrorKey(errorJson);
            if(reason.Contains("responsetoomanyfailedattempts")) return Loc.T("Reconnect attempts failed · Check your network");
            if (reason.Contains("ratelimit") || reason.Contains("429")) return Loc.T("Too many requests. Try again later.");
            if (reason.Contains("contextwindow") || reason.Contains("contextlength")) return Loc.T("Conversation exceeds the context limit");
            if (reason.Contains("unauthorized") || reason.Contains("401") || reason.Contains("authentication")) return Loc.T("Session expired. Sign in again.");
            if (reason.Contains("permission") || reason.Contains("forbidden") || reason.Contains("403")) return Loc.T("Access denied. Check permissions.");
            if (reason.Contains("timeout") || reason.Contains("timed out")) return Loc.T("Request timed out. Try again.");
            if (reason.Contains("network") || reason.Contains("connect") || reason.Contains("stream") || reason.Contains("http")) return Loc.T("Connection failed. Check your network.");
            if (reason.Contains("sandbox")) return Loc.T("Local environment error");
            if (reason.Contains("server") || reason.Contains("overloaded")) return Loc.T("Service unavailable. Try again later.");
            return Loc.T("Turn failed. Open the chat for details.");
        }
    }
}
