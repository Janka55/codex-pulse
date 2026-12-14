using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace CodexFloat
{
    internal partial class Overlay
    {
        // These are constant local templates. No conversation data enters the markup.
        static string templateKey;
        static ResourceDictionary templateCache;
        static ResourceDictionary MenuTemplates {
            get {
                string key=Theme.Light.ToString()+Theme.Color(Mint)+Theme.Color(Ink)+Theme.Color("#18212E");
                if(templateCache!=null && templateKey==key) return templateCache;
                templateCache=(ResourceDictionary)XamlReader.Parse(Theme.Markup(@"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <ControlTemplate x:Key='Number' TargetType='TextBox'>
    <Border Background='Transparent'>
      <ScrollViewer x:Name='PART_ContentHost' HorizontalScrollBarVisibility='Hidden'
                    VerticalScrollBarVisibility='Hidden' Focusable='False'/>
    </Border>
  </ControlTemplate>
  <ControlTemplate x:Key='Step' TargetType='RepeatButton'>
    <Border x:Name='Surface' Background='Transparent' CornerRadius='5' BorderThickness='1'>
      <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </Border>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'>
        <Setter TargetName='Surface' Property='Background' Value='#314454'/>
      </Trigger>
      <Trigger Property='IsKeyboardFocused' Value='True'>
        <Setter TargetName='Surface' Property='BorderBrush' Value='#60E6CE'/>
      </Trigger>
      <Trigger Property='IsPressed' Value='True'>
        <Setter TargetName='Surface' Property='Background' Value='#305E62'/>
      </Trigger>
      <Trigger Property='IsEnabled' Value='False'>
        <Setter TargetName='Surface' Property='Opacity' Value='0.35'/>
      </Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <ControlTemplate x:Key='PickerButton' TargetType='ToggleButton'>
    <Border Background='Transparent' CornerRadius='8'/>
  </ControlTemplate>
  <ControlTemplate x:Key='Picker' TargetType='ComboBox'>
    <Grid SnapsToDevicePixels='True'>
      <Border x:Name='Shell' CornerRadius='8' Background='#101923' BorderBrush='#354457' BorderThickness='1'>
        <Grid IsHitTestVisible='False' Margin='8,0,8,0'>
          <Viewbox Stretch='Uniform' StretchDirection='DownOnly' Margin='0,0,14,0' HorizontalAlignment='Left' VerticalAlignment='Center'>
            <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>
          </Viewbox>
          <Path x:Name='Chevron' Data='M1,1 L5,5 L9,1' Stroke='#60E6CE' StrokeThickness='1.5'
                StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round'
                HorizontalAlignment='Right' VerticalAlignment='Center' RenderTransformOrigin='0.5,0.5'/>
        </Grid>
      </Border>
      <ToggleButton Template='{StaticResource PickerButton}' Focusable='False' ClickMode='Press'
                    IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'/>
      <Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True'
             PlacementTarget='{Binding RelativeSource={RelativeSource TemplatedParent}}'
             IsOpen='{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}'>
        <Border Width='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}'
                UseLayoutRounding='True' SnapsToDevicePixels='True' TextOptions.TextFormattingMode='Display'
                Background='#18212E' BorderBrush='#394759' BorderThickness='1' Padding='3' Margin='0,3'
                CornerRadius='9'>
          <ScrollViewer MaxHeight='{TemplateBinding MaxDropDownHeight}' VerticalScrollBarVisibility='Auto'
                        HorizontalScrollBarVisibility='Disabled' CanContentScroll='True'>
            <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Contained'/>
          </ScrollViewer>
        </Border>
      </Popup>
    </Grid>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'>
        <Setter TargetName='Shell' Property='BorderBrush' Value='#8694AA'/>
      </Trigger>
      <Trigger Property='IsKeyboardFocusWithin' Value='True'>
        <Setter TargetName='Shell' Property='BorderBrush' Value='#60E6CE'/>
      </Trigger>
      <Trigger Property='IsDropDownOpen' Value='True'>
        <Setter TargetName='Shell' Property='BorderBrush' Value='#60E6CE'/>
        <Setter TargetName='Chevron' Property='RenderTransform'>
          <Setter.Value><RotateTransform Angle='180'/></Setter.Value>
        </Setter>
      </Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <ControlTemplate x:Key='PickerChoice' TargetType='ComboBoxItem'>
    <Border x:Name='Item' Background='Transparent' Height='28' CornerRadius='5' Padding='5,0'>
      <Grid>
        <Viewbox Stretch='Uniform' StretchDirection='DownOnly' HorizontalAlignment='Left' Margin='0,0,13,0'>
          <ContentPresenter/>
        </Viewbox>
        <Path x:Name='Check' Visibility='Hidden' Data='M1,5 L4,8 L10,1' Stroke='#60E6CE'
              StrokeThickness='1.5' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round'
              HorizontalAlignment='Right' VerticalAlignment='Center'/>
      </Grid>
    </Border>
    <ControlTemplate.Triggers>
      <Trigger Property='IsSelected' Value='True'>
        <Setter TargetName='Check' Property='Visibility' Value='Visible'/>
      </Trigger>
      <Trigger Property='IsHighlighted' Value='True'>
        <Setter TargetName='Item' Property='Background' Value='#314454'/>
      </Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <ControlTemplate x:Key='Rail' TargetType='RepeatButton'>
    <Grid Background='Transparent'>
      <Border Background='{TemplateBinding Background}' Height='4' CornerRadius='2'/>
    </Grid>
  </ControlTemplate>
  <ControlTemplate x:Key='Opacity' TargetType='Slider'>
    <Grid Background='Transparent'>
      <Track x:Name='PART_Track' Orientation='Horizontal' VerticalAlignment='Stretch'>
        <Track.DecreaseRepeatButton>
          <RepeatButton Template='{StaticResource Rail}' Background='#60E6CE' Focusable='False'
                        Command='{x:Static Slider.DecreaseLarge}'/>
        </Track.DecreaseRepeatButton>
        <Track.Thumb>
          <Thumb Width='14' Focusable='False'>
            <Thumb.Template>
              <ControlTemplate TargetType='Thumb'>
                <Grid Background='Transparent'>
                  <Ellipse x:Name='Knob' Height='14' Width='14' Fill='#60E6CE' Stroke='#ACFFEF' StrokeThickness='1'/>
                </Grid>
                <ControlTemplate.Triggers>
                  <Trigger Property='IsMouseOver' Value='True'>
                    <Setter TargetName='Knob' Property='Fill' Value='#ACFFEF'/>
                  </Trigger>
                  <Trigger Property='IsDragging' Value='True'>
                    <Setter TargetName='Knob' Property='Fill' Value='#FFFFFF'/>
                  </Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate>
            </Thumb.Template>
          </Thumb>
        </Track.Thumb>
        <Track.IncreaseRepeatButton>
          <RepeatButton Template='{StaticResource Rail}' Background='#445469' Focusable='False'
                        Command='{x:Static Slider.IncreaseLarge}'/>
        </Track.IncreaseRepeatButton>
      </Track>
      <Border x:Name='FocusRing' CornerRadius='6' BorderThickness='1' IsHitTestVisible='False'/>
    </Grid>
    <ControlTemplate.Triggers>
      <Trigger Property='IsKeyboardFocused' Value='True'>
        <Setter TargetName='FocusRing' Property='BorderBrush' Value='#6060E6CE'/>
      </Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
</ResourceDictionary>"));
                templateKey=key;return templateCache;
            }
        }

        static RepeatButton NumberStep(bool increase, string hint)
        {
            var icon = new System.Windows.Shapes.Path {
                Width=12, Height=12, Stroke=B(Mint), StrokeThickness=1.6,
                StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round,
                Data=Geometry.Parse(increase ? "M1,6 H11 M6,1 V11" : "M1,6 H11")
            };
            var key = new RepeatButton {
                Content=icon, Template=(ControlTemplate)MenuTemplates["Step"],
                Delay=420, Interval=90, Cursor=Cursors.Hand, ToolTip=hint,
                FocusVisualStyle=null, ClickMode=ClickMode.Press
            };
            AutomationProperties.SetName(key,hint);
            return key;
        }

        FrameworkElement IntervalInput()
        {
            return NumberInput(options.Seconds,3600,Loc.T("Interval (s)"),
                Loc.T("Subtract one second"),Loc.T("Add one second"),Loc.T("Enter 1–3600 seconds. Use ↑ or ↓ to adjust."),
                Loc.T("Interval (s)"),delegate(int seconds) {
                    options.Seconds=seconds;
                    ResetTimer();
                    options.Save();
                });
        }

        FrameworkElement LimitInput()
        {
            return NumberInput(options.MaxRows,99,Loc.T("Max visible rows"),
                Loc.T("Remove one row"),Loc.T("Add one row"),Loc.T("Enter 1–99. Extra rows move to the next page."),
                Loc.T("Maximum visible chats"),ChangeLimit);
        }

        // Keep translated labels on one line, shrinking only if the font or text is unusually wide.
        static Viewbox SettingLabel(string label, double maxWidth)
        {
            return new Viewbox {
                Child=Text(label,13,Ink), MaxWidth=maxWidth, MaxHeight=26,
                Stretch=Stretch.Uniform, StretchDirection=StretchDirection.DownOnly,
                HorizontalAlignment=HorizontalAlignment.Left, VerticalAlignment=VerticalAlignment.Center,
                RenderTransform=new TranslateTransform(0,Loc.Code=="ru"?-2:-1),
                Margin=new Thickness(0,0,10,0)
            };
        }

        const double SettingControlWidth=104;
        FrameworkElement NumberInput(int initial, int maximum, string label,
            string decrease, string increase, string hint, string accessibleName, Action<int> apply)
        {
            var row=Columns(0,SettingControlWidth);
            row.Height=40;
            Put(row,0,SettingLabel(label,160));
            int digits=maximum.ToString(CultureInfo.InvariantCulture).Length;
            var panel=Columns(26,0,26);
            var shell=new Border {
                Height=30, VerticalAlignment=VerticalAlignment.Center,
                Background=B("#101923"), BorderBrush=B("#354457"), BorderThickness=new Thickness(1),
                Padding=new Thickness(2), CornerRadius=new CornerRadius(8), Child=panel
            };
            Put(row,1,shell);
            var down=NumberStep(false,decrease);
            var up=NumberStep(true,increase);
            var input=new TextBox {
                Template=(ControlTemplate)MenuTemplates["Number"], MaxLength=digits,
                FontFamily=UiFont, FontSize=13, FontWeight=FontWeights.SemiBold,
                Foreground=B(Ink), CaretBrush=B(Mint), SelectionBrush=B("#318A85"), SelectionOpacity=0.85,
                HorizontalContentAlignment=HorizontalAlignment.Center, VerticalContentAlignment=VerticalAlignment.Center,
                RenderTransform=new TranslateTransform(0,-1),
                TextAlignment=TextAlignment.Center, Cursor=Cursors.IBeam, FocusVisualStyle=null,
                ToolTip=hint, AllowDrop=false
            };
            AutomationProperties.SetName(input,accessibleName);
            InputMethod.SetIsInputMethodEnabled(input,false);
            Put(panel,0,down);
            Put(panel,1,input);
            Put(panel,2,up);

            int saved=Math.Max(1,Math.Min(maximum,initial));
            Func<int> read=delegate {
                int n;
                return Int32.TryParse(input.Text,NumberStyles.None,CultureInfo.InvariantCulture,out n)
                    ? Math.Max(1,Math.Min(maximum,n)) : saved;
            };
            Action paint=delegate {
                int n=read();
                down.IsEnabled=n>1;
                up.IsEnabled=n<maximum;
                shell.BorderBrush=B(input.IsKeyboardFocused ? Mint : "#354457");
            };
            Action<int> commit=delegate(int n) {
                n=Math.Max(1,Math.Min(maximum,n));
                if (saved!=n) { saved=n; apply(n); }
                input.Text=n.ToString(CultureInfo.InvariantCulture);
                if (input.IsKeyboardFocused) input.SelectAll();
                paint();
            };
            input.Text=saved.ToString(CultureInfo.InvariantCulture);
            paint();
            input.TextChanged+=delegate { paint(); };
            input.PreviewTextInput+=(s,e)=> {
                foreach (char ch in e.Text) if (ch<'0'||ch>'9') {e.Handled=true; break;}
            };
            DataObject.AddPastingHandler(input,(s,e)=> {
                string value=e.DataObject.GetData(DataFormats.UnicodeText) as string;
                int n;
                if (String.IsNullOrEmpty(value) || value.Length>digits ||
                    !Int32.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out n))
                    e.CancelCommand();
            });
            input.PreviewMouseLeftButtonDown+=(s,e)=> {
                if (!input.IsKeyboardFocused) { input.Focus(); input.SelectAll(); e.Handled=true; }
            };
            input.GotKeyboardFocus+=delegate { input.SelectAll(); paint(); };
            input.LostKeyboardFocus+=delegate { commit(read()); };
            input.PreviewKeyDown+=(s,e)=> {
                switch (e.Key) {
                    case Key.Enter: commit(read()); break;
                    case Key.Escape: commit(saved); break;
                    case Key.Up: commit(read()+1); break;
                    case Key.Down: commit(read()-1); break;
                    case Key.Space: break;
                    default: return;
                }
                e.Handled=true;
            };
            down.Click+=delegate { commit(read()-1); };
            up.Click+=delegate { commit(read()+1); };
            row.Unloaded+=delegate { commit(read()); };
            return row;
        }

        FrameworkElement ChoiceInput(string name, string label, string selected, string[] choices,
            Func<string,string> display, Action<string> apply, string refocus)
        {
            var row=Columns(0,SettingControlWidth);
            row.Height=40;
            Put(row,0,SettingLabel(label,160));
            var picker=new ComboBox {
                Name=name, Template=(ControlTemplate)MenuTemplates["Picker"],
                FontFamily=UiFont, FontSize=12.5, Foreground=B(Ink), Height=30,
                Cursor=Cursors.Hand, FocusVisualStyle=null, VerticalAlignment=VerticalAlignment.Center,
                MaxDropDownHeight=224, IsTextSearchEnabled=true
            };
            AutomationProperties.SetName(picker,label);
            Action<string> add=code=>{
                var item=new ComboBoxItem {
                    Template=(ControlTemplate)MenuTemplates["PickerChoice"],
                    Content=display(code), Tag=code, FontFamily=UiFont, FontSize=12.5,
                    Foreground=B(Ink), FocusVisualStyle=null, Cursor=Cursors.Hand
                };
                picker.Items.Add(item);
                if (code==selected) picker.SelectedItem=item;
            };
            add("auto");
            foreach(string code in choices) add(code);
            Action commit=delegate {
                var choice=picker.SelectedItem as ComboBoxItem;
                if(choice==null || (string)choice.Tag==selected) return;
                selected=(string)choice.Tag;
                apply(selected);
            };
            picker.SelectionChanged+=delegate {if(!picker.IsDropDownOpen) commit();};
            picker.DropDownClosed+=delegate {commit();};
            picker.PreviewMouseWheel+=(s,e)=>{if(!picker.IsDropDownOpen) e.Handled=true;};
            picker.Loaded+=delegate {
                var popup=picker.Template.FindName("PART_Popup",picker) as Popup;
                if(popup!=null && popup.Child!=null) FollowOpacity(popup.Child);
                PlaceDropDown(picker);
                if(refocus==name) picker.Focus();
            };
            picker.DropDownOpened+=delegate {PlaceDropDown(picker);};
            Put(row,1,picker);
            return row;
        }

        // Drop-downs and the context menu each have a separate native surface.
        void FollowOpacity(UIElement target)
        {
            System.Windows.Data.BindingOperations.SetBinding(target,OpacityProperty,
                new System.Windows.Data.Binding("Opacity") {Source=this,Mode=System.Windows.Data.BindingMode.OneWay});
        }

        // WPF's automatic placement can extend over the taskbar. Use the active
        // monitor's working area, including when the menu was opened from the tray.
        static void PlaceDropDown(ComboBox picker)
        {
            var popup=picker.Template.FindName("PART_Popup",picker) as Popup;
            var source=PresentationSource.FromVisual(picker);
            if(popup==null || source==null || source.CompositionTarget==null) return;
            var top=picker.PointToScreen(new Point(picker.ActualWidth/2,0));
            var area=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)top.X,(int)top.Y)).WorkingArea;
            double scale=source.CompositionTarget.TransformToDevice.M22;
            double below=(area.Bottom-top.Y)/scale-picker.ActualHeight;
            double above=(top.Y-area.Top)/scale;
            double wanted=popup.Child.DesiredSize.Height;
            if(wanted<=0) wanted=picker.Items.Count*28+14;
            popup.Placement=below<wanted && above>below ? PlacementMode.Top : PlacementMode.Bottom;
        }

        FrameworkElement OpacitySlider()
        {
            var row=Columns(0,-1,SettingControlWidth);
            row.Height=40;
            Put(row,0,SettingLabel(Loc.T("Opacity"),118));
            var slider=new Slider {
                Template=(ControlTemplate)MenuTemplates["Opacity"], Height=28,
                Minimum=30, Maximum=100, SmallChange=Options.OpacityStep,
                LargeChange=Options.OpacityStep, TickFrequency=Options.OpacityStep,
                IsSnapToTickEnabled=true, Value=Options.SnapOpacity(options.Alpha*100),
                VerticalAlignment=VerticalAlignment.Center, FocusVisualStyle=null, Cursor=Cursors.Hand
            };
            AutomationProperties.SetName(slider,Loc.T("Opacity in percent"));
            var readout=Text(slider.Value+"%",12.5,Mint,true);
            readout.RenderTransform=new TranslateTransform(0,-1);
            readout.HorizontalAlignment=HorizontalAlignment.Right;
            readout.Margin=new Thickness(0,0,10,0);
            Put(row,1,readout);
            Put(row,2,slider);
            var debounce=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(320) };
            bool dirty=false;
            Action persist=delegate {
                debounce.Stop();
                if (dirty) { options.Save(); dirty=false; }
            };
            debounce.Tick+=delegate { persist(); };
            slider.ValueChanged+=delegate {
                int percent=Options.SnapOpacity(slider.Value);
                if (slider.Value!=percent) { slider.Value=percent; return; }
                readout.Text=percent+"%";
                this.Opacity=options.Alpha=percent/100.0;
                dirty=true;
                debounce.Stop();
                if (!slider.IsMouseCaptureWithin) debounce.Start();
            };
            // Native Thumb dragging preserves the grab offset. A press on the rail
            // should jump to that point and immediately let the user drag as well.
            Action<MouseEventArgs> trackPointer=delegate(MouseEventArgs e) {
                var rail=slider.Template.FindName("PART_Track",slider) as Track;
                if (rail==null || rail.ActualWidth<=rail.Thumb.ActualWidth) return;
                double point=rail.ValueFromPoint(e.GetPosition(rail));
                if (!Double.IsNaN(point)) slider.Value=Options.SnapOpacity(point);
            };
            slider.PreviewMouseWheel+=(s,e)=> {
                slider.Value=Options.SnapOpacity(slider.Value+Math.Sign(e.Delta)*Options.OpacityStep);
                e.Handled=true;
            };
            slider.PreviewMouseLeftButtonDown+=(s,e)=> {
                slider.Focus();
                var rail=slider.Template.FindName("PART_Track",slider) as Track;
                if (rail==null || rail.Thumb.IsMouseOver) return;
                slider.CaptureMouse(); trackPointer(e); e.Handled=true;
            };
            slider.MouseMove+=(s,e)=> {
                if (slider.IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed) trackPointer(e);
            };
            slider.PreviewMouseLeftButtonUp+=(s,e)=> {
                if (slider.IsMouseCaptured) { trackPointer(e); slider.ReleaseMouseCapture(); e.Handled=true; }
            };
            slider.AddHandler(Mouse.LostMouseCaptureEvent, new MouseEventHandler((s,e)=>persist()),true);
            slider.LostKeyboardFocus+=delegate { persist(); };
            row.Unloaded+=delegate { persist(); };
            return row;
        }
    }
}
