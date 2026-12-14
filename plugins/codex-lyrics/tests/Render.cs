using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Linq;
using System.IO;
namespace CodexFloat {
  internal partial class Overlay {
    internal Border TestMenu(Entry e){return CreateMenu(e);}
    internal System.Windows.Media.Visual LayoutPreview(int page) {
        if(page>0) Step(page);
        var el=(FrameworkElement)Content;
        var size=new Size(Width,Height);
        el.Measure(size);el.Arrange(new Rect(size));el.UpdateLayout();
        return el;
    }
  }
  class Render {
    static List<Entry> Sample() {
      var xs=new List<Entry>();
      Action<string,string,Kind,int> add=(name,line,k,elapsed)=>xs.Add(new Entry{Id=Guid.NewGuid().ToString(),Title=name,Detail=line,State=k,Updated=Clock.Now-elapsed*1000,Turn="1"});
      var edit=new EditStats("Overlay.cs",19,5);
      add("Window.tsx",edit.Text,Kind.Active,2);
      xs.Last().Edit=edit;
      add("build.yml",Loc.T("Blocked"),Kind.Blocked,315);
      add("LoginTests.cs",Loc.T("Done"),Kind.Unread,1120);
      xs.Last().DurationMs=138000;
      add("assets/export/sprites/foreground/menu/preview/background-high-resolution.png",Loc.T("Connection failed. Check your network."),Kind.Failed,135);
      add("staging.example.com",Loc.T("Waiting for your approval"),Kind.Approval,201);
      add("README.md",Loc.T("Action interrupted"),Kind.Stopped,2022);
      return xs;
    }
    [STAThread] static void Main(string[] args) {
      var app=new Application();
      if(args.Length>1){Theme.Root=args[1];Theme.Refresh();Loc.Apply("auto",Theme.Locale);}
      if(args.Length>2) Loc.Set(args[2]);
      var data=Sample();
      var root=new StackPanel {Width=640,Background=new LinearGradientBrush(Color.FromRgb(229,237,242),Color.FromRgb(205,221,235),65)};
      bool all=args[0].Contains("full");
      bool withMenu=args[0].Contains("menu");
      for(int i=0;i<(all?7:2);i++){
        var w=new Overlay(new Options{MaxRows=i==1||i==3?1:3,Private=i==4||args[0].Contains("TitleOnly")},null);
        w.Accept(i==5?new List<Entry>():i==6?data.Skip(1).Take(1).ToList():data);
        var el=(FrameworkElement)w.LayoutPreview(i==1?5:i==2?1:i==3?3:0);
        w.Content=null;
        var box=new Border {Width=w.Width,Height=w.Height,Child=el,HorizontalAlignment=HorizontalAlignment.Center};
        root.Children.Add(box);
        if(withMenu&&i==1){
          var menu=w.TestMenu(data[1]);
          menu.HorizontalAlignment=HorizontalAlignment.Center;root.Children.Add(menu);
        }
      }
      root.Margin=new Thickness(0); var outer=new Border {Child=root,Padding=new Thickness(0,20,0,20),Background=root.Background};
      outer.Measure(new Size(640,2000));outer.Arrange(new Rect(outer.DesiredSize));outer.UpdateLayout();
      var b=new RenderTargetBitmap(1280,(int)outer.ActualHeight*2,192,192,PixelFormats.Pbgra32);
      b.Render(outer);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(b));
      using(var f=File.Create(args[0]))encoder.Save(f);
    }
  }
}
