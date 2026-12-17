using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

partial class Shelf
{
    // The clipboard stays locked between ownership checks and clearing.
    [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format, IntPtr data);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr memory);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr memory);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr memory);

    enum Outcome { Done, Locked, Failed }
    int copyId, noticeId;
    uint ownedSequence;
    IntPtr owner;
    bool exiting;
    Func<string, Outcome> simulatedWrite;
    static readonly int[] delays = { 0, 35, 70, 120, 180, 260, 350, 460 };
    Outcome WriteClipboard(string text)
    {
        if (simulatedWrite != null) return simulatedWrite(text);
        if (string.IsNullOrEmpty(text) || text.Contains('\0')) return Outcome.Failed;
        owner = new WindowInteropHelper(this).Handle;
        if (owner == IntPtr.Zero) return Outcome.Failed;
        if (!OpenClipboard(owner)) return Outcome.Locked;
        IntPtr memory = IntPtr.Zero;
        try
        {
            memory = GlobalAlloc(0x42, (UIntPtr)checked((text.Length + 1) * 2));
            if (memory == IntPtr.Zero) return Outcome.Failed;
            var buffer = GlobalLock(memory);
            if (buffer == IntPtr.Zero) return Outcome.Failed;
            try
            {
                for (int i = 0; i < text.Length; i++) Marshal.WriteInt16(buffer, i * 2, unchecked((short)text[i]));
            }
            finally { GlobalUnlock(memory); }
            if (!EmptyClipboard() || SetClipboardData(13, memory) == IntPtr.Zero) return Outcome.Failed;
            memory = IntPtr.Zero;
            ownedSequence = GetClipboardSequenceNumber();
            return Outcome.Done;
        }
        finally
        {
            if (memory != IntPtr.Zero) GlobalFree(memory);
            CloseClipboard();
        }
    }
    async void Notice(string text, bool error = false)
    {
        int id = ++noticeId;
        status.Foreground = B(error ? "#FFD393" : "#B1F3DC");
        status.Text = text;
        await Task.Delay(error ? 4500 : 2200);
        if (id == noticeId && !exiting) status.Text = "";
    }
    bool ClearOwned(uint expected)
    {
        if (expected == 0 || expected != ownedSequence) return true;
        if (!OpenClipboard(owner)) return false;
        try
        {
            if (GetClipboardOwner() == owner && GetClipboardSequenceNumber() == expected && !EmptyClipboard()) return false;
            ownedSequence = 0; return true;
        }
        finally { CloseClipboard(); }
    }
    async Task Expire(uint expected)
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        foreach (int delay in delays)
        {
            if (delay > 0) await Task.Delay(delay);
            if (exiting || ClearOwned(expected)) return;
        }
        Notice("未能清空剪贴板", true);
    }
    async Task Copy(string text, string label)
    {
        int id = ++copyId;
        try
        {
            foreach (int delay in delays)
            {
                if (delay > 0) await Task.Delay(delay);
                if (exiting || id != copyId) return;
                var result = WriteClipboard(text);
                if (result == Outcome.Locked) continue;
                if (result == Outcome.Failed) { Notice("复制失败，请重试", true); return; }
                Notice(label + "已复制");
                if (ownedSequence != 0) _ = Expire(ownedSequence);
                return;
            }
            Notice("剪贴板被占用，未复制", true);
        }
        catch { Notice("复制失败，请重试", true); }
    }
    void ClearCopy() { exiting = true; copyId++; ClearOwned(ownedSequence); }
    static void Pump(Task work)
    {
        if (!work.IsCompleted)
        {
            var frame = new DispatcherFrame();
            work.GetAwaiter().OnCompleted(() => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }
        work.GetAwaiter().GetResult();
    }
    bool TestCopy()
    {
        int tries = 0;
        simulatedWrite = _ => ++tries < 4 ? Outcome.Locked : Outcome.Done;
        Pump(Copy("sample", "密钥"));
        if (tries != 4 || status.Text != "密钥已复制") return false;
        simulatedWrite = _ => Outcome.Locked;
        var first = Copy("first", "密钥");
        simulatedWrite = _ => Outcome.Done;
        Pump(Copy("second", "地址")); Pump(first);
        if (status.Text != "地址已复制") return false;
        simulatedWrite = _ => Outcome.Locked; Pump(Copy("sample", "密钥"));
        if (!status.Text.Contains("未复制")) return false;
        simulatedWrite = _ => Outcome.Failed; Pump(Copy("sample", "密钥"));
        if (status.Text != "复制失败，请重试") return false;
        simulatedWrite = null;
        return true;
    }
}
