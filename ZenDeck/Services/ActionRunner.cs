using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ZenDeck.Services;

public static class ActionRunner
{
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

    public static void Key(byte key)
    {
        keybd_event(key, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, 2, UIntPtr.Zero);
    }

    public static void Hotkey(params byte[] keys)
    {
        foreach (var key in keys) keybd_event(key, 0, 0, UIntPtr.Zero);
        foreach (var key in keys.Reverse()) keybd_event(key, 0, 2, UIntPtr.Zero);
    }

    public static void Open(string target) =>
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });

    public static bool OpenWindowsVirtualTouchpad()
    {
        try
        {
            // ASUS ScreenXpert is installed on this target machine, but no public
            // touchpad-specific protocol/alias is exposed. Use Windows' documented
            // virtual touchpad protocol first; do not depend on ASUS private binaries.
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Touchpad");
            key?.SetValue("EnableTouchpad", 1, RegistryValueKind.DWord);

            var launcher = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "LaunchWinApp.exe");
            if (File.Exists(launcher))
            {
                Process.Start(new ProcessStartInfo(launcher, "ms-virtualtouchpad:") { UseShellExecute = false });
                return true;
            }

            Process.Start(new ProcessStartInfo("ms-virtualtouchpad:") { UseShellExecute = true });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
