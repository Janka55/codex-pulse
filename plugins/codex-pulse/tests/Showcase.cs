using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CodexFloat {
 internal partial class Overlay {
    static IEnumerable<T> Parts<T>(DependencyObject obj) where T:DependencyObject{
       if(obj is T)yield return (T)obj;
       for(int i=0;i<VisualTreeHelper.GetChildrenCount(obj);i++)
         foreach(var part in Parts<T>(VisualTreeHelper.GetChild(obj,i))) yield return part;
    }
    static void Assert(bool good,string test){if(!good)throw new InvalidOperationException(test);}
    static void AssertToolWindow(Window window,string name) {
        var handle=new System.Windows.Interop.WindowInteropHelper(window).Handle;
        int style=GetWindowLong(handle,GWL_EXSTYLE);
        Assert(handle!=IntPtr.Zero && (style & WS_EX_TOOLWINDOW)!=0 && (style & WS_EX_APPWINDOW)==0,
            name+" excluded from the task switcher");
        Assert(!window.ShowInTaskbar && window.Topmost && window.AllowsTransparency,name+" overlay flags");
        const int WS_EX_NOACTIVATE=0x08000000;
        Assert((style & WS_EX_NOACTIVATE)==0,name+" still accepts focus");
    }
    static Color InkOf(TextBlock b){return ((SolidColorBrush)b.Foreground).Color;}
    internal static Entry Sample(int n){
        var e=new Entry{Id=n.ToString(),Turn="turn",Title="修复对话列表的滚动位置",Detail="ThreadList.tsx · +37 −12",Edit=new EditStats("ThreadList.tsx",37,12),Token="zh-CN|test",State=Kind.Active,Updated=Clock.Now-12000};
        if(n==2){e.State=Kind.Retry;e.Detail=Loc.T("Connection lost · Retrying")+" 3/5";e.Title="核对本周发布清单";e.Edit=null;e.Updated=Clock.Now-21000;}
        if(n==3){e.Title="调整用户偏好设置";e.Thinking=true;e.Edit=null;e.Detail="思考中";}
        if(n==4){e.State=Kind.Quota;e.Title="检查页面布局";e.Edit=null;e.Detail="You've hit your usage limit. Try again at 17:30.";}
        return e;
    }
    void CheckView(bool narrow){
        var blocks=Parts<TextBlock>(surface).ToList();
        var runs=blocks.SelectMany(b=>b.Inlines.OfType<Run>()).Where(r=>r.Text=="+37"||r.Text=="−12"||r.Text=="+148"||r.Text=="−63").ToList();
        if(!options.Private){
          Assert(runs.Count==2,"delta count");
          var counts=(TextBlock)runs[0].Parent;
          var filename=blocks.Single(b=>b.Text=="ThreadList.tsx");
          double baseline=filename.TranslatePoint(new Point(0,filename.BaselineOffset),surface).Y;
          Assert(Math.Abs(counts.TranslatePoint(new Point(0,counts.BaselineOffset),surface).Y-baseline)<.01,
              "filename and diff counts share a baseline at width "+Width);
          foreach(var r in runs){
            var target=Hit(r);
            Assert(target!=null && ((Entry)target.DataContext).Edit!=null,"inline diff click resolves its chat");
            var brush=(SolidColorBrush)r.Foreground;
            Assert(brush.Color==ColorOf(r.Text[0]=='+'?AdditionInk:AlertInk) && !brush.HasAnimatedProperties,"delta steady");
            var b=(TextBlock)r.Parent;
            Assert(Math.Abs(r.FontSize-(BodyFontSize-2))<.001,"smaller diff counts");
            Assert(b.ActualWidth>40&&b.TranslatePoint(new Point(b.ActualWidth,0),surface).X<=surface.ActualWidth,"delta visible at "+Width);
          }
        } else Assert(blocks.Count==4,"hidden");
        var title=blocks.Single(x=>x.Text=="核对本周发布清单");
        Assert((InkOf(title)==ColorOf(AlertInk))==options.Private,"title color");
        var quota=blocks.Single(b=>b.Text=="检查页面布局");
        Assert((InkOf(quota)==ColorOf(AlertInk))==options.Private,"quota title color");
        Assert(blocks.Any(b=>b.Text=="额度已耗尽" && InkOf(b)==ColorOf(AlertInk))!=options.Private,"quota body");
        var clock=blocks.Single(b=>b.Text.Contains(":"));
        Assert(InkOf(clock)==ColorOf("#B5C1D6"),"quota time color");
        Assert(Parts<FrameworkElement>(surface).All(x=>x.ToolTip==null),"no row details in either privacy mode");
        var age=blocks.Last(b=>b.Text.Contains("秒前"));
        Assert(InkOf(age)==ColorOf("#B5C1D6"),"age retained");
        if(!options.Private){
          var body=blocks.Single(b=>b.Text.Contains("3/5"));
          Assert(InkOf(body)==ColorOf(AlertInk) && !((SolidColorBrush)body.Foreground).HasAnimatedProperties,"fixed red body");
        }
    }
    internal static void Save(string path) {
        var root=new StackPanel{Orientation=Orientation.Horizontal,Background=Brushes.Transparent};
        foreach(var mode in new[]{"dark","light"}){
            Theme.SetAppearance(mode);
            var col=new StackPanel{Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(mode=="dark"?"#111315":"#EBEDF0")),Margin=new Thickness(0),Width=448};
            root.Children.Add(col);
            foreach(bool privacy in new[]{false,true}) {
                var o=new Options{Width=440,MaxRows=3,Private=privacy};
                var w=new Overlay(o,null);
                w.Accept((privacy?new[]{2,4}:new[]{1,2,4}).Select(Sample).ToList());
                var child=(FrameworkElement)w.Content;w.Content=null;
                child.Width=w.Width;child.Height=w.Height;col.Children.Add(child);
                child.Measure(new Size(child.Width,child.Height));child.Arrange(new Rect(child.DesiredSize));child.UpdateLayout();
                w.CheckView(false);
                w.Close();
            }
            var narrow=new Overlay(new Options{Width=320,MaxRows=3},null);
            narrow.Accept(new[]{1,2,4}.Select(Sample).ToList());
            var frame=(FrameworkElement)narrow.Content;
            frame.Measure(new Size(narrow.Width,narrow.Height));frame.Arrange(new Rect(0,0,narrow.Width,narrow.Height));frame.UpdateLayout();
            narrow.CheckView(true);
            narrow.Close();
        }
        root.UseLayoutRounding=true;root.SnapsToDevicePixels=true;
        root.Measure(new Size(1500,900));root.Arrange(new Rect(root.DesiredSize));root.UpdateLayout();
        var b=new RenderTargetBitmap((int)root.ActualWidth*2,(int)root.ActualHeight*2,192,192,PixelFormats.Pbgra32);
        b.Render(root);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));
        using(var f=File.Create(path))enc.Save(f);
    }
    internal async void Simulate(){
        try{
          var old=Sample(1);old.Token="zh-CN|initial";old.Detail="准备修改";old.Edit=null;
          Accept(new List<Entry>{old});
          await Task.Delay(100);
          var n=Sample(1);
          Accept(new List<Entry>{n});
          await Task.Delay(90);
          var counts=Parts<TextBlock>(surface).Single(b=>b.Inlines.OfType<Run>().Any(r=>r.Text=="+37"));
          Assert(counts.Inlines.OfType<Run>().All(r=>!((SolidColorBrush)r.Foreground).HasAnimatedProperties),"pulse protection");
          bool moving=SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;
          Func<TextBlock> current=()=>Parts<TextBlock>(surface).Single(b=>b.Foreground is LinearGradientBrush);
          Func<TranslateTransform> light=()=> (TranslateTransform)((TransformGroup)((LinearGradientBrush)current().Foreground).Transform).Children[0];
          if(moving){
            var first=light();
            Assert(first.HasAnimatedProperties && current().Text=="ThreadList.tsx","sweep on filename only");
            double x=first.X;
            await Task.Delay(180);
            Assert(first.X>x,"sweep moves right");
            double last=first.X;
            n=n.Copy();n.Detail="代码检查仍在进行";n.Edit=null;n.Token="revision";
            Accept(new List<Entry>{n});
            await Task.Delay(75);
            Assert(!first.HasAnimatedProperties && light().HasAnimatedProperties,"detach old animation");
            Assert(light().X>=last-.04 && light().X-last<.3,"keep phase on updates");
            double low=light().X;bool wrapped=false;
            for(int i=0;i<24;i++) {
                await Task.Delay(100);
                if(light().X<low-.8) wrapped=true;
                low=light().X;
            }
            Assert(wrapped && light().HasAnimatedProperties,"loop without events");
            options.Private=true;Accept(new List<Entry>{n});await Task.Delay(60);
            Assert(current().Text==n.Title && light().HasAnimatedProperties,"private title sweep");
            options.Private=false;
          }
          foreach(var kind in new[]{Kind.Quiet,Kind.Stopped,Kind.Unread,Kind.Failed,Kind.Waiting,Kind.Approval,Kind.Blocked}) {
              var idle=Sample(1);idle.State=kind;idle.Edit=null;idle.Detail="固定内容";
              Accept(new List<Entry>{idle});
              var body=Parts<TextBlock>(surface).Single(b=>b.Text==idle.Detail);
              Assert(InkOf(body)==ColorOf(SystemParameters.HighContrast?Ink:Dim),"static gray "+kind);
          }
          var literal=Sample(1);literal.Edit=null;
          Accept(new List<Entry>{literal});
          Assert(Parts<TextBlock>(surface).Any(b=>b.Text==literal.Detail && b.FontSize==BodyFontSize),"plain signed text unchanged");
          Assert(!Parts<TextBlock>(surface).Any(b=>b.Inlines.OfType<Run>().Any(r=>r.Text=="+37")),"no false colors");
          literal=literal.Copy();literal.Edit=new EditStats("示例 · +37 −12",2,1);literal.Detail=literal.Edit.Text;
          Accept(new List<Entry>{literal});
          Assert(Parts<TextBlock>(surface).Any(b=>b.Text==literal.Edit.Label),"signed title is ordinary text");
          Assert(Parts<TextBlock>(surface).Any(b=>b.Inlines.OfType<Run>().Any(r=>r.Text=="+2")),"only computed additions");
          var thought=Sample(3);thought.Id="1";Accept(new List<Entry>{thought});
          Assert(Parts<TextBlock>(surface).Any(b=>b.Text=="思考中") && !Parts<TextBlock>(surface).Any(b=>b.Text.Contains("ThreadList")),"latest only");
          if(moving) Assert(current().Text=="思考中","thinking sweep");
          var answer=Sample(1);answer.Edit=null;answer.Replying=true;answer.Detail="正在回复";
          Accept(new List<Entry>{answer});
          Assert(Parts<TextBlock>(surface).Any(b=>b.Text=="正在回复"),"replying before message arrives");
          if(moving) Assert(current().Text=="正在回复","reply sweep");
          answer.Replying=false;answer.Detail="第一行\n第二行\n"+new string('字',2000)+"最后";
          Accept(new List<Entry>{answer});await Task.Delay(50);
          Assert(Parts<TextBlock>(surface).Any(b=>b.Text.StartsWith("第一行 第二行 ")),"single line body");
          Assert(Parts<FrameworkElement>(surface).All(x=>x.ToolTip==null),"long text stays inline without a popup");
          Assert(options.MaxRows==3 && options.KeepVisible,"default to three rows and stay visible when idle");
          var retry=Sample(2);
          Accept(new List<Entry>{retry});await Task.Delay(200);
          Assert(!Parts<TextBlock>(surface).Any(b=>((SolidColorBrush)b.Foreground).HasAnimatedProperties),"no text animation");
          Assert(!SystemParameters.ClientAreaAnimation || Parts<Grid>(surface).Any(g=>g.HasAnimatedProperties),"icon animation");
          var quota=Sample(4);
          var alerts=new List<Entry>{retry,Sample(1),Sample(3)};
          Accept(alerts);
          Assert(pager.Size==3 && pager.Pages==1 && pager.Current(items).Count()==3,"three chats fit on a page");
          alerts.Add(quota);
          Accept(alerts);await Task.Delay(100);
          Assert(pager.Page==1,"new quota alert brings its page forward");
          Assert(!Parts<TextBlock>(surface).Any(b=>((SolidColorBrush)b.Foreground).HasAnimatedProperties),"steady quota text");
          Assert(!SystemParameters.ClientAreaAnimation || Parts<Grid>(surface).Any(g=>g.HasAnimatedProperties),"quota icon animation");
          Step(1);Accept(alerts);
          Assert(pager.Page==0,"same alert does not steal the page");
          AssertToolWindow(this,"overlay");
          Command("hide");
          var trayMenu=CreateMenuWindow(null);
          trayMenu.ShowActivated=false;trayMenu.IsHitTestVisible=false;
          ((FrameworkElement)trayMenu.Content).Opacity=0;
          trayMenu.Show();
          AssertToolWindow(trayMenu,"tray menu");
          trayMenu.Close();
          Command("show");
          AssertToolWindow(this,"restored overlay");
          var settings=CreateMenuWindow(quota);
          settings.Owner=this;
          settings.ShowActivated=false;settings.IsHitTestVisible=false;
          ((FrameworkElement)settings.Content).Opacity=0;
          settings.Show();await Task.Delay(100);
          AssertToolWindow(settings,"overlay menu");
          Assert(Parts<TextBox>(settings).Count(t=>t.Focusable && t.IsEnabled && !t.IsReadOnly)==2,
              "both menu number fields are editable");
          foreach(double alpha in new[]{.3,.7,1.0}) {
              Opacity=alpha;
              Assert(settings.Opacity==.95,"menu opacity independent of overlay");
              var pickers=Parts<ComboBox>(settings).ToList();
              Assert(pickers.Count==2,"theme and language");
              foreach(var picker in pickers) {
                  var popup=(System.Windows.Controls.Primitives.Popup)picker.Template.FindName("PART_Popup",picker);
                  Assert(popup.Child.Opacity==.95,"dropdown opacity");
              }
          }
          Assert(Parts<Button>(settings).Single(b=>b.Name=="GitHub").IsEnabled,"GitHub link");
          Func<Button> offer=()=>Parts<Button>(settings).Single(b=>b.Name=="InstallUpdate");
          Func<TextBlock> version=()=>Parts<TextBlock>(settings).Single(b=>b.Name=="CurrentVersion");
          Assert(!offer().IsVisible && version().Text=="当前版本：v"+Release.Current,"version without offer");
          await CheckQuietly(delegate {throw new IOException("Offline");});
          Assert(available==null && !offer().IsVisible && version().IsVisible &&
              Control(new[]{"status"}).Contains("check_failed"),"silent offline check");
          int checks=0;
          using(var resume=new System.Threading.ManualResetEventSlim()) {
              var pending=CheckQuietly(delegate {
                  checks++;
                  if(!resume.Wait(3000)) throw new TimeoutException();
                  return new Release{Tag="v1.10.0"};
              });
              var before=CreateMenu(quota);
              before.Opacity=0;
              settings.Content=before;
              settings.UpdateLayout();
              var initialSize=settings.RenderSize;
              var initialButton=offer();
              Assert(!pending.IsCompleted && version().IsVisible && !initialButton.IsVisible &&
                  Parts<Button>(settings).Any(b=>b.Name=="GitHub"),"menu usable during check");
              Assert(Control(new[]{"check-update"}).Contains("checking") &&
                  Control(new[]{"update","v1.10.0"}).Contains("busy"),"concurrent check is shared");
              resume.Set();
              await pending;
              settings.UpdateLayout();
              Assert(checks==1 && available!=null && settings.Content==before &&
                  offer()==initialButton && initialButton.IsVisible && settings.RenderSize==initialSize,
                  "one check reveals update in place without resizing");
          }
          Assert(Control(new[]{"update","v1.10.1"}).Contains("check_version") && !updating,"refuse wrong tag");
          // No URL on the simulated release. Exercise the real failure path without a network request.
          Assert(Control(new[]{"update","v1.10.0"}).Contains("downloading") && updating,"chat starts download");
          Assert(Control(new[]{"update","v1.10.0"}).Contains("busy"),"prevent double install");
          for(int i=0;i<100 && updating;i++) await Task.Delay(20);
          Assert(Control(new[]{"status"}).Contains("update_failed") && !updating,"report failure");
          updateFailed=false;
          foreach(var mode in new[]{"light","dark"})
          foreach(var code in Loc.Codes) {
              Theme.SetAppearance(mode);
              Loc.Set(code);
              var panel=CreateMenu(quota);
              panel.Opacity=0;
              settings.Content=panel;
              settings.UpdateLayout();
              var button=offer();
              var label=version();
              var labelText=Loc.T("Current version: v{0}",Release.Current);
              Assert(label.Text==labelText && ((TextBlock)button.Content).Text==Loc.T("Update"),code+" update label");
              var ring=Parts<Grid>(panel).Single(b=>b.Name=="ProgressRing");
              var percent=Parts<TextBlock>(panel).Single(b=>b.Name=="UpdatePercent");
              var menuSize=panel.RenderSize;
              Assert(!ring.IsVisible && button.IsEnabled && button.IsVisible &&
                  label.TranslatePoint(new Point(label.ActualWidth,0),panel).X<=button.TranslatePoint(new Point(),panel).X,
                  code+" update button on the right");
              updating=true;
              double anchor=-1,numberX=-1,titleX=-1;
              foreach(int value in new[]{0,9,10,50,99,100}) {
                  downloaded=value;
                  refreshUpdate();
                  settings.UpdateLayout();
                  Assert(!button.IsEnabled && !button.IsVisible && percent.Text==value+"%" && ring.IsVisible &&
                      label.Text==labelText && menuSize==panel.RenderSize,code+" updating");
                  double x=ring.TranslatePoint(new Point(),panel).X;
                  double y=percent.TranslatePoint(new Point(),panel).X;
                  double z=label.TranslatePoint(new Point(),panel).X;
                  if(value==0){anchor=x;numberX=y;titleX=z;}
                  Assert(x==anchor && y==numberX && z==titleX && y+percent.ActualWidth<x,code+" stable progress columns");
              }
              updating=false;
              updateFailed=true;
              refreshUpdate();
              settings.UpdateLayout();
              Assert(button.IsVisible && button.IsEnabled && ((TextBlock)button.Content).Text==Loc.T("Retry")
                  && !ring.IsVisible && label.Text==labelText,code+" retry after failure");
              updateFailed=false;
              downloaded=0;
          }
          settings.Close();
          Console.WriteLine("PASS: overlay and menu tool styles, tray restore, paging, opacity, version, async checks, install guards, progress and retry");
        }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
        finally{Close();Application.Current.Shutdown(Environment.ExitCode);}
    }
 }
 class Showcase {
  [STAThread] static int Main(string[] args){
    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
    Loc.Set("zh-CN");
    try { Overlay.Save(args[0]); }
    catch(Exception ex) { Console.Error.WriteLine(ex.Message);return 1; }
    Theme.SetAppearance("dark");
    var w=new Overlay(new Options{X=-3000,Y=-3000},null){ShowActivated=false,IsHitTestVisible=false};
    ((FrameworkElement)w.Content).Opacity=0;
    w.Show();w.Dispatcher.BeginInvoke(new Action(w.Simulate));
    return app.Run();
  }
 }
}
