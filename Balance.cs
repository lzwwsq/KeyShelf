using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Shelf
{
    static string Preference => Path.Combine(dir, "deepseek-balance.enabled");
    static bool SupportsBalance(Entry e) => Endpoint(e) == "https://api.deepseek.com/user/balance";
    readonly DispatcherTimer pulse = new() { Interval = TimeSpan.FromMinutes(1) };
    readonly Dictionary<string, TextBlock> lines = new();
    readonly Dictionary<string, (string amount, string time, string error)> last = new();
    readonly Dictionary<string, CancellationTokenSource> pending = new();
    readonly SemaphoreSlim slots = new(3);
    readonly TextBlock indicator = T("", 12, Muted);
    bool enabled;
    bool demo;
    void InitBalances()
    {
        demo = Environment.GetCommandLineArgs().Any(x => x is "--test" or "--preview");
        enabled = !demo && File.Exists(Preference);
        indicator.Text = enabled ? "每分钟" : "手动";
        pulse.Tick += (_, _) => RefreshAll();
        Loaded += (_, _) => { if (enabled) { pulse.Start(); RefreshAll(); } };
    }
    void CancelBalance(string key)
    {
        if (pending.Remove(key, out var c)) c.Cancel();
        ShowAmount(key);
    }
    void StopBalances()
    {
        pulse.Stop();
        foreach (var key in pending.Keys.ToArray()) CancelBalance(key);
        foreach (var key in lines.Keys) ShowAmount(key);
    }
    void SetAuto(bool on)
    {
        Directory.CreateDirectory(dir);
        if (on) File.WriteAllText(Preference, "1"); else File.Delete(Preference);
        enabled = on; indicator.Text = on ? "每分钟" : "手动";
        if (on) { pulse.Start(); RefreshAll(); } else StopBalances();
    }
    void Settings()
    {
        var body = new StackPanel { Margin = new Thickness(24) };
        var dialog = new Window { Owner = this, Icon = Icon, Title = "设置", Width = 420, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, Background = B("#171D28"), FontFamily = FontFamily, Content = body };
        Dark(dialog);
        body.Children.Add(T("余额查询", 21, Ink, true)); Gap(body, 22);
        var row = new DockPanel();
        Button toggle = null;
        void State()
        {
            toggle.Content = T(enabled ? "已开启" : "已关闭", 14, "White", true);
            toggle.Background = B(enabled ? "#23644E" : "#48505F");
        }
        toggle = Btn("", () => { try { SetAuto(!enabled); State(); } catch { MessageBox.Show(dialog, "无法保存设置，请检查目录权限。"); } });
        State(); Dock(row, toggle, System.Windows.Controls.Dock.Right);
        row.Children.Add(T("自动查询余额", 16, Ink, true)); body.Children.Add(row); Gap(body, 16);
        var hint = T("开启后立即查询，随后每 60 秒刷新。最小化时继续，退出后停止。关闭后仍可手动刷新。\n\n仅将 DeepSeek 密钥发往 api.deepseek.com 查询账户余额。自定义域名和其他供应商会跳过。", 14, "#CFD8E5");
        hint.TextWrapping = TextWrapping.Wrap; hint.LineHeight = 23; body.Children.Add(hint); Gap(body, 20);
        var ok = Btn("完成", dialog.Close, "#245181", "White"); ok.HorizontalAlignment = HorizontalAlignment.Right; body.Children.Add(ok); dialog.ShowDialog();
    }
    void ShowAmount(string key)
    {
        if (!lines.TryGetValue(key, out var line)) return;
        var v = last.GetValueOrDefault(key);
        var busy = pending.ContainsKey(key);
        var warning = busy ? null : v.error;
        line.Text = v.amount != null ? v.amount + (warning != null ? " · 上次 " + v.time : "") : (busy ? "查询中…" : warning ?? (enabled ? "等待刷新" : "手动查询"));
        if (busy && v.amount != null) line.Text = v.amount + " · 刷新中";
        if (warning != null && v.amount != null) line.Text = v.amount + " · 上次成功";
        line.ToolTip = (v.amount == null ? "" : v.amount + " · " + v.time + "\n") + (warning ?? (busy ? "刷新中" : "账户余额"));
        line.Foreground = B(warning != null ? "#FFCB87" : v.amount != null ? "#A6F0D0" : "#C8D4E9");
    }
    void RefreshAll(bool onlyNew = false)
    {
        if (!enabled) return;
        foreach (var e in entries.Where(SupportsBalance).ToArray())
            if (!onlyNew || !last.ContainsKey(e.Key)) _ = RefreshOne(e);
    }
    void SyncBalances()
    {
        var active = entries.Where(SupportsBalance).Select(e => e.Key).ToHashSet();
        foreach (var k in last.Keys.Except(active).ToArray()) last.Remove(k);
        foreach (var k in pending.Keys.Except(active).ToArray()) CancelBalance(k);
        RefreshAll(true);
    }
    Func<Entry, CancellationToken, Task<string>> fakeRequest;
    async Task RefreshOne(Entry e)
    {
        if (!SupportsBalance(e) || pending.ContainsKey(e.Key)) return;
        using var c = new CancellationTokenSource();
        pending[e.Key] = c; ShowAmount(e.Key);
        string result;
        try
        {
            await slots.WaitAsync(c.Token);
            try { result = await (demo ? fakeRequest(e, c.Token) : QueryOfficial(e, c.Token)); }
            finally { slots.Release(); }
        }
        catch (Exception) { result = "查询失败"; }
        if (c.IsCancellationRequested) return;
        pending.Remove(e.Key);
        var prev = last.GetValueOrDefault(e.Key);
        last[e.Key] = result.StartsWith("余额  ") && result.Trim().Length > 2
         ? (result, DateTime.Now.ToString("HH:mm:ss"), null) : (prev.amount, prev.time, result);
        ShowAmount(e.Key);
    }
    bool TestRefresh(Entry e)
    {
        entries = new() { e }; Draw(); UpdateLayout();
        int calls = 0;
        var wait = new TaskCompletionSource<string>();
        fakeRequest = (_, _) => { calls++; return wait.Task; };
        var active = RefreshOne(e);
        RefreshAll(); _ = RefreshOne(e);
        if (calls != 1 || !pending.ContainsKey(e.Key)) return false;
        wait.SetResult("余额  28.60 CNY"); Pump(active);
        if (!lines[e.Key].Text.Contains("28.60")) return false;
        fakeRequest = (_, _) => Task.FromResult("余额  " + (++calls) + " CNY");
        pulse.Interval = TimeSpan.FromMilliseconds(80);
        SetAuto(true); Pump(Task.Delay(380)); SetAuto(false);
        var n = calls; Pump(Task.Delay(165));
        pulse.Interval = TimeSpan.FromMinutes(1);
        if (n < 3 || calls != n || !lines[e.Key].Text.Contains(n + " CNY")) return false;
        wait = new TaskCompletionSource<string>();
        fakeRequest = (_, _) => wait.Task;
        var canceled = RefreshOne(e); SetAuto(false); wait.SetResult("余额  999 CNY"); Pump(canceled);
        return !lines[e.Key].Text.Contains("999") && pending.Count == 0;
    }
    bool TestBalance(Entry e)
    {
        if (!demo || !SupportsBalance(e with { Url = "https://api.deepseek.com/anthropic" }) || SupportsBalance(e with { Url = "https://api.deepseek.com.invalid" }) || pulse.Interval != TimeSpan.FromSeconds(60)) return false;
        int calls = 0;
        fakeRequest = (_, _) => Task.FromResult(++calls == 1 ? "余额  10 CNY" : "查询失败");
        entries = new() { e }; SetAuto(true);
        if (!File.Exists(Preference) || !pulse.IsEnabled || calls != 1) return false;
        RefreshAll(); SetAuto(false); RefreshAll(); entries.Clear();
        return calls == 2 && !pulse.IsEnabled && !File.Exists(Preference) && last[e.Key].amount == "余额  10 CNY" && last[e.Key].error == "查询失败";
    }
}
