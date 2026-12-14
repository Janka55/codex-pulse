using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Documents;

namespace CodexFloat
{
    internal partial class Overlay : Window
    {
        const string Ink="#F3F6FD", Dim="#A0AABC", Muted="#8694AA", Mint="#60E6CE";
        static readonly FontFamily mainFont=new FontFamily("Segoe UI, Microsoft YaHei UI, Microsoft YaHei, Microsoft JhengHei UI, Yu Gothic UI, Malgun Gothic");
        static readonly FontFamily twFont=new FontFamily("Segoe UI, Microsoft JhengHei UI, Microsoft JhengHei, Microsoft YaHei UI");
        static readonly FontFamily jaFont=new FontFamily("Segoe UI, Yu Gothic UI, Meiryo UI, Microsoft YaHei UI");
        static readonly FontFamily koFont=new FontFamily("Segoe UI, Malgun Gothic, Microsoft YaHei UI");
        static FontFamily UiFont {get{
            switch(Loc.Code){case "zh-TW":return twFont;case "ja":return jaFont;case "ko":return koFont;default:return mainFont;}
        }}
        static Color ColorOf(string hex) { return (Color)ColorConverter.ConvertFromString(Theme.Color(hex)); }
        static SolidColorBrush B(string color)
        {
            var brush=new SolidColorBrush(ColorOf(color)); brush.Freeze(); return brush;
        }
        static string ColorFor(Kind k)
        {
            switch(k) {
                case Kind.Approval: case Kind.Waiting: return "#FFCA77";
                case Kind.Blocked: case Kind.Failed: return "#FF8A93";
                case Kind.Stopped: case Kind.Quiet: return "#DEB0FC";
                case Kind.Unread: return "#93B9FF";
                default: return Mint;
            }
        }
        static TextBlock Text(string s,double size,string color,bool bold=false)
        {
            return new TextBlock {Text=s??"",FontFamily=UiFont,FontSize=size*Theme.Scale,Foreground=B(color),
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis,
                TextWrapping=TextWrapping.NoWrap,VerticalAlignment=VerticalAlignment.Center};
        }
        static Grid Columns(params double[] sizes)
        {
            var g=new Grid();
            foreach(double n in sizes)
                g.ColumnDefinitions.Add(new ColumnDefinition {Width=n<0?GridLength.Auto:n==0?new GridLength(1,GridUnitType.Star):new GridLength(n)});
            return g;
        }
        static void Put(Grid g,int col,UIElement elm,double pad=0)
        {
            Grid.SetColumn(elm,col);
            if(pad!=0) ((FrameworkElement)elm).Margin=new Thickness(pad,0,0,0);
            g.Children.Add(elm);
        }
        static Path Symbol(string data,string color,double weight=1.55)
        {
            return new Path {Width=18,Height=18,Data=Geometry.Parse(data),Stroke=B(color),
                StrokeThickness=weight,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        }
        static Border Bar(string color,double width,double height)
        {
            return new Border {Background=B(color),Width=width,Height=height,
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        }
        static string AlertInk {get{return Theme.Light?"#BD2034":"#FF8088";}}
        static string AdditionInk {get{return Theme.Light?"#13763B":"#62D990";}}
        static Grid Sign(Entry entry)
        {
            Kind k=entry.State;
            var g=new Grid {Width=22,Height=22,VerticalAlignment=VerticalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(g,entry.Label);
            string col=entry.Disconnected?AlertInk:ColorFor(k), path;
            g.Children.Add(new Ellipse{Fill=B("#21"+col.Substring(1))});
            if(entry.Disconnected) {
                g.Children.Add(Symbol("M2,2 L16,16 M2,6 Q3,5 4,4.6 M7,3.6 Q12,2.6 16,6 M4,9 Q5.3,7.7 7,7.4 M11.8,7.8 L14,9 M6.6,12 Q8.6,10.1 10.7,11.6 M9,14.6 L9,14.7",col,1.5));
                if(k==Kind.Retry && SystemParameters.ClientAreaAnimation) {
                    var blink=new DoubleAnimation(1,.3,TimeSpan.FromMilliseconds(630)){
                        AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};
                    Timeline.SetDesiredFrameRate(blink,16);
                    g.IsVisibleChanged+=delegate {g.BeginAnimation(OpacityProperty,g.IsVisible?blink:null);};
                }
                return g;
            }
            switch(k) {
                case Kind.Active:
                    var wave=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,
                        HorizontalAlignment=HorizontalAlignment.Center};
                    int[] highs=entry.Thinking?new[]{3,3,3}:new[]{8,13,10,8};
                    for(int i=0;i<highs.Length;i++) {
                        var bar=Bar(col,entry.Thinking?3:2,highs[i]);
                        bar.CornerRadius=new CornerRadius(entry.Thinking?1.5:1);
                        bar.Margin=new Thickness(1,0,1,0);
                        bar.RenderTransformOrigin=new Point(0.5,0.5);
                        var scale=new ScaleTransform(1,1);
                        bar.RenderTransform=scale;
                        var bounce=new DoubleAnimation(0.32,1.0,TimeSpan.FromMilliseconds(entry.Thinking?490:310+45*(i%3))) {
                            AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,
                            BeginTime=TimeSpan.FromMilliseconds(105*i),
                            EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
                        Timeline.SetDesiredFrameRate(bounce,18);
                        bar.IsVisibleChanged+=delegate {
                            if(entry.Thinking) bar.BeginAnimation(OpacityProperty,bar.IsVisible?bounce:null);
                            else scale.BeginAnimation(ScaleTransform.ScaleYProperty,bar.IsVisible?bounce:null);
                        };
                        wave.Children.Add(bar);
                    }
                    g.Children.Add(wave);return g;
                case Kind.Unread: path="M4.6,9.3 L7.6,12.1 L13.3,6.2"; break;
                case Kind.Waiting: path="M6.5,6.4 C6.7,3.4 12,3.5 11.7,6.7 C11.6,8.6 9,8.3 9,10.4 M9,13.5 L9,13.65"; break;
                case Kind.Approval: path="M9,2.7 L14.4,4.8 V8 C14.4,11.4 12.3,13.7 9,15.3 C5.7,13.7 3.6,11.4 3.6,8 V4.8 Z M6.8,8.8 L8.4,10.4 L11.5,7.1"; break;
                case Kind.Blocked: path="M9,3.3 A5.7,5.7 0 1 1 8.99,3.3 M5,5 L13,13"; break;
                case Kind.Quiet: path="M9,4 A5,5 0 1 1 8.99,4 M9,6 L9,9.3 L11,10.5"; break;
                case Kind.Stopped: path="M6.8,5.5 V12.5 M11.2,5.5 V12.5";break;
                default: path="M9,4.7 V9.9 M9,13.2 L9,13.4";break;
            }
            g.Children.Add(Symbol(path,col,1.75));
            return g;
        }
        string TitleOf(Entry e) {return options.Private&&e.TitleFromPreview?Loc.T("Untitled chat"):e.Title;}
        string DetailOf(Entry e)
        {
            if(e.Thinking) return Loc.T("Thinking");
            return e.Detail;
        }
        static double BodyFontSize {get {return Math.Min(14*Theme.Scale,15.5);}}
        readonly List<KeyValuePair<TextBlock,long>> ages=new List<KeyValuePair<TextBlock,long>>();
        static TextBlock HeaderText(string value)
        {
            var block=Text(value,10,"#B5C1D6");
            block.FontSize=Math.Min(block.FontSize,11.5);
            return block;
        }
        TextBlock Age(Entry entry)
        {
            bool live=entry.UsesRelativeTime;
            string time=live?Clock.Ago(entry.Updated):Clock.LocalTime(entry.Updated);
            string duration=Clock.Duration(entry.ElapsedMs);
            var block=HeaderText(duration.Length>0?duration+" · "+time:time);
            if(live) ages.Add(new KeyValuePair<TextBlock,long>(block,entry.Updated));
            return block;
        }
        void TickAges()
        {
            foreach(var age in ages) {
                string ago=Clock.Ago(age.Value);
                if(ago!=age.Key.Text) age.Key.Text=ago;
            }
        }
        static void Counts(TextBlock block,EditStats edit)
        {
            block.Inlines.Add(new Run("+"+edit.Added){Foreground=B(AdditionInk),FontWeight=FontWeights.SemiBold});
            block.Inlines.Add(new Run(" "));
            block.Inlines.Add(new Run("−"+edit.Removed){Foreground=B(AlertInk),FontWeight=FontWeights.SemiBold});
        }
        // Every line uses the same phase, including replacement rows painted mid-sweep.
        // A hidden row has no running animation clock.
        const int SweepPeriod=2050;
        readonly System.Diagnostics.Stopwatch sweepTime=System.Diagnostics.Stopwatch.StartNew();
        static Color Mix(Color a,Color b,double t)
        {
            return Color.FromRgb((byte)Math.Round(a.R+(b.R-a.R)*t),
                (byte)Math.Round(a.G+(b.G-a.G)*t),(byte)Math.Round(a.B+(b.B-a.B)*t));
        }
        void Sweep(TextBlock text,Entry e)
        {
            if(e.State!=Kind.Active || e.Disconnected || !SystemParameters.ClientAreaAnimation ||
                SystemParameters.HighContrast || String.IsNullOrEmpty(text.Text)) return;
            Color ink=ColorOf(Ink);
            Color rest=ColorOf(Dim);
            Color peak=Mix(ink,Theme.Light?Colors.Black:Colors.White,.85);
            var brush=new LinearGradientBrush {
                MappingMode=BrushMappingMode.Absolute,StartPoint=new Point(-.34,0),EndPoint=new Point(.34,0)
            };
            brush.GradientStops.Add(new GradientStop(rest,0));
            brush.GradientStops.Add(new GradientStop(Mix(rest,peak,.16),.18));
            brush.GradientStops.Add(new GradientStop(Mix(rest,peak,.82),.40));
            brush.GradientStops.Add(new GradientStop(peak,.50));
            brush.GradientStops.Add(new GradientStop(Mix(rest,peak,.82),.60));
            brush.GradientStops.Add(new GradientStop(Mix(rest,peak,.16),.82));
            brush.GradientStops.Add(new GradientStop(rest,1));
            // Scale to the displayed text, not the unused part of a wide row.
            var shift=new TranslateTransform(-.34,0);
            var scale=new ScaleTransform(1,1);
            var transform=new TransformGroup();
            transform.Children.Add(shift);
            transform.Children.Add(scale);
            brush.Transform=transform;
            text.HorizontalAlignment=HorizontalAlignment.Left;
            text.SizeChanged+=delegate {scale.ScaleX=Math.Max(1,text.ActualWidth);};
            text.Foreground=brush;
            text.IsVisibleChanged+=delegate {
                if(!text.IsVisible) {
                    shift.BeginAnimation(TranslateTransform.XProperty,null);
                    return;
                }
                var sweep=new DoubleAnimation(-.34,1.34,TimeSpan.FromMilliseconds(SweepPeriod)) {
                    BeginTime=TimeSpan.FromMilliseconds(-(sweepTime.ElapsedMilliseconds%SweepPeriod)),
                    RepeatBehavior=RepeatBehavior.Forever
                };
                Timeline.SetDesiredFrameRate(sweep,30);
                shift.BeginAnimation(TranslateTransform.XProperty,sweep);
            };
        }
        FrameworkElement ActivityLine(Entry e)
        {
            string content=Preview.SingleLine(e.Edit==null?DetailOf(e):e.Edit.Label);
            var line=Text(content,14,e.Disconnected?AlertInk:SystemParameters.HighContrast?Ink:Dim);
            line.FontSize=BodyFontSize;
            Sweep(line,e);
            if(e.Edit==null) return line;
            var row=Columns(0,-1);
            row.HorizontalAlignment=HorizontalAlignment.Left;
            var counts=Text("",14,Ink);
            counts.FontSize=BodyFontSize-2;Counts(counts,e.Edit);
            Put(row,0,line);Put(row,1,counts,8);
            return row;
        }
        Border Row(Entry entry)
        {
            var body=Columns(23,0);
            Put(body,0,Sign(entry));
            var header=Columns(0,-1);
            var title=HeaderText(TitleOf(entry));
            title.FontWeight=FontWeights.Bold;
            var time=Age(entry);
            // Keep the clock on the title line so its changing width never reflows the activity.
            Put(header,0,title);
            Put(header,1,time,10);
            if(options.Private) {
                if(entry.Disconnected) title.Foreground=B(AlertInk);
                else Sweep(title,entry);
                title.FontSize=BodyFontSize-1;
                header.VerticalAlignment=VerticalAlignment.Center;
                Put(body,1,header,10);
            } else {
                var lines=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
                lines.Children.Add(header);
                lines.Children.Add(ActivityLine(entry));
                Put(body,1,lines,10);
            }
            var box=new Border {Child=body,Height=44,Padding=new Thickness(13,0,16,0),DataContext=entry,Cursor=Cursors.Hand,
                Background=Brushes.Transparent,CornerRadius=new CornerRadius(19)};
            box.MouseEnter+=(s,e)=>box.Background=B("#0BDDE7FF");
            box.MouseLeave+=(s,e)=>box.Background=Brushes.Transparent;
            Tip(box,entry);
            return box;
        }
        void Tip(Border box,Entry e)
        {
            var txt=Text(TitleOf(e)+"   ·   "+e.Label,12,Ink);
            bool details=!options.Private && !e.Thinking && !e.Replying && !String.IsNullOrWhiteSpace(e.Detail) && e.Detail!=e.Label;
            if(details) {
                txt.Inlines.Add(new LineBreak());
                if(e.Edit==null) txt.Inlines.Add(new Run(Preview.SingleLine(DetailOf(e))));
                else {
                    txt.Inlines.Add(new Run(Preview.SingleLine(e.Edit.Label)+"  "));
                    Counts(txt,e.Edit);
                }
            }
            txt.MaxWidth=385;txt.TextWrapping=TextWrapping.Wrap; txt.LineHeight=20;
            var tip=new ToolTip {Content=txt,Padding=new Thickness(12,7,12,8), Background=B("#18212E"),
                BorderBrush=B("#374355"),BorderThickness=new Thickness(1)};
            box.ToolTip=tip;
            ToolTipService.SetInitialShowDelay(box,550);
            if(!details) return;
            ToolTipService.SetShowDuration(box,60000);
            TextBox reader=null;
            int generation=0;
            tip.Closed+=delegate { generation++;reader=null;tip.Content=txt; };
            box.Unloaded+=delegate { tip.IsOpen=false; };
            tip.Opened+=async delegate {
                int request=++generation;
                if(options.Private) {tip.IsOpen=false;return;}
                string extra=null;
                if(feed!=null && e.ItemOrdinal!=null)
                    extra=await System.Threading.Tasks.Task.Run(()=>feed.Expanded(e));
                if(!tip.IsOpen || request!=generation || !box.IsVisible || options.Private) return;
                if(String.IsNullOrWhiteSpace(extra) && e.Detail.Length<180 && !e.Detail.Contains("\n") && !e.Detail.Contains("\r")) return;
                reader=new TextBox {
                    Text=TitleOf(e)+"   ·   "+e.Label+"\n"+e.Detail+(String.IsNullOrWhiteSpace(extra)?"":"\n\n"+extra),
                    Background=Brushes.Transparent,Foreground=B(Ink),FontFamily=UiFont,FontSize=12,
                    BorderThickness=new Thickness(0),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,TextWrapping=TextWrapping.Wrap,
                    Width=Math.Min(530,SystemParameters.WorkArea.Width*.65),MaxHeight=Math.Min(460,SystemParameters.WorkArea.Height*.5),
                    IsReadOnly=true,IsUndoEnabled=false,Focusable=false
                };
                tip.Content=reader;
            };
            box.PreviewMouseWheel+=(s,args)=>{
                if(!tip.IsOpen || reader==null) return;
                reader.ScrollToVerticalOffset(Math.Max(0,reader.VerticalOffset-args.Delta*.6));
                args.Handled=true;
            };
        }
        string EmptyText()
        {
            if(error!=null) return error;
            if(!loaded) return Loc.T("Loading local chats");
            return Loc.T("No chats need your attention");
        }

        static string Identity(string text)
        {
            return text==null || text.Length<1024?text:text.Length+"/"+text.GetHashCode();
        }
        string fingerprint;
        void Paint(bool slide)
        {
            if(refreshPages!=null) refreshPages();
            var visible=pager.Current(items).ToList();
            string next=Loc.Code+"|"+options.MaxRows+"|"+options.Private+"|"+items.Count+"|"+pager.Page+"|"+EmptyText()
                +string.Join("\n",visible.Select(x=>x.Key+"|"+(x.Edit!=null)+"|"+x.State+"|"+x.Label+"|"+TitleOf(x)+"|"+x.Updated+"|"+x.ElapsedMs+"|"+x.Disconnected+"|"+x.Recovered+
                    (options.Private?"":"|"+Identity(x.Detail)+"|"+x.Token)));
            if(next==fingerprint) return;
            fingerprint=next;
            ages.Clear();
            var stack=new StackPanel();
            var changing=stack;
            if(visible.Count==0) {
                stack.Children.Add(new Border {Height=44,Padding=new Thickness(18,0,16,0),Child=Text(EmptyText(),13,Dim)});
            } else {
                foreach(var entry in visible) {
                    if(stack.Children.Count>0)
                        stack.Children.Add(new Border {Height=1,Background=B("#16CBD3DC"),Margin=new Thickness(18,0,18,0)});
                    stack.Children.Add(Row(entry));
                }
            }
            surface.Child=stack;
            surface.CornerRadius=new CornerRadius(visible.Count<=1?22:19);
            Height=26+45*Math.Max(1,visible.Count)-1;
            Opacity=options.Alpha;
            if(slide && IsVisible && SystemParameters.ClientAreaAnimation && !visible.Any(e=>e.Disconnected)) {
                var trans=new TranslateTransform();
                changing.RenderTransform=trans;
                var timing=new Duration(TimeSpan.FromMilliseconds(220));
                trans.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(7,0,timing){EasingFunction=new CubicEase {EasingMode=EasingMode.EaseOut}});
                changing.BeginAnimation(OpacityProperty,new DoubleAnimation(0.2,1,timing));
            }
            if(IsLoaded) Fit();
        }
    }
}
