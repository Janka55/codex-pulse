using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using Forms=System.Windows.Forms;

namespace CodexFloat
{
    // The first eight bytes of Settings are the legacy rows/language slots.
    // Serialize senders and use a private reply slot so a timeout can't deliver
    // an old result to a later caller. No polling or extra resident process.
    internal static class ControlClient
    {
        const int Capacity=4096;
        static string Channel(Guid id) {return Program.Prefix+"Request"+id.ToString("N");}
        static string Read(MemoryMappedViewAccessor view)
        {
            int n=view.ReadInt32(0);
            if(n<1 || n>Capacity-4) throw new InvalidDataException();
            byte[] data=new byte[n];
            view.ReadArray(4,data,0,n);
            return Encoding.UTF8.GetString(data);
        }
        static void Write(MemoryMappedViewAccessor view,string message)
        {
            var data=Encoding.UTF8.GetBytes(message);
            if(data.Length>Capacity-4) throw new InvalidDataException();
            view.Write(0,data.Length);
            view.WriteArray(4,data,0,data.Length);
        }
        static int Fail(string reason)
        {
            Console.WriteLine(new JavaScriptSerializer().Serialize(new {ok=false,error=reason,clientVersion=Release.Current}));
            return 1;
        }
        internal static int Send(string[] args)
        {
            if(args.Length<2 || args.Length>4 || args.Skip(1).Any(x=>!Regex.IsMatch(x,@"\A[a-zA-Z0-9.-]{1,32}\z")))
                return Fail("invalid_arguments");
            try {
                using(var sender=new Mutex(false,Program.Prefix+"Sender")) {
                    try {if(!sender.WaitOne(3000)) return Fail("busy");}
                    catch(AbandonedMutexException) {}
                    try {
                        EventWaitHandle server;
                        if(!EventWaitHandle.TryOpenExisting(Program.Prefix+"control",out server)) {
                            Mutex owner;
                            if(!Mutex.TryOpenExisting(Program.Prefix+"Owner",out owner)) return Fail("not_running");
                            owner.Dispose();
                            return Fail("not_ready");
                        }
                        var id=Guid.NewGuid();
                        using(server)
                        using(var addr=MemoryMappedFile.OpenExisting(Program.Prefix+"Settings"))
                        using(var header=addr.CreateViewAccessor(8,16))
                        using(var buffer=MemoryMappedFile.CreateNew(Channel(id),Capacity))
                        using(var view=buffer.CreateViewAccessor())
                        using(var done=new EventWaitHandle(false,EventResetMode.AutoReset,Channel(id)+"Done")) {
                            Write(view,String.Join(" ",args.Skip(1)));
                            header.WriteArray(0,id.ToByteArray(),0,16);
                            server.Set();
                            if(!done.WaitOne(4000)) return Fail("timeout");
                            string reply=Read(view);
                            Console.WriteLine(reply);
                            return new JavaScriptSerializer().Deserialize<Result>(reply).ok?0:1;
                        }
                    } finally {sender.ReleaseMutex();}
                }
            } catch(IOException) {return Fail("connection_lost");}
              catch(UnauthorizedAccessException) {return Fail("access_denied");}
        }
        sealed class Result {public bool ok {get;set;}}
        internal static void Receive(MemoryMappedViewAccessor header,Overlay window)
        {
            var bytes=new byte[16];
            header.ReadArray(8,bytes,0,16);
            header.WriteArray(8,new byte[16],0,16);
            string name=Channel(new Guid(bytes));
            try {
                using(var buffer=MemoryMappedFile.OpenExisting(name))
                using(var view=buffer.CreateViewAccessor(0,Capacity))
                using(var done=EventWaitHandle.OpenExisting(name+"Done")) {
                    try {Write(view,window.Control(Read(view).Split(' ')));}
                    catch(Exception) {Write(view,"{\"ok\":false,\"error\":\"command_failed\"}");}
                    done.Set();
                }
            } catch(IOException) {} catch(WaitHandleCannotBeOpenedException) {}
              catch(InvalidDataException) {}
              catch(UnauthorizedAccessException) {} catch(ArgumentException) {}
        }
    }

    internal partial class Overlay
    {
        string Snapshot(string failure=null)
        {
            var state=updating?(downloaded==100?"verifying":"downloading"):
                checking?"checking":checkFailed?"check_failed":updateFailed?"update_failed":
                available!=null?"available":!checkedRelease?"unknown":
                Release.Packaged?"no_matching_update":"unsupported";
            return new JavaScriptSerializer().Serialize(new {
                ok=failure==null,error=failure,version=Release.Current,visible=IsVisible,
                rows=options.MaxRows,interval=options.Seconds,opacity=Options.SnapOpacity(options.Alpha*100),
                theme=options.Appearance,language=options.Language,hideContent=options.Private,
                hideWhenIdle=!options.KeepVisible,width=Width,x=Left,y=Top,
                page=items.Count==0?0:pager.Page+1,pages=items.Count==0?0:pager.Pages,
                update=state,availableVersion=available==null?null:available.Tag,
                percent=updating?(int?)downloaded:null
            });
        }

        static readonly string[] Anchors={"top-left","top","top-right","left","center","right","bottom-left","bottom","bottom-right"};
        void Place(int index)
        {
            var source=PresentationSource.FromVisual(this);
            var m=source.CompositionTarget.TransformToDevice;
            var area=Forms.Screen.FromPoint(new System.Drawing.Point((int)((Left+Width/2)*m.M11),
                (int)((Top+Height/2)*m.M22))).WorkingArea;
            Left=area.Left/m.M11+(area.Width/m.M11-Width)*(index%3)/2;
            Top=area.Top/m.M22+(area.Height/m.M22-Height)*(index/3)/2;
        }
        internal string Control(string[] args)
        {
            if(closing) return Snapshot("closing");
            if(press.HasValue && args[0]!="status") return Snapshot("dragging");
            string value=args.Length==2?args[1]:"";
            int n,x,y;
            bool numeric=Int32.TryParse(value,out n);
            bool toggle=value=="on" || value=="off";
            const string invalid="invalid_arguments";
            switch(args[0]) {
                case "status":return Snapshot(args.Length==1?null:invalid);
                case "check-update":
                    if(args.Length!=1) return Snapshot(invalid);
                    if(updating) return Snapshot("busy");
                    CheckForUpdates();
                    return Snapshot();
                case "update":
                    if(updating || checking) return Snapshot("busy");
                    if(available==null || checkFailed || value!=available.Tag) return Snapshot("check_version");
                    InstallUpdate();
                    return Snapshot();
                case "github":return Snapshot(args.Length!=1?invalid:OpenProject()?null:"open_failed");
                case "open":
                    if(!numeric || n<1 || n>pager.Size || !IsVisible) return Snapshot("row_unavailable");
                    var chat=pager.Current(items).ElementAtOrDefault(n-1);
                    return Snapshot(chat==null?"row_unavailable":Navigate(chat)?null:"open_failed");
                case "previous": case "next":
                    if(args.Length!=1) return Snapshot(invalid);
                    if(pager.Pages<2) return Snapshot("no_more_pages");
                    Step(args[0]=="previous"?-1:1);
                    return Snapshot();
                case "reset":
                    if(value!="confirm") return Snapshot("confirmation_required");
                    return Snapshot(RestoreDefaults()?null:"save_failed");
                case "rows":
                    if(!numeric || n<1 || n>99) return Snapshot(invalid);
                    options.MaxRows=n;
                    pager.Set(items.Count,VisibleLimit(),false);
                    break;
                case "interval":
                    if(!numeric || n<1 || n>3600) return Snapshot(invalid);
                    options.Seconds=n; ResetTimer();break;
                case "opacity":
                    if(!numeric || n<30 || n>100 || n%Options.OpacityStep!=0) return Snapshot(invalid);
                    Opacity=options.Alpha=n/100.0;break;
                case "hide-content":
                    if(!toggle) return Snapshot(invalid);
                    options.Private=value=="on";break;
                case "hide-idle":
                    if(!toggle) return Snapshot(invalid);
                    options.KeepVisible=value=="off";emptyTime=Clock.Now;
                    if(options.KeepVisible && !manualHide && !IsVisible) Show();
                    break;
                case "theme":
                    if(value!="auto" && Theme.Option(value)=="auto") return Snapshot(invalid);
                    options.Appearance=value;
                    if(Theme.SetAppearance(value)) ApplyTheme();
                    break;
                case "language":
                    if(value!="auto" && !Loc.Codes.Contains(value)) return Snapshot(invalid);
                    options.Language=value;ApplyLanguage();break;
                case "width":
                    if(args.Length<2 || !Int32.TryParse(args[1],out n) || n<Options.MinWidth || n>Options.MaxWidth)
                        return Snapshot(invalid);
                    if(args.Length==3) {
                        if(args[2]=="left") Left+=Width-n;
                        else if(args[2]!="right") return Snapshot(invalid);
                    }
                    Width=options.Width=n;break;
                case "position": case "move":
                    int anchor=Array.IndexOf(Anchors,value);
                    if(anchor>=0 && args[0]=="position") Place(anchor);
                    else if(args.Length==3 && Int32.TryParse(args[1],out x) && Int32.TryParse(args[2],out y)
                        && Math.Abs((long)x)<=100000 && Math.Abs((long)y)<=100000) {
                        Left=args[0]=="move"?Left+x:x;
                        Top=args[0]=="move"?Top+y:y;
                    }
                    else return Snapshot(invalid);
                    pager.Set(items.Count,VisibleLimit(),false);
                    break;
                default:return Snapshot(invalid);
            }
            Paint(false);Fit();
            options.X=Left;options.Y=Top;
            RefreshMenu(null);
            return Snapshot(options.Save()?null:"save_failed");
        }
    }
}
