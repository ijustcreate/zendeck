using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using System.Runtime.InteropServices;
using WinRT.Interop;

namespace ZenDeck;

public sealed partial class MainWindow : Window
{
    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }

    public MainWindow()
    {
        InitializeComponent();
        RootFrame.Navigate(typeof(MainPage));

        var hwnd = WindowNative.GetWindowHandle(this);
        var id = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(id);
        appWindow.IsShownInSwitchers = false;
        var presenter = OverlappedPresenter.Create();
        presenter.IsAlwaysOnTop = true;
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsResizable = false;
        appWindow.SetPresenter(presenter);

        var target = FindScreenPad();
        if (target is not null)
        {
            var r = target.Value;
            appWindow.MoveAndResize(new Windows.Graphics.RectInt32(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top));
        }
    }

    private static Rect? FindScreenPad()
    {
        Rect? best = null;
        double bestScore = double.MinValue;

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info)) return true;

            var width = info.Monitor.Right - info.Monitor.Left;
            var height = info.Monitor.Bottom - info.Monitor.Top;
            var aspect = (double)width / Math.Max(height, 1);
            var isSecondary = (info.Flags & 1) == 0;
            var score = aspect * 1000 - height + (isSecondary ? 10000 : 0);
            if (score > bestScore)
            {
                bestScore = score;
                best = info.Monitor;
            }
            return true;
        }, IntPtr.Zero);

        return best;
    }
}
