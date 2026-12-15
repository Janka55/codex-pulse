using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms=System.Windows.Forms;

namespace CodexFloat
{
    internal sealed class Release
    {
        internal const string Home="https://github.com/Janka55/codex-pulse";
        internal const string Website="https://janka55.github.io/codex-pulse/";
        const string Latest="https://api.github.com/repos/Janka55/codex-pulse/releases/latest";
        internal string Tag, Digest, Url;
        internal long Size;
        internal sealed class Asset {
            public string name {get;set;} public string browser_download_url {get;set;}
            public string digest {get;set;} public string state {get;set;}
            public long size {get;set;}
        }
        internal sealed class Metadata {
            public string tag_name {get;set;}
            public bool? draft {get;set;} public bool? prerelease {get;set;}
            public Asset[] assets {get;set;}
        }
        internal sealed class Package {
            public string language {get;set;}
            public string version {get;set;}
            public System.Collections.Generic.Dictionary<string,string> files {get;set;}
        }
        internal static void VerifyHelper()
        {
            string folder=Folder;
            var pack=new JavaScriptSerializer().Deserialize<Package>(File.ReadAllText(Path.Combine(folder,"release.json")));
            using(var sha=System.Security.Cryptography.SHA256.Create())
            using(var input=File.OpenRead(Path.Combine(folder,"Update.ps1"))) {
                string hash=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
                if(pack.version!=Current || pack.files["plugins/codex-pulse/Update.ps1"]!=hash)
                    throw new InvalidDataException();
            }
        }
        internal static string Folder {get{return AppDomain.CurrentDomain.BaseDirectory;}}
        internal static string Current {get{return typeof(Release).Assembly.GetName().Version.ToString(3);}}
        internal static Release Parse(string json,string locale,string current)
        {
            if(!Loc.Codes.Contains(locale)) return null;
            var data=new JavaScriptSerializer().Deserialize<Metadata>(json);
            if(data==null || data.draft!=false || data.prerelease!=false || data.assets==null ||
               !Regex.IsMatch(data.tag_name??"", @"\Av(0|[1-9][0-9]{0,5})(\.(0|[1-9][0-9]{0,5})){2}\z")) return null;
            if(new Version(data.tag_name.Substring(1))<=new Version(current)) return null;
            string name="CodexPulse-Windows-x64"+(locale=="en"?"":"-"+locale)+".zip";
            string url=Home+"/releases/download/"+data.tag_name+"/"+name;
            var a=data.assets.FirstOrDefault(x=>x!=null && x.name==name && x.state=="uploaded" && x.browser_download_url==url);
            if(a==null || a.size<=0 || a.size>32*1024*1024 || !Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-f]{64}\z")) return null;
            return new Release{Tag=data.tag_name,Digest=a.digest.Substring(7),Size=a.size,Url=url};
        }
        internal static bool Packaged {get;private set;}
        internal static Release Check()
        {
            // Only official packages carry an installation inventory and locale.
            Packaged=false;
            string path=Path.Combine(Folder,"release.json");
            if(!File.Exists(path) || !File.Exists(Path.Combine(Folder,"Update.ps1"))) return null;
            var package=new JavaScriptSerializer().Deserialize<Package>(File.ReadAllText(path));
            if(package.version!=Current || !Loc.Codes.Contains(package.language)) return null;
            Packaged=true;
            return Query(package.language,Current);
        }
        internal static Release Query(string language,string version)
        {
            using(var bytes=new MemoryStream()) {
                Fetch(Latest,bytes,1024*1024,false);
                return Parse(System.Text.Encoding.UTF8.GetString(bytes.ToArray()),language,version);
            }
        }
        static void Fetch(string url,Stream target,long limit,bool asset,IProgress<int> progress=null)
        {
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            int reported=0;
            var clock=Stopwatch.StartNew();
            int timeout=asset?180000:10000;
            Uri uri=new Uri(url);
            for(int i=0;i<3;i++) {
                var request=(HttpWebRequest)WebRequest.Create(uri);
                request.UserAgent="CodexPulse/"+Current;
                request.AllowAutoRedirect=false;
                request.Timeout=Math.Min(20000,Math.Max(1,timeout-(int)clock.ElapsedMilliseconds));
                request.ReadWriteTimeout=asset?45000:request.Timeout;
                using(var response=(HttpWebResponse)request.GetResponse()) {
                    if(asset && (int)response.StatusCode>=300 && (int)response.StatusCode<400) {
                        uri=new Uri(response.Headers["Location"]);
                        if(uri.Scheme!="https" || !uri.IsDefaultPort || uri.UserInfo!="" ||
                           (uri.Host!="release-assets.githubusercontent.com" && uri.Host!="objects.githubusercontent.com"))
                            throw new InvalidDataException();
                        continue;
                    }
                    if(response.StatusCode!=HttpStatusCode.OK || response.ContentLength>limit) throw new InvalidDataException();
                    using(var input=response.GetResponseStream()) {
                        byte[] buffer=new byte[32768];
                        int count;
                        while((count=input.Read(buffer,0,buffer.Length))>0) {
                            if(clock.ElapsedMilliseconds>timeout || target.Length+count>limit) throw new InvalidDataException();
                            target.Write(buffer,0,count);
                            if(progress!=null) {
                                int percent=(int)(target.Length*100/limit);
                                if(percent!=reported) {reported=percent;progress.Report(percent);}
                            }
                        }
                    }
                    return;
                }
            }
            throw new InvalidDataException();
        }
        internal void Download(string file,IProgress<int> progress)
        {
            using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                Fetch(Url,output,Size,true,progress);
                if(output.Length!=Size) throw new InvalidDataException();
            }
        }
    }

    internal static class UpdateGate
    {
        internal static bool AllowStart(string token)
        {
            EventWaitHandle gate;
            if(!EventWaitHandle.TryOpenExisting(Program.Prefix+"Updating",out gate)) return true;
            using(gate) {
                EventWaitHandle signal;
                if(!Regex.IsMatch(token??"",@"\A[0-9a-f]{32}\z") ||
                   !EventWaitHandle.TryOpenExisting(Program.Prefix+token+"Ready",out signal)) return false;
                signal.Dispose();
                return true;
            }
        }
    }

    internal partial class Overlay
    {
        internal Release available;
        internal int FollowPid;
        internal string Handoff;
        bool updating,updateFailed,checking,checkFailed;
        bool checkedRelease;
        int downloaded;
        Action refreshUpdate;
        Border UpdateRow()
        {
            var grid=Columns(0,-1);
            var title=Text(Loc.T("Current version: v{0}",Release.Current),13,Ink);
            title.Name="CurrentVersion";
            Put(grid,0,title);
            var caption=Text("",13,Mint,true);
            caption.Margin=new Thickness(6,0,6,0);
            var button=new Button{Name="InstallUpdate",Content=caption,Height=30,
                Cursor=System.Windows.Input.Cursors.Hand,Template=(ControlTemplate)MenuTemplates["Step"]};
            button.Click+=delegate {InstallUpdate();};
            Put(grid,1,button);
            var status=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,
                Margin=new Thickness(0,0,7,0)};
            var number=Text("",12,Mint);
            // Reserve space for three digits from the first frame; the ring never moves.
            number.Name="UpdatePercent";
            number.Width=Math.Ceiling(41*Theme.Scale);
            number.TextAlignment=TextAlignment.Right;
            System.Windows.Documents.Typography.SetNumeralAlignment(number,FontNumeralAlignment.Tabular);
            number.Margin=new Thickness(3,0,7,0);
            status.Children.Add(number);
            var ring=new Grid{Name="ProgressRing",Width=15,Height=15,RenderTransformOrigin=new Point(.5,.5)};
            ring.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=B(Mint),Opacity=.25,StrokeThickness=1.75});
            var arc=new System.Windows.Shapes.Path{Stroke=B(Mint),StrokeThickness=1.75,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
            ring.Children.Add(arc);
            status.Children.Add(ring);
            Put(grid,1,status);
            var spin=new RotateTransform();
            ring.RenderTransform=spin;
            Action animate=delegate {
                var move=new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(900)){RepeatBehavior=RepeatBehavior.Forever};
                Timeline.SetDesiredFrameRate(move,24);
                spin.BeginAnimation(RotateTransform.AngleProperty,ring.IsVisible && downloaded==100 && SystemParameters.ClientAreaAnimation?move:null);
            };
            ring.IsVisibleChanged+=delegate {animate();};
            refreshUpdate=delegate {
                button.IsEnabled=available!=null && !updating;
                button.Visibility=button.IsEnabled?Visibility.Visible:Visibility.Collapsed;
                caption.Text=Loc.T(updateFailed?"Retry":"Update");
                AutomationProperties.SetName(button,caption.Text+(available==null?"":" "+available.Tag));
                status.Visibility=updating?Visibility.Visible:Visibility.Collapsed;
                number.Text=downloaded+"%";
                if(!updating) return;
                double fraction=downloaded==100?.72:downloaded/100.0;
                double angle=2*Math.PI*fraction;
                var geo=new StreamGeometry();
                using(var context=geo.Open()) {
                    context.BeginFigure(new Point(7.5,1),false,false);
                    if(fraction>0) context.ArcTo(new Point(7.5+6.5*Math.Sin(angle),7.5-6.5*Math.Cos(angle)),
                        new Size(6.5,6.5),0,fraction>.5,SweepDirection.Clockwise,true,false);
                }
                arc.Data=geo;
                animate();
            };
            refreshUpdate();
            return new Border{Child=grid,Padding=new Thickness(11,1,4,1),MinHeight=32};
        }
        Border ProjectLinks(Action<Action> invoke)
        {
            var row=Columns(0,-1);
            Put(row,0,Text(Loc.T("Related links"),13,Ink));
            var icons=new StackPanel{Orientation=Orientation.Horizontal};
            Action<string,string,UIElement,Action> add=(name,label,image,open)=>{
                var link=new Button{Name=name,Content=image,ToolTip=label,Width=30,Height=30,
                    Cursor=System.Windows.Input.Cursors.Hand,Background=Brushes.Transparent,
                    Template=(ControlTemplate)MenuTemplates["Step"]};
                AutomationProperties.SetName(link,label);
                link.Click+=delegate {invoke(open);};
                icons.Children.Add(link);
            };
            var globe=Symbol("M8,1 A7,7 0 1 1 8,15 A7,7 0 1 1 8,1 Z M1,8 H15 M8,1 C4,4 4,12 8,15 C12,12 12,4 8,1 Z",Ink,1.3);
            globe.Width=globe.Height=16;
            add("Website",Loc.T("Codex Pulse website"),globe,()=>OpenLink(Release.Website,"Could not open the website."));
            // GitHub Octicons mark-github-16, see assets/Octicons-LICENSE.txt.
            var icon=new System.Windows.Shapes.Path {
                Data=Geometry.Parse("M6.766 11.328c-2.063-.25-3.516-1.734-3.516-3.656 0-.781.281-1.625.75-2.188-.203-.515-.172-1.609.063-2.062.625-.078 1.468.25 1.968.703.594-.187 1.219-.281 1.985-.281.765 0 1.39.094 1.953.265.484-.437 1.344-.765 1.969-.687.218.422.25 1.515.046 2.047.5.593.766 1.39.766 2.203 0 1.922-1.453 3.375-3.547 3.64.531.344.89 1.094.89 1.954v1.625c0 .468.391.734.86.547C13.781 14.359 16 11.53 16 8.03 16 3.61 12.406 0 7.984 0 3.563 0 0 3.61 0 8.031a7.88 7.88 0 0 0 5.172 7.422c.422.156.828-.125.828-.547v-1.25c-.219.094-.5.156-.75.156-1.031 0-1.64-.562-2.078-1.609-.172-.422-.36-.672-.719-.719-.187-.015-.25-.093-.25-.187 0-.188.313-.328.625-.328.453 0 .844.281 1.25.86.313.452.64.655 1.031.655s.641-.14 1-.5c.266-.265.47-.5.657-.656"),Width=16,Height=16,Stretch=Stretch.Uniform,Fill=B(Ink)
            };
            add("GitHub","GitHub",icon,()=>OpenProject());
            Put(row,1,icons);
            return new Border{Child=row,Padding=new Thickness(11,1,4,1)};
        }
        bool OpenProject()
        {
            return OpenLink(Release.Home,"Could not open GitHub.");
        }
        bool OpenLink(string url,string failure)
        {
            try {Process.Start(new ProcessStartInfo(url){UseShellExecute=true});return true;}
            catch(Exception){NotifyFailure(failure);return false;}
        }
        void NotifyFailure(string key)
        {
            if(tray!=null && !closing) tray.ShowBalloonTip(4000,"Codex Pulse",Loc.T(key),Forms.ToolTipIcon.Warning);
        }
        void InitializeUpdates()
        {
            if(!String.IsNullOrEmpty(Handoff) && Regex.IsMatch(Handoff,@"\A[0-9a-f]{32}\z")) {
                EventWaitHandle ready;
                if(EventWaitHandle.TryOpenExisting(Program.Prefix+Handoff+"Ready",out ready))
                    using(ready) ready.Set();
                if(Environment.GetEnvironmentVariable("CODEX_PULSE_ROLLBACK")=="1") {
                    NotifyFailure("Update failed. Check the installation and try again.");
                    Environment.SetEnvironmentVariable("CODEX_PULSE_ROLLBACK",null);
                }
            }
            CheckForUpdates();
        }
        async void CheckForUpdates() {await CheckQuietly(Release.Check);}
        internal async Task CheckQuietly(Func<Release> check)
        {
            if(checking || updating || closing) return;
            checking=true;
            checkFailed=false;
            // The version row already exists. Reveal the button without rebuilding the menu.
            try {
                var candidate=await Task.Run(check);
                if(closing || updating) return;
                checkedRelease=true;
                if(available==null || candidate==null || candidate.Tag!=available.Tag) updateFailed=false;
                available=candidate;
            } catch(Exception) {if(!updating) {checkFailed=true;available=null;}}
            finally {
                checking=false;
                if(!closing && refreshUpdate!=null) refreshUpdate();
            }
        }
        async void InstallUpdate()
        {
            if(updating || available==null || closing) return;
            updating=true;
            updateFailed=false;
            downloaded=0;
            if(refreshUpdate!=null) refreshUpdate();
            var progress=new Progress<int>(value=>{
                if(!updating || closing) return;
                downloaded=value;
                if(refreshUpdate!=null) refreshUpdate();
            });
            var update=available;
            string nonce=Guid.NewGuid().ToString("N");
            string file=Path.Combine(Path.GetTempPath(),"CodexPulse-"+nonce+".zip");
            bool transferred=false,complete=false;
            try {
                await Task.Run(()=>update.Download(file,progress));
                complete=true;
                if(closing) return;
                Release.VerifyHelper();
                using(var prepared=new EventWaitHandle(false,EventResetMode.AutoReset,Program.Prefix+nonce+"Prepared")) {
                    var start=new ProcessStartInfo {
                        FileName=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                        Arguments="-NoProfile -NonInteractive -File \""+Path.Combine(Release.Folder,"Update.ps1")+"\" "+
                            Process.GetCurrentProcess().Id+" "+FollowPid+" "+nonce+" "+update.Tag+" "+update.Digest,
                        UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetTempPath()
                    };
                    using(var helper=Process.Start(start)) {
                        bool ready=await Task.Run(delegate {
                            for(int i=0;i<450 && !helper.HasExited;i++) if(prepared.WaitOne(100))return true;
                            return false;
                        });
                        if(!ready || helper.HasExited) throw new IOException();
                        transferred=true;
                        Close();
                    }
                }
            } catch(Exception) {
                updateFailed=true;
                NotifyFailure(complete?"Update failed. Check the installation and try again.":"Download failed. Retry from the menu.");
            }
            finally {
                if(!transferred) {
                    try {File.Delete(file);} catch(IOException){} catch(UnauthorizedAccessException){}
                    updating=false;
                    if(refreshUpdate!=null) refreshUpdate();
                }
            }
        }
    }
}
