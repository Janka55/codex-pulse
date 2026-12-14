using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodexFloat
{
    internal sealed partial class Feed
    {
        internal sealed class RetrySignal
        {
            public long First,Last;
            public int Attempt,Limit;
            internal string Text {
                get {
                    string attempt=Attempt>0 ? " "+Attempt+(Limit>=Attempt?"/"+Limit:"") : "";
                    return Loc.T("Connection lost · Retrying")+attempt;
                }
            }
        }
        readonly Dictionary<string,RetrySignal> retries=new Dictionary<string,RetrySignal>();

        // Both quoted and unquoted turn IDs occur. Extract only counters inside SQLite.
        // Ignore threadless remote-control, MCP and background connection messages.
        internal static RetrySignal RetryFromLog(ReadDb logs,string thread,string turn,long after,long now)
        {
            if(String.IsNullOrEmpty(turn) || after>=now) return null;
            const string sql=@"SELECT ts*1000+ts_nanos/1000000,
              CASE WHEN instr(feedback_log_body,' retries=')>0 THEN
                CAST(substr(feedback_log_body,instr(feedback_log_body,' retries=')+9,5) AS INTEGER) END,
              CASE WHEN instr(feedback_log_body,' max_retries=')>0 THEN
                CAST(substr(feedback_log_body,instr(feedback_log_body,' max_retries=')+13,5) AS INTEGER) END
              FROM logs WHERE thread_id=? AND ts BETWEEN CAST(? AS INTEGER) AND CAST(? AS INTEGER)
                AND target='codex_core::responses_retry' AND instr(feedback_log_body,'retrying')>0
                AND (instr(feedback_log_body,?)>0 OR instr(feedback_log_body,?)>0 OR instr(feedback_log_body,?)>0
                     OR instr(feedback_log_body,?)>0)
              ORDER BY ts DESC,ts_nanos DESC LIMIT 32";
            RetrySignal result=null;
            foreach(var r in logs.Rows(sql,thread,(after/1000).ToString(),(now/1000).ToString(),
                "turn.id=\""+turn+"\"","turn.id="+turn+" ","turn_id="+turn+" ","turn.id="+turn+"}")) {
                long stamp=Clock.Stamp(r[0]);
                if(stamp<=after || stamp>now) continue;
                if(result==null) {
                    result=new RetrySignal{Last=stamp};
                    Int32.TryParse(r[1],out result.Attempt);
                    Int32.TryParse(r[2],out result.Limit);
                }
                result.First=stamp;
            }
            return result;
        }

        // The history projection can lag the start of an output item by the
        // entire generation. Read only the item's public phase and time.
        internal static long OutputPhase(ReadDb db,string thread,string turn,long after,long now,out string phase)
        {
            phase=null;
            if(String.IsNullOrEmpty(turn) || after>=now) return 0;
            long since=Math.Max(after,now-4*Clock.Minute);
            var row=db.Rows(@"SELECT ts*1000+ts_nanos/1000000,CASE
                WHEN instr(feedback_log_body,'output_item_done')>0 THEN 'end'
                WHEN instr(feedback_log_body,'Output item item_type=""message""')>0 THEN 'reply'
                WHEN instr(feedback_log_body,'Output item item_type=""reasoning""')>0 THEN 'thinking'
                ELSE 'other' END
                FROM logs WHERE thread_id=? AND ts BETWEEN CAST(? AS INTEGER) AND CAST(? AS INTEGER)
                  AND target='codex_core::stream_events_utils'
                  AND (instr(feedback_log_body,'Output item item_type=')>0 OR instr(feedback_log_body,'output_item_done')>0)
                  AND (instr(feedback_log_body,?)>0 OR instr(feedback_log_body,?)>0 OR instr(feedback_log_body,?)>0 OR instr(feedback_log_body,?)>0)
                ORDER BY ts DESC,ts_nanos DESC LIMIT 1",thread,(since/1000).ToString(),(now/1000).ToString(),
                "turn.id=\""+turn+"\"","turn.id="+turn+" ","turn_id="+turn+" ","turn.id="+turn+"}").FirstOrDefault();
            if(row==null) return 0;
            long at=Clock.Stamp(row[0]);
            if(at<=since || at>now) return 0;
            phase=row[1];
            return at;
        }

        internal bool ApplySignals(List<Entry> entries)
        {
            bool changed=false;
            var live=entries.Where(e=>e.State==Kind.Active || e.State==Kind.Quiet || e.State==Kind.Retry).ToList();
            if(live.Count==0) return false;
            long now=Clock.Now;
            ReadDb logs=null;
            try {
                try {logs=new ReadDb(Locate("logs"));}
                catch(IOException) {} catch(UnauthorizedAccessException) {}
                foreach(var e in live) {
                    RetrySignal pending;
                    retries.TryGetValue(e.Key,out pending);
                    long progress=Math.Max(e.Started,e.Progress);
                    long stream=0;
                    string phase=null;
                    if(logs!=null) {
                        try {stream=OutputPhase(logs,e.Id,e.Turn,e.Token==null?e.Started:e.Updated,now,out phase);}
                        catch(IOException) {} catch(UnauthorizedAccessException) {}
                    }
                    if(phase=="reply" || phase=="thinking") {
                        progress=Math.Max(progress,stream);
                        if(e.RetrySince<stream) e.RetrySince=0;
                    }
                    if(pending!=null && progress>pending.Last) {
                        retries.Remove(e.Key);pending=null;
                        e.Recovered=true;
                    }
                    long compact=0;
                    if(logs!=null) {
                        try {
                            var marker=RetryFromLog(logs,e.Id,e.Turn,Math.Max(progress,pending==null?0:pending.Last),now);
                            if(marker!=null) {
                                if(pending!=null) marker.First=pending.First;
                                pending=marker;
                            }
                            compact=CompactionStamp(logs,e.Id,e.Turn,e.Updated,now);
                        } catch(IOException) {} catch(UnauthorizedAccessException) {}
                    }
                    if(e.RetrySince>0 && (pending==null || pending.Last<e.RetrySince))
                        pending=new RetrySignal{First=pending==null?e.RetrySince:pending.First,Last=e.RetrySince};
                    if(pending!=null) {
                        retries[e.Key]=pending;
                        string token="retry|"+pending.Last;
                        if(e.Token==token) continue;
                        e.State=Kind.Retry;e.Thinking=false;e.Replying=false;e.Edit=null;e.ItemOrdinal=null;e.Recovered=false;
                        e.RetrySince=pending.First;e.Updated=pending.Last;
                        e.Detail=pending.Text;e.Token=token;
                        changed=true;continue;
                    }
                    if(stream>compact && (phase=="reply" || phase=="thinking" || e.Replying || e.Thinking)) {
                        e.State=Kind.Active;e.Updated=stream;e.ActionStatus=null;e.Edit=null;e.ItemOrdinal=null;
                        e.Thinking=phase=="thinking";e.Replying=phase=="reply";e.Progress=progress;
                        e.Detail=e.Replying?Loc.T("Replying"):e.Thinking?Loc.T("Thinking"):Loc.T("Processing your request");
                        e.Token=phase+"|"+stream;changed=true;continue;
                    }
                    if(compact==0) continue;
                    changed=true;
                    e.State=Kind.Active;e.Thinking=false;e.Replying=false;e.Edit=null;e.ItemOrdinal=null;e.Updated=compact;e.ActionStatus=null;
                    e.Detail=Loc.T("Compacting context");
                    e.Token="compact|"+compact;
                }
            } finally {if(logs!=null) logs.Dispose();}
            return changed;
        }
    }
}
