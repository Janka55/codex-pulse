using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace CodexFloat
{
    internal partial class Overlay
    {
        Options options;
        readonly Feed feed;
        readonly Pager pager=new Pager();
        readonly Border surface;
        readonly DispatcherTimer timer=new DispatcherTimer();
        Changes changes;
        bool activeFeed;
        long ageTime;
        Forms.NotifyIcon tray;
        List<Entry> items=new List<Entry>();
        string error;
        bool busy,loaded,manualHide,closing;
        long refreshTime,advanceTime,emptyTime;
        int failures;
        Window menu;
        long themeTime;
        Point? press;
        Point start;
        int resizeEdge;
        double startWidth,resizeLimit;
        bool dragging;
        Entry pressedEntry;
        static string Caption {get{return "Codex Pulse · "+Loc.T("Chat activity");}}

        const int GWL_EXSTYLE=-20, WS_EX_TOOLWINDOW=0x80, WS_EX_APPWINDOW=0x40000;
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]
        static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]
        static extern int SetWindowLong(IntPtr hwnd,int index,int value);

        // Set the native style before first show. WPF needs WindowStyle.None for
        // transparency, and the settings window must still accept keyboard focus.
        static void UseToolWindowStyle(object sender,EventArgs args)
        {
            var hwnd=new WindowInteropHelper((Window)sender).Handle;
            int style=GetWindowLong(hwnd,GWL_EXSTYLE);
            SetWindowLong(hwnd,GWL_EXSTYLE,(style | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW);
        }

        public Overlay(Options o,Feed f)
        {
            options=o;feed=f;
            MinWidth=Options.MinWidth; MaxWidth=Options.MaxWidth;
            ApplyGeometry();
            Title=Caption;
            Background=Brushes.Transparent; AllowsTransparency=true; WindowStyle=WindowStyle.None;
            Topmost=true;ShowInTaskbar=false; ShowActivated=false; ResizeMode=ResizeMode.NoResize;
            SourceInitialized+=UseToolWindowStyle;
            UseLayoutRounding=true;SnapsToDevicePixels=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
            surface=new Border {Padding=new Thickness(0),BorderThickness=new Thickness(1),
                BorderBrush=B("#364453"),Margin=new Thickness(12),
                Background=new LinearGradientBrush(ColorOf("#1B2633"),ColorOf("#10141D"),48)};
            var frame=new Grid();
            // Keep the expensive blur off the animated content.
            var shadow=new Border {Margin=surface.Margin,Background=B("#10141D"),IsHitTestVisible=false,
                Effect=new DropShadowEffect {BlurRadius=17,Opacity=0.34,ShadowDepth=3,Direction=270}};
            shadow.SetBinding(Border.CornerRadiusProperty,new System.Windows.Data.Binding("CornerRadius"){Source=surface});
            frame.Children.Add(shadow);
            frame.Children.Add(surface);
            var leftEdge=ResizeGrip(HorizontalAlignment.Left);
            var rightEdge=ResizeGrip(HorizontalAlignment.Right);
            frame.Children.Add(leftEdge);
            frame.Children.Add(rightEdge);
            Content=frame;
            pager.Set(0,o.MaxRows,true);Paint(false);
            Loaded+=delegate { Fit(); if(feed!=null && tray==null) Start(); };
            Closed+=delegate {
                closing=true;timer.Stop();
                if(changes!=null && !busy) changes.Dispose();
                if(menu!=null) menu.Close();
                if(tray!=null) {tray.Visible=false;tray.Dispose();}
            };
            MouseEnter+=delegate {ResetTimer();};
            IsVisibleChanged+=delegate {
                if(feed==null || closing) return;
                timer.Interval=TimeSpan.FromMilliseconds(IsVisible?250:900);
                if(IsVisible) {ageTime=0;Paint(false);}
            };
            MouseLeave+=delegate {ResetTimer();emptyTime=Clock.Now;};
            MouseLeftButtonDown+=(s,e)=>{
                int edge=e.OriginalSource==leftEdge?-1:e.OriginalSource==rightEdge?1:0;
                var box=Hit(e.OriginalSource as DependencyObject);
                StartPointer(e.GetPosition(this),edge,box==null?null:box.DataContext as Entry);
                if(!Mouse.Capture(this)) EndPointer();
                e.Handled=true;
            };
            MouseMove+=(s,e)=>{
                if(!press.HasValue||e.LeftButton!=MouseButtonState.Pressed) return;
                Follow(e.GetPosition(this));
            };
            MouseLeftButtonUp+=(s,e)=>{
                if(press.HasValue) Follow(e.GetPosition(this));
                Entry target=dragging||resizeEdge!=0?null:pressedEntry;
                EndPointer();
                ReleaseMouseCapture();
                if(target!=null) Navigate(target);
                e.Handled=true;
            };
            LostMouseCapture+=delegate {EndPointer();};
            MouseRightButtonUp+=(s,e)=>{
                var box=Hit(e.OriginalSource as DependencyObject);
                OpenMenu(box==null?null:box.DataContext as Entry);e.Handled=true;
            };
        }
        static Border ResizeGrip(HorizontalAlignment side)
        {
            // Straddle the visible border (12 units inside the window's shadow).
            return new Border {Name=side==HorizontalAlignment.Left?"ResizeLeft":"ResizeRight",
                HorizontalAlignment=side,Width=18,Margin=new Thickness(4,12,4,12),
                Background=Brushes.Transparent,Cursor=Cursors.SizeWE};
        }
        void StartPointer(Point pos,int edge,Entry entry)
        {
            press=PointToScreen(pos);
            start=new Point(Left,Top);
            startWidth=Width;
            dragging=false;
            resizeEdge=edge;
            pressedEntry=edge==0?entry:null;
            if(edge==0) return;
            Cursor=Cursors.SizeWE;ForceCursor=true;
            var matrix=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
            var center=PointToScreen(new Point(Width/2,Height/2));
            var area=Forms.Screen.FromPoint(new System.Drawing.Point((int)center.X,(int)center.Y)).WorkingArea;
            double available=edge<0?start.X+startWidth-area.Left/matrix.M11+4:area.Right/matrix.M11+4-start.X;
            resizeLimit=Math.Max(startWidth,Math.Min(MaxWidth,Math.Floor(available)));
        }
        void EndPointer()
        {
            if(!press.HasValue) return;
            if(resizeEdge!=0) {ForceCursor=false;ClearValue(CursorProperty);}
            if(dragging) {Fit();SavePosition();}
            pressedEntry=null;press=null;dragging=false;resizeEdge=0;
        }
        void Follow(Point pos)
        {
            var d=PointToScreen(pos)-press.Value;
            if(!dragging && (resizeEdge==0?d.Length<5:Math.Abs(d.X)<1)) return;
            var src=PresentationSource.FromVisual(this);
            if(src==null || src.CompositionTarget==null) return;
            var offset=src.CompositionTarget.TransformFromDevice.Transform(d);
            dragging=true; pressedEntry=null;
            if(resizeEdge!=0) {
                double next=Math.Min(resizeLimit,Options.ClampWidth(startWidth+resizeEdge*offset.X));
                if(Width!=next) {
                    Width=options.Width=next;
                    if(resizeEdge<0) Left=start.X+startWidth-next;
                }
                return;
            }
            Left=start.X+offset.X;Top=start.Y+offset.Y;
        }
        Border Hit(DependencyObject source)
        {
            while(source!=null && source!=this) {
                var b=source as Border;
                if(b!=null && b.DataContext is Entry) return b;
                // Inline runs (including the edit counts) belong to the content tree.
                var content=source as ContentElement;
                if(content!=null) source=ContentOperations.GetParent(content)??LogicalTreeHelper.GetParent(content);
                else if(source is Visual) source=VisualTreeHelper.GetParent(source);
                else return null;
            }
            return null;
        }
        void Fit()
        {
            if(!IsLoaded || Double.IsNaN(Left) || Double.IsNaN(Top)) return;
            var source=PresentationSource.FromVisual(this);
            if(source==null||source.CompositionTarget==null) return;
            Matrix m=source.CompositionTarget.TransformToDevice;
            var loc=m.Transform(new Point(Left+Width/2,Top+Height/2));
            var a=Forms.Screen.FromPoint(new System.Drawing.Point((int)loc.X,(int)loc.Y)).WorkingArea;
            Left=Math.Max(a.Left/m.M11-4,Math.Min(Left,a.Right/m.M11-Width+4));
            Top=Math.Max(a.Top/m.M22-4,Math.Min(Top,a.Bottom/m.M22-Height+4));
        }
        void ApplyGeometry()
        {
            Width=options.Width=Options.ClampWidth(options.Width);
            var area=SystemParameters.WorkArea;
            Left=options.X??area.Right-Width-10;
            Top=options.Y??area.Top+36;
        }
        void SavePosition() {options.X=Left;options.Y=Top;options.Save();}
        void Start()
        {
            tray=new Forms.NotifyIcon {Text=Caption,Visible=false};
            tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            tray.MouseClick+=(s,e)=>Dispatcher.BeginInvoke(new Action(delegate {
                if(e.Button==Forms.MouseButtons.Left) Command("show");
                else if(e.Button==Forms.MouseButtons.Right) OpenMenu(null);
            }));
            tray.Visible=true;
            changes=new Changes(feed,Theme.Root,Options.Dir);
            emptyTime=Clock.Now; ResetTimer();
            timer.Interval=TimeSpan.FromMilliseconds(250);
            timer.Tick+=delegate { Tick(); };
            timer.Start();Tick();
            InitializeUpdates();
        }
        bool Hover {get { return IsMouseOver || (menu!=null && menu.IsVisible) || press.HasValue; }}
        void Tick()
        {
            long now=Clock.Now;
            if(menu==null && (now>=themeTime || (changes!=null && changes.ThemeChanged))) {
                themeTime=now+10000;
                if(Theme.Refresh()) ApplyTheme();
            }
            if(IsVisible && now>=ageTime) {TickAges();ageTime=now+900;}
            if(!busy && now>=refreshTime && (refreshTime==0 || changes.Due(now,activeFeed))) Refresh();
            if(!IsVisible || Hover) return;
            if(pager.Pages>1 && now>=advanceTime) Step(1);
            if(loaded && items.Count==0 && error==null && !options.KeepVisible && now-emptyTime>=12000) Hide();
        }
        async void Refresh()
        {
            busy=true;
            string locale=Loc.Code;
            var prior=items;bool active=activeFeed;
            bool force=refreshTime==0 || failures>0;
            try {
                var data=await Task.Run(()=>Loc.InLanguage(locale,()=>changes.Read(prior,active,force)));
                if(closing || locale!=Loc.Code || data==null) return;
                error=null;failures=0;
                Accept(data);
            } catch(Exception ex) {
                if(!closing && ++failures>=3) {
                    error=ex is FileNotFoundException||ex is DirectoryNotFoundException?Loc.T("Local chat database not found. Retrying"):Loc.T("Can’t read chats. Retrying");
                    Accept(new List<Entry>());
                }
            } finally {
                busy=false;
                if(closing && changes!=null) changes.Dispose();
                refreshTime=locale==Loc.Code?Clock.Now+(failures>0?1800:1):0;
            }
        }
        internal void Accept(List<Entry> data)
        {
            var next=data.ToList();
            bool changed=!items.Select(x=>x.Key).SequenceEqual(next.Select(x=>x.Key));
            bool reset=changed && next.Count>0 && (items.Count==0||next[0].Key!=items[0].Key);
            int alert=next.FindIndex(e=>e.Alert && !items.Any(old=>old.Key==e.Key && old.Token==e.Token && old.State==e.State && old.Alert));
            reset=reset || alert>=0;
            if(!loaded || (items.Count>0 && next.Count==0)) emptyTime=Clock.Now;
            loaded=true;
            if(reset || changed) ResetTimer();
            pager.Set(next.Count,VisibleLimit(),reset);
            if(alert>=0) pager.Step(alert/pager.Size);
            items=next;
            activeFeed=items.Any(x=>x.State==Kind.Active || x.State==Kind.Retry || x.State==Kind.Waiting || x.State==Kind.Approval || x.State==Kind.Blocked);
            if(tray!=null && (changed || tray.Text==Caption)) tray.Text="Codex Pulse · "+Loc.T("Activity · {0}",items.Count);
            if(feed==null || IsVisible || menu!=null) Paint(changed);
            if((items.Count>0||error!=null) && !manualHide && !IsVisible && feed!=null) Show();
        }
        void ResetTimer() { advanceTime=Clock.Now+1000*options.Seconds; }
        void Step(int n) {ResetTimer();if(pager.Pages>1){pager.Step(n);Paint(true);}}
        int VisibleLimit()
        {
            double height=SystemParameters.WorkArea.Height;
            if(IsLoaded && !Double.IsNaN(Left) && !Double.IsNaN(Top)) {
                var source=PresentationSource.FromVisual(this);
                if(source!=null && source.CompositionTarget!=null) {
                    var matrix=source.CompositionTarget.TransformToDevice;
                    var pos=matrix.Transform(new Point(Left+Width/2,Top+32));
                    height=Forms.Screen.FromPoint(new System.Drawing.Point((int)pos.X,(int)pos.Y)).WorkingArea.Height/matrix.M22;
                }
            }
            return Math.Max(1,Math.Min(options.MaxRows,(int)((height-25)/45)));
        }
        internal void ChangeLimit(int n)
        {
            if(n<1 || n>99 || n==options.MaxRows) return;
            options.MaxRows=n;
            pager.Set(items.Count,VisibleLimit(),false);
            Paint(true);Fit();SavePosition();ResetTimer();
        }
        internal void SetLanguage(string code)
        {
            string previous=options.Language;
            options.Language=Loc.Option(code);
            ApplyLanguage();options.Save();
            if(previous!=options.Language) RefreshMenu("LanguagePicker");
        }
        void ApplyTheme()
        {
            surface.Background=new LinearGradientBrush(ColorOf("#1B2633"),ColorOf("#10141D"),48);
            surface.BorderBrush=B("#364453");
            fingerprint=null;
            ApplyLanguage();
            Paint(false);
        }
        internal void SetAppearance(string value)
        {
            options.Appearance=Theme.Option(value);
            if(Theme.SetAppearance(options.Appearance)) ApplyTheme();
            options.Save();
            RefreshMenu("ThemePicker");
        }
        void RefreshMenu(string refocus)
        {
            // Finish native dropdown dismissal before swapping the menu contents.
            var win=menu;
            if(win!=null) win.Dispatcher.BeginInvoke(new Action(delegate {
                if(win!=menu || !win.IsVisible) return;
                var src=PresentationSource.FromVisual(win);
                if(src==null || src.CompositionTarget==null) return;
                var pos=win.PointToScreen(new Point(win.ActualWidth/2,win.ActualHeight/2));
                var area=Forms.Screen.FromPoint(new System.Drawing.Point((int)pos.X,(int)pos.Y)).WorkingArea;
                var matrix=src.CompositionTarget.TransformFromDevice;
                var panel=CreateMenu(win.Tag as Entry,refocus);
                panel.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                win.Left=Math.Max(area.Left*matrix.M11,Math.Min(win.Left,area.Right*matrix.M11-panel.DesiredSize.Width-3));
                win.Top=Math.Max(area.Top*matrix.M22,Math.Min(win.Top,area.Bottom*matrix.M22-panel.DesiredSize.Height-3));
                win.Title=Loc.T("Overlay settings");
                win.Content=panel;
            }));
        }
        void ApplyLanguage()
        {
            if(!Loc.Apply(options.Language,Theme.Locale)) return;
            Title=Caption;
            if(tray!=null) tray.Text="Codex Pulse · "+Loc.T("Activity · {0}",items.Count);
            if(error!=null) error=Loc.T("Can’t read chats. Retrying");
            fingerprint=null;refreshTime=0;
            Paint(false);
            if(changes!=null&&!busy) Refresh();
        }
        public void Command(string verb)
        {
            if(closing) return;
            if(verb=="exit") {Close();return;}
            if(verb=="hide") {manualHide=true;Hide();return;}
            manualHide=false; emptyTime=Clock.Now;
            if(!IsVisible) Show();
            if(verb=="next") Step(1);
            Fit();ResetTimer();
        }
        static string ThreadLink(Entry entry)
        {
            Guid id;
            return entry!=null && Guid.TryParse(entry.Id,out id) ? "codex://threads/"+id.ToString("D") : null;
        }
        bool Navigate(Entry entry)
        {
            string uri=ThreadLink(entry);
            if(uri==null) return false;
            try {Process.Start(new ProcessStartInfo(uri) {UseShellExecute=true});return true;}
            catch(Exception) {
                if(tray!=null) tray.ShowBalloonTip(2600,"Codex Pulse",Loc.T("Couldn’t open the link. Find the chat in the desktop app."),Forms.ToolTipIcon.Warning);
                return false;
            }
        }

        static Border MenuAction(string name,string detail,Action command,bool rightAlign=false,string color=Ink)
        {
            var row=Columns(0,-1);
            var label=Text(name,13,color);
            if(rightAlign) label.TextAlignment=TextAlignment.Right;
            Put(row,0,label); Put(row,1,Text(detail,12,Mint,true));
            var item=new Border {Child=row,CornerRadius=new CornerRadius(7),Background=Brushes.Transparent,
                Cursor=Cursors.Hand,Focusable=true,Padding=new Thickness(11,6,11,7)};
            System.Windows.Automation.AutomationProperties.SetName(item,name);
            item.MouseEnter+=(s,e)=>item.Background=B("#12DBE8FF");
            item.MouseLeave+=(s,e)=>item.Background=Brushes.Transparent;
            item.GotKeyboardFocus+=(s,e)=>item.Background=B("#16DBE8FF");
            item.LostKeyboardFocus+=(s,e)=>item.Background=Brushes.Transparent;
            item.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;command();};
            item.KeyDown+=(s,e)=>{if(e.Key==Key.Enter || e.Key==Key.Space){e.Handled=true;command();}};
            return item;
        }

        bool RestoreDefaults()
        {
            // A fresh Options instance is the single source of startup defaults.
            // Keep the active account, conversation history and permission events intact.
            var defaults=new Options();
            if(!defaults.Save()) return false;
            options=defaults;
            if(menu!=null) menu.Close();
            manualHide=false;
            pager.Set(items.Count,options.MaxRows,true);
            ApplyGeometry();
            Theme.SetAppearance(options.Appearance);
            ApplyTheme();
            Command("show");
            return true;
        }

        Border ResetRow()
        {
            var row=new Border();
            var confirm=MenuAction(Loc.T("Restore factory settings?"),"",()=> {
                if(!RestoreDefaults()) {
                    var notice=new ToolTip {Content=Loc.T("Couldn’t save settings. Try again."),PlacementTarget=row,IsOpen=true};
                    var timeout=new DispatcherTimer {Interval=TimeSpan.FromSeconds(3)};
                    timeout.Tick+=delegate {timeout.Stop();notice.IsOpen=false;};
                    timeout.Start();
                }
            },color:"#FF8A93");
            confirm.Name="ConfirmReset";
            confirm.PreviewKeyDown+=(s,e)=>{if(e.IsRepeat && (e.Key==Key.Enter||e.Key==Key.Space)) e.Handled=true;};
            var trigger=MenuAction(Loc.T("Restore defaults"),"",()=> {
                row.Child=confirm;
                confirm.Focus();
            });
            trigger.Name="ResetSettings";
            trigger.PreviewMouseLeftButtonDown+=delegate {trigger.Focus();};
            row.Child=trigger;
            return row;
        }

        static Border MenuFrame(StackPanel list)
        {
            return new Border {Child=list,Background=B("#18212E"),BorderBrush=B("#394759"),BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(14),Padding=new Thickness(6),Width=296+Math.Max(0,(Theme.Scale-1)*180)};
        }
        Action refreshPages;
        Grid PageControls(Action<Action> invoke)
        {
            var pages=Columns(99,0,99);
            Action<int> move=direction=>{if(pager.Pages>1) invoke(()=>Step(direction));};
            var prev=MenuAction(Loc.T("Previous"),"",()=>move(-1));
            var next=MenuAction(Loc.T("Next"),"",()=>move(1),true);
            var num=Text("",12,Dim,true);
            num.HorizontalAlignment=HorizontalAlignment.Center;
            Put(pages,0,prev);Put(pages,1,num);Put(pages,2,next);
            // Update in place so editing the row limit never loses focus.
            refreshPages=delegate {
                num.Text=pager.Count==0?"0 / 0":(pager.Page+1)+" / "+pager.Pages;
                bool enabled=pager.Pages>1;
                if(prev.IsEnabled==enabled) return;
                foreach(var button in new[]{prev,next}) {
                    button.IsEnabled=button.Focusable=button.IsHitTestVisible=enabled;
                    button.Opacity=enabled?1:.45;
                    button.Cursor=enabled?Cursors.Hand:Cursors.Arrow;
                    if(!enabled) button.Background=Brushes.Transparent;
                }
            };
            refreshPages();
            return pages;
        }
        Border CreateMenu(Entry selected,string refocus=null)
        {
            var list=new StackPanel();
            var container=MenuFrame(list);
            Action line=()=>list.Children.Add(new Border {Height=1,Background=B("#304053"),Margin=new Thickness(10,5,10,5)});
            Action<Action> invoke=run=>{if(menu!=null)menu.Close();run();};
            Action<string,string,Action> add=(title,value,run)=>list.Children.Add(MenuAction(title,value,()=>invoke(run)));
            Action<FrameworkElement> setting=control=>list.Children.Add(new Border{Padding=new Thickness(11,0,11,0),Child=control});

            // Conversation
            if(selected!=null) add(Loc.T("Open chat"),"↗",()=>Navigate(selected));
            add(Loc.T("Hide chat content"),options.Private?"✓":"",()=>{options.Private=!options.Private;options.Save();Paint(false);});

            // Pages and rotation
            line();
            list.Children.Add(PageControls(invoke));
            setting(LimitInput());
            setting(IntervalInput());

            // Interface
            line();
            setting(OpacitySlider());
            setting(ChoiceInput(
                "ThemePicker", Loc.T("Theme"), options.Appearance, new[]{"light","dark"},
                x=>Loc.T(x=="light"?"Light":x=="dark"?"Dark":"Match Codex"), SetAppearance, refocus));
            setting(ChoiceInput(
                "LanguagePicker", Loc.T("Language"), options.Language, Loc.Codes, Loc.Name, SetLanguage, refocus));

            // Visibility
            line();
            add(Loc.T("Hide when idle"),!options.KeepVisible?"✓":"",()=>{options.KeepVisible=!options.KeepVisible;options.Save();emptyTime=Clock.Now;});
            if(IsVisible || feed==null) add(Loc.T("Minimize to tray"),"",()=>Command("hide"));
            else add(Loc.T("Show overlay"),"",()=>Command("show"));

            // Project and maintenance
            line();
            list.Children.Add(ProjectLinks(invoke));
            list.Children.Add(UpdateRow());

            // Reset and quit
            line();
            list.Children.Add(ResetRow());
            add(Loc.T("Quit overlay"),"",()=>Command("exit"));
            return container;
        }

        Window CreateMenuWindow(Entry selected)
        {
            var pos=Forms.Control.MousePosition;
            var area=Forms.Screen.FromPoint(pos).WorkingArea;
            double x,y;
            using(var graphics=System.Drawing.Graphics.FromHwnd(IntPtr.Zero)){
                x=96.0/graphics.DpiX; y=96.0/graphics.DpiY;
            }
            var panel=CreateMenu(selected);
            panel.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            double w=panel.DesiredSize.Width,h=panel.DesiredSize.Height;
            // A focusable window lets the numeric editor receive real keyboard input.
            var win=new Window {Title=Loc.T("Overlay settings"),Tag=selected,WindowStyle=WindowStyle.None,AllowsTransparency=true,
                ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Topmost=true,Background=Brushes.Transparent,
                UseLayoutRounding=true,SnapsToDevicePixels=true,Content=panel,SizeToContent=SizeToContent.WidthAndHeight,
                Left=Math.Max(area.Left*x,Math.Min(pos.X*x,area.Right*x-w-3)),
                Top=Math.Max(area.Top*y,Math.Min(pos.Y*y,area.Bottom*y-h-3))};
            win.SourceInitialized+=UseToolWindowStyle;
            win.Opacity=MenuOpacity;
            TextOptions.SetTextFormattingMode(win,TextFormattingMode.Display);
            return win;
        }
        void OpenMenu(Entry selected)
        {
            if(menu!=null) menu.Close();
            var win=CreateMenuWindow(selected);
            if(IsVisible) win.Owner=this;
            menu=win;
            win.KeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;win.Close();}};
            bool ended=false;
            win.Closing+=delegate {ended=true;};
            win.Deactivated+=delegate {
                if(!ended && !closing) win.Dispatcher.BeginInvoke(new Action(delegate {
                    if(!ended && !win.IsActive) win.Close();
                }));
            };
            win.Closed+=delegate {
                if(menu==win) {menu=null;refreshPages=null;refreshUpdate=null;}
                options.Save();ResetTimer();emptyTime=Clock.Now;
            };
            win.Show();
            win.Activate();
        }
    }
}
