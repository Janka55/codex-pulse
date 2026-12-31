using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using CodexFloat;

internal static class FeedTests
{
    static int checks, failures;
    static string Id(int n) { return "00000000-0000-0000-0000-" + n.ToString("x12"); }
    static string Turn(int n) { return Id(1000+n); }
    static void Test(bool value, string label)
    {
        checks++;
        if (!value) { failures++; Console.WriteLine("FAIL " + label); }
    }

    static void PagerTests()
    {
        var p = new Pager();
        p.Set(0, 5, true);
        p.Step(-1);
        Test(p.Size==5 && p.Page==0 && p.Pages==1 && !p.Current(new List<Entry>()).Any(), "empty feed");
        foreach (int size in new[] { 1, 2, 3, 5, 99 })
        {
            int count=size==99 ? 203 : 12;
            var all=Enumerable.Range(1,count).Select(n=>new Entry { Id=Id(n) }).ToList();
            p.Set(count,size,true);
            int pages=1+(count-1)/size;
            string label=" [limit " + size + "]";
            Test(p.Size==size && p.Pages==pages && p.Page==0, "page count and reset" + label);
            var cycle=new List<Entry>();
            for(int i=0;i<pages;i++)
            {
                Test(p.Page==i && p.Current(all).Count()==Math.Min(size,count-i*size), "page size and index" + label);
                cycle.AddRange(p.Current(all));
                p.Step(1);
            }
            Test(p.Page==0 && cycle.SequenceEqual(all), "exactly once and wrap" + label);
            p.Step(-1);
            Test(p.Page==pages-1 && p.Current(all).SequenceEqual(all.Skip((pages-1)*size)), "backwards wrap" + label);
            p.Set(2,size,false);
            Test(p.Page==(size==1?1:0) && p.Size==size, "clamp after removal" + label);
        }
        var items=Enumerable.Range(1,21).Select(n=>new Entry { Id=Id(n) }).ToList();
        p.Set(items.Count,5,true); p.Step(1);
        foreach(int next in new[]{3,2,1,5,99})
        {
            Entry first=p.Current(items).First();
            p.Set(items.Count,next,false);
            Test(p.Size==next && p.Page==items.IndexOf(first)/next && p.Current(items).Contains(first),
                "keep first visible entry on limit change to " + next);
        }
        p.Set(21,0,true);
        Test(p.Size==1 && p.Pages==21, "zero limit clamped");
        p.Set(21,-5,true);
        Test(p.Size==1 && p.Pages==21, "negative limit clamped");
        p.Set(100,100,true);
        Test(p.Size==99 && p.Pages==2, "limit clamped to 99");
        p.Step(1); p.Set(0,3,false);
        Test(p.Page==0 && p.Pages==1, "reset after last entry removed");
    }

    static void Stamp(string local, int n, string kind)
    {
        var obj=new {hook_event_name=kind,session_id=Id(n),turn_id=Turn(n),tool_name="never-write-this",tool_input="private"};
        Approval.Observe(local,new StringReader(new JavaScriptSerializer().Serialize(obj)));
    }

    static void FeedChecks(string root)
    {
        string local=Path.Combine(root,"local"), fixture=Path.Combine(root,"fixture 测试");
        Directory.CreateDirectory(local);
        Stamp(local,30,"PreToolUse");
        Test(Approval.Stamp(local,Id(30),Turn(30))==0,"other events ignored");
        Approval.Observe(local,new StringReader("not-json"));
        Test(Approval.FileFor(local,"../invalid",Turn(30))==null && !Directory.GetFiles(local).Any(),"invalid hook ignored");
        foreach(int n in new[] {30,31,32}) Stamp(local,n,"PermissionRequest");
        File.SetLastWriteTimeUtc(Approval.FileFor(local,Id(31),Turn(31)),DateTime.UtcNow.AddMinutes(-8));
        File.SetLastWriteTimeUtc(Approval.FileFor(local,Id(32),Turn(32)),DateTime.UtcNow.AddDays(-2));
        Test(Directory.GetFiles(local,"*.pending").Length==3 &&
             Directory.GetFiles(local).All(f=>new FileInfo(f).Length==0),"zero-byte stamps");
        Test(Approval.Stamp(local,Id(30),Turn(31))==0,"stamp limited to one turn");

        var feed=new Feed(fixture,local);
        var rows=feed.Read();
        var byId=rows.ToDictionary(e=>e.Id);
        Func<int,Entry> row = n => byId.ContainsKey(Id(n)) ? byId[Id(n)] : new Entry();
        Action<int,Kind> state = (n,k) => Test(byId.ContainsKey(Id(n)) && row(n).State==k,"fixture "+n+" expected "+k);
        foreach(int n in new[]{4,13,14,15,16,17,18,21,22,24,25})
            Test(!byId.ContainsKey(Id(n)),"omit fixture "+n);
        Test(rows.Count==53,"only expected entries");
        Test(rows.All(e=>e.ElapsedMs==0),"legacy data never estimates duration");
        foreach(int n in new[]{1,2,8,19,20,26,29,31,32,36,38,39,40,42,43,64}) state(n,Kind.Active);
        foreach(int n in new[]{3,12,37}) state(n,Kind.Unread);
        foreach(int n in new[]{5,23}) state(n,Kind.Failed);
        foreach(int n in new[]{6,33}) state(n,Kind.Blocked);
        foreach(int n in new[]{7,27,35,41}) state(n,Kind.Waiting);
        foreach(int n in new[]{10,28,30,34}) state(n,Kind.Approval);
        state(9,Kind.Stopped); state(11,Kind.Quiet);
        Test(rows.Select(x=>x.State).Distinct().SequenceEqual(new[]{Kind.Retry,Kind.Quota,Kind.Approval,Kind.Waiting,Kind.Blocked,
             Kind.Failed,Kind.Quiet,Kind.Active,Kind.Unread,Kind.Stopped}),"priority order");
        Test(rows.Where(e=>e.State==Kind.Active).First().Id==Id(20),"newer active first across local accounts");
        Func<int,string,bool> includes=(n,text)=>(row(n).Detail??"").Contains(text);
        Test(row(1).Detail=="pytest -q","command leads after hidden output");
        Test(row(1).Title=="**测试** 登录" && row(2).Title=="标题" && row(29).Title=="预览","title fallbacks");
        Test(!row(1).TitleFromPreview && !row(2).TitleFromPreview && row(29).TitleFromPreview,"distinguish preview from a real title");
        Test(row(2).Detail=="核对截图","caption without injected attachment label");
        Test(row(3).Detail=="已完成" && row(37).Detail=="最终答复","latest unread result");
        Test(row(5).Detail=="timeout from server","failed reason");
        Test(row(6).Detail=="缺少依赖" && !String.IsNullOrWhiteSpace(row(33).Detail),"blocked detail");
        Test(includes(7,"网页") && !includes(7,"选择主题") && row(8).Detail=="PNG",
             "latest web action with unresolved async question");
        Test(row(26).Title=="未命名对话" && row(26).Detail=="查看图片","bounded large payload");
        Test(row(29).Detail=="1. 分析\n2. 修复","plan formatting");
        Test(includes(35,"同时处理其他任务") && !includes(35,"未答问题"),
             "later message preserves unanswered question across empty questions array");
        Test(includes(38,"校验依赖版本") && !includes(38,"准备校验文件"),"large MCP result preserves safe title");
        Test(row(39).Thinking && row(39).Label=="思考中" && row(39).Detail=="思考中",
             "thinking only shows current status");
        Test(row(40).Detail=="pytest -q" && row(40).Label=="操作失败" && row(40).State==Kind.Active,"failed tool status separate from original body");
        Test(includes(41,"选择目录"),"pending request visible");
        Test(row(42).Detail=="正在处理本轮请求","unknown event does not replay older activity");
        Test(includes(43,"使用新版模板"),"user input newer than earlier reply");
        foreach(int n in new[]{44,45,47,49})
            Test(row(n).State==Kind.Active && row(n).Detail=="正在压缩上下文",
                 "live compaction "+n);
        Test(row(46).Detail=="准备工作","ignore unrelated, stale and wrong-turn markers");
        Test(row(48).Detail=="上下文已压缩","history completion without a status");
        Test(row(50).Thinking && row(50).Edit==null && row(50).Detail=="思考中","no stale edits or counts while thinking");
        Test(row(51).Disconnected && includes(51,"2/5") && row(51).Updated-row(51).RetrySince==3000,"retain attempt count and series start");
        Test(!row(52).Disconnected,"never adopt another turn or MCP retries");
        Test(row(53).State==Kind.Failed && row(53).Disconnected,"terminal network failure");
        Test(row(54).State==Kind.Retry && row(55).State==Kind.Retry && includes(55,"3/5"),"structured and unquoted retry");
        Test(row(56).Replying && !row(56).Thinking && row(56).Detail=="正在回复","message start beats closed reasoning, rejects other turn");
        Test(row(57).Detail=="初稿","initial revision");
        foreach(int n in new[]{58,60,61})
            Test(row(n).State==Kind.Quota && row(n).Alert && !row(n).Disconnected && !row(n).UsesRelativeTime && row(n).Label=="额度已耗尽","quota alert "+n);
        Test(row(58).Detail==row(58).Label,"quota needs only the visible message");
        Test(row(59).State==Kind.Failed && !row(59).Alert,"rate limit is not usage exhaustion");
        Test(!row(62).Alert && !row(63).Alert,"ignore chat and tool text");
        string log=Path.Combine(fixture,"logs_2.sqlite");
        File.Move(log,log+".offline");
        var offline=feed.Read().ToDictionary(e=>e.Id);
        Test(offline[Id(44)].Detail=="准备工作" && offline[Id(48)].Detail=="上下文已压缩","history works without logs");
        Test(!offline[Id(56)].Thinking && !offline[Id(56)].Replying,"closed reasoning is not live when logs unavailable");
        File.Move(log+".offline",log);
        Func<Entry,string> visible=e=>e.Title+e.Label+e.Detail;
        Test(rows.All(e=>!visible(e).Contains("internal-")),"no private outputs, reasoning, summaries or unknown fields");
        Test(rows.All(e=>!String.IsNullOrWhiteSpace(e.Detail) && Preview.SingleLine(visible(e)).IndexOfAny(new[]{'\r','\n'})<0),"single line");
        Test(rows.All(e=>e.Key==e.Id+"/"+e.Turn && !String.IsNullOrEmpty(e.Label)),"entry identity and labels");
        string legacy=Path.Combine(local,"scope");
        Test(!File.Exists(legacy),"fresh feed does not pin an account");
        File.WriteAllText(legacy,Convert.ToBase64String(new byte[32]));
        Test(new Feed(fixture,local).Read().Select(e=>e.Id).SequenceEqual(rows.Select(e=>e.Id)),
            "restart ignores a legacy account scope");
        Test(!byId.ContainsKey(Id(65)),"other Codex data directories are not scanned");

        foreach(string path in Directory.GetFiles(Path.Combine(root,"next"),"*.sqlite"))
            File.Copy(path,Path.Combine(fixture,Path.GetFileName(path)),true);
        byId=feed.Read().ToDictionary(e=>e.Id);
        Test(row(65).Detail=="新对话进展" && row(65).State==Kind.Active && byId.ContainsKey(Id(1)),
            "new local account appears without restarting or losing earlier chats");
        Test(byId.ContainsKey(Id(67)) && row(67).State==Kind.Unread &&
            new[]{66,68,69}.All(i=>!byId.ContainsKey(Id(i))),"read, agent and archive rules still apply across accounts");
        Test(row(61).State==Kind.Active && row(61).Detail=="继续处理" && !row(61).Alert,"new activity clears quota");
        Test(row(57).Detail=="修订后","same ordinal, timestamp and type, new text");
        Test(!row(56).Replying && row(56).Detail=="正文第一行\n正文第二行","persisted message replaces phase");
        Test(!byId.ContainsKey(Id(3)) && byId.ContainsKey(Id(4)) && row(4).State==Kind.Unread,"receipt changes");
        Test(row(7).State==Kind.Active && includes(7,"theme.css") && !includes(7,"选择主题"),"answer clears request and new file action leads");
        Test(!row(39).Thinking && includes(39,"已完成检查"),"new reply ends thinking");
        Test(row(40).State==Kind.Active && includes(40,"已改用备用方案"),"reply after failed tool");
        Test(row(41).State==Kind.Active && includes(41,"继续处理目录"),"answered input request resumes");
        Test(includes(43,"已切换模板"),"reply newer than user input");
        Test(row(44).Detail=="上下文已压缩" && row(45).Detail=="继续工作","new activity supersedes live compaction");
        Test(new[]{51,54,55}.All(i=>row(i).State==Kind.Active && row(i).Recovered && !row(i).Disconnected && includes(i,"连接后继续")),"actual progress clears retry");
        Test(byId.Values.All(e=>!visible(e).Contains("internal-")),"no private data after refresh");
        Test(!byId.ContainsKey(Id(30)),"completed turn overrides stamp");
        var durations=new Feed(fixture,local).Read().ToDictionary(e=>e.Id);
        Test(durations[Id(4)].ElapsedMs==138000,"use recorded turn duration, not timestamp difference");
        Test(durations[Id(12)].ElapsedMs==0&&durations[Id(37)].ElapsedMs==0,"negative and null durations omitted");
        Test(durations.Values.Where(e=>e.State!=Kind.Unread).All(e=>e.ElapsedMs==0),"no duration for other states");
        Stamp(local,31,"PermissionRequest");
        Test(!File.Exists(Approval.FileFor(local,Id(32),Turn(32))),"expired stamp cleanup");
    }

    // State and history may be committed separately. A new local account must
    // appear when the second database catches up, without a forced refresh.
    static void NewChatChecks(string root)
    {
        string dir=Path.Combine(root,"new-chat"), local=Path.Combine(root,"new-chat-local");
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(local);
        foreach(string path in Directory.GetFiles(Path.Combine(root,"fixture 测试"),"*.sqlite"))
            File.Copy(path,Path.Combine(dir,Path.GetFileName(path)));
        File.WriteAllText(Path.Combine(local,"scope"),Convert.ToBase64String(new byte[32]));
        using(var changes=new Changes(new Feed(dir,local),dir,local)) {
            var list=changes.Read(new List<Entry>(),true,true);
            Test(list.Any(e=>e.Id==Id(1)) && list.All(e=>e.Id!=Id(65)),"existing local chats before new account");
            foreach(string file in new[]{"state_5.sqlite","thread_history_1.sqlite"}) {
                var target=Path.Combine(dir,file);
                File.Copy(Path.Combine(root,"next",file),target,true);
                File.SetLastWriteTimeUtc(target,DateTime.UtcNow.AddSeconds(2));
                Test(System.Threading.SpinWait.SpinUntil(delegate {
                    if(changes.Due(Clock.Now,true)) list=changes.Read(list,true,false)??list;
                    return file=="state_5.sqlite"
                        ? list.All(e=>e.Id!=Id(3))
                        : list.Any(e=>e.Id==Id(65) && e.State==Kind.Active && e.Detail=="新对话进展");
                },2500),"live discovery after "+file);
                if(file=="state_5.sqlite") Test(list.All(e=>e.Id!=Id(65)),"no phantom row before first turn");
            }
        }
    }

    static void SegmentChecks(string root)
    {
        string dir=Path.Combine(root,"segments"), local=Path.Combine(root,"segment-local");
        Directory.CreateDirectory(local);
        Stamp(local,30,"PermissionRequest");
        var feed=new Feed(dir,local);
        var rows=feed.Read().ToDictionary(e=>e.Id);
        Func<int,Entry> row=n=>rows.ContainsKey(Id(n)) ? rows[Id(n)] : new Entry();
        Test(row(1).Turn==Turn(1) && row(1).Detail=="pytest -q" && row(1).State==Kind.Active,
            "live continuation wins over an old completed turn and keeps the original chat ID");
        Test(row(7).State==Kind.Waiting,"pending question in a continuation");
        Test(row(30).State==Kind.Approval,"approval marker uses original chat ID");
        Test(row(37).State==Kind.Unread && row(37).Detail=="最终答复","compressed continuation with no original history");
        Test(row(44).Detail=="正在压缩上下文" && row(51).Disconnected,"log signals use original chat ID");
        Test(row(60).State==Kind.Quota,"error item comes from continuation");
        Test(row(2).Detail=="核对截图" && row(36).Turn==Turn(36),"fall back if segment is empty or older");
        Test(row(8).Turn==Turn(8) && !rows.ContainsKey(Id(4)),"ignore mismatched or independently owned history");
        Test(rows.Count==53 && !rows.ContainsKey(Id(5001)),"one row per logical chat");
    }

    static void ChangeChecks(string root)
    {
        string dir=Path.Combine(root,"next"), local=Path.Combine(root,"observer");
        Directory.CreateDirectory(local);
        var feed=new Feed(dir,local);
        using(var changes=new Changes(feed,dir,local)) {
            var list=changes.Read(new List<Entry>(),true,true);
            Test(list.Count>0 && changes.Read(list,true,false)==null,"unchanged data skips full scan");
            File.WriteAllText(Path.Combine(dir,"config.toml"),"[desktop]");
            Test(System.Threading.SpinWait.SpinUntil(()=>changes.ThemeChanged,1500),"theme file notification");
            Test(!changes.Due(Clock.Now+100,true),"theme does not invalidate feed");
            Stamp(local,31,"PermissionRequest");
            Test(System.Threading.SpinWait.SpinUntil(()=>changes.Due(Clock.Now+100,true),1000),"approval notification");
            var next=changes.Read(list,true,false);
            Test(next!=null && next.Single(e=>e.Id==Id(31)).State==Kind.Approval,"immediate approval refresh");
            File.SetLastWriteTimeUtc(Path.Combine(dir,"thread_history_1.sqlite"),DateTime.UtcNow.AddSeconds(2));
            Test(System.Threading.SpinWait.SpinUntil(()=>changes.Due(Clock.Now+100,true),1000),"history notification");
            Test(changes.Read(next,true,false)!=null,"changed history refresh");
            Test(changes.Due(Clock.Now+2500,true),"missing notification fallback");
        }
    }

    // Optional live probe reads just the active thread in memory. It never instantiates
    // Feed, logs an ID or stores any conversation data.
    static void Probe()
    {
        string anchor=Environment.GetEnvironmentVariable("CODEX_SESSION_ID");
        if(String.IsNullOrWhiteSpace(anchor)) anchor=Environment.GetEnvironmentVariable("CODEX_THREAD_ID");
        string home=Environment.GetEnvironmentVariable("CODEX_HOME");
        if(String.IsNullOrWhiteSpace(home)) home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
        Guid id;
        if(!Guid.TryParse(anchor,out id)) { Test(false,"live session missing"); return; }
        try
        {
            using(var m=new ReadDb(Path.Combine(home,"state_5.sqlite")))
            using(var h=new ReadDb(Path.Combine(home,"thread_history_1.sqlite")))
            {
                var meta=m.Query("SELECT t.archived,r.first_unread_turn IS NOT NULL FROM threads t LEFT JOIN thread_read_receipts r ON t.id=r.thread_id WHERE t.id=?",anchor);
                var turns=h.Query("SELECT turn_id,status FROM thread_turns WHERE thread_id=? ORDER BY rollout_ordinal DESC LIMIT 1",anchor);
                Test(meta.Count==1 && turns.Count==1,"live metadata");
                if(turns.Count==0) return;
                var items=h.Query(@"SELECT item_type,item_json FROM thread_items
                    WHERE thread_id=? AND turn_id=? AND item_type IN ('agentMessage','userMessage','plan')
                    AND length(CAST(item_json AS BLOB))<=131072 ORDER BY rollout_ordinal DESC LIMIT 3",anchor,turns[0][0]);
                bool readable=items.Any(i=>!String.IsNullOrWhiteSpace(Preview.Format(i[0],i[1])));
                Console.WriteLine("Live threads={0} turns={1} messages={2} readable={3} active={4}",
                    meta.Count, turns.Count, items.Count,readable,turns[0][1]=="inProgress");
                Test(readable,"live message preview");
            }
        }
        catch { Test(false,"live probe unavailable"); }
    }
    static int Main(string[] args)
    {
        Loc.Set("zh-CN"); // This fixture also checks that user text survives unchanged.
        PagerTests();
        NewChatChecks(args[0]);
        SegmentChecks(args[0]);
        FeedChecks(args[0]);
        ChangeChecks(args[0]);
        if(args[1]=="live") Probe();
        Console.WriteLine("Checks={0} failures={1}",checks,failures);
        return failures==0 ? 0 : 1;
    }
}
