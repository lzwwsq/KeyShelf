using System.Windows.Media.Animation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;
using System.Runtime.InteropServices;
record Entry(string Platform, string Name, string Key, string Url, bool Pin, string Account = "", string Note = "");
partial class Shelf : Window
{
    const string Ink = "#F4F8FF", Green = "#E7ECEC", Muted = "#ABAEB4", Paper = "#20DAEEFF", Mint = "#24FFFFFF";
    static Brush B(string c) => (Brush)new BrushConverter().ConvertFromString(c);
    static string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeyShelf");
    static string file => Path.Combine(dir, "vault.bin");
    static List<Entry> Read() => File.Exists(file) ? JsonSerializer.Deserialize<List<Entry>>(ProtectedData.Unprotect(File.ReadAllBytes(file), null, DataProtectionScope.CurrentUser)) ?? throw new InvalidDataException() : new();
    static void Write(List<Entry> data)
    {
        Directory.CreateDirectory(dir);
        var tmp = file + Guid.NewGuid();
        File.WriteAllBytes(tmp, ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(data), null, DataProtectionScope.CurrentUser));
        File.Move(tmp, file, true);
    }
    [STAThread]
    static int Main(string[] args)
    {
        using var single = new Mutex(true, "Local\\KeyShelf.V1" + Environment.UserName + (args.Contains("--test") || args.Contains("--preview") ? ".demo" : ""), out bool first);
        if (!first) return 1;
        var app = new Application();
        app.Resources = (ResourceDictionary)XamlReader.Parse("""
 <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
 <Style TargetType="Button"><Setter Property="Cursor" Value="Hand"/><Setter Property="Template"><Setter.Value>
 <ControlTemplate TargetType="Button"><Border Background="{TemplateBinding Background}" CornerRadius="9" BorderThickness="0" BorderBrush="#26D1EDFF" Padding="{TemplateBinding Padding}"><ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="False"/></Border>
 </ControlTemplate>
 </Setter.Value></Setter></Style></ResourceDictionary>
 """);
        if (args.Contains("--preview"))
        {
            dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            var demo = new Shelf(); demo.entries = new() { new("DeepSeek", "代码助手", "demo", "", false), new("MiniMax", "视频配音", "demo", "https://example.org", true, "个人", "示例项目"), new("OpenAI", "个人工作区", "demo", "https://api.openai.com", true), new("Gemini", "图像理解", "demo", "", false) };
            demo.Width = args.Contains("--small") ? 900 : 1380; demo.Draw(); demo.Show(); demo.Dispatcher.InvokeAsync(() => { var el = (FrameworkElement)demo.Content; var img = new System.Windows.Media.Imaging.RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, PixelFormats.Pbgra32); img.Render(el); var png = new System.Windows.Media.Imaging.PngBitmapEncoder(); png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img)); using var stream = File.Create("sample.png"); png.Save(stream); demo.Close(); }, DispatcherPriority.ApplicationIdle); return app.Run();
        }
        if (args.Contains("--test"))
        {
            dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            var w = new Shelf(); var e = new Entry("DeepSeek", "开发", "dummy-only-128912", "", true);
            if (Endpoint(e with { Url = "https://invalid.example" }) != null || Result(401, "", true) != "认证失败" || !Result(200, "{\"balance_infos\":[{\"currency\":\"CNY\",\"total_balance\":\"1.00\"}]}", true).Contains("1.00")) return 6;
            if (!w.TestBalance(e)) return 18; w.Show(); SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(w.Dispatcher)); if (!w.TestCopy()) return 19; if (!w.TestRefresh(e)) return 22; w.Edit(null); w.Edit(e); w.Save(new() { e }); w.UpdateLayout(); if (Read().Single() != e || System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(file)).Contains(e.Key)) return 2;
            w.Save(new() { e with { Name = "修改" } }); if (Read().Single().Name != "修改") return 3;
            foreach (int width in new[] { 850, 900, 1090, 1380, 1800 })
            {
                w.Width = width; w.Height = width == 850 ? 460 : 720; w.Notice("剪贴板被占用，未复制", true); w.UpdateLayout();
                if (w.status.TranslatePoint(new Point(w.status.ActualWidth, 0), w).X >= w.heading.TranslatePoint(new Point(), w).X) return 21;
            }
            var original = w.Content; w.Width = 900; w.Height = 530;
            w.entries = Enumerable.Range(0, 24).Select(i => e with { Name = "测试" + i, Key = "dummy" + i }).ToList();
            w.Draw(); w.UpdateLayout();
            var sv = (ScrollViewer)w.pages.Children[w.pages.Children.Count - 1]; sv.ScrollToVerticalOffset(200); w.UpdateLayout();
            w.Draw(); w.UpdateLayout(); var updated = (ScrollViewer)w.pages.Children[w.pages.Children.Count - 1];
            if (updated.VerticalOffset < 195 || original != w.Content) return 8;
            for (int i = 0; i < 4; i++) { w.group = i % 2 == 0 ? "DeepSeek" : null; w.Draw(); w.UpdateLayout(); if (w.pages.Children.Count != 1) return 20; }
            var frame = new DispatcherFrame(); var delay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(550) };
            delay.Tick += (_, _) => { delay.Stop(); frame.Continue = false; }; delay.Start(); Dispatcher.PushFrame(frame);
            if (w.pages.Children.Count != 1) return 9;
            w.Save(new()); if (Read().Count != 0) return 4; File.Delete(file); Directory.Delete(dir); return 0;
        }
        try { return app.Run(new Shelf()); } catch { MessageBox.Show("无法打开密钥架。请检查 Windows 账户和数据文件权限。"); return 5; }
    }
    List<Entry> entries = Read();
    string group = null;
    static TextBlock T(string s, double size = 14, string color = Ink, bool bold = false) => new() { Text = s, FontSize = size, Foreground = B(color), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    static Button Btn(string text, Action click, string bg = Paper, string fg = Ink)
    {
        var b = new Button { Content = T(text, 14, fg, true), Background = B(bg), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 3, 6, 3) };
        void Tint(double v) { if (Motion) b.BeginAnimation(OpacityProperty, Ease(b.Opacity, v, 175)); }
        b.MouseEnter += (_, _) => Tint(.88); b.MouseLeave += (_, _) => Tint(1);
        b.PreviewMouseLeftButtonDown += (_, _) => Tint(.68); b.PreviewMouseLeftButtonUp += (_, _) => Tint(.88);
        b.Click += (_, _) => click(); return b;
    }
    static StackPanel Row() => new() { Orientation = Orientation.Horizontal };
    static void Gap(Panel p, int n) => p.Children.Add(new Border { Height = n });
    static void Dock(DockPanel p, UIElement el, Dock d) { DockPanel.SetDock(el, d); p.Children.Add(el); }
    TextBlock status = T("", 13, Green);
    Shelf()
    {
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/MistKey-Clear.ico")); Dark(this); Title = "密钥架   ·   KeyShelf"; Width = Math.Min(1380, SystemParameters.WorkArea.Width); Height = Math.Min(810, SystemParameters.WorkArea.Height); MinWidth = 850; MinHeight = 460; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = B("#091120"); FontFamily = new FontFamily("Microsoft YaHei UI"); UseLayoutRounding = true; InitBalances();
        Draw();
    }
    bool Save(List<Entry> list, string switchTo = null)
    {
        try { Write(list); } catch { MessageBox.Show("保存失败，请检查磁盘空间与权限。"); return false; }
        entries = list; if (group != null && switchTo != null) group = switchTo; if (!list.Any(e => e.Platform == group)) group = null; Draw(); SyncBalances(); return true;
    }
    protected override void OnClosed(EventArgs e) { StopBalances(); ClearCopy(); base.OnClosed(e); }
    readonly ImageBrush wall = new(sky.Value) { Stretch = Stretch.Fill };
    readonly Border headingReserve = new(); readonly Grid pages = new() { ClipToBounds = true };
    readonly TextBlock heading = T("", 25, Ink, true);
    StackPanel menu; ScrollViewer navScroll;
    string previous;
    void Shell()
    {
        var scene = new Grid { Background = wall }; Content = scene;
        var root = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(18) };
        scene.Children.Add(root);
        scene.SizeChanged += (_, _) =>
        {
            double w = scene.ActualWidth, h = scene.ActualHeight; if (w <= 0 || h <= 0) return;
            double ratio = w / h * sky.Value.Height / sky.Value.Width;
            double x = Math.Min(1, ratio), y = Math.Min(1, 1 / ratio);
            wall.Viewbox = new Rect(.768 * (1 - x) - Math.Min(.116 * x, .34 * (1 - x)), .14 * (1 - y), x, y);
            double available = Math.Min(w - 36, Math.Max(776, w * .715));
            double scale = Math.Min(1, available / 1030);
            double overlap = Math.Clamp((available + 18 - w * .716) / (w * .12), 0, 1); pages.Margin = new Thickness(0, overlap * Math.Max(0, h * .242 / scale - 95), 0, 0); headingReserve.Width = overlap * 190; root.Width = available / scale; root.LayoutTransform = new ScaleTransform(scale, scale);
        };
        var side = new DockPanel { Width = 198 };
        Dock(root, Glass(side), System.Windows.Controls.Dock.Left);
        var foot = T("本地加密", 12, Muted); foot.Margin = new Thickness(22, 22, 0, 26); Dock(side, foot, System.Windows.Controls.Dock.Bottom);
        status = T("", 13, Green, true); status.TextAlignment = TextAlignment.Center; status.TextWrapping = TextWrapping.Wrap;
        var notice = new Border { Height = 48, Padding = new Thickness(6, 0, 6, 0), Child = status };
        Dock(side, notice, System.Windows.Controls.Dock.Bottom);
        var settings = Btn("", Settings, "#252E3C"); settings.Margin = new Thickness(12, 0, 12, 0);
        var settingsRow = new DockPanel { Width = 144 }; Dock(settingsRow, indicator, System.Windows.Controls.Dock.Right); settingsRow.Children.Add(T("设置", 14, Ink, true)); settings.Content = settingsRow;
        Dock(side, settings, System.Windows.Controls.Dock.Bottom);
        menu = new StackPanel { Margin = new Thickness(16, 30, 10, 0) };
        navScroll = new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; side.Children.Add(navScroll);
        var main = new DockPanel { Margin = new Thickness(32, 17, 6, 0) }; root.Children.Add(main);
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 16) }; Dock(main, head, System.Windows.Controls.Dock.Top);
        Dock(head, headingReserve, System.Windows.Controls.Dock.Right); Dock(head, Btn("＋  新增密钥", () => Edit(null), "#245181", "#FFFFFF"), System.Windows.Controls.Dock.Right);
        heading.Margin = new Thickness(0, 0, 18, 0); head.Children.Add(heading); main.Children.Add(pages);
    }
    void Draw()
    {
        lines.Clear();
        if (Content == null) Shell();
        var navOffset = navScroll.VerticalOffset; menu.Children.Clear();
        menu.Children.Add(T("  KeyShelf", 21, Ink, true)); Gap(menu, 40);
        void Nav(string name, int count)
        {
            bool on = name == group;
            var b = Btn("", () => { if (group == name) return; group = name; Draw(); }, "Transparent");
            var highlight = new SolidColorBrush(C(on ? Mint : "#00FFFFFF")); b.Background = highlight;
            if (Motion && IsLoaded && previous != group && (on || name == previous))
                highlight.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(C(on ? "#00FFFFFF" : Mint), highlight.Color, TimeSpan.FromMilliseconds(240)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
            var p = new DockPanel { Width = 135 }; if (name != null) { var logo = Logo(name); logo.Width = 24; logo.Height = 24; logo.Margin = new Thickness(0, 0, 9, 0); ((Border)logo).Padding = new Thickness(4); ((Border)logo).CornerRadius = new CornerRadius(7); Dock(p, logo, System.Windows.Controls.Dock.Left); }
            Dock(p, T(count.ToString(), 13, on ? Green : Muted), System.Windows.Controls.Dock.Right);
            p.Children.Add(T(name ?? "全部密钥", 14, on ? Ink : "#D8DADD", on)); b.Content = p; menu.Children.Add(b);
        }
        Nav(null, entries.Count); Gap(menu, 28); menu.Children.Add(T("   平台", 12, "#9FB6B7")); Gap(menu, 8);
        foreach (var g in entries.GroupBy(e => e.Platform).OrderBy(g => g.Key)) Nav(g.Key, g.Count());

        navScroll.ScrollToVerticalOffset(navOffset); heading.Text = group ?? "全部密钥";
        var prior = pages.Children.OfType<FrameworkElement>().LastOrDefault();
        var offset = prior is ScrollViewer sv && previous == group ? sv.VerticalOffset : 0;
        previous = group;
        void Present(FrameworkElement next)
        {
            pages.Children.Clear(); pages.Children.Add(next);
            if (Motion && IsLoaded && prior != null)
                next.BeginAnimation(OpacityProperty, Ease(.76, 1, 175));
        }
        if (entries.Count == 0)
        {
            var box = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var title = T("还没有密钥", 22, Ink, true); title.HorizontalAlignment = HorizontalAlignment.Center; box.Children.Add(title); Gap(box, 10); box.Children.Add(T("添加后会按平台整理，常用密钥可以置顶。", 14, Muted)); Gap(box, 22);
            var start = Btn("＋  添加密钥", () => Edit(null), "#245181", "#FFFFFF"); start.HorizontalAlignment = HorizontalAlignment.Center; box.Children.Add(start); box.Margin = new Thickness(54); var empty = box; empty.HorizontalAlignment = HorizontalAlignment.Center; empty.VerticalAlignment = VerticalAlignment.Center; Present(empty); return;
        }
        var grid = new StackPanel(); var scroll = new ScrollViewer { Content = grid, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        scroll.ScrollToVerticalOffset(offset); Present(scroll);
        var items = entries.Where(x => group == null || x.Platform == group).OrderByDescending(x => x.Pin).ThenBy(x => x.Platform);
        foreach (var set in items.GroupBy(x => x.Pin))
        {
            var section = T(set.Key ? "已置顶" : "密钥", 13, Muted, true); section.Margin = new Thickness(4, 12, 0, 12); grid.Children.Add(section);
            var list = new StackPanel(); grid.Children.Add(new Border { Child = list, Background = B("#B411151E"), CornerRadius = new CornerRadius(15), BorderBrush = B("#1EFFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 8, 14) });
            foreach (var e in set)
            {
                if (list.Children.Count > 0) list.Children.Add(new Border { Height = 1, Background = B("#14FFFFFF"), Margin = new Thickness(68, 0, 10, 0) });
                var row = new DockPanel(); var fill = new SolidColorBrush(Colors.Transparent);
                var item = new Border { Child = row, Padding = new Thickness(13, 15, 4, 15), Background = fill, CornerRadius = new CornerRadius(11) };
                void Hover(byte a) { fill.BeginAnimation(SolidColorBrush.ColorProperty, new System.Windows.Media.Animation.ColorAnimation(Color.FromArgb(a, 255, 255, 255), TimeSpan.FromMilliseconds(Motion ? 210 : 0)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }); }
                item.MouseEnter += (_, _) => Hover(14); item.MouseLeave += (_, _) => Hover(0); list.Children.Add(item);
                Dock(row, Logo(e.Platform), System.Windows.Controls.Dock.Left);
                var labels = new StackPanel { Width = 136, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 12, 0) };
                labels.Children.Add(T(e.Name, 15, Ink, true)); Gap(labels, 4); labels.Children.Add(T(e.Platform + (string.IsNullOrEmpty(e.Account) ? "" : "  ·  " + e.Account), 12, Muted));
                labels.ToolTip = string.Join("  ", e.Platform, e.Account, e.Name); Dock(row, labels, System.Windows.Controls.Dock.Left);
                var meta = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var keyline = T("••••  ••••  " + (e.Key.Length > 10 ? e.Key[^4..] : "••••"), 13, "#DCDDDF"); meta.Children.Add(keyline);
                if (!string.IsNullOrWhiteSpace(e.Note)) { Gap(meta, 4); meta.Children.Add(T(e.Note, 12, Muted)); meta.ToolTip = e.Note; }
                var actions = Row(); actions.VerticalAlignment = VerticalAlignment.Center;
                if (SupportsBalance(e))
                {
                    var line = T("", 13, Green, true); lines[e.Key] = line; Gap(meta, 4); meta.Children.Add(line); ShowAmount(e.Key);
                    actions.Children.Add(Btn("刷新", () => _ = RefreshOne(e), "Transparent", Muted));
                }
                else if (Endpoint(e) != null) { Button check = null; check = Btn(e.Platform.ToLowerInvariant() == "deepseek" ? "余额" : "检测", () => Check(e, keyline, check), "Transparent", Muted); actions.Children.Add(check); }
                if (e.Url != "") actions.Children.Add(Btn("复制地址", () => _ = Copy(e.Url, "地址"), "Transparent", Muted));
                actions.Children.Add(Btn("复制 Key", () => _ = Copy(e.Key, "密钥"), "#19FFFFFF", Ink));
                Button Icon(string code, string tip, Action act, string color) { var b = Btn("", act, "Transparent"); b.Content = new TextBlock { Text = code, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 15, Foreground = B(color) }; b.ToolTip = tip; return b; }
                actions.Children.Add(Icon(e.Pin ? "\uE735" : "\uE734", e.Pin ? "取消置顶" : "置顶", () => Save(entries.Select(x => ReferenceEquals(x, e) ? x with { Pin = !x.Pin } : x).ToList()), e.Pin ? "#F4C784" : Muted));
                actions.Children.Add(Icon("\uE70F", "编辑", () => Edit(e), Muted));
                Dock(row, actions, System.Windows.Controls.Dock.Right); row.Children.Add(meta);
            }
        }
    }
    void Edit(Entry old)
    {
        var form = new StackPanel { Margin = new Thickness(26) };
        var dlg = new Window { Owner = this, Title = old == null ? "新增密钥" : "编辑密钥", WindowStartupLocation = WindowStartupLocation.CenterOwner, Width = 440, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, FontFamily = FontFamily, Background = B("#1D1F23"), Content = new ScrollViewer { Background = B("#1D1F23"), Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, MaxHeight = SystemParameters.WorkArea.Height - 40 };
        dlg.Icon = Icon; Dark(dlg); Reveal(form); form.Children.Add(T(dlg.Title, 22, Ink, true));
        void Field(string label, Control c) { Gap(form, 15); form.Children.Add(T(label, 14, "#E9EDF6", true)); Gap(form, 5); DarkInput(c); form.Children.Add(c); }
        var platform = ProviderPicker(dlg, form, old?.Platform ?? group ?? "");
        var name = new TextBox { Text = old?.Name ?? "" }; Field("名称 / 用途", name);
        var account = new TextBox { Text = old?.Account ?? "" }; Field("账号（可选）", account); var note = new TextBox { Text = old?.Note ?? "" }; Field("备注（可选）", note); var key = new PasswordBox { Password = old?.Key ?? "" }; Field("API Key", key);
        var url = new TextBox { Text = old?.Url ?? "" }; Field("Base URL（可选）", url);
        Gap(form, 22); var row = Row(); form.Children.Add(row);
        row.Children.Add(Btn("保存", () =>
        {
            var e = new Entry(platform(), name.Text.Trim(), key.Password.Trim(), url.Text.Trim(), old?.Pin ?? false, account.Text.Trim(), note.Text.Trim());
            if (e.Platform == "" || e.Name == "" || e.Key == "") { MessageBox.Show(dlg, "请填写平台、名称和密钥。"); return; }
            if (entries.Any(x => x != old && x.Key == e.Key)) { MessageBox.Show(dlg, "这把密钥已存在。"); return; }
            var list = entries.ToList(); if (old == null) list.Add(e); else list[list.IndexOf(old)] = e;
            if (Save(list, e.Platform)) dlg.Close();
        }, "#245181", "#FFFFFF"));
        row.Children.Add(Btn("取消", dlg.Close, "#394455", "#FFFFFF"));
        if (old != null) row.Children.Add(Btn("删除", () => { if (MessageBox.Show(dlg, "确定删除这把密钥？此操作无法撤销。", "删除密钥", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes && Save(entries.Where(x => x != old).ToList())) dlg.Close(); }, "#50232C", "#FFD3D7"));
        dlg.ShowDialog();
    }
}
