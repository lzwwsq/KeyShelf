using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Net.Http;
using System.Text.Json;
partial class Shelf
{
    static Color C(string s) => (Color)ColorConverter.ConvertFromString(s);
    static LinearGradientBrush Grad(string a, string b, double angle = 55) => new(C(a), C(b), angle);
    static ImageSource Aurora()
    {
        try
        {
            var image = new BitmapImage(new Uri("pack://application:,,,/wallpaper.png"));
            image.Freeze();
            return image;
        }
        catch (System.IO.IOException)
        {
            // Optional local wallpaper is intentionally excluded from source control.
            var canvas = new DrawingVisual();
            using (var dc = canvas.RenderOpen())
            {
                dc.DrawRectangle(Grad("#171D29", "#090E18"), null, new Rect(0, 0, 1920, 1080));
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, 1920, 1080)));
                dc.DrawEllipse(new RadialGradientBrush(C("#66385C87"), C("#00122235")), null, new Point(1650, 390), 950, 830);
                for (int i = 0; i < 56; i++)
                {
                    var line = new StreamGeometry();
                    using (var g = line.Open())
                    {
                        g.BeginFigure(new Point(420, 1220 + i * 5), false, false);
                        g.BezierTo(new Point(1460, 470 - i * 11), new Point(1250 + i * 9, 1220), new Point(2050, 70 + i * 14), true, false);
                    }
                    dc.DrawGeometry(null, new Pen(Grad("#007EAEDC", "#527FB7D8"), 1.25), line);
                }
                dc.Pop();
            }
            var result = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32);
            result.Render(canvas);
            result.Freeze();
            return result;
        }
    }
    static readonly Lazy<ImageSource> sky = new(Aurora);
    static bool Motion => !Environment.GetCommandLineArgs().Contains("--preview") && SystemParameters.ClientAreaAnimation;
    static DoubleAnimation Ease(double from, double to, int ms) => new(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
    static void Reveal(FrameworkElement el)
    {
        if (!Motion) return;
        el.BeginAnimation(OpacityProperty, Ease(.8, 1, 180));
    }
    FrameworkElement Glass(FrameworkElement child, int radius = 24)
    {
        var layer = new Grid { ClipToBounds = true };
        var lens = new DrawingVisual();
        var surface = new System.Windows.Shapes.Rectangle { RadiusX = radius, RadiusY = radius };
        layer.Children.Add(surface);
        var edge = Grad("#35EDFAFF", "#1AFFFFFF"); edge.GradientStops.Insert(1, new GradientStop(C("#18D4ECFF"), .42)); edge.GradientStops.Add(new GradientStop(C("#22CDE3EF"), .98));
        var light = new RadialGradientBrush(C("#19DEFBFF"), C("#00E0FFFF")) { RadiusX = .92, RadiusY = .65 };
        var shine = new Border { Background = light, CornerRadius = new CornerRadius(radius), Opacity = 0 };
        layer.Children.Add(new Border { CornerRadius = new CornerRadius(radius), Background = Grad("#542E353A", "#A00F1013"), BorderThickness = new Thickness(1), BorderBrush = edge });
        layer.Children.Add(new Border { CornerRadius = new CornerRadius(radius), BorderThickness = new Thickness(4, 3, 4, 3), BorderBrush = Grad("#08EEFAFF", "#0C95CEFF") }); layer.Children.Add(shine); layer.Children.Add(child);
        Rect last = Rect.Empty;
        void Paint()
        {
            double w = layer.ActualWidth, h = layer.ActualHeight;
            if (!layer.IsLoaded || w < 60 || h < 60 || Content is not Grid root || root.ActualWidth < 1 || root.ActualHeight < 1) return;
            var rect = new Rect(layer.TranslatePoint(new Point(), root), new Size(w, h));
            if (rect == last) return; last = rect;
            using (var d = lens.RenderOpen())
            {
                for (int k = 0; k <= 12; k++)
                {
                    double f = 1 - Math.Sqrt(1 - Math.Pow(1 - k / 12d, 2)), s = .99 - .09 * f;
                    var crop = wall.Viewbox;
                    var brush = new ImageBrush(sky.Value) { Stretch = Stretch.Fill, Viewbox = new Rect(crop.X + crop.Width * (rect.X + w * (1 - s) / 2) / root.ActualWidth, crop.Y + crop.Height * (rect.Y + h * (1 - s) / 2) / root.ActualHeight, crop.Width * w * s / root.ActualWidth, crop.Height * h * s / root.ActualHeight) };
                    d.DrawRoundedRectangle(brush, null, new Rect(k, k, w - k * 2, h - k * 2), radius - k, radius - k);
                }
            }
            surface.Fill = new DrawingBrush(lens.Drawing) { Stretch = Stretch.Fill };
        }
        SizeChanged += (_, _) => { last = Rect.Empty; Paint(); }; layer.Loaded += (_, _) => Paint(); layer.SizeChanged += (_, _) => Paint();
        layer.MouseMove += (_, e) => { if (!Motion) return; var pt = e.GetPosition(layer); light.Center = light.GradientOrigin = new Point(pt.X / layer.ActualWidth, pt.Y / layer.ActualHeight); };
        layer.MouseEnter += (_, _) => { if (Motion) shine.BeginAnimation(OpacityProperty, Ease(shine.Opacity, .52, 310)); };
        layer.MouseLeave += (_, _) => shine.BeginAnimation(OpacityProperty, Ease(shine.Opacity, 0, 260));
        return layer;
    }
    static FrameworkElement Logo(string platform)
    {
        var id = platform.ToLowerInvariant() switch { "openai" or "chatgpt" => "openai", "deepseek" => "deepseek-color", "minimax" => "minimax-color", "claude" or "anthropic" => "claude-color", "gemini" => "gemini-color", "火山引擎" => "volcengine-color", "硅基流动" or "siliconflow" => "siliconcloud-color", _ => null };
        var letter = T(System.Globalization.StringInfo.GetNextTextElement(platform), 17, "#122034", true); letter.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(14), Background = B("#EDFAFFFF"), Padding = new Thickness(7), Margin = new Thickness(0, 0, 12, 0), Child = id == null ? letter : new Image { Source = new BitmapImage(new Uri("pack://application:,,,/icons/" + id + ".png")) } };
    }
    static readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 524288 };
    static string Endpoint(Entry e)
    {
        string ep = e.Platform.ToLowerInvariant() switch { "deepseek" => "https://api.deepseek.com/user/balance", "openai" => "https://api.openai.com/v1/models", _ => null };
        if (ep == null) return null;
        var host = new Uri(ep).GetLeftPart(UriPartial.Authority); var url = e.Url.TrimEnd('/');
        return url == "" || url == host || url == host + "/v1" || (ep.EndsWith("/user/balance") && (url == host + "/anthropic" || url == host + "/beta")) ? ep : null;
    }
    static string Result(int code, string body, bool balance)
    {
        if (code != 200) return code switch { 401 => "认证失败", 403 => "访问受限", 429 => "请求受限", _ => "请求失败 " + code };
        using var json = JsonDocument.Parse(body); var root = json.RootElement;
        if (!balance) return root.GetProperty("data").ValueKind == JsonValueKind.Array ? "模型列表可访问" : "响应异常";
        return "余额  " + string.Join("  ", root.GetProperty("balance_infos").EnumerateArray().Select(i => i.GetProperty("total_balance").GetString() + " " + i.GetProperty("currency").GetString()));
    }
    async void Check(Entry e, TextBlock line, Button b)
    {
        var ep = Endpoint(e); if (ep == null || !b.IsEnabled) return;
        if (MessageBox.Show(this, "将把这把密钥发送至 " + new Uri(ep).Host + " 进行查询，是否继续？", "仅本次查询", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
        b.IsEnabled = false; line.Text = "正在查询…";
        try { line.Text = await QueryOfficial(e, CancellationToken.None); }
        catch { line.Text = "查询失败，请检查网络或响应格式"; }
        finally { b.IsEnabled = true; }
    }
    static async Task<string> QueryOfficial(Entry e, CancellationToken token)
    {
        var ep = Endpoint(e) ?? throw new InvalidOperationException();
        using var req = new HttpRequestMessage(HttpMethod.Get, ep); req.Headers.Authorization = new("Bearer", e.Key);
        using var res = await http.SendAsync(req, token);
        return Result((int)res.StatusCode, await res.Content.ReadAsStringAsync(token), ep.EndsWith("balance"));
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int len);
    static void Dark(Window w) { w.SourceInitialized += (_, _) => { int on = 1; DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(w).Handle, 20, ref on, 4); }; }
}
