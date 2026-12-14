using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;

namespace CodexFloat
{
    // File notifications can arrive in bursts, or only when a WAL handle closes.
    // Keep a single pending flag per category instead of queuing UI callbacks.
    internal sealed class Changes : IDisposable
    {
        readonly Feed feed;
        readonly List<FileSystemWatcher> watches=new List<FileSystemWatcher>();
        int data,logs,theme,force;
        readonly Probe state=new Probe(),history=new Probe(),log=new Probe();
        long nextProbe, nextFull;
        public Changes(Feed source,string root,string local)
        {
            feed=source;
            Watch(root,"*",false);
            Watch(local,"*.pending",true);
        }
        void Watch(string dir,string filter,bool approvals)
        {
            try {
                var watcher=new FileSystemWatcher(dir,filter) {
                    IncludeSubdirectories=approvals,
                    NotifyFilter=NotifyFilters.FileName|NotifyFilters.Size|NotifyFilters.LastWrite
                };
                watches.Add(watcher);
                FileSystemEventHandler onChange=(s,e)=>Signal(e.Name,approvals);
                watcher.Changed+=onChange;watcher.Created+=onChange;watcher.Deleted+=onChange;
                watcher.Renamed+=(s,e)=>{Signal(e.OldName,approvals);Signal(e.Name,approvals);};
                watcher.Error+=delegate {Interlocked.Exchange(ref force,1);Interlocked.Exchange(ref theme,1);};
                watcher.EnableRaisingEvents=true;
            } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(ArgumentException) {}
              catch(System.ComponentModel.Win32Exception) {}
        }
        void Signal(string name,bool approvals)
        {
            if(approvals) {Interlocked.Exchange(ref force,1);return;}
            if(String.Equals(name,"config.toml",StringComparison.OrdinalIgnoreCase)) {
                Interlocked.Exchange(ref theme,1);return;
            }
            if(name==null || !(name.EndsWith(".sqlite",StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith(".sqlite-wal",StringComparison.OrdinalIgnoreCase))) return;
            if(name.StartsWith("thread_history_",StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("state_",StringComparison.OrdinalIgnoreCase)) Interlocked.Exchange(ref data,1);
            if(name.StartsWith("logs_",StringComparison.OrdinalIgnoreCase)) Interlocked.Exchange(ref logs,1);
        }
        public bool ThemeChanged {get {return Interlocked.Exchange(ref theme,0)!=0;}}
        public bool Due(long now,bool active)
        {
            return (now>=nextProbe || now>=nextFull || Volatile.Read(ref data)!=0 ||
                Volatile.Read(ref force)!=0 || (active && Volatile.Read(ref logs)!=0));
        }
        // The worker alone owns these tiny read-only connections. No open transaction
        // or retained statement between probes. Reopen periodically after migrations.
        sealed class Probe : IDisposable
        {
            ReadDb db;
            string version;
            DateTime modified;
            public bool Changed(Feed source,string stem,bool reset)
            {
                try {
                    if(reset) Dispose();
                    if(db==null) {
                        var path=source.Locate(stem);
                        if(!File.Exists(path+"-wal")) {
                            var stamp=File.GetLastWriteTimeUtc(path);
                            bool dirty=modified!=stamp;
                            modified=stamp;
                            return dirty;
                        }
                        db=new ReadDb(path);
                    }
                    var value=db.Query("PRAGMA data_version")[0][0];
                    bool changed=version!=value;
                    version=value;
                    return changed;
                } catch(IOException) { Dispose();return true; }
                  catch(UnauthorizedAccessException) { Dispose();return true; }
            }
            public void Dispose(){if(db!=null) db.Dispose();db=null;version=null;modified=DateTime.MinValue;}
        }
        public List<Entry> Read(List<Entry> previous,bool active,bool requested)
        {
            long now=Clock.Now;
            bool full=Interlocked.Exchange(ref force,0)!=0 || requested || now>=nextFull;
            bool check=Interlocked.Exchange(ref data,0)!=0 || now>=nextProbe || full;
            bool checkLog=(Interlocked.Exchange(ref logs,0)!=0) || now>=nextProbe || full;
            if(now>=nextProbe || full) nextProbe=now+(active?500:3000);
            bool historyChanged=check && history.Changed(feed,"thread_history",full);
            bool changed=check && (historyChanged | state.Changed(feed,"state",full));
            bool logChanged=active && checkLog && log.Changed(feed,"logs",full);
            if(!active) log.Dispose();
            if(full || changed) {
                var result=feed.Read(full || historyChanged);
                if(full) nextFull=now+(active?30000:60000);
                if(!active && result.Any(x=>x.State==Kind.Active)) nextProbe=Math.Min(nextProbe,now+500);
                return result;
            }
            if(logChanged) {
                // Never mutate an Entry currently used by the UI from the worker.
                var copy=previous.Select(e=>e.Copy()).ToList();
                if(feed.ApplySignals(copy))
                    return copy.OrderBy(e=>e.State).ThenByDescending(e=>e.State==Kind.Retry?e.Updated:e.Started).ThenBy(e=>e.Id).ToList();
            }
            return null;
        }
        public void Dispose()
        {
            foreach(var w in watches) w.Dispose();
            state.Dispose();history.Dispose();log.Dispose();
        }
    }
}
