using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
partial class Shelf
{
    sealed class PickerWidth : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture) => Math.Max(0, (double)value - (double)parameter);
        public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }
    Func<string> ProviderPicker(Window dlg, StackPanel form, string initial)
    {
        Gap(form, 15); form.Children.Add(T("供应商", 14, "#F1F4FA", true)); Gap(form, 6);
        var selected = initial;
        var input = new TextBox { Visibility = Visibility.Collapsed, FontSize = 16, Padding = new Thickness(10), Margin = new Thickness(0, 6, 0, 0) }; DarkInput(input);
        var box = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), BorderBrush = B("#94A2B9") };
        var trigger = new Button { Height = 45, Background = B("#101621"), Cursor = Cursors.Hand };
        box.Child = trigger; form.Children.Add(box); form.Children.Add(input);
        var rows = new StackPanel();
        var scroll = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 304 };
        var panel = new DockPanel();
        var surface = new Border { Child = panel, Background = B("#161B24"), BorderThickness = new Thickness(1), BorderBrush = B("#9DAEC9"), Padding = new Thickness(5), CornerRadius = new CornerRadius(12) };
        var popup = new Popup { PlacementTarget = box, Placement = PlacementMode.Bottom, VerticalOffset = 3, Child = surface, AllowsTransparency = true, StaysOpen = true, PopupAnimation = Motion ? PopupAnimation.Fade : PopupAnimation.None };

        var choices = new[] { "DeepSeek", "MiniMax", "JoJoCode", "OpenAI", "Claude", "Gemini", "硅基流动", "火山引擎", "通义千问", "智谱 AI", "Kimi", "腾讯混元", "OpenRouter", "xAI", "Groq", "Mistral", "Azure OpenAI", "百度千帆", "百川智能", "豆包" };
        var providers = entries.Select(x => x.Platform).Concat(choices).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        DockPanel Label(string name, bool header)
        {
            var line = new DockPanel { Margin = new Thickness(10, 0, 10, 0) };
            line.SetBinding(WidthProperty, new System.Windows.Data.Binding("ActualWidth") { Source = box, Converter = new PickerWidth(), ConverterParameter = header ? 22d : 54d });
            var mark = T(header ? (popup.IsOpen ? "⌃" : "⌄") : (name == selected ? "✓" : ""), header ? 21 : 16, "#FFFFFF", true);
            mark.Width = 22; mark.TextAlignment = TextAlignment.Center;
            if (header) { mark.FontFamily = new FontFamily("Segoe MDL2 Assets"); mark.FontSize = 14; mark.Text = popup.IsOpen ? "\uE70E" : "\uE70D"; }
            Dock(line, mark, System.Windows.Controls.Dock.Right);
            if (!string.IsNullOrEmpty(name) && name != "请选择供应商")
            {
                var icon = (Border)Logo(name); icon.Width = icon.Height = 26; icon.Padding = new Thickness(4); icon.CornerRadius = new CornerRadius(7);
                if (icon.Child is TextBlock letter) letter.FontSize = 12;
                Dock(line, icon, System.Windows.Controls.Dock.Left);
            }
            line.Children.Add(T(name ?? "＋   自定义", 15, name == null ? "#B7DCFF" : "#FFFFFF", true));
            return line;
        }
        void Header() { trigger.Content = Label(input.Visibility == Visibility.Visible ? null : selected == "" ? "请选择供应商" : selected, true); }
        void Close() { popup.IsOpen = false; Header(); }
        Button Option(string value)
        {
            var b = new Button { Height = 42, Cursor = Cursors.Hand, Content = Label(value, false), Margin = new Thickness(0, 1, 0, 1) };
            void Paint() => b.Background = B(b.IsMouseOver || b.IsKeyboardFocused ? "#405E80" : value == selected ? "#2B4766" : "#161B24");
            b.MouseEnter += (_, _) => Paint(); b.MouseLeave += (_, _) => Paint(); b.GotKeyboardFocus += (_, _) => Paint(); b.LostKeyboardFocus += (_, _) => Paint(); Paint();
            b.Click += (_, _) =>
            {
                selected = value ?? ""; input.Visibility = value == null ? Visibility.Visible : Visibility.Collapsed;
                Close(); if (value == null) { input.Focus(); input.SelectAll(); } else trigger.Focus();
            };
            return b;
        }
        var custom = Option(null);
        Dock(panel, custom, System.Windows.Controls.Dock.Bottom);
        Dock(panel, new Border { Height = 1, Background = B("#566476"), Margin = new Thickness(8, 4, 8, 2) }, System.Windows.Controls.Dock.Bottom);
        panel.Children.Add(scroll);
        void Open()
        {
            if (popup.IsOpen || !box.IsLoaded) return;
            surface.Width = box.ActualWidth;
            rows.Children.Clear(); foreach (var name in providers) rows.Children.Add(Option(name));
            scroll.ScrollToTop(); popup.IsOpen = true; Header();
        }
        trigger.MouseEnter += (_, _) => box.BorderBrush = B("#BFE4FF");
        trigger.MouseLeave += (_, _) => box.BorderBrush = B("#94A2B9");
        trigger.Click += (_, _) => { if (popup.IsOpen) Close(); else Open(); };
        dlg.PreviewMouseDown += (_, _) => { if (!box.IsMouseOver && !surface.IsMouseOver) Close(); };
        dlg.PreviewMouseWheel += (_, _) => { if (!surface.IsMouseOver) Close(); };
        dlg.Deactivated += (_, _) => Close(); dlg.Closed += (_, _) => Close(); dlg.LocationChanged += (_, _) => Close();
        void Keys(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && popup.IsOpen) { Close(); trigger.Focus(); e.Handled = true; }
            else if (e.Key == Key.Down && trigger.IsKeyboardFocused) { Open(); ((Button)rows.Children[0]).Focus(); e.Handled = true; }
            else if (e.Key == Key.Tab && !surface.IsKeyboardFocusWithin) Close();
        }
        dlg.PreviewKeyDown += Keys; surface.PreviewKeyDown += Keys;
        Header();
        if (Environment.GetCommandLineArgs().Contains("--test") && dir.StartsWith(System.IO.Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
        {
            dlg.ContentRendered += (_, _) =>
            {
                void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                trigger.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = Mouse.MouseEnterEvent }); if (popup.IsOpen) Environment.Exit(15);
                Click(trigger); if (!popup.IsOpen) Environment.Exit(16);
                Click(trigger); if (popup.IsOpen) Environment.Exit(17);
                Click(trigger); surface.UpdateLayout();
                if (!popup.IsOpen || rows.Children.Count < 20 || surface.ActualWidth < 300) Environment.Exit(12);
                Click(custom);
                if (!input.IsVisible || popup.IsOpen) Environment.Exit(13);
                input.Text = "自定义测试";
                if (Environment.GetCommandLineArgs().Contains("--form-shot"))
                {
                    dlg.UpdateLayout(); var el = (FrameworkElement)dlg.Content;
                    var img = new System.Windows.Media.Imaging.RenderTargetBitmap((int)el.ActualWidth, (int)el.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    img.Render(el); var png = new System.Windows.Media.Imaging.PngBitmapEncoder(); png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
                    using var stream = System.IO.File.Create("form.png"); png.Save(stream);
                }
                Click(trigger); Click((Button)rows.Children[0]);
                if (input.IsVisible || popup.IsOpen || selected != providers[0]) Environment.Exit(14);
                dlg.Close();
            };
        }
        return () => input.Visibility == Visibility.Visible ? input.Text.Trim() : selected;
    }
}



