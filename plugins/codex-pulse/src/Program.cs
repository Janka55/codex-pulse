using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Reflection;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Threading;

[assembly: AssemblyTitle("Codex Pulse")]
[assembly: AssemblyDescription("Codex Pulse for Windows")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace CodexFloat
{
    internal sealed class Options
    {
        public bool Private;
        public bool KeepVisible=true;
        public const int DefaultMaxRows=3;
        public int MaxRows=DefaultMaxRows;
        public string Language="auto";
        public string Appearance="auto";
        public int Seconds=8;
        public double? X,Y;
        public const double MinWidth=320, MaxWidth=640, DefaultWidth=480;
        public double Width=DefaultWidth;
        public static double ClampWidth(double width)
        {
            if(double.IsInfinity(width) || double.IsNaN(width)) return DefaultWidth;
            return Math.Max(MinWidth,Math.Min(MaxWidth,Math.Round(width)));
        }
        public const int OpacityStep=5;
        public const double DefaultAlpha=0.70;
        public double Alpha=DefaultAlpha;
        public static int SnapOpacity(double percent)
        {
            return (int)(Math.Round(Math.Max(30,Math.Min(100,percent))/OpacityStep,
                MidpointRounding.AwayFromZero)*OpacityStep);
        }
        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexPulse"); } }
        static string FileName { get {return Path.Combine(Dir,"preferences.json");} }
        public static Options Load()
        {
            try {
                var x=new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(FileName));
                if(x.MaxRows<1 || x.MaxRows>99) x.MaxRows=DefaultMaxRows;
                x.Width=ClampWidth(x.Width);
                x.Language=Loc.Option(x.Language);
                x.Appearance=Theme.Option(x.Appearance);
                if(x.Seconds<1 || x.Seconds>3600) x.Seconds=8;
                x.Alpha=x.Alpha>=0.30 && x.Alpha<=1 ? SnapOpacity(x.Alpha*100)/100.0 : DefaultAlpha;
                return x;
            } catch {return new Options();}
        }
        public bool Save()
        {
            try {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FileName,new JavaScriptSerializer().Serialize(this));
                return true;
            } catch(IOException) {return false;} catch(UnauthorizedAccessException) {return false;}
        }
    }
    internal static class Program
    {
        internal const string Prefix=@"Local\CodexPulse_28B7167C_";
        static readonly string[] Ops={"show","rows","language","exit","hide","next","control"};
        static readonly List<EventWaitHandle> events=new List<EventWaitHandle>();
        static readonly List<RegisteredWaitHandle> handles=new List<RegisteredWaitHandle>();

        // The Store package has many helpers and may also be installed alongside
        // the CLI. Only the original desktop process in our session owns the UI.
        internal static Process Desktop(int launched)
        {
            int session;
            using(var current=Process.GetCurrentProcess()) session=current.SessionId;
            Process host=null;
            DateTime first=DateTime.MaxValue;
            foreach(var name in new[]{"ChatGPT","Codex"})
            foreach(var p in Process.GetProcessesByName(name)) {
                try {
                    if(p.SessionId!=session || p.StartTime>=first) continue;
                    string path=p.MainModule.FileName;
                    if(path.IndexOf(@"\WindowsApps\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)<0 ||
                       !path.EndsWith(@"__2p2nqsd0c76g0\app\"+name+".exe",StringComparison.OrdinalIgnoreCase)) continue;
                    first=p.StartTime;
                    if(host!=null) host.Dispose();
                    host=p;
                } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) {}
                  finally {if(p!=host) p.Dispose();}
            }
            if(host!=null && launched!=0 && host.Id!=launched) {host.Dispose();return null;}
            return host;
        }
        internal static void CloseWith(Process host,Window window)
        {
            host.Exited+=delegate {
                if(!window.Dispatcher.HasShutdownStarted)
                    window.Dispatcher.BeginInvoke(new Action(delegate {if(!window.Dispatcher.HasShutdownStarted) window.Close();}));
            };
            host.EnableRaisingEvents=true;
        }

        // Keep command IDs stable regardless of the order in the language menu.
        static readonly string[] WireCodes={"zh-CN","zh-TW","en","ja","ko","ru"};

        [STAThread] static int Main(string[] args)
        {
            string op=args.Length==0?"show":args[0].TrimStart('-').ToLowerInvariant();
            if(op=="control") return ControlClient.Send(args);
            if(op=="permission") { Approval.Observe(Path.Combine(Options.Dir,"approvals"),Console.In); return 0; }
            bool follow=op=="follow";
            int launched=0;
            if(follow) {
                if(args.Length>2 || (args.Length==2 && (!int.TryParse(args[1],out launched) || launched<=0))) return 2;
                op="show";
            }
            if(Array.IndexOf(Ops,op)<0) return 2;
            int input=0;
            if(op=="rows" && (args.Length!=2 || !int.TryParse(args[1],out input) || input<1 || input>99)) return 2;
            if(op=="language") {
                if(args.Length!=2 || (args[1]!="auto" && Loc.Option(args[1])=="auto")) return 2;
                input=Array.IndexOf(WireCodes,args[1])+1;
            }
            // During handoff only the updater's restart may acquire the instance lock.
            string handoff=Environment.GetEnvironmentVariable("CODEX_PULSE_HANDOFF");
            Environment.SetEnvironmentVariable("CODEX_PULSE_HANDOFF",null);
            if(!UpdateGate.AllowStart(handoff)) return 0;
            bool first;
            using(var single=new Mutex(true,Prefix+"Owner",out first))
            using(var data=MemoryMappedFile.CreateOrOpen(Prefix+"Settings",24,MemoryMappedFileAccess.ReadWrite))
            using(var values=data.CreateViewAccessor())
            {
                if(!first) {
                    if(follow) return 0; // A repeated desktop activation must not unhide the tray.
                    for(int i=0;i<16;i++) {
                        try { using(var e=EventWaitHandle.OpenExisting(Prefix+op)) {
                            if(op=="rows" || op=="language") values.Write(op=="rows"?0:4,input);
                            e.Set(); return 0;
                        } }
                        catch(WaitHandleCannotBeOpenedException) {Thread.Sleep(80);}
                    }
                    return 1;
                }
                if(op=="exit"||op=="hide"||op=="next") return 0;
                using(var host=follow?Desktop(launched):null) {
                    if(follow && host==null) return 0;
                    // Small, transparent windows do not need a separate D3D device.
                    System.Windows.Media.RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                    var app=new Application {ShutdownMode=ShutdownMode.OnMainWindowClose};
                    var o=Options.Load();
                    if(op=="rows") {o.MaxRows=input; o.Save();}
                    if(op=="language") {o.Language=args[1]; o.Save();}
                    string root=Environment.GetEnvironmentVariable("CODEX_HOME");
                    if(String.IsNullOrWhiteSpace(root)) root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
                    Theme.Root=root;
                    Theme.SetAppearance(o.Appearance);
                    Loc.Apply(o.Language,Theme.Locale);
                    var feed = new Feed(root,Options.Dir,Environment.GetEnvironmentVariable("CODEX_THREAD_ID"));
                    var win=new Overlay(o,feed){FollowPid=host==null?0:host.Id, Handoff=handoff};
                    app.MainWindow=win;
                    if(host!=null) {
                        try {CloseWith(host,win);}
                        catch(InvalidOperationException) {return 0;}
                        catch(System.ComponentModel.Win32Exception) {return 1;}
                    }
                    foreach(string name in Ops) {
                        string verb=name;
                        var signal=new EventWaitHandle(false,EventResetMode.AutoReset,Prefix+verb);
                        events.Add(signal);
                        handles.Add(ThreadPool.RegisterWaitForSingleObject(signal,delegate {
                            if(!app.Dispatcher.HasShutdownStarted) {
                                app.Dispatcher.BeginInvoke(new Action(delegate {
                                    if(verb=="control") {ControlClient.Receive(values,win);return;}
                                    if(verb=="rows") win.ChangeLimit(values.ReadInt32(0));
                                    else if(verb=="language") {
                                        int n=values.ReadInt32(4);
                                        if(n>=0&&n<=WireCodes.Length) win.SetLanguage(n==0?"auto":WireCodes[n-1]);
                                    }
                                    win.Command(verb);
                                }));
                            }
                        },null,Timeout.Infinite,false));
                    }
                    try {app.Run(win);}
                    finally {
                        foreach(var handle in handles) handle.Unregister(null);
                        foreach(var signal in events) signal.Dispose();
                        single.ReleaseMutex();
                    }
                }
            }
            return 0;
        }
    }
}
