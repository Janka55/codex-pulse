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
        internal static string Expanded(string type,string json,string shown)
        {
            Map d=Parse(json,8388608);
            if(d==null || Hidden(d)) return null;
            var parts=new List<string>();
            Action<string> add=value=>{
                if(!String.IsNullOrWhiteSpace(value) && value!=shown && !parts.Contains(value)) parts.Add(value);
            };
            switch(Key(type)) {
                case "commandexecution":
                    add(EventTitle(d));add(Command(d));add(S(d,"aggregatedOutput"));add(S(d,"output"));
                    break;
                case "websearch":
                    var web=Obj(d,"action");
                    add(S(web,"query"));add(S(web,"pattern"));add(S(web,"url"));
                    foreach(var q in List(web,"queries")) add(q as string);
                    break;
                case "plan":
                    foreach(var step in List(d,"plan")) add(S(step as Map,"step"));
                    break;
                case "filechange":
                    foreach(var obj in List(d,"changes")) {
                        var change=obj as Map;
                        string path=S(change,"path");
                        var kind=Obj(change,"kind");
                        string dest=S(kind,"movePath")+S(kind,"move_path");
                        if(dest!="") path+=" → "+dest;
                        parts.Add(path+"\n"+S(change,"diff"));
                    }
                    break;
                case "mcptoolcall": case "dynamictoolcall": case "toolcall":
                    Map args=Obj(d,"arguments") ?? Obj(d,"input") ?? Parse(S(d,"arguments"));
                    foreach(string name in new[]{"title","command","cmd","query","code","script","input","path","url","pattern","text","message"})
                        add(S(args,name));
                    var result=Obj(d,"result");
                    add(S(result,"text"));
                    foreach(var items in new[]{List(result,"content"),List(d,"contentItems")})
                        foreach(var obj in items) {
                            var part=obj as Map;
                            switch(Key(S(part,"type"))) {
                                case "text":case "inputtext":case "outputtext":add(S(part,"text"));break;
                            }
                        }
                    add(S(Obj(d,"error"),"message"));
                    break;
                default:return null;
            }
            return String.Join("\n\n",parts);
        }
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
            return raw!=""?raw:Loc.T("工具");
        }
        static string Web(Map d)
        {
            Map action = Obj(d,"action");
            string kind = Key(S(action,"type"));
            string location = S(action,"url");
            if (location == "") location = S(d,"url");
            if (kind=="openpage" || kind=="open") return location!=""?location:Loc.T("查看网页");
            if (kind == "findinpage" || kind == "find")
            {
                string pattern = Description(S(action,"pattern"),55);
                if(pattern=="") return location==""?Loc.T("查看网页"):location;
                return pattern;
            }
            string query = S(action,"query");
            if (query == "") query = S(d,"query");
            if (query == "" && List(action,"queries").Count > 0) query = List(action,"queries")[0] as string;
            query = Description(query,105);
            return query == "" ? Loc.T("搜索网络资料") : query;
        }
        static string Action(string type, Map d)
        {
            switch (type)
            {
                case "commandexecution": case "shellexecution": case "execcommand": return Command(d);
                case "dynamictoolcall": case "mcptoolcall": case "toolcall": case "functioncall": case "customtoolcall": return Tool(d);
                case "collabagenttoolcall": return S(d,"tool")==""?Loc.T("子任务"):Tool(d);
                case "imageview": case "viewimage":
                    string file = FileLabel(S(d,"path"));
                    return !Regex.IsMatch(file,@"(?i)\.(?:png|jpe?g|bmp|webp|gif|svg|avif)$") ? Loc.T("查看图片") : file;
                case "imagegeneration": case "imagegenerationcall": case "imagegen": return Loc.T("生成图片");
                case "websearch": case "websearchcall": return Web(d);
                case "contextcompaction": case "compaction": return Loc.T("压缩上下文");
                case "fileupload": case "attachment": case "fileattachment":
                    string attachment = FileLabel(S(d,"filename"));
                    if (attachment == "") attachment = FileLabel(S(d,"name"));
                    return attachment == "" ? Loc.T("处理附件") : attachment;
                case "audio": case "transcription": return Loc.T("转写音频");
                case "videogeneration": return Loc.T("生成视频");
                case "sleep": return Loc.T("等待下一次检查");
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
            if(Hidden(d)) return Loc.T("〔已隐藏〕");
            string state=Key(S(d,"status"));
            if(type=="dynamictoolcall" && Object.Equals(Get(d,"success"),false)) state="failed";
            switch(state) {
                case "error": case "failed": outcome=Loc.T("操作失败");break;
                case "cancelled": case "canceled": case "interrupted": outcome=Loc.T("操作已中断");break;
                case "declined": case "denied": case "rejected": outcome=Loc.T("操作被拒绝");break;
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
                        case "completed": return Loc.T("子任务已完成");
                        case "interrupted": return Loc.T("子任务已中断");
                        case "started": return Loc.T("子任务已启动");
                        case "interacted": return Loc.T("子任务有新消息");
                        case "failed": return Loc.T("子任务执行失败");
                        default: return Loc.T("子任务有新进展");
                    }
                case "enteredreviewmode": return Loc.T("正在审查代码");
                case "exitedreviewmode": return Loc.T("代码审查结束");
                case "streamerror": case "error": case "retry": case "reconnecting":
                    return Retrying(type,json)?Loc.T("连接中断，正在重试"):Error(json);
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
                    case "completed": case "success": case "succeeded": return Loc.T("上下文已压缩");
                    case "inprogress": case "running": case "started": return Loc.T("正在压缩上下文");
                    case "":
                        if(finished.HasValue) return Loc.T(finished.Value?"上下文已压缩":"正在压缩上下文");
                        break;
                }
            }
            if (type == "dynamictoolcall" || type == "mcptoolcall" || type == "toolcall" ||
                type == "functioncall" || type == "customtoolcall")
            {
                string title = ToolTitle(d);
                if(title!="") return title;
            }
            if(type=="sleep" && Ended(state)) return Loc.T("等待结束");
            if((type=="contextcompaction" || type=="compaction") && (state=="failed" || state=="error"))
                return Loc.T("{0}失败",Loc.T("压缩上下文"));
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
            string reason=ErrorKey(errorJson);
            if(reason.Contains("responsetoomanyfailedattempts")) return Loc.T("多次重连失败，请检查网络");
            if (reason.Contains("usagelimit") || reason.Contains("quota")) return Loc.T("可用额度已用完");
            if (reason.Contains("ratelimit") || reason.Contains("429")) return Loc.T("请求过于频繁，请稍后重试");
            if (reason.Contains("contextwindow") || reason.Contains("contextlength")) return Loc.T("对话内容超出上下文长度限制");
            if (reason.Contains("unauthorized") || reason.Contains("401") || reason.Contains("authentication")) return Loc.T("登录状态失效，请重新登录");
            if (reason.Contains("permission") || reason.Contains("forbidden") || reason.Contains("403")) return Loc.T("权限不足，请检查授权");
            if (reason.Contains("timeout") || reason.Contains("timed out")) return Loc.T("请求超时，请重试");
            if (reason.Contains("network") || reason.Contains("connect") || reason.Contains("stream") || reason.Contains("http")) return Loc.T("连接出现问题，请检查网络");
            if (reason.Contains("sandbox")) return Loc.T("本地执行环境出现异常");
            if (reason.Contains("server") || reason.Contains("overloaded")) return Loc.T("服务暂时不可用，请稍后重试");
            return Loc.T("本轮执行失败，请打开对话查看详情");
        }
    }
}
