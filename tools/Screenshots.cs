using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CodexFloat
{
    // Use the real controls with local fixtures. No client, feed or live window is opened.
    internal partial class Overlay
    {
        static readonly Dictionary<string,string[]> Samples=new Dictionary<string,string[]> {
            {"en",new[]{"Fix the sidebar layout","Check the test suite","All 32 tests passed.","Publish the preview","Review the API changes","Check the release notes","Update the search index"}},
            {"zh-CN",new[]{"修复侧边栏布局","运行回归测试","32 项测试全部通过。","发布预览版本","审查 API 变更","核对发布说明","更新搜索索引"}},
            {"zh-TW",new[]{"修正側邊欄版面配置","執行回歸測試","32 項測試全部通過。","發佈預覽版本","審查 API 變更","核對版本資訊","更新搜尋索引"}},
            {"ja",new[]{"サイドバーのレイアウトを修正","回帰テストを実行","32 件のテストがすべて合格しました。","プレビュー版を公開","API の変更をレビュー","リリースノートを確認","検索インデックスを更新"}},
            {"ko",new[]{"사이드바 레이아웃 수정","회귀 테스트 실행","테스트 32개를 모두 통과했습니다.","미리 보기 버전 배포","API 변경 사항 검토","릴리스 노트 확인","검색 색인 업데이트"}},
            {"ru",new[]{"Исправить боковую панель","Запустить тесты","Все 32 теста пройдены.","Опубликовать сборку","Проверить изменения API","Проверить описание выпуска","Обновить поисковый индекс"}}
        };
        static List<Entry> Examples(string code)
        {
            var s=Samples[code];
            var edit=new EditStats("Sidebar.tsx",37,12);
            long done=new DateTimeOffset(DateTime.Today.AddHours(14).AddMinutes(32)).ToUnixTimeMilliseconds();
            return new List<Entry>{
                new Entry{Id="1",Title=s[0],Detail=edit.Text,Edit=edit,State=Kind.Active,Updated=Clock.Now-5000},
                new Entry{Id="2",Title=s[3],Detail=Loc.T("Connection lost · Retrying")+" 2/5",State=Kind.Retry,Updated=Clock.Now-17000},
                new Entry{Id="3",Title=s[1],Detail=s[2],State=Kind.Unread,Updated=done,DurationMs=76000},
                new Entry{Id="4",Title=s[4],Detail=Loc.T("Thinking"),Thinking=true,State=Kind.Active,Updated=Clock.Now-8000},
                new Entry{Id="5",Title=s[5],Detail=Loc.T("Waiting for your approval"),State=Kind.Approval,Updated=done+60000},
                new Entry{Id="6",Title=s[6],Detail=Loc.T("Compacting context"),State=Kind.Active,Updated=Clock.Now-10000}
            };
        }
        static void Frame(Panel panel,Overlay w)
        {
            var view=(FrameworkElement)w.Content;
            w.Content=null;
            view.Width=w.Width;view.Height=w.Height;
            panel.Children.Add(view);
            w.Close();
        }
        static void Capture(string dir,string code,string theme)
        {
            Loc.Set(code);Theme.SetAppearance(theme);
            bool light=theme=="light";
            var data=Examples(code);
            var rows=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var opts=new Options{MaxRows=3,Width=480,Language=code,Appearance=theme,Alpha=1};
            var w=new Overlay(opts,null);
            w.Accept(data);
            var menu=w.CreateMenu(data[0]);
            menu.VerticalAlignment=VerticalAlignment.Center;
            Frame(rows,w);
            var single=new Overlay(new Options{Width=480,Alpha=1},null);
            single.Accept(data.GetRange(3,1));Frame(rows,single);
            var compact=new Overlay(new Options{Width=480,MaxRows=2,Private=true,Alpha=1},null);
            compact.Accept(data.GetRange(4,2));Frame(rows,compact);
            var stack=new StackPanel{Orientation=Orientation.Horizontal};
            rows.Margin=new Thickness(0,0,13,0);
            stack.Children.Add(rows);stack.Children.Add(menu);
            var canvas=new Border{Padding=new Thickness(20,26,32,26),Child=stack,
                Background=new LinearGradientBrush(
                    light?Color.FromRgb(230,240,247):Color.FromRgb(14,22,30),
                    light?Color.FromRgb(214,228,227):Color.FromRgb(21,41,40),34)};
            canvas.UseLayoutRounding=true;canvas.SnapsToDevicePixels=true;
            canvas.Measure(new Size(1200,900));canvas.Arrange(new Rect(canvas.DesiredSize));canvas.UpdateLayout();
            var image=new RenderTargetBitmap((int)canvas.ActualWidth*2,(int)canvas.ActualHeight*2,192,192,PixelFormats.Pbgra32);
            image.Render(canvas);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(image));
            using(var f=File.Create(Path.Combine(dir,code+"-"+theme+".png"))) png.Save(f);
        }
        [STAThread] public static void Main(string[] args)
        {
            new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Directory.CreateDirectory(args[0]);
            foreach(var code in Loc.Codes)
                foreach(var theme in new[]{"light","dark"}) Capture(args[0],code,theme);
        }
    }
}
