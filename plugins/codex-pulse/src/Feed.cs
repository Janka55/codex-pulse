using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CodexFloat
{
    internal enum Kind { Retry, Quota, Approval, Waiting, Blocked, Failed, Quiet, Active, Unread, Stopped }

    internal sealed class Entry
    {
        public string Id, HistoryId, Turn, Title, Detail, Token, ActionStatus;
        public bool Thinking, Replying, TitleFromPreview, Recovered, ConnectionFailure;
        public EditStats Edit;
        public long Progress,RetrySince;
        public bool Disconnected {get{return State==Kind.Retry || ConnectionFailure;}}
        public bool Alert {get{return Disconnected || State==Kind.Quota;}}
        internal Entry Copy(){return (Entry)MemberwiseClone();}
        public Kind State;
        public long Updated, Started, DurationMs;
        public bool UsesRelativeTime {get {return State==Kind.Active || State==Kind.Retry;}}
        public long ElapsedMs
        {
            get {
                // Only the completed turn's recorded duration. No estimate from timestamps or tool items.
                return State==Kind.Unread && DurationMs>0 && DurationMs<=Clock.MaxStamp ? DurationMs : 0;
            }
        }
        public string Key { get { return Id + "/" + Turn; } }
        public string Label
        {
            get
            {
                switch(State) {
                    case Kind.Retry: return Loc.T("Reconnecting");
                    case Kind.Quota: return Loc.T("Usage limit reached");
                    case Kind.Approval: return Loc.T("Approval");
                    case Kind.Waiting: return Loc.T("Your reply");
                    case Kind.Blocked: return Loc.T("Blocked");
                    case Kind.Failed: return Loc.T("Error");
                    case Kind.Quiet: return Loc.T("Check");
                    case Kind.Unread: return Loc.T("Done");
                    case Kind.Stopped: return Loc.T("Stopped");
                    default: return Replying?Loc.T("Replying"):Thinking?Loc.T("Thinking"):ActionStatus??(Recovered?Loc.T("Resumed"):Loc.T("Working"));
                }
            }
        }
    }

    internal static class Clock
    {
        public static long Now { get { return (DateTime.UtcNow.Ticks - 621355968000000000L) / 10000; } }
        public const long Minute = 60000, Day = 86400000, MaxStamp = 253402300799999L;
        public static long Stamp(string s)
        {
            long n;
            return !long.TryParse(s,out n) ? 0 : n < 100000000000 ? n * 1000 : n;
        }
        public static string Ago(long stamp)
        {
            long d = Math.Max(0,Now-stamp);
            if (d < 3000) return Loc.T("Just now");
            if (d < Minute) return Loc.T("{0}s ago",d/1000);
            if (d < 60*Minute) return Loc.T("{0}m ago",d/Minute);
            if (d < Day) return Loc.T("{0}h ago",d/(60*Minute));
            return Loc.T("{0}d ago",d/Day);
        }
        public static string LocalTime(long stamp)
        {
            if(stamp<=0 || stamp>MaxStamp) return "—";
            return DateTimeOffset.FromUnixTimeMilliseconds(stamp).ToLocalTime()
                .ToString("HH':'mm",System.Globalization.CultureInfo.InvariantCulture);
        }
        public static string Duration(long ms)
        {
            if(ms<=0 || ms>MaxStamp) return "";
            if(ms<1000) return Loc.T("Took <1 s");
            long seconds=ms/1000;
            string value=seconds<60 ? Loc.T("{0} s",seconds) :
                seconds<3600 ? Loc.T("{0} min {1} s",seconds/60,seconds%60) :
                Loc.T("{0} h {1} min {2} s",seconds/3600,seconds/60%60,seconds%60);
            return Loc.T("Took {0}",value);
        }
    }

    // The optional hook never decides an approval or stores the command or arguments.
    internal static class Approval
    {
        public static string FileFor(string dir, string id, string turn)
        {
            Guid a,b;
            if(!Guid.TryParse(id,out a)||!Guid.TryParse(turn,out b)) return null;
            return Path.Combine(dir, a.ToString("N")+"-"+b.ToString("N")+".pending");
        }
        public static void Observe(string dir,TextReader input)
        {
            try {
                var obj = new JavaScriptSerializer {MaxJsonLength=4194304}.Deserialize<Dictionary<string,object>>(input.ReadToEnd());
                if ((string)obj["hook_event_name"]!="PermissionRequest") return;
                var file=FileFor(dir,obj["session_id"] as string,obj["turn_id"] as string);
                if(file==null) return;
                Directory.CreateDirectory(dir);
                File.WriteAllText(file,"");
                foreach(var old in Directory.GetFiles(dir, "*.pending"))
                    if(File.GetLastWriteTimeUtc(old) < DateTime.UtcNow.AddDays(-1)) File.Delete(old);
            } catch { }
        }
        public static long Stamp(string dir, string id, string turn)
        {
            var f=FileFor(dir,id,turn);
            if(f==null || !File.Exists(f)) return 0;
            return (File.GetLastWriteTimeUtc(f).Ticks-621355968000000000L)/10000;
        }
    }

    internal sealed partial class Feed
    {
        readonly string root,local;
        public Feed(string root,string local)
        {
            this.root=root; this.local=local;
        }
        internal string Locate(string stem)
        {
            var path = Directory.GetFiles(root,stem+"_*.sqlite")
                .Where(p=>Path.GetFileNameWithoutExtension(p).Substring(stem.Length+1).All(char.IsDigit))
                .OrderByDescending(p=>File.GetLastWriteTimeUtc(p)).FirstOrDefault();
            if(path==null) throw new FileNotFoundException(stem);
            return path;
        }
        // A Codex home can contain active chats created under multiple identities.
        // Scope discovery to that directory and apply the same visibility rules to all.
        const string Filter = @"archived=0 AND (thread_source IS NULL OR thread_source='user')
            AND coalesce(source,'') NOT LIKE '%subagent%' AND agent_nickname IS NULL
            AND (agent_path IS NULL OR agent_path='/root')";
        // Read the event header separately. No reasoning payload, raw tool result or
        // command output is needed to show that a task is moving.
        const string Recent=" FROM thread_items WHERE thread_id=? AND turn_id=? ";
        const string TimeColumn="coalesce(completed_at_ms,started_at_ms,created_at_ms)";
        string payload, order, latestTurn, revision, rolloutPath;
        void Prepare(ReadDb meta,ReadDb db)
        {
            if(payload!=null) return;
            rolloutPath=meta.Query("PRAGMA table_info(threads)").Any(x=>x[1]=="rollout_path")
                ? "substr(t.rollout_path,-128)" : "NULL";
            bool hasDuration=db.Query("PRAGMA table_info(thread_turns)").Any(x=>x[1]=="duration_ms");
            latestTurn="SELECT turn_id,status,started_at,completed_at,error_json,"+
                (hasDuration?"duration_ms":"NULL")+
                ",thread_id,rollout_ordinal FROM thread_turns WHERE thread_id=? ORDER BY rollout_ordinal DESC LIMIT 1";
            bool updated=db.Query("PRAGMA table_info(thread_items)").Any(x=>x[1]=="updated_at_ordinal");
            revision=updated?",updated_at_ordinal":"";
            order=updated
                ? " ORDER BY updated_at_ordinal DESC,rollout_ordinal DESC " : " ORDER BY rollout_ordinal DESC ";
            bool json=false;
            try {json=db.Query("SELECT json_valid('{}')")[0][0]=="1";} catch(IOException) {}
            // Older Windows SQLite versions may lack JSON functions.
            string data=json ? @"CASE
                WHEN item_type='commandExecution' AND completed_at_ms IS NULL AND json_valid(item_json)
                THEN json_set(json_remove(item_json,'$.aggregatedOutput','$.output'),'$.latestOutput',
                    substr(coalesce(json_extract(item_json,'$.aggregatedOutput'),json_extract(item_json,'$.output')),-2048))
                WHEN item_type IN ('commandExecution','mcpToolCall','dynamicToolCall','toolCall','webSearch','imageGeneration')
                AND json_valid(item_json) THEN json_remove(item_json,'$.aggregatedOutput','$.result','$.results',
                    '$.output','$.error','$.contentItems','$.image','$.inputImages')
                ELSE item_json END" : "item_json";
            string compactStatus=json ? @"CASE WHEN json_valid(item_json)
                THEN json_object('status',json_extract(item_json,'$.status')) END" : "NULL";
            payload=@"item_type,CASE WHEN item_type IN ('reasoning','functionCallOutput') THEN NULL
                WHEN length(CAST(item_json AS BLOB))>8388608 THEN NULL
                WHEN item_type IN ('contextCompaction','compaction') THEN "+compactStatus+@"
                ELSE "+data+" END,"+TimeColumn+",rollout_ordinal,completed_at_ms";
        }
        // Rotated rollouts end in -<chat UUID>_<history UUID>.jsonl[.zst].
        // Only the history tables use the second ID. Never open the path or
        // follow a reference to another chat (including archived chats).
        static readonly Regex SegmentFile=new Regex(
            @"(?:^|[\\/])rollout-[^\\/]+-(?<chat>[0-9a-f-]{36})_(?<segment>[0-9a-f-]{36})\.jsonl(?:\.zst)?\z",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        string[] LatestTurn(ReadDb meta,ReadDb hist,string id,string path)
        {
            var original=hist.Query(latestTurn,id).FirstOrDefault();
            if(String.IsNullOrEmpty(path) || path.IndexOf('_')<0) return original;
            var match=SegmentFile.Match(path);
            Guid segment;
            if(!match.Success || !String.Equals(match.Groups["chat"].Value,id,StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(match.Groups["segment"].Value,"D",out segment)) return original;
            string historyId=segment.ToString("D");
            if(historyId==id || meta.Query("SELECT 1 FROM threads WHERE id=?",historyId).Count!=0) return original;
            var current=hist.Query(latestTurn,historyId).FirstOrDefault();
            if(current==null) return original;
            if(original==null) return current;
            long start=Clock.Stamp(current[2]), previous=Clock.Stamp(original[2]);
            if(start!=previous && start>0 && previous>0) return start>previous?current:original;
            long currentOrdinal,originalOrdinal;
            return long.TryParse(current[7],out currentOrdinal) && long.TryParse(original[7],out originalOrdinal)
                && currentOrdinal<originalOrdinal ? original:current;
        }

        // Cache only the text used by the overlay. A new event, completion, or
        // in-place revision forces a reread, even if the new text is identical.
        sealed class Update
        {
            public string Token,Body,Question,ActionStatus;
            public bool Thinking,Quota;
            public EditStats Edit;
            public long Timestamp,Checked,Progress,Retry;
        }
        readonly Dictionary<string,Update> cache=new Dictionary<string,Update>();
        Update Events(ReadDb history,Entry e,bool live)
        {
            // The newest public event owns the row. Older timestamps are used only
            // to tell whether a pending response retry has already recovered.
            var head=history.Rows("SELECT item_type,"+TimeColumn+",rollout_ordinal,completed_at_ms,started_at_ms"+revision+
                Recent+" AND item_type NOT IN ('functionCallOutput','hookPrompt') "+order+"LIMIT 1",e.HistoryId,e.Turn).FirstOrDefault();
            if(head==null) return new Update();
            string token=Loc.Code+"|"+e.HistoryId+"|"+String.Join("|",head)+"|"+e.State;
            Update old;
            if(cache.TryGetValue(e.Key,out old) && old.Token==token && (!live || !historyChanged) &&
                Clock.Now-old.Checked < (live?(revision==""?3000:15000):60000)) return old;
            string type=head[0];
            var u=new Update{Token=token,Timestamp=Clock.Stamp(head[1]),Thinking=live && type=="reasoning" && Clock.Stamp(head[3])==0,Checked=Clock.Now};
            if(live) {
                var progress=history.Rows("SELECT max(stamp) FROM (SELECT coalesce(started_at_ms,completed_at_ms,created_at_ms) AS stamp"+
                    Recent+" AND item_type NOT IN ('userMessage','error','subAgentActivity','hookPrompt','streamError','retry','reconnecting','functionCallOutput') "+
                    order+"LIMIT 24)",e.HistoryId,e.Turn).FirstOrDefault();
                if(progress!=null) u.Progress=Clock.Stamp(progress[0]);
            }
            bool isError=type=="error" || type=="streamError" || type=="retry" || type=="reconnecting";
            if(e.State==Kind.Failed && !isError) return u;
            if(type!="reasoning") {
                var raw=history.Rows("SELECT "+payload+Recent+" AND rollout_ordinal=CAST(? AS INTEGER) LIMIT 1",
                    e.HistoryId,e.Turn,head[2]).FirstOrDefault();
                if(raw!=null) {
                    string json=raw[1]??"{}";
                    bool? finished=Clock.Stamp(head[3])>0 ? true : live ? false : (bool?)null;
                    if(isError && e.State!=Kind.Unread) u.Body=Preview.QuotaDetail(json);
                    u.Quota=u.Body!=null;
                    if(!u.Quota) u.Body=Preview.Format(type,json,finished,out u.Question,out u.ActionStatus,out u.Edit);
                    if(live && isError && !u.Quota && Preview.Retrying(type,json)) u.Retry=u.Timestamp;
                }
            }
            if(live && !u.Quota && u.Question==null) {
                // A pending async question keeps its badge while later work leads the line.
                var candidates=history.Rows("SELECT "+payload+Recent+@"AND (item_type='userMessage'
                    OR (item_type='agentMessage' AND item_json LIKE '%""questions""%[%')
                    OR item_type IN ('requestUserInput','userInputRequest','permissionRequest','approvalRequest'))
                    ORDER BY rollout_ordinal DESC LIMIT 32",e.HistoryId,e.Turn);
                foreach(var row in candidates) {
                    if(row[0]=="userMessage") break;
                    u.Question=Preview.Waiting(row[0],row[1]??"{}");
                    if(u.Question!=null || row[0]!="agentMessage") break;
                }
            }
            cache[e.Key]=u;
            return u;
        }
        void Describe(Entry e, ReadDb history,bool live)
        {
            var u=Events(history,e,live);
            e.Detail=u.Body??(live?Loc.T("Processing your request"):Loc.T("Task ended. Click to open the chat."));
            e.Token=u.Token;e.Edit=u.Edit;e.ActionStatus=u.ActionStatus;
            e.Progress=u.Progress;e.RetrySince=u.Retry;
            if(live && u.Timestamp>0) e.Updated=Math.Max(e.Started,u.Timestamp);
            if(u.Quota) {e.State=Kind.Quota;e.Token=null;return;}
            if(!live) return;
            var stamp=Math.Max(Approval.Stamp(local,e.Id,e.Turn),Approval.Stamp(Path.Combine(local,"approvals"),e.Id,e.Turn));
            if(stamp>0 && stamp>=e.Updated && Clock.Now-stamp<Clock.Day) {
                e.State=Kind.Approval;e.Edit=null;
                e.Detail=Loc.T("Review a new permission request in Codex");e.Updated=stamp;
            } else if(!String.IsNullOrEmpty(u.Question)) {
                e.State=u.Question==Preview.ApprovalHint?Kind.Approval:Kind.Waiting;
                if(u.Body==null) e.Detail=u.Question;
            } else if(e.State==Kind.Blocked) {
                e.Detail=u.Body??Loc.T("Open the chat to see what’s blocking progress");
            } else if(e.State==Kind.Active && e.Updated<Clock.Now-4*Clock.Minute) {
                e.State=Kind.Quiet;e.Detail=Loc.T("No recent updates");e.Edit=null;
            }
            e.Thinking=u.Thinking && e.State==Kind.Active;
            if(e.Thinking) e.Detail=Loc.T("Thinking");
        }

        // Some clients persist contextCompaction only on completion. Match the live
        // span within this turn in SQLite. Only the timestamp leaves the database.
        internal static long CompactionStamp(ReadDb logs, string thread, string turn, long after, long now)
        {
            if(String.IsNullOrEmpty(turn) || after>=now) return 0;
            long since=Math.Max(after,now-4*Clock.Minute);
            var row=logs.Query(@"SELECT ts*1000+ts_nanos/1000000 FROM logs
                WHERE thread_id=? AND ts BETWEEN CAST(? AS INTEGER) AND CAST(? AS INTEGER)
                AND ((target IN ('codex_core::compact_remote_v2::attempt','codex_core::session::world_state')
                      AND instr(feedback_log_body,'run_auto_compact{')>0)
                  OR (target='codex_api::sse::responses' AND instr(feedback_log_body,'response.compaction.compacting')>0))
                AND instr(feedback_log_body,?)>0
                ORDER BY ts DESC,ts_nanos DESC LIMIT 1",thread,(since/1000).ToString(),
                (now/1000).ToString(),"turn.id=\""+turn+"\"").FirstOrDefault();
            long stamp=row==null?0:Clock.Stamp(row[0]);
            return stamp>since && stamp<=now ? stamp : 0;
        }
        bool historyChanged;
        public List<Entry> Read(){return Read(true);}
        internal List<Entry> Read(bool changed)
        {
            historyChanged=changed;
            var list=new List<Entry>();
            using(var meta=new ReadDb(Locate("state")))
            using(var hist=new ReadDb(Locate("thread_history"))) {
                Prepare(meta,hist);
                var threads=meta.Query(@"SELECT t.id,substr(coalesce(nullif(t.name,''),nullif(t.title,''),t.preview),1,512),
                      t.updated_at_ms,r.first_unread_turn,
                      coalesce(nullif(t.name,''),nullif(t.title,'')) IS NULL,"+rolloutPath+@"
                    FROM threads t LEFT JOIN thread_read_receipts r ON r.thread_id=t.id
                    WHERE "+Filter+@" AND (t.updated_at_ms>=CAST(? AS INTEGER) OR r.first_unread_turn IS NOT NULL)
                    ORDER BY t.updated_at_ms DESC",(Clock.Now-Clock.Day).ToString());
                foreach(var t in threads) {
                    var turn=LatestTurn(meta,hist,t[0],t[5]);
                    if(turn==null) continue;
                    long started=Clock.Stamp(turn[2]), end=Clock.Stamp(turn[3]);
                    bool unread=!String.IsNullOrWhiteSpace(t[3]), live=false;
                    Kind kind;
                    switch(turn[1]) {
                        case "inProgress": case "in_progress": case "running": kind=Kind.Active; live=true; break;
                        case "waitingForInput": case "waitingForUserInput": kind=Kind.Waiting; live=true; break;
                        case "waitingForApproval": kind=Kind.Approval; live=true; break;
                        case "blocked": kind=Kind.Blocked; live=true; break;
                        case "failed": case "error":
                            if(!unread && Math.Max(end,started)<Clock.Now-Clock.Day) continue;
                            kind=Kind.Failed; break;
                        case "interrupted": if(!unread) continue; kind=Kind.Stopped; break;
                        case "completed": if(!unread) continue; kind=Kind.Unread; break;
                        default: continue;
                    }
                    var e=new Entry{Id=t[0],HistoryId=turn[6],Turn=turn[0],Title=Preview.SingleLine(t[1]),TitleFromPreview=t[4]=="1",State=kind,Started=started,
                        Updated=live?Math.Max(started,Clock.Stamp(t[2])):end>0?end:Clock.Stamp(t[2])};
                    if(kind==Kind.Unread) long.TryParse(turn[5],out e.DurationMs);
                    if(String.IsNullOrWhiteSpace(e.Title)) e.Title=Loc.T("Untitled chat");
                    string quota=kind==Kind.Unread?null:Preview.QuotaDetail(turn[4]);
                    if(kind==Kind.Failed && String.IsNullOrWhiteSpace(turn[4])) {
                        // Some clients persist the final error only on the latest item.
                        var item=Events(hist,e,false);
                        if(item.Quota) quota=item.Body;
                    }
                    if(quota!=null) {
                        e.State=Kind.Quota;e.Detail=quota;
                    } else if(kind==Kind.Failed) {
                        e.Detail=Preview.Error(turn[4]);
                        e.ConnectionFailure=Preview.ConnectionError(turn[4]);
                    } else {
                        Describe(e,hist,live);
                        if(kind==Kind.Active && e.State!=Kind.Quota && Preview.Retrying("error",turn[4]) && e.RetrySince==0)
                            e.RetrySince=e.Updated;
                    }
                    list.Add(e);
                }
            }
            ApplySignals(list);
            foreach(var key in retries.Keys.Where(k=>!list.Any(e=>e.Key==k && e.State==Kind.Retry)).ToList()) retries.Remove(key);
            var visible=new HashSet<string>(list.Select(x=>x.Key));
            foreach(var k in cache.Keys.Where(k=>!visible.Contains(k)).ToList()) cache.Remove(k);
            return list.OrderBy(e=>e.State).ThenByDescending(e=>e.State==Kind.Retry?e.Updated:e.Started).ThenBy(e=>e.Id).ToList();
        }
    }

    internal sealed class Pager
    {
        public int Page {get;private set;}
        public int Size {get;private set;}
        public int Count {get;private set;}
        public int Pages {get {return Math.Max(1,(Count+Size-1)/Size);}}
        public void Set(int count,int maxRows,bool reset)
        {
            int pos=Page*Size;
            Size=Math.Min(99,Math.Max(1,maxRows)); Count=Math.Max(0,count);
            Page=reset?0:Math.Min(pos/Size,Pages-1);
        }
        public void Step(int direction) { Page=(Page+direction+Pages)%Pages; }
        public IEnumerable<Entry> Current(List<Entry> all) { return all.Skip(Page*Size).Take(Size); }
    }
}
