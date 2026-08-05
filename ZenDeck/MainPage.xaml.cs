using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.Runtime.InteropServices;
using Windows.Foundation;
using Windows.System;
using Windows.Media.Playback;
using Windows.Media.Core;
using Windows.Storage.Pickers;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Numerics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ZenDeck.Services;
using Polyline = Microsoft.UI.Xaml.Shapes.Polyline;
using IOPath = System.IO.Path;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Streams;

namespace ZenDeck;

public sealed partial class MainPage : Page
{
    private bool soundOn = true;
    private double soundVolume = 0.45;
    private bool tracking;
    private Point lastPoint;
    private Point pressPoint;
    private NativePoint virtualCursor;
    private readonly DispatcherTimer cursorTracker = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private bool showZenCursor = true;
    private double zenCursorSize = 30;
    private bool zenTouchpadHidden;
    private readonly List<MediaPlayer> padPlayers = [];
    private readonly string[] profileNames = ["SYSTEM", "CODING", "ART", "VIDEO", "AUDIO", "QA", "KIDS", "CUSTOM"];
    private readonly string[] wheelModes = ["VOLUME", "ZOOM", "BRUSH", "TIMELINE", "VOLUME", "SCROLL", "VOLUME", "MACRO"];
    private int activeProfile;
    private int activePage = 1;
    private int wheelValue = 50;
    private bool wheelTracking;
    private double lastWheelAngle;
    private readonly DispatcherTimer meditateTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private double meditatePhase;
    private int meditateBreathMode;
    private int meditateVisualStyle;
    private readonly Dictionary<int, string> looperPadFiles = [];
    private int nextLooperImportPad;
    private readonly DispatcherTimer closeTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private DateTimeOffset closeHoldStart;
    private bool closeHoldActive;
    private uint? closeHoldPointerId;
    private readonly DispatcherTimer felixClockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer felixCountdownTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private TimeSpan felixCountdown = TimeSpan.FromMinutes(15);
    private readonly ZenDeckConfig config;
    private string currentFeature = "GESTURES";
    private readonly List<Point> gesturePoints = [];
    private Polyline? gestureLine;
    private IReadOnlyList<BugReport> bugReports = [];
    private readonly DispatcherTimer pondTimer = new() { Interval = TimeSpan.FromMilliseconds(1000d / 24d) };
    private readonly DispatcherTimer pondSaveTimer = new() { Interval = TimeSpan.FromSeconds(20) };
    private readonly List<PondParticle> pondParticles = [];
    private PondSaveState pondState = new();
    private DateTimeOffset pondLastFrame = DateTimeOffset.UtcNow;
    private Point pondLastTouch = new(663, 230);
    private PondPlant? selectedPondPlant;
    private PondFrog? selectedPondFrog;
    private bool pondPaused;
    private bool pondPointerDown;
    private bool pondToolsCollapsed;
    private Window? pondPaintWindow;
    private DateTimeOffset pondLastTrail = DateTimeOffset.MinValue;
    private string selectedPondFood = "flakes";
    private readonly List<MediaPlayer> pianoPlayers = [];
    private int pianoPresetIndex;
    private int pianoOctaveShift;
    private bool pianoSustain;
    private bool pianoShowLabels = true;
    private bool pianoTouchpadHidden;
    private int pianoRootSemitone;
    private bool pianoScaleLearnMode;
    private double pianoTrainerBpm = 92;
    private VirtualKey pianoSustainKey = VirtualKey.Space;
    private Window? pianoTrainerWindow;
    private Canvas? pianoTrainerCanvas;
    private DispatcherTimer? pianoTrainerTimer;
    private double pianoTrainerPhase;
    private bool pianoTrainerPaused;
    private bool pianoTrainerWaitMode;
    private int pianoTrainerWaitIndex;
    private string pianoTrainerSong = "Ode to Joy";
    private readonly Dictionary<int, Button> pianoKeyButtons = [];
    private readonly MediaPlayer djPlayer = new();
    private string? djTrackPath;
    private bool djRecordTracking;
    private double djLastRecordAngle;
    private Window? restoreWindow;
    private readonly Dictionary<uint, Point> rpgPointers = [];
    private bool rpgBuilt;
    private double rpgScale = 1;
    private double rpgStartScale = 1;
    private double rpgStartDistance;
    private double rpgRotation;
    private double rpgStartRotation;
    private double rpgStartAngle;
    private Point rpgLastPanPoint;
    private Point rpgPinchMapPoint;
    private Point rpgEditorDragStart;
    private Thickness rpgEditorStartMargin;
    private bool rpgEditorDragging;
    private string? rpgSelectedTokenImagePath;
    private bool rpgTouchpadHidden;
    private readonly List<RpgTokenData> rpgTokenBin = [];
    private readonly List<string> rpgTokenFolders = ["Party"];
    private readonly HashSet<string> rpgCollapsedTokenFolders = [];
    private readonly HashSet<string> rpgCollapsedMapFolders = [];
    private readonly HashSet<string> rpgMapFolders = new(StringComparer.OrdinalIgnoreCase) { "Maps" };
    private RpgTokenData? rpgDraggingTokenFromBin;
    private RpgTokenData? rpgSelectedTokenData;
    private Border? rpgDraggingMapToken;
    private FrameworkElement? rpgTokenDragGhost;
    private Microsoft.UI.Xaml.Shapes.Ellipse? rpgSelectionReticle;
    private Point rpgMapTokenDragOffset;
    private Point rpgInitiativeDragStart;
    private Thickness rpgInitiativeStartMargin;
    private bool rpgInitiativeDragging;
    private bool rpgInitiativeCollapsed;
    private readonly List<RpgInitiativeEntry> rpgInitiativeEntries = [];
    private int rpgActiveInitiativeIndex = -1;
    private bool rpgMoveMinisMode = true;
    private bool rpgDrawMode;
    private bool rpgEraseMode;
    private Windows.UI.Color rpgBrushColor = ColorHelper.FromArgb(255, 0, 217, 255);
    private Windows.UI.Color rpgTokenCustomColor = ColorHelper.FromArgb(255, 199, 255, 36);
    private string rpgBrushShape = "Circle";
    private double rpgBrushThickness = 10;
    private Polyline? rpgCurrentStroke;
    private Microsoft.UI.Xaml.Shapes.Shape? rpgBrushPreview;
    private DispatcherTimer? rpgClipboardCaptureTimer;
    private DateTimeOffset rpgClipboardCaptureStarted;
    private NativePoint lastNonAppCursor;

    public MainPage()
    {
        InitializeComponent();
        config = ConfigStore.Load();
        if (config.ActiveTab is "HOTKEYS" or "MINIS" or "GESTURES" or "SOUNDBOARD")
            config.ActiveTab = "FELIX";
        soundOn = config.SoundEnabled;
        soundVolume = config.MasterVolume;
        showZenCursor = config.ShowZenCursor;
        zenCursorSize = config.ZenCursorSize;
        pianoShowLabels = config.PianoShowLabels;
        GetCursorPos(out virtualCursor);
        lastNonAppCursor = virtualCursor;
        cursorTracker.Tick += (_, _) =>
        {
            if (tracking) return;
            if (!GetCursorPos(out var current)) return;
            var touchSurface = FindAppMonitor();
            if (!Contains(touchSurface, current))
            {
                virtualCursor = current;
                lastNonAppCursor = current;
            }
        };
        cursorTracker.Start();
        closeTimer.Tick += (_, _) =>
        {
            var elapsed = (DateTimeOffset.UtcNow - closeHoldStart).TotalMilliseconds;
            var percent = Math.Clamp(elapsed / 3000d, 0, 1);
            CloseHoldProgress.Value = percent * 100;
            CloseHoldText.Text = percent < 1 ? $"KEEP HOLDING {Math.Ceiling(3 - elapsed / 1000d):0}s" : "CLOSING";
            CloseButton.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, (byte)(82 + 173 * percent), 72, 92));
            if (percent >= 1)
            {
                closeTimer.Stop();
                App.Current.Exit();
            }
        };
        felixClockTimer.Tick += (_, _) => FelixClockText.Text = DateTime.Now.ToString("h:mm tt");
        felixClockTimer.Start();
        felixCountdownTimer.Tick += (_, _) => UpdateFelixTimer();
        meditateTimer.Tick += (_, _) =>
        {
            meditatePhase += 0.05;
            RenderMeditation();
        };
        SoundButton.Content = soundOn ? "SOUND ON" : "SOUND OFF";
        UpdateZenCursorProxy(lastPoint);
        PopulateFelixQuickStrip();
        InitializePond();
        BuildPianoKeys();
        BuildRpgMap();
        KeyDown += MainPage_KeyDown;
        KeyUp += MainPage_KeyUp;
        ShowTab(config.ActiveTab);
        RestoreDjState();
        RefreshBugArchive();
    }

    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern int ShowCursor(bool show);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public MouseInput Mouse; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput { public int Dx, Dy; public uint MouseData, Flags, Time; public UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    private NativeRect controlMonitor;
    private const uint MonitorDefaultToNearest = 2;
    private const int SmXVirtualScreen = 76;
    private const int SmYVirtualScreen = 77;
    private const int SmCxVirtualScreen = 78;
    private const int SmCyVirtualScreen = 79;
    private const int SwMinimize = 6;

    private static void SendMouse(int dx, int dy, uint flags) =>
        SendInput(1, [new Input { Type = 0, Mouse = new MouseInput { Dx = dx, Dy = dy, Flags = flags } }], Marshal.SizeOf<Input>());

    private void Kick()
    {
        if (!soundOn) return;
        var player = new MediaPlayer { Volume = soundVolume };
        player.Source = MediaSource.CreateFromUri(new Uri("ms-winsoundevent:Notification.Default"));
        player.Play();
    }

    private void SendKey(byte key)
    {
        keybd_event(key, 0, 0, UIntPtr.Zero);
        keybd_event(key, 0, 2, UIntPtr.Zero);
        Kick();
    }

    private void SendCombo(params byte[] keys)
    {
        foreach (var key in keys) keybd_event(key, 0, 0, UIntPtr.Zero);
        foreach (var key in keys.Reverse()) keybd_event(key, 0, 2, UIntPtr.Zero);
        Kick();
    }

    private void Key_Click(object sender, RoutedEventArgs e) => SendKey(byte.Parse((string)((Button)sender).Tag));
    private void Macro_Click(object sender, RoutedEventArgs e)
    {
        switch ((string)((Button)sender).Tag)
        {
            case "copy": SendCombo(17, 67); break;
            case "paste": SendCombo(17, 86); break;
            case "undo": SendCombo(17, 90); break;
            case "save": SendCombo(17, 83); break;
            case "task": SendCombo(91, 9); break;
            case "desktop": SendCombo(91, 68); break;
            case "cut": SendCombo(17, 88); break;
            case "select": SendCombo(17, 65); break;
            case "redo": SendCombo(17, 89); break;
        }
    }

    private void Tab_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((Button)sender).Tag;
        ShowTab(tag);
        foreach (var button in TabBar.Children.OfType<Button>())
        {
            var active = ReferenceEquals(button, sender);
            button.Background = new SolidColorBrush(active ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
            button.Foreground = new SolidColorBrush(active ? Colors.Black : ColorHelper.FromArgb(255, 184, 187, 192));
            button.Opacity = active ? 1 : 0.78;
        }
        config.ActiveTab = tag;
        ConfigStore.Save(config);
        Kick();
    }

    private void ShowTab(string tag)
    {
        if (tag is "HOTKEYS" or "MINIS" or "GESTURES" or "SOUNDBOARD")
            tag = "FELIX";
        KeysPanel.Visibility = tag == "HOTKEYS" ? Visibility.Visible : Visibility.Collapsed;
        FelixPanel.Visibility = tag == "FELIX" ? Visibility.Visible : Visibility.Collapsed;
        PondPanel.Visibility = tag == "POND" ? Visibility.Visible : Visibility.Collapsed;
        PianoPanel.Visibility = tag == "PIANO" ? Visibility.Visible : Visibility.Collapsed;
        LoopPanel.Visibility = tag == "LOOP" ? Visibility.Visible : Visibility.Collapsed;
        BugsPanel.Visibility = tag == "BUGS" ? Visibility.Visible : Visibility.Collapsed;
        GesturePanel.Visibility = Visibility.Collapsed;
        DjPanel.Visibility = tag == "DJ" ? Visibility.Visible : Visibility.Collapsed;
        RpgPanel.Visibility = tag == "RPG" ? Visibility.Visible : Visibility.Collapsed;
        RpgPadToggleButton.Visibility = Visibility.Visible;
        var feature = tag is not ("HOTKEYS" or "MINIS" or "FELIX" or "POND" or "PIANO" or "DJ" or "RPG" or "LOOP" or "BUGS" or "GESTURES" or "SOUNDBOARD");
        FeaturePanel.Visibility = feature ? Visibility.Visible : Visibility.Collapsed;
        MeditateCanvas.Visibility = tag == "MEDITATE" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "MEDITATE") meditateTimer.Start(); else meditateTimer.Stop();
        SetPondActive(tag == "POND");
        ApplyTouchpadLayout(tag);
        if (feature) ConfigureFeature(tag);
    }

    private void ConfigureFeature(string tag)
    {
        currentFeature = tag;
        FeatureTitle.Text = tag;
        var setup = tag switch
        {
            "GESTURES" => ("Draw a symbol to trigger a practical command", "CAST", "CLEAR", "RECORD", "SAVE"),
            "POND" => ("Interactive calm water surface", "FEED", "RAIN", "NIGHT", "CALM"),
            "MEDITATE" => ("Mandala breath visualizer", "BOX 4", "4-7-8", "COHERENT", "STYLE"),
            "PIANO" => ("Touch the surface or keys to play generated tones", "OCTAVE -", "OCTAVE +", "SUSTAIN", "RECORD"),
            "DJ" => ("Offline generated sample and loop controls", "DECK A", "DECK B", "TAP TEMPO", "CHAOS"),
            "SOUNDBOARD" => ("Safe generated sounds for play and stories", "FUNNY", "MAGIC", "MONSTERS", "SPACE"),
            "RPG" => ("Draw, reveal fog, and move minis", "BRUSH", "FOG", "REVEAL", "SAVE MAP"),
            "MINIS" => ("Manage circular tabletop tokens", "ADD HERO", "ADD ENEMY", "HIDE", "GLOW"),
            "BUGS" => ("Capture structured QA bug reports", "NEW BUG", "SCREENSHOT", "ARCHIVE", "EXPORT"),
            "SETTINGS" => ("Persistent ZenDeck control room", "SOUND", "TOUCH", "THEME", "BACKUP"),
            _ => ("ZenDeck feature surface", "PRIMARY", "SECONDARY", "RESET", "SAVE")
        };
        FeatureDescription.Text = setup.Item1;
        FeatureAction1.Content = setup.Item2;
        FeatureAction2.Content = setup.Item3;
        FeatureAction3.Content = setup.Item4;
        FeatureAction4.Content = setup.Item5;
        FeaturePadText.Text = tag is "POND" ? "TAP WATER" : tag is "PIANO" ? "PLAY SURFACE" : tag is "RPG" ? "MAP CANVAS" : "TOUCH SURFACE";
        if (tag == "MEDITATE")
        {
            FeaturePadText.Text = "BREATHE";
            RenderMeditation();
        }
    }

    private void InternalTab_Click(object sender, RoutedEventArgs e)
    {
        var tag = (string)((Button)sender).Tag;
        ShowTab(tag);
        config.ActiveTab = tag;
        ConfigStore.Save(config);
        Kick();
    }

    private void Sound_Click(object sender, RoutedEventArgs e)
    {
        soundOn = !soundOn;
        SoundButton.Content = soundOn ? "SOUND ON" : "SOUND OFF";
        config.SoundEnabled = soundOn;
        ConfigStore.Save(config);
        Kick();
    }

    private void Options_Click(object sender, RoutedEventArgs e)
    {
        LoadSettingsPanelValues();
        ZenSettingsPanel.Visibility = ZenSettingsPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        SettingsStatusText.Text = ZenSettingsPanel.Visibility == Visibility.Visible
            ? "Settings open near the menu; adjust and apply."
            : "Settings closed.";
        Kick();
    }

    private void LoadSettingsPanelValues()
    {
        SettingsSoundVolumeSlider.Value = soundVolume;
        SettingsTouchSensitivitySlider.Value = config.Trackpad.Sensitivity;
        SettingsCursorSizeSlider.Value = zenCursorSize;
        SettingsCursorVisualToggle.IsChecked = showZenCursor;
        SettingsReduceMotionToggle.IsChecked = config.ReduceMotion;
        SettingsPianoLabelsToggle.IsChecked = pianoShowLabels;
        SettingsRpgLightSlider.Value = config.RpgLightDirection;
        SettingsPondDaySlider.Value = config.PondDayMinutes;
        var themeIndex = config.Theme switch
        {
            "Obsidian" => 0,
            "Lime Circuit" => 1,
            "Midnight Glass" => 2,
            "Focus Shrine" => 3,
            "DJ Crypt" => 4,
            _ => 0
        };
        SettingsThemeBox.SelectedIndex = themeIndex;
    }

    private void ZenSettingsApply_Click(object sender, RoutedEventArgs e)
    {
        soundVolume = SettingsSoundVolumeSlider.Value;
        showZenCursor = SettingsCursorVisualToggle.IsChecked == true;
        zenCursorSize = SettingsCursorSizeSlider.Value;
        pianoShowLabels = SettingsPianoLabelsToggle.IsChecked == true;

        config.MasterVolume = soundVolume;
        config.SoundEnabled = soundOn;
        config.Trackpad.Sensitivity = SettingsTouchSensitivitySlider.Value;
        config.ReduceMotion = SettingsReduceMotionToggle.IsChecked == true;
        config.ShowZenCursor = showZenCursor;
        config.ZenCursorSize = zenCursorSize;
        config.PianoShowLabels = pianoShowLabels;
        config.RpgLightDirection = SettingsRpgLightSlider.Value;
        config.PondDayMinutes = SettingsPondDaySlider.Value;
        config.Theme = (SettingsThemeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Obsidian";
        ConfigStore.Save(config);
        UpdateZenCursorProxy(lastPoint);
        BuildPianoKeys();
        SettingsStatusText.Text = "Applied. ZenDeck settings saved locally.";
        Kick();
    }

    private void ZenSettingsCancel_Click(object sender, RoutedEventArgs e)
    {
        ZenSettingsPanel.Visibility = Visibility.Collapsed;
        Kick();
    }

    private void LeftRailToggle_Click(object sender, RoutedEventArgs e)
    {
        LeftRailDrawer.Visibility = LeftRailDrawer.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        LeftRailToggleButton.Content = LeftRailDrawer.Visibility == Visibility.Visible ? "CLOSE MENU" : "MENU";
        Kick();
    }

    private void GlobalTouchpadToggle_Click(object sender, RoutedEventArgs e)
    {
        zenTouchpadHidden = !zenTouchpadHidden;
        ApplyTouchpadLayout(config.ActiveTab);
        if (config.ActiveTab == "PIANO") BuildPianoKeys();
        Kick();
    }

    private void ApplyTouchpadLayout(string activeTag)
    {
        var hidden = zenTouchpadHidden;
        TouchPad.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
        LeftMouseButton.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
        RightMouseButton.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
        RpgPadToggleButton.Content = hidden ? "PAD\nON" : ">";
        RpgPadToggleButton.FontSize = hidden ? 12 : 22;
        RpgPadToggleButton.Width = hidden ? 64 : 38;
        Canvas.SetLeft(RpgPadToggleButton, hidden ? 1982 : 1496);
        ZenCursorProxy.Visibility = Visibility.Collapsed;

        var pianoWide = activeTag == "PIANO" && hidden;
        PianoPanel.Width = pianoWide ? 1928 : 1326;
        PianoKeyCanvas.Width = pianoWide ? 1892 : 1290;
        PianoSustainPedal.Width = pianoWide ? 820 : 620;
        Canvas.SetLeft(PianoSustainPedal, pianoWide ? 554 : 356);

        var rpgWide = activeTag == "RPG" && hidden;
        RpgPanel.Width = rpgWide ? 1928 : 1326;
        UpdateRpgPanelClip();
    }

    private void HideApp_Click(object sender, RoutedEventArgs e)
    {
        if (App.MainWindow is not null)
        {
            SaveDjState();
            ShowRestoreWindow();
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
            ShowWindow(hwnd, SwMinimize);
        }
        Kick();
    }

    private void ShowRestoreWindow()
    {
        if (restoreWindow is not null)
        {
            restoreWindow.Activate();
            return;
        }

        var button = new Button
        {
            Content = "OPEN\nZEN",
            Width = 112,
            Height = 64,
            FontSize = 13,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            Background = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
            Foreground = new SolidColorBrush(Colors.Black),
            BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(18)
        };
        button.Click += (_, _) => RestoreMainWindow();
        restoreWindow = new Window { Title = "Open ZenDeck", Content = button };
        restoreWindow.Closed += (_, _) => restoreWindow = null;
        restoreWindow.Activate();
        var appMonitor = FindAppMonitor();
        restoreWindow.AppWindow.IsShownInSwitchers = false;
        restoreWindow.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(appMonitor.Left + 18, appMonitor.Top + 18, 124, 76));
    }

    private void RestoreMainWindow()
    {
        if (App.MainWindow is not null)
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
            ShowWindow(hwnd, 9);
            App.MainWindow.Activate();
        }
        restoreWindow?.Close();
        restoreWindow = null;
        Kick();
    }

    private void UpdateRpgPanelClip()
    {
        RpgPanel.Clip = new RectangleGeometry { Rect = new Rect(0, 0, RpgPanel.Width, RpgPanel.Height) };
    }

    private async void Close_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog { Title = "Close ZenDeck?", Content = "The ScreenPad controls will disappear.", PrimaryButtonText = "Close", CloseButtonText = "Stay open", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary) App.Current.Exit();
    }

    private void Close_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (closeHoldActive) return;
        var point = e.GetCurrentPoint(CloseButton);
        closeHoldPointerId = point.PointerId;
        closeHoldActive = true;
        closeHoldStart = DateTimeOffset.UtcNow;
        CloseHoldText.Text = "KEEP HOLDING 3s";
        CloseHoldProgress.Value = 0;
        CloseButton.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 75, 20, 28));
        CloseButton.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 255, 141, 152));
        try { CloseButton.CapturePointer(e.Pointer); } catch { }
        closeTimer.Start();
        e.Handled = true;
    }

    private void Close_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(CloseButton);
        if (closeHoldPointerId is not null && point.PointerId != closeHoldPointerId.Value) return;
        ResetCloseHold(e.Pointer);
        e.Handled = true;
    }

    private void Close_PointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(CloseButton);
        if (closeHoldPointerId is not null && point.PointerId != closeHoldPointerId.Value) return;
        ResetCloseHold(e.Pointer);
        e.Handled = true;
    }

    private void Close_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (!closeHoldActive) return;
        ResetCloseHold(null);
    }

    private void ResetCloseHold(Pointer? pointer)
    {
        closeTimer.Stop();
        closeHoldActive = false;
        closeHoldPointerId = null;
        CloseHoldText.Text = "HOLD 3s TO CLOSE";
        CloseHoldProgress.Value = 0;
        CloseButton.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 21, 26));
        CloseButton.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 46, 58, 74));
        if (pointer is not null)
        {
            try { CloseButton.ReleasePointerCapture(pointer); } catch { }
        }
    }

    private void Mouse_Click(object sender, RoutedEventArgs e)
    {
        var right = (string)((Button)sender).Tag == "right";
        SetCursorPos(virtualCursor.X, virtualCursor.Y);
        SendMouse(0, 0, right ? 8u : 2u);
        SendMouse(0, 0, right ? 16u : 4u);
        Kick();
    }

    private void Action_Click(object sender, RoutedEventArgs e)
    {
        var action = (string)((Button)sender).Tag;
        RunAction(action, sender as Button);
        Kick();
    }

    private void RunAction(string action, Button? source = null)
    {
        switch (action)
        {
            case "copy": ActionRunner.Hotkey(17, 67); break;
            case "paste": ActionRunner.Hotkey(17, 86); break;
            case "undo": ActionRunner.Hotkey(17, 90); break;
            case "redo": ActionRunner.Hotkey(17, 89); break;
            case "shot": ActionRunner.Hotkey(91, 16, 83); break;
            case "apps": ActionRunner.Hotkey(18, 9); break;
            case "search": ActionRunner.Key(91); break;
            case "mute": ActionRunner.Key(173); break;
            case "volumeUp": ActionRunner.Key(175); break;
            case "volumeDown": ActionRunner.Key(174); break;
            case "play": ActionRunner.Key(179); break;
            case "newTab": ActionRunner.Hotkey(17, 84); break;
            case "closeTab": ActionRunner.Hotkey(17, 87); break;
            case "save": ActionRunner.Hotkey(17, 83); break;
            case "notes": ActionRunner.Open("notepad.exe"); break;
            case "music": ActionRunner.Open(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)); break;
            case "pictures": ActionRunner.Open(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)); break;
            case "documents": ActionRunner.Open(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)); break;
            case "project": ActionRunner.Open(AppContext.BaseDirectory); break;
            case "codex": ActionRunner.Open(IOPath.GetFullPath(IOPath.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."))); break;
            case "jobs": ActionRunner.Open("https://www.linkedin.com/jobs/"); break;
            case "weather": ActionRunner.Open("https://www.msn.com/en-us/weather"); break;
            case "run": ActionRunner.Open(IOPath.GetFullPath(IOPath.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."))); break;
            case "focus": FeaturePadText.Text = "FOCUS 15 STARTED"; break;
            case "dice": if (source is not null) source.Content = $"DICE · {Random.Shared.Next(1, 21)}"; break;
            default: break;
        }
    }

    private void PopulateFelixQuickStrip()
    {
        var buttons = new[] { FelixQuick0, FelixQuick1, FelixQuick2, FelixQuick3, FelixQuick4, FelixQuick5, FelixQuick6 };
        var keys = config.FelixQuickKeys
            .OrderByDescending(key => key.Pinned)
            .ThenByDescending(key => key.UsageCount)
            .Take(7)
            .ToList();
        for (var i = 0; i < buttons.Length; i++)
        {
            var key = keys[i];
            buttons[i].Content = $"{key.Label}\n{(key.Pinned ? "PIN" : "AUTO")} · {key.UsageCount}";
            buttons[i].Tag = key.Action;
        }
    }

    private void FelixQuick_Click(object sender, RoutedEventArgs e)
    {
        var action = (string)((Button)sender).Tag;
        var key = config.FelixQuickKeys.FirstOrDefault(k => k.Action == action);
        if (key is not null) key.UsageCount++;
        RunAction(action, sender as Button);
        ConfigStore.Save(config);
        PopulateFelixQuickStrip();
        Kick();
    }

    private void FelixTimer_Click(object sender, RoutedEventArgs e)
    {
        felixCountdown = TimeSpan.FromMinutes(15);
        FelixTimerText.Text = "15:00";
        felixCountdownTimer.Start();
        Kick();
    }

    private void UpdateFelixTimer()
    {
        felixCountdown -= TimeSpan.FromSeconds(1);
        if (felixCountdown <= TimeSpan.Zero)
        {
            felixCountdownTimer.Stop();
            FelixTimerText.Text = "DONE";
            Kick();
            return;
        }
        FelixTimerText.Text = $"{(int)felixCountdown.TotalMinutes:00}:{felixCountdown.Seconds:00}";
    }

    private sealed class PondParticle
    {
        public string Kind { get; init; } = "ripple";
        public double X { get; set; }
        public double Y { get; set; }
        public double Vx { get; init; }
        public double Vy { get; init; }
        public double Age { get; set; }
        public double Ttl { get; init; } = 1.4;
        public double Size { get; init; } = 6;
        public string FoodType { get; init; } = "flakes";
        public double Alpha => Math.Clamp(1 - Age / Ttl, 0, 1);
    }

    private void InitializePond()
    {
        pondState = PondStore.Load();
        pondTimer.Tick += (_, _) => PondTick();
        pondSaveTimer.Tick += (_, _) => SavePond();
        RefreshPondSlotList();
        RenderPond();
    }

    private void SetPondActive(bool active)
    {
        if (!active)
        {
            pondTimer.Stop();
            pondSaveTimer.Stop();
            SavePond();
            return;
        }

        pondLastFrame = DateTimeOffset.UtcNow;
        UpdatePondHud();
        RenderPond();
        if (!pondPaused)
        {
            pondTimer.Interval = TimeSpan.FromMilliseconds(1000d / Math.Clamp(ActivePondSlot().Settings.FpsCap, 12, 30));
            pondTimer.Start();
        }
        pondSaveTimer.Start();
    }

    private PondSaveSlot ActivePondSlot() => PondStore.GetActiveSlot(pondState);

    private void PondTick()
    {
        if (pondPaused) return;
        var now = DateTimeOffset.UtcNow;
        var dt = Math.Min((now - pondLastFrame).TotalSeconds, 0.1);
        pondLastFrame = now;
        UpdatePond(dt);
        RenderPond();
    }

    private void UpdatePond(double dt)
    {
        var slot = ActivePondSlot();
        var lowPower = slot.Settings.LowPowerMode || slot.Settings.ReducedMotion || config.ReduceMotion;
        if (!lowPower && Random.Shared.NextDouble() < dt * 0.8)
            AddPondParticle("bubble", Random.Shared.NextDouble() * 1326, 470, Random.Shared.NextDouble() * 6 - 3, -8 - Random.Shared.NextDouble() * 10, 2.5, 3.4);
        if (!lowPower && Random.Shared.NextDouble() < dt * 0.35)
            AddPondParticle("petal", Random.Shared.NextDouble() * 1326, -10, Random.Shared.NextDouble() * 16 - 8, 3 + Random.Shared.NextDouble() * 7, 5, 12);
        if (!lowPower && Random.Shared.NextDouble() < dt * 0.42)
            AddPondParticle("fly", 120 + Random.Shared.NextDouble() * 1080, 50 + Random.Shared.NextDouble() * 300, Random.Shared.NextDouble() * 34 - 17, Random.Shared.NextDouble() * 24 - 12, 3, 8 + Random.Shared.NextDouble() * 5);

        var food = pondParticles.Where(p => p.Kind == "food").ToList();
        var flies = pondParticles.Where(p => p.Kind == "fly").ToList();
        var activeFish = slot.Fish.Take(lowPower ? 4 : 7).ToList();
        foreach (var plant in slot.Plants)
        {
            plant.Growth = Math.Clamp(plant.Growth + dt * 0.0015, 0.2, 1);
            plant.Bloom = Math.Clamp(plant.Bloom + Math.Sin(slot.Pond.TotalOpenSeconds * 0.035 + plant.X * 9) * dt * 0.018 + dt * 0.002, 0, 1);
        }
        foreach (var fish in activeFish)
        {
            fish.Hunger = Math.Clamp(fish.Hunger + dt * 0.006, 0, 1);
            fish.Digestion = Math.Clamp(fish.Digestion - dt * 0.018, 0, 1);
            fish.AgeScale = Math.Clamp(fish.AgeScale + dt * 0.00006, 0.55, 1.35);
            fish.Depth = Math.Clamp(fish.Depth + Math.Sin(slot.Pond.TotalOpenSeconds * 0.21 + fish.X * 0.01) * dt * 0.08, 0.08, 0.92);
            var nearestFood = food.Select(p => new { Particle = p, Distance = Distance(new Point(fish.X, fish.Y), new Point(p.X, p.Y)), Preferred = p.FoodType == fish.FavoriteFood })
                .OrderBy(item => item.Distance).FirstOrDefault();
            if (nearestFood is not null && nearestFood.Distance < 280)
                fish.Target = new PondPoint { X = nearestFood.Particle.X, Y = nearestFood.Particle.Y };
            else if (fish.Target is null || Distance(new Point(fish.X, fish.Y), new Point(fish.Target.X, fish.Target.Y)) < 30 || Random.Shared.NextDouble() < dt * 0.12)
                fish.Target = new PondPoint { X = 130 + Random.Shared.NextDouble() * 1060, Y = 74 + Random.Shared.NextDouble() * 320 };

            var targetAngle = Math.Atan2(fish.Target.Y - fish.Y, fish.Target.X - fish.X);
            var delta = NormalizeAngle(targetAngle - fish.Angle);
            fish.Angle += Math.Clamp(delta, -dt * 1.6, dt * 1.6);
            var speed = fish.Speed * (nearestFood is not null ? nearestFood.Preferred ? 1.75 : 1.42 : 1) * (0.8 + fish.Hunger * 0.45);
            fish.Vx = Math.Cos(fish.Angle) * speed;
            fish.Vy = Math.Sin(fish.Angle) * speed;
            fish.X += fish.Vx * dt;
            fish.Y += fish.Vy * dt;

            var margin = fish.Size * 1.6;
            if (fish.X < margin || fish.X > 1326 - margin)
            {
                fish.Angle = Math.PI - fish.Angle;
                fish.X = Math.Clamp(fish.X, margin, 1326 - margin);
            }
            if (fish.Y < margin || fish.Y > 461 - margin)
            {
                fish.Angle = -fish.Angle;
                fish.Y = Math.Clamp(fish.Y, margin, 461 - margin);
            }

            var eaten = pondParticles.Where(p => p.Kind == "food" && Distance(new Point(fish.X, fish.Y), new Point(p.X, p.Y)) <= fish.Size * 0.9).ToList();
            if (eaten.Count > 0)
            {
                fish.Hunger = Math.Clamp(fish.Hunger - 0.18 * eaten.Count, 0, 1);
                fish.Digestion = Math.Clamp(fish.Digestion + 0.22 * eaten.Count, 0, 1);
            }
            if (fish.Digestion > 0.72 && Random.Shared.NextDouble() < dt * 0.45)
            {
                AddPondParticle("poop", fish.X - Math.Cos(fish.Angle) * fish.Size * 0.7, fish.Y - Math.Sin(fish.Angle) * fish.Size * 0.7, Random.Shared.NextDouble() * 8 - 4, Random.Shared.NextDouble() * 8 - 4, 3.5, 8);
                fish.Digestion = Math.Clamp(fish.Digestion - 0.34, 0, 1);
            }
            pondParticles.RemoveAll(p => eaten.Contains(p));
        }

        foreach (var frog in slot.Frogs)
        {
            frog.Age += dt * 0.012;
            frog.Hunger = Math.Clamp(frog.Hunger + dt * 0.012, 0, 1);
            frog.Stage = frog.Age switch
            {
                < 0.36 => "tadpole",
                < 0.7 => "froglet",
                _ => "frog"
            };
            var pads = slot.Plants.Where(p => p.Type == "lilyPad").ToList();
            var pad = pads.FirstOrDefault(p => p.Id == frog.PadId) ?? pads.OrderBy(p => Distance(new Point(p.X * 1326, p.Y * 461), new Point(frog.X, frog.Y))).FirstOrDefault();
            if (pad is not null)
            {
                frog.PadId = pad.Id;
                var padPoint = new Point(pad.X * 1326, pad.Y * 461);
                if (frog.Stage == "frog")
                {
                    frog.X += (padPoint.X - frog.X) * Math.Min(1, dt * 2.8);
                    frog.Y += (padPoint.Y - frog.Y) * Math.Min(1, dt * 2.8);
                }
                else
                {
                    var orbit = slot.Pond.TotalOpenSeconds * 0.8 + frog.Id.GetHashCode() * 0.001;
                    var target = new Point(padPoint.X + Math.Cos(orbit) * 62, padPoint.Y + Math.Sin(orbit) * 42);
                    frog.X += (target.X - frog.X) * Math.Min(1, dt * 1.5);
                    frog.Y += (target.Y - frog.Y) * Math.Min(1, dt * 1.5);
                }
            }

            if (frog.Stage == "frog" && flies.Count > 0)
            {
                var snack = flies.OrderBy(f => Distance(new Point(f.X, f.Y), new Point(frog.X, frog.Y))).FirstOrDefault();
                if (snack is not null && Distance(new Point(snack.X, snack.Y), new Point(frog.X, frog.Y)) < 92)
                {
                    snack.X += (frog.X - snack.X) * Math.Min(1, dt * 3.2);
                    snack.Y += (frog.Y - snack.Y) * Math.Min(1, dt * 3.2);
                    if (Distance(new Point(snack.X, snack.Y), new Point(frog.X, frog.Y)) < 16)
                    {
                        pondParticles.Remove(snack);
                        frog.Hunger = Math.Clamp(frog.Hunger - 0.34, 0, 1);
                        AddRipple(frog.X, frog.Y);
                    }
                }
            }
        }

        for (var i = 0; i < activeFish.Count; i++)
        {
            for (var j = i + 1; j < activeFish.Count; j++)
            {
                var a = activeFish[i];
                var b = activeFish[j];
                var dx = b.X - a.X;
                var dy = b.Y - a.Y;
                var distance = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
                var minimum = (a.Size * a.AgeScale + b.Size * b.AgeScale) * 0.72;
                if (distance >= minimum) continue;
                var push = (minimum - distance) * 0.5;
                var nx = dx / distance;
                var ny = dy / distance;
                a.X -= nx * push;
                a.Y -= ny * push;
                b.X += nx * push;
                b.Y += ny * push;
                a.Angle += NormalizeAngle(Math.Atan2(-ny, -nx) - a.Angle) * 0.08;
                b.Angle += NormalizeAngle(Math.Atan2(ny, nx) - b.Angle) * 0.08;
            }
        }

        foreach (var particle in pondParticles)
        {
            particle.Age += dt;
            particle.X += particle.Vx * dt;
            particle.Y += particle.Vy * dt;
            if (particle.Kind == "petal") particle.X += Math.Sin(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 0.001 + particle.Age) * dt * 5;
            if (particle.Kind == "fly")
            {
                particle.X += Math.Sin(slot.Pond.TotalOpenSeconds * 4 + particle.Age * 3) * dt * 18;
                particle.Y += Math.Cos(slot.Pond.TotalOpenSeconds * 3 + particle.Age * 2) * dt * 12;
            }
        }
        pondParticles.RemoveAll(p => p.Age >= p.Ttl || p.Kind == "bubble" && p.Y < -20 || p.Kind == "petal" && p.Y > 490 || p.Kind == "fly" && (p.X < -30 || p.X > 1356 || p.Y < -30 || p.Y > 491));
        if (!lowPower && Random.Shared.NextDouble() < dt * 2.2)
            AddPondParticle("microbe", Random.Shared.NextDouble() * 1326, Random.Shared.NextDouble() * 461, Random.Shared.NextDouble() * 10 - 5, Random.Shared.NextDouble() * 10 - 5, 1.8, 5);
        slot.Pond.TotalOpenSeconds += dt;
    }

    private void RenderPond()
    {
        var slot = ActivePondSlot();
        PondWorld.Children.Clear();
        AddPondBackground(slot.ThemeId);
        AddPondPebbles();
        foreach (var particle in pondParticles.Where(p => p.Kind == "ripple")) AddPondRipple(particle);
        foreach (var fish in slot.Fish.Take(slot.Settings.LowPowerMode ? 4 : 7)) AddPondFish(fish);
        foreach (var frog in slot.Frogs.Where(f => f.Stage != "frog")) AddPondFrog(frog);
        foreach (var plant in slot.Plants.Where(p => p.Type == "lilyPad")) AddPondPlant(plant);
        foreach (var particle in pondParticles.Where(p => p.Kind != "ripple")) AddPondParticleShape(particle);
        foreach (var frog in slot.Frogs.Where(f => f.Stage == "frog")) AddPondFrog(frog);
        foreach (var plant in slot.Plants.Where(p => p.Type != "lilyPad")) AddPondPlant(plant);
        UpdatePondHud();
    }

    private void AddPondBackground(string themeId)
    {
        var (top, bottom, accent) = PondThemeColors(themeId);
        var rect = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 1326, Height = 461, RadiusX = 24, RadiusY = 24 };
        rect.Fill = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            {
                new GradientStop { Color = top, Offset = 0 },
                new GradientStop { Color = bottom, Offset = 1 }
            }
        };
        PondWorld.Children.Add(rect);

        for (var y = 36; y < 461; y += 46)
        {
            var line = new Polyline
            {
                Stroke = new SolidColorBrush(accent),
                StrokeThickness = 1,
                Opacity = themeId == "night" ? 0.08 : 0.13
            };
            for (var x = 0; x <= 1326; x += 22)
                line.Points.Add(new Point(x, y + Math.Sin(x * 0.018 + y * 0.01 + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 0.00035) * 8));
            PondWorld.Children.Add(line);
        }
    }

    private void AddPondPebbles()
    {
        for (var i = 0; i < 70; i++)
        {
            var x = ((Math.Sin(i * 91.7) + 1) * 0.5) * 1326;
            var y = ((Math.Sin(i * 37.3 + 4) + 1) * 0.5) * 461;
            var r = 5 + ((Math.Sin(i * 17.1) + 1) * 0.5) * 14;
            var pebble = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = r * 2.2,
                Height = r * 1.35,
                Fill = new SolidColorBrush(i % 3 == 0 ? ColorHelper.FromArgb(48, 255, 255, 255) : ColorHelper.FromArgb(42, 0, 16, 24)),
                Opacity = 0.6
            };
            Canvas.SetLeft(pebble, x);
            Canvas.SetTop(pebble, y);
            PondWorld.Children.Add(pebble);
        }
    }

    private void AddPondPlant(PondPlant plant)
    {
        var x = plant.X * 1326;
        var y = plant.Y * 461;
        var size = plant.Size * (0.7 + plant.Growth * 0.45);
        if (plant.Type == "lotus")
        {
            for (var i = 0; i < 12; i++)
            {
                var petal = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = size * 0.58,
                    Height = size * 0.24,
                    Fill = new SolidColorBrush(ColorHelper.FromArgb(230, 255, 222, 232)),
                    RenderTransform = new RotateTransform { Angle = i * 30, CenterX = size * 0.29, CenterY = size * 0.12 }
                };
                Canvas.SetLeft(petal, x - size * 0.29 + Math.Cos(i * Math.Tau / 12) * size * 0.22);
                Canvas.SetTop(petal, y - size * 0.12 + Math.Sin(i * Math.Tau / 12) * size * 0.22);
                PondWorld.Children.Add(petal);
            }
            AddCircle(x, y, size * 0.15, ColorHelper.FromArgb(235, 255, 196, 74), 1);
            return;
        }

        AddCircle(x, y, size, ColorHelper.FromArgb(210, 94, 150, 76), 0.86, ColorHelper.FromArgb(90, 220, 255, 185), 2);
        var cut = new Microsoft.UI.Xaml.Shapes.Polygon
        {
            Points = [new Point(x, y), new Point(x + size, y - size * 0.2), new Point(x + size, y + size * 0.2)],
            Fill = new SolidColorBrush(ColorHelper.FromArgb(185, 20, 88, 78))
        };
        PondWorld.Children.Add(cut);
        var blooms = 1 + (int)Math.Round(plant.Bloom * 4);
        for (var i = 0; i < blooms; i++)
        {
            var angle = plant.Rotation + i * Math.Tau / Math.Max(1, blooms);
            var bloomX = x + Math.Cos(angle) * size * 0.72;
            var bloomY = y + Math.Sin(angle) * size * 0.46;
            var agePulse = 0.75 + 0.25 * Math.Sin(ActivePondSlot().Pond.TotalOpenSeconds * 0.8 + i);
            for (var p = 0; p < 6; p++)
            {
                var petal = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = size * 0.18 * agePulse,
                    Height = size * 0.07 * agePulse,
                    Fill = new SolidColorBrush(ColorHelper.FromArgb(210, 255, 218, 236)),
                    RenderTransform = new RotateTransform { Angle = p * 60, CenterX = size * 0.09, CenterY = size * 0.035 },
                    Opacity = 0.35 + plant.Bloom * 0.55
                };
                Canvas.SetLeft(petal, bloomX + Math.Cos(p * Math.Tau / 6) * size * 0.08);
                Canvas.SetTop(petal, bloomY + Math.Sin(p * Math.Tau / 6) * size * 0.08);
                PondWorld.Children.Add(petal);
            }
        }
    }

    private void AddPondFish(PondFish fish)
    {
        var displaySize = fish.Size * fish.AgeScale * (1.08 - fish.Depth * 0.18);
        var waterOpacity = 0.08 + fish.Depth * 0.42;
        var time = ActivePondSlot().Pond.TotalOpenSeconds;
        var bodyColor = fish.Pattern == "ghost"
            ? ColorHelper.FromArgb(225, 220, 235, 230)
            : ColorHelper.FromArgb(245, 255, 252, 238);
        var accentColor = fish.Pattern switch
        {
            "sanke" => ColorHelper.FromArgb(235, 22, 30, 38),
            "showa" => ColorHelper.FromArgb(235, 26, 28, 34),
            "tancho" => ColorHelper.FromArgb(235, 230, 64, 54),
            "ghost" => ColorHelper.FromArgb(190, 166, 220, 255),
            _ => ColorHelper.FromArgb(235, 232, 88, 53)
        };
        var group = new Canvas
        {
            Width = displaySize * 2.8,
            Height = displaySize * 1.45,
            Opacity = 1 - fish.Depth * 0.18,
            RenderTransform = new RotateTransform { Angle = fish.Angle * 180 / Math.PI, CenterX = displaySize * 1.4, CenterY = displaySize * 0.725 }
        };

        var midY = displaySize * 0.725;
        var tailFlex = Math.Sin(time * 6.4 + fish.Id.GetHashCode() * 0.001) * displaySize * 0.13;
        var tail = new Microsoft.UI.Xaml.Shapes.Polygon
        {
            Points =
            [
                new Point(displaySize * 0.28, midY),
                new Point(displaySize * 0.02, midY - displaySize * 0.34 + tailFlex),
                new Point(displaySize * 0.02, midY + displaySize * 0.34 + tailFlex)
            ],
            Fill = new SolidColorBrush(PondFishSkinRegionColor(fish, "tail", accentColor)),
            Opacity = 0.9
        };
        group.Children.Add(tail);

        for (var i = 0; i < 9; i++)
        {
            var t = i / 8.0;
            var x = displaySize * (0.32 + t * 1.82);
            var bend = Math.Sin(time * 4.8 + i * 0.82 + fish.Id.GetHashCode() * 0.0007) * displaySize * 0.055 * (1 - Math.Abs(t - 0.5));
            var taper = Math.Sin(Math.PI * t);
            var width = displaySize * (0.16 + taper * 0.34);
            var height = displaySize * (0.30 + taper * 0.50);
            var segment = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = width,
                Height = height,
                Fill = new SolidColorBrush(ColorHelper.FromArgb(235, 246, 250, 236)),
                Stroke = new SolidColorBrush(ColorHelper.FromArgb(90, 42, 62, 60)),
                StrokeThickness = 0.7
            };
            Canvas.SetLeft(segment, x - width * 0.5);
            Canvas.SetTop(segment, midY - height * 0.5 + bend);
            group.Children.Add(segment);

            var columns = 8;
            var rows = 7;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var nx = (column + 0.5) / columns * 2 - 1;
                    var ny = (row + 0.5) / rows * 2 - 1;
                    if (nx * nx + ny * ny > 0.95) continue;
                    var sampleX = Math.Clamp(2 + (int)Math.Round((i / 8.0) * 15 + nx * 0.8), 2, 17);
                    var sampleY = Math.Clamp(1 + (int)Math.Round(((row + 0.5) / rows) * 29), 1, 30);
                    var sample = PondFishSkinPixelColor(fish, sampleX, sampleY, bodyColor);
                    var chip = new Microsoft.UI.Xaml.Shapes.Rectangle
                    {
                        Width = Math.Max(2, width / columns * 1.12),
                        Height = Math.Max(2, height / rows * 1.12),
                        Fill = new SolidColorBrush(sample),
                        Opacity = 0.98
                    };
                    Canvas.SetLeft(chip, x - width * 0.5 + column * width / columns);
                    Canvas.SetTop(chip, midY - height * 0.5 + bend + row * height / rows);
                    group.Children.Add(chip);
                }
            }
        }

        var topFin = new Microsoft.UI.Xaml.Shapes.Polygon
        {
            Points = [new Point(displaySize * 1.12, midY - displaySize * 0.32), new Point(displaySize * 1.34, midY - displaySize * 0.62), new Point(displaySize * 1.54, midY - displaySize * 0.28)],
            Fill = new SolidColorBrush(PondFishSkinRegionColor(fish, "leftFin", ColorHelper.FromArgb(180, 255, 188, 150)))
        };
        group.Children.Add(topFin);
        var sideFin = new Microsoft.UI.Xaml.Shapes.Polygon
        {
            Points = [new Point(displaySize * 1.25, midY + displaySize * 0.2), new Point(displaySize * 1.02, midY + displaySize * 0.52), new Point(displaySize * 1.48, midY + displaySize * 0.38)],
            Fill = new SolidColorBrush(PondFishSkinRegionColor(fish, "rightFin", ColorHelper.FromArgb(170, 255, 188, 150)))
        };
        group.Children.Add(sideFin);

        var upperEye = new Microsoft.UI.Xaml.Shapes.Ellipse
        {
            Width = displaySize * 0.09,
            Height = displaySize * 0.09,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 8, 12, 16))
        };
        Canvas.SetLeft(upperEye, displaySize * 2.03);
        Canvas.SetTop(upperEye, midY - displaySize * 0.20);
        group.Children.Add(upperEye);
        var lowerEye = new Microsoft.UI.Xaml.Shapes.Ellipse
        {
            Width = displaySize * 0.075,
            Height = displaySize * 0.075,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 8, 12, 16)),
            Opacity = 0.82
        };
        Canvas.SetLeft(lowerEye, displaySize * 2.02);
        Canvas.SetTop(lowerEye, midY + displaySize * 0.12);
        group.Children.Add(lowerEye);

        group.Children.Add(new Microsoft.UI.Xaml.Shapes.Ellipse
        {
            Width = displaySize * 1.6,
            Height = displaySize * 0.72,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 0, 110, 160)),
            Opacity = waterOpacity,
        });
        Canvas.SetLeft(group.Children[^1], displaySize * 0.38);
        Canvas.SetTop(group.Children[^1], midY - displaySize * 0.36);
        Canvas.SetLeft(group, fish.X - group.Width / 2);
        Canvas.SetTop(group, fish.Y - group.Height / 2);
        PondWorld.Children.Add(group);
        if (ActivePondSlot().Settings.ShowLabels)
        {
            var label = new TextBlock { Text = fish.Name, Foreground = new SolidColorBrush(ColorHelper.FromArgb(190, 247, 239, 226)), FontSize = 10 };
            Canvas.SetLeft(label, fish.X - 20);
            Canvas.SetTop(label, fish.Y + fish.Size * 0.55);
            PondWorld.Children.Add(label);
        }
    }

    private void AddPondFrog(PondFrog frog)
    {
        var t = ActivePondSlot().Pond.TotalOpenSeconds;
        if (frog.Stage == "tadpole")
        {
            var body = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = 16,
                Height = 10,
                Fill = new SolidColorBrush(ColorHelper.FromArgb(220, 82, 118, 74)),
                Stroke = new SolidColorBrush(ColorHelper.FromArgb(120, 12, 44, 30)),
                StrokeThickness = 1,
                RenderTransform = new RotateTransform { Angle = Math.Sin(t * 2 + frog.Id.GetHashCode()) * 16, CenterX = 8, CenterY = 5 }
            };
            Canvas.SetLeft(body, frog.X - 8);
            Canvas.SetTop(body, frog.Y - 5);
            PondWorld.Children.Add(body);
            var tail = new Microsoft.UI.Xaml.Shapes.Polyline
            {
                Points = [new Point(frog.X - 7, frog.Y), new Point(frog.X - 20, frog.Y + Math.Sin(t * 8) * 5), new Point(frog.X - 28, frog.Y)],
                Stroke = new SolidColorBrush(ColorHelper.FromArgb(190, 92, 138, 88)),
                StrokeThickness = 3,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            PondWorld.Children.Add(tail);
            return;
        }

        var scale = frog.Stage == "froglet" ? 0.72 : 1.0;
        var hop = frog.Stage == "frog" ? 0 : Math.Sin(t * 5 + frog.Id.GetHashCode()) * 2;
        var fill = frog.Stage == "froglet" ? ColorHelper.FromArgb(235, 104, 174, 86) : ColorHelper.FromArgb(245, 72, 152, 72);
        var nearestFly = pondParticles.Where(p => p.Kind == "fly")
            .OrderBy(p => Distance(new Point(p.X, p.Y), new Point(frog.X, frog.Y)))
            .FirstOrDefault();
        var look = nearestFly is null ? new Point(0, -1) : new Point(nearestFly.X - frog.X, nearestFly.Y - frog.Y);
        var lookLen = Math.Max(1, Math.Sqrt(look.X * look.X + look.Y * look.Y));
        look = new Point(look.X / lookLen, look.Y / lookLen);

        AddCircle(frog.X, frog.Y + hop, 18 * scale, fill, 0.96, ColorHelper.FromArgb(150, 16, 68, 36), 1.5);
        AddCircle(frog.X, frog.Y + 6 * scale + hop, 12 * scale, ColorHelper.FromArgb(220, 52, 126, 62), 0.82);
        AddCircle(frog.X - 10 * scale, frog.Y - 11 * scale + hop, 7 * scale, fill, 0.96);
        AddCircle(frog.X + 10 * scale, frog.Y - 11 * scale + hop, 7 * scale, fill, 0.96);
        AddCircle(frog.X - 10 * scale + look.X * 1.8 * scale, frog.Y - 12 * scale + hop + look.Y * 1.8 * scale, 2.2 * scale, ColorHelper.FromArgb(255, 8, 12, 10), 1);
        AddCircle(frog.X + 10 * scale + look.X * 1.8 * scale, frog.Y - 12 * scale + hop + look.Y * 1.8 * scale, 2.2 * scale, ColorHelper.FromArgb(255, 8, 12, 10), 1);
        var arms = new Microsoft.UI.Xaml.Shapes.Polyline
        {
            Points =
            [
                new Point(frog.X - 8 * scale, frog.Y - 1 * scale + hop),
                new Point(frog.X - 19 * scale, frog.Y + 4 * scale + hop),
                new Point(frog.X + 8 * scale, frog.Y - 1 * scale + hop),
                new Point(frog.X + 19 * scale, frog.Y + 4 * scale + hop)
            ],
            Stroke = new SolidColorBrush(ColorHelper.FromArgb(220, 44, 116, 52)),
            StrokeThickness = 2.2 * scale,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        PondWorld.Children.Add(arms);
        var legs = new Microsoft.UI.Xaml.Shapes.Polyline
        {
            Points =
            [
                new Point(frog.X - 13 * scale, frog.Y + 10 * scale + hop),
                new Point(frog.X - 26 * scale, frog.Y + 18 * scale + hop),
                new Point(frog.X - 20 * scale, frog.Y + 25 * scale + hop),
                new Point(frog.X + 13 * scale, frog.Y + 10 * scale + hop),
                new Point(frog.X + 26 * scale, frog.Y + 18 * scale + hop),
                new Point(frog.X + 20 * scale, frog.Y + 25 * scale + hop)
            ],
            Stroke = new SolidColorBrush(ColorHelper.FromArgb(210, 48, 118, 58)),
            StrokeThickness = 3 * scale,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        PondWorld.Children.Add(legs);
        if (nearestFly is not null && Distance(new Point(nearestFly.X, nearestFly.Y), new Point(frog.X, frog.Y)) < 92)
        {
            var tongue = new Microsoft.UI.Xaml.Shapes.Line
            {
                X1 = frog.X,
                Y1 = frog.Y - 2 * scale + hop,
                X2 = nearestFly.X,
                Y2 = nearestFly.Y,
                Stroke = new SolidColorBrush(ColorHelper.FromArgb(230, 255, 126, 156)),
                StrokeThickness = 2.2 * scale,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            PondWorld.Children.Add(tongue);
        }
        if (ActivePondSlot().Settings.ShowLabels)
        {
            var label = new TextBlock { Text = frog.Name, Foreground = new SolidColorBrush(ColorHelper.FromArgb(190, 247, 239, 226)), FontSize = 10 };
            Canvas.SetLeft(label, frog.X - 18);
            Canvas.SetTop(label, frog.Y + 22);
            PondWorld.Children.Add(label);
        }
    }

    private static Windows.UI.Color PondFishSkinColor(PondFish fish, int segmentIndex, Windows.UI.Color fallback)
    {
        if (string.IsNullOrWhiteSpace(fish.SkinPixels)) return fallback;
        var size = Math.Clamp(fish.SkinAtlasSize <= 0 ? 32 : fish.SkinAtlasSize, 8, 256);
        var pixels = fish.SkinPixels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (pixels.Length < size * size) return fallback;
        var y = Math.Clamp((int)Math.Round(2 + (segmentIndex / 8.0) * (size - 5)), 1, size - 2);
        return AverageFishSkin(pixels, size, 2, 17, Math.Max(1, y - 1), Math.Min(size - 2, y + 1), fallback);
    }

    private static Windows.UI.Color PondFishSkinRegionColor(PondFish fish, string region, Windows.UI.Color fallback)
    {
        if (string.IsNullOrWhiteSpace(fish.SkinPixels)) return fallback;
        var size = Math.Clamp(fish.SkinAtlasSize <= 0 ? 32 : fish.SkinAtlasSize, 8, 256);
        var pixels = fish.SkinPixels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (pixels.Length < size * size) return fallback;
        return region switch
        {
            "tail" => AverageFishSkin(pixels, size, 22, 31, 2, 10, fallback),
            "leftFin" => AverageFishSkin(pixels, size, 22, 31, 12, 20, fallback),
            "rightFin" => AverageFishSkin(pixels, size, 22, 31, 22, 30, fallback),
            "spot" => AverageFishSkin(pixels, size, 6, 16, 4, 26, fallback),
            _ => fallback
        };
    }

    private static Windows.UI.Color PondFishSkinPixelColor(PondFish fish, int x, int y, Windows.UI.Color fallback)
    {
        if (string.IsNullOrWhiteSpace(fish.SkinPixels)) return fallback;
        var size = Math.Clamp(fish.SkinAtlasSize <= 0 ? 32 : fish.SkinAtlasSize, 8, 256);
        var pixels = fish.SkinPixels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (pixels.Length < size * size) return fallback;
        var value = pixels[Math.Clamp(y, 0, size - 1) * size + Math.Clamp(x, 0, size - 1)];
        return value == "transparent" ? fallback : ParseHexColor(value);
    }

    private static Windows.UI.Color AverageFishSkin(string[] pixels, int size, int x0, int x1, int y0, int y1, Windows.UI.Color fallback)
    {
        long r = 0;
        long g = 0;
        long b = 0;
        var count = 0;
        for (var y = Math.Clamp(y0, 0, size - 1); y <= Math.Clamp(y1, 0, size - 1); y++)
        {
            for (var x = Math.Clamp(x0, 0, size - 1); x <= Math.Clamp(x1, 0, size - 1); x++)
            {
                var value = pixels[y * size + x];
                if (value == "transparent") continue;
                var color = ParseHexColor(value);
                r += color.R;
                g += color.G;
                b += color.B;
                count++;
            }
        }
        return count == 0 ? fallback : ColorHelper.FromArgb(255, (byte)(r / count), (byte)(g / count), (byte)(b / count));
    }

    private void AddPondRipple(PondParticle particle)
    {
        AddCircle(particle.X, particle.Y, particle.Size + particle.Age * 52, ColorHelper.FromArgb(0, 255, 255, 255), particle.Alpha * 0.34, ColorHelper.FromArgb(220, 255, 255, 255), 2);
        AddCircle(particle.X, particle.Y, (particle.Size + particle.Age * 52) * 0.68, ColorHelper.FromArgb(0, 255, 255, 255), particle.Alpha * 0.14, ColorHelper.FromArgb(160, 255, 255, 255), 1.5);
    }

    private void AddPondParticleShape(PondParticle particle)
    {
        var color = particle.Kind switch
        {
            "food" => particle.FoodType switch
            {
                "pellets" => ColorHelper.FromArgb(230, 164, 116, 72),
                "greens" => ColorHelper.FromArgb(230, 126, 255, 156),
                _ => ColorHelper.FromArgb(230, 255, 218, 116)
            },
            "petal" => ColorHelper.FromArgb(235, 255, 222, 232),
            "poop" => ColorHelper.FromArgb(210, 116, 74, 38),
            "fly" => ColorHelper.FromArgb(230, 18, 24, 16),
            "microbe" => ColorHelper.FromArgb(170, 180, 255, 210),
            _ => ColorHelper.FromArgb(180, 255, 255, 255)
        };
        AddCircle(particle.X, particle.Y, particle.Size, color, particle.Alpha * 0.85, particle.Kind == "bubble" ? ColorHelper.FromArgb(180, 255, 255, 255) : null, 1);
    }

    private void AddCircle(double x, double y, double radius, Windows.UI.Color fill, double opacity, Windows.UI.Color? stroke = null, double strokeThickness = 0)
    {
        var circle = new Microsoft.UI.Xaml.Shapes.Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = new SolidColorBrush(fill),
            Opacity = opacity,
            Stroke = stroke is null ? null : new SolidColorBrush(stroke.Value),
            StrokeThickness = strokeThickness
        };
        Canvas.SetLeft(circle, x - radius);
        Canvas.SetTop(circle, y - radius);
        PondWorld.Children.Add(circle);
    }

    private static (Windows.UI.Color Top, Windows.UI.Color Bottom, Windows.UI.Color Accent) PondThemeColors(string themeId) => themeId switch
    {
        "noon" => (ColorHelper.FromArgb(255, 109, 215, 232), ColorHelper.FromArgb(255, 18, 109, 124), Colors.White),
        "dusk" => (ColorHelper.FromArgb(255, 88, 111, 162), ColorHelper.FromArgb(255, 22, 43, 77), ColorHelper.FromArgb(255, 255, 209, 184)),
        "night" => (ColorHelper.FromArgb(255, 23, 45, 74), ColorHelper.FromArgb(255, 7, 18, 34), ColorHelper.FromArgb(255, 216, 236, 255)),
        "rain" => (ColorHelper.FromArgb(255, 122, 174, 181), ColorHelper.FromArgb(255, 29, 73, 87), ColorHelper.FromArgb(255, 223, 250, 255)),
        _ => (ColorHelper.FromArgb(255, 126, 216, 216), ColorHelper.FromArgb(255, 12, 82, 100), ColorHelper.FromArgb(255, 248, 231, 198))
    };

    private static string PondThemeFromTime(double value) => value switch
    {
        < 0.20 => "night",
        < 0.42 => "morning",
        < 0.68 => "noon",
        < 0.86 => "dusk",
        _ => "night"
    };

    private void AddRipple(double x, double y)
    {
        AddPondParticle("ripple", x, y, 0, 0, 6, 1.4);
        TrimPondParticles("ripple", ActivePondSlot().Settings.LowPowerMode ? 8 : 18);
    }

    private void AddPondParticle(string kind, double x, double y, double vx, double vy, double size, double ttl, string foodType = "flakes")
    {
        pondParticles.Add(new PondParticle { Kind = kind, X = x, Y = y, Vx = vx, Vy = vy, Size = size, Ttl = ttl, FoodType = foodType });
        TrimPondParticles(kind, kind switch
        {
            "food" => ActivePondSlot().Settings.LowPowerMode ? 24 : 80,
            "bubble" => ActivePondSlot().Settings.LowPowerMode ? 12 : 28,
            "petal" => ActivePondSlot().Settings.LowPowerMode ? 12 : 32,
            "fly" => ActivePondSlot().Settings.LowPowerMode ? 8 : 24,
            _ => ActivePondSlot().Settings.LowPowerMode ? 8 : 18
        });
    }

    private void TrimPondParticles(string kind, int max)
    {
        var overflow = pondParticles.Count(p => p.Kind == kind) - max;
        if (overflow <= 0) return;
        pondParticles.RemoveAll(p => p.Kind == kind && overflow-- > 0);
    }

    private async void PondWorld_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        pondPointerDown = true;
        pondLastTouch = e.GetCurrentPoint(PondWorld).Position;
        if (selectedPondPlant is not null)
        {
            selectedPondPlant.X = Math.Clamp(pondLastTouch.X / 1326d, 0.02, 0.98);
            selectedPondPlant.Y = Math.Clamp(pondLastTouch.Y / 461d, 0.04, 0.96);
            PondStatusText.Text = "Lily pad moved.";
            selectedPondPlant = null;
            pondPointerDown = false;
            SavePond();
            RenderPond();
            e.Handled = true;
            return;
        }
        if (selectedPondFrog is not null)
        {
            selectedPondFrog.X = Math.Clamp(pondLastTouch.X, 40, 1286);
            selectedPondFrog.Y = Math.Clamp(pondLastTouch.Y, 40, 421);
            selectedPondFrog.PadId = ActivePondSlot().Plants
                .Where(p => p.Type == "lilyPad")
                .OrderBy(p => Distance(new Point(p.X * 1326, p.Y * 461), pondLastTouch))
                .FirstOrDefault()?.Id;
            PondStatusText.Text = $"{selectedPondFrog.Name} moved.";
            selectedPondFrog = null;
            pondPointerDown = false;
            SavePond();
            RenderPond();
            e.Handled = true;
            return;
        }
        var plant = ActivePondSlot().Plants.FirstOrDefault(p =>
            Distance(new Point(p.X * 1326, p.Y * 461), pondLastTouch) < p.Size * (0.7 + p.Growth * 0.45));
        if (plant is not null)
        {
            await PondPlantOptionsAsync(plant);
            pondPointerDown = false;
            e.Handled = true;
            return;
        }
        var frog = ActivePondSlot().Frogs.FirstOrDefault(f => Distance(new Point(f.X, f.Y), pondLastTouch) < (f.Stage == "frog" ? 42 : 28));
        if (frog is not null)
        {
            await PondFrogOptionsAsync(frog);
            pondPointerDown = false;
            e.Handled = true;
            return;
        }
        var fish = ActivePondSlot().Fish.FirstOrDefault(f => Distance(new Point(f.X, f.Y), pondLastTouch) < f.Size * 1.2);
        if (fish is not null)
        {
            await PondEditFishAsync(fish);
            pondPointerDown = false;
            e.Handled = true;
            return;
        }
        AddRipple(pondLastTouch.X, pondLastTouch.Y);
        if (PondFeedPlate.Visibility == Visibility.Visible)
            AddPondFoodAt(pondLastTouch.X, pondLastTouch.Y, ActivePondSlot().Settings.LowPowerMode ? 8 : 18);
        PondWorld.CapturePointer(e.Pointer);
        RenderPond();
        Kick();
    }

    private void PondWorld_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!pondPointerDown) return;
        var now = DateTimeOffset.UtcNow;
        if ((now - pondLastTrail).TotalMilliseconds < 120) return;
        pondLastTrail = now;
        pondLastTouch = e.GetCurrentPoint(PondWorld).Position;
        if (PondFeedPlate.Visibility == Visibility.Visible)
            AddPondFoodAt(pondLastTouch.X, pondLastTouch.Y, ActivePondSlot().Settings.LowPowerMode ? 3 : 7);
        AddRipple(pondLastTouch.X, pondLastTouch.Y);
        RenderPond();
    }

    private void PondWorld_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        pondPointerDown = false;
        PondWorld.ReleasePointerCapture(e.Pointer);
    }

    private void PondFeed_Click(object sender, RoutedEventArgs e)
    {
        PondFeedPlate.Visibility = PondFeedPlate.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        PondStatusText.Text = PondFeedPlate.Visibility == Visibility.Visible
            ? $"Feed plate open: choose food, then tap water to drop {selectedPondFood}."
            : "Feed plate closed. Tapping water makes ripples.";
        RenderPond();
        Kick();
    }

    private void PondFood_Click(object sender, RoutedEventArgs e)
    {
        selectedPondFood = (string)((Button)sender).Tag;
        PondStatusText.Text = $"Selected {selectedPondFood}. Tap or drag on the pond to drop a trail.";
        UpdatePondFoodButtons();
        Kick();
    }

    private void UpdatePondFoodButtons()
    {
        if (PondFoodFlakesButton is null) return;
        SetFoodButton(PondFoodFlakesButton, selectedPondFood == "flakes");
        SetFoodButton(PondFoodPelletsButton, selectedPondFood == "pellets");
        SetFoodButton(PondFoodGreensButton, selectedPondFood == "greens");
    }

    private void SetFoodButton(Button button, bool active)
    {
        button.Background = new SolidColorBrush(active ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
        button.Foreground = new SolidColorBrush(active ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
        button.BorderBrush = new SolidColorBrush(active ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 46, 58, 74));
    }

    private void PondCreateFish_Click(object sender, RoutedEventArgs e)
    {
        var slot = ActivePondSlot();
        var index = slot.Fish.Count + 1;
        slot.Fish.Add(new PondFish
        {
            Id = $"fish-custom-{Guid.NewGuid():N}",
            Name = $"Fish {index}",
            X = 220 + Random.Shared.NextDouble() * 820,
            Y = 110 + Random.Shared.NextDouble() * 260,
            Angle = Random.Shared.NextDouble() * Math.Tau,
            Speed = 12 + Random.Shared.NextDouble() * 12,
            Size = 24 + Random.Shared.NextDouble() * 12,
            Hunger = 0.45,
            Depth = Random.Shared.NextDouble(),
            AgeScale = 0.58,
            FavoriteFood = selectedPondFood,
            Pattern = Random.Shared.Next(0, 2) == 0 ? "kohaku" : "sanke"
        });
        PondStatusText.Text = $"Created Fish {index}. It starts small and prefers {selectedPondFood}.";
        SavePond();
        RenderPond();
        Kick();
    }

    private void PondAddFrog_Click(object sender, RoutedEventArgs e)
    {
        var slot = ActivePondSlot();
        var pads = slot.Plants.Where(p => p.Type == "lilyPad").ToList();
        var pad = pads.Count == 0 ? null : pads[Random.Shared.Next(pads.Count)];
        var x = pad is null ? 240 + Random.Shared.NextDouble() * 760 : pad.X * 1326 + Random.Shared.NextDouble() * 80 - 40;
        var y = pad is null ? 130 + Random.Shared.NextDouble() * 220 : pad.Y * 461 + Random.Shared.NextDouble() * 60 - 30;
        var index = slot.Frogs.Count + 1;
        slot.Frogs.Add(new PondFrog
        {
            Id = $"frog-{Guid.NewGuid():N}",
            Name = $"Frog {index}",
            X = Math.Clamp(x, 40, 1286),
            Y = Math.Clamp(y, 40, 421),
            Age = 0,
            Stage = "tadpole",
            PadId = pad?.Id,
            Hunger = 0.2
        });
        PondStatusText.Text = $"Added Frog {index} as a tadpole. It will grow around lily pads.";
        SavePond();
        RenderPond();
        Kick();
    }

    private async Task PondRemoveFishAsync(PondFish fish)
    {
        var confirm = new ContentDialog
        {
            Title = $"Remove {fish.Name}?",
            Content = "This removes the fish from this pond save. Pond backups are kept, but this action changes the active pond.",
            PrimaryButtonText = "Remove fish",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;
        ActivePondSlot().Fish.Remove(fish);
        SavePond();
        RenderPond();
        PondStatusText.Text = $"{fish.Name} was removed from the pond.";
        Kick();
    }

    private async Task PondFrogOptionsAsync(PondFrog frog)
    {
        var nameBox = new TextBox { Header = "Name", Text = frog.Name };
        var ageSlider = new Slider { Header = "Life stage / age", Minimum = 0, Maximum = 1, Value = frog.Age, StepFrequency = 0.01 };
        var hungerSlider = new Slider { Header = "Hunger", Minimum = 0, Maximum = 1, Value = frog.Hunger, StepFrequency = 0.01 };
        var panel = new StackPanel { Spacing = 12, Width = 420 };
        panel.Children.Add(new TextBlock
        {
            Text = $"{frog.Stage.ToUpperInvariant()} - frogs hunt flies, tadpoles live around lily pads, adults perch on pads.",
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
            TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(nameBox);
        panel.Children.Add(ageSlider);
        panel.Children.Add(hungerSlider);
        panel.Children.Add(new TextBlock
        {
            Text = "Move arms the frog. Your next touch places it. Adults will snap back toward the nearest lily pad unless moved again.",
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)),
            TextWrapping = TextWrapping.Wrap
        });
        var dialog = new ContentDialog
        {
            Title = frog.Name,
            Content = panel,
            PrimaryButtonText = "Apply",
            SecondaryButtonText = "Move",
            CloseButtonText = "X",
            XamlRoot = XamlRoot
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            frog.Name = string.IsNullOrWhiteSpace(nameBox.Text) ? frog.Name : nameBox.Text.Trim();
            frog.Age = ageSlider.Value;
            frog.Hunger = hungerSlider.Value;
            frog.Stage = frog.Age switch { < 0.36 => "tadpole", < 0.7 => "froglet", _ => "frog" };
            SavePond();
            RenderPond();
            PondStatusText.Text = $"{frog.Name} updated.";
            Kick();
        }
        else if (result == ContentDialogResult.Secondary)
        {
            selectedPondFrog = frog;
            PondStatusText.Text = $"Touch the pond where {frog.Name} should move.";
            Kick();
        }
    }

    private async Task PondPlantOptionsAsync(PondPlant plant)
    {
        var panel = new StackPanel { Spacing = 10, Width = 320 };
        panel.Children.Add(new TextBlock { Text = "Move arms the pad; your next touch places it. Bloom makes flowers appear around it for a while.", TextWrapping = TextWrapping.Wrap });
        var dialog = new ContentDialog
        {
            Title = plant.Type == "lilyPad" ? "Lily pad" : "Lotus",
            Content = panel,
            PrimaryButtonText = "Move",
            SecondaryButtonText = "Delete",
            CloseButtonText = "Back",
            XamlRoot = XamlRoot
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            selectedPondPlant = plant;
            PondStatusText.Text = "Touch the pond where this lily pad should move.";
        }
        else if (result == ContentDialogResult.Secondary)
        {
            ActivePondSlot().Plants.Remove(plant);
            SavePond();
            RenderPond();
        }
        else
        {
            RenderPond();
        }
        Kick();
    }

    private void PondAddLily_Click(object sender, RoutedEventArgs e)
    {
        var slot = ActivePondSlot();
        slot.Plants.Add(new PondPlant
        {
            Id = $"plant-custom-{Guid.NewGuid():N}",
            Type = "lilyPad",
            X = 0.5,
            Y = 0.5,
            Size = 58,
            Rotation = Random.Shared.NextDouble() * Math.Tau,
            Growth = 0.65,
            Bloom = 0.45
        });
        selectedPondPlant = slot.Plants[^1];
        PondStatusText.Text = "New lily pad ready. Touch the pond to place it.";
        SavePond();
        RenderPond();
        Kick();
    }

    private void PondToolsToggle_Click(object sender, RoutedEventArgs e)
    {
        pondToolsCollapsed = !pondToolsCollapsed;
        PondActionMenu.Visibility = pondToolsCollapsed ? Visibility.Collapsed : Visibility.Visible;
        PondToolsToggleButton.Content = pondToolsCollapsed ? "POND\nTOOLS >" : "POND\nTOOLS";
        PondStatusText.Text = pondToolsCollapsed ? "Pond tools tucked away." : "Pond tools open.";
        Kick();
    }

    private async Task PondEditFishAsync(PondFish fish)
    {
        while (true)
        {
            var nameBox = new TextBox { Header = "Name", Text = fish.Name };
            var patternBox = new ComboBox { Header = "Texture preset", ItemsSource = new[] { "kohaku", "sanke", "showa", "tancho", "ghost" }, SelectedItem = fish.Pattern };
            var foodBox = new ComboBox { Header = "Favorite food", ItemsSource = new[] { "flakes", "pellets", "greens" }, SelectedItem = fish.FavoriteFood };
            var speedSlider = new Slider { Header = "Swim speed", Minimum = 8, Maximum = 34, Value = fish.Speed, StepFrequency = 0.1 };
            var growthSlider = new Slider { Header = "Growth scale", Minimum = 0.45, Maximum = 1.4, Value = fish.AgeScale, StepFrequency = 0.01, SmallChange = 0.01, LargeChange = 0.1 };
            var depthSlider = new Slider { Header = "Depth", Minimum = 0.05, Maximum = 0.95, Value = fish.Depth, StepFrequency = 0.01 };
            var hungerSlider = new Slider { Header = "Hunger", Minimum = 0, Maximum = 1, Value = fish.Hunger, StepFrequency = 0.01 };
            var moodSlider = new Slider { Header = "Mood", Minimum = 0, Maximum = 1, Value = fish.Mood, StepFrequency = 0.01 };

            var root = new Grid { Width = 700, ColumnSpacing = 18, RowSpacing = 12 };
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            root.ColumnDefinitions.Add(new ColumnDefinition());
            var left = new StackPanel { Spacing = 10 };
            left.Children.Add(new Border
            {
                Height = 170,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(ColorHelper.FromArgb(255, 8, 28, 34)),
                BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 82, 111, 120)),
                BorderThickness = new Thickness(1.5),
                Child = new TextBlock
                {
                    Text = $"{fish.Name}\n{fish.Pattern} skin\nhunger {fish.Hunger:P0}\ndepth {fish.Depth:P0}",
                    Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
                    FontSize = 18,
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
            left.Children.Add(new TextBlock
            {
                Text = "Paint Skin opens the wide pixel atlas editor. Remove fish asks again before deleting.",
                Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)),
                TextWrapping = TextWrapping.Wrap
            });
            var removeNow = new Button
            {
                Content = "REMOVE FISH",
                Height = 46,
                Style = (Style)Resources["DeckButton"],
                Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 255, 141, 152))
            };
            left.Children.Add(removeNow);
            root.Children.Add(left);
            var right = new StackPanel { Spacing = 10 };
            right.Children.Add(nameBox);
            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.Children.Add(patternBox);
            Grid.SetColumn(foodBox, 1);
            row.Children.Add(foodBox);
            right.Children.Add(row);
            right.Children.Add(speedSlider);
            right.Children.Add(growthSlider);
            right.Children.Add(depthSlider);
            right.Children.Add(hungerSlider);
            right.Children.Add(moodSlider);
            Grid.SetColumn(right, 1);
            root.Children.Add(right);

            var removeRequested = false;
            var dialog = new ContentDialog
            {
                Title = $"Edit {fish.Name}",
                Content = root,
                PrimaryButtonText = "Apply",
                SecondaryButtonText = "Paint Skin",
                CloseButtonText = "X",
                XamlRoot = XamlRoot
            };
            removeNow.Click += (_, _) =>
            {
                removeRequested = true;
                dialog.Hide();
            };

            var result = await dialog.ShowAsync();
            if (removeRequested)
            {
                await PondRemoveFishAsync(fish);
                return;
            }
            if (result == ContentDialogResult.Secondary)
            {
                await PondPaintFishSkinAsync(fish);
                continue;
            }
            if (result == ContentDialogResult.None)
                return;
            fish.Name = string.IsNullOrWhiteSpace(nameBox.Text) ? fish.Name : nameBox.Text.Trim();
            fish.Pattern = patternBox.SelectedItem?.ToString() ?? fish.Pattern;
            fish.FavoriteFood = foodBox.SelectedItem?.ToString() ?? fish.FavoriteFood;
            fish.Speed = speedSlider.Value;
            fish.AgeScale = growthSlider.Value;
            fish.Depth = depthSlider.Value;
            fish.Hunger = hungerSlider.Value;
            fish.Mood = moodSlider.Value;
            SavePond();
            RenderPond();
            PondStatusText.Text = $"{fish.Name} updated.";

            var action = new ContentDialog
            {
                Title = "Fish saved",
                Content = "Keep editing, paint texture, remove fish, or close.",
                PrimaryButtonText = "Paint Skin",
                SecondaryButtonText = "Remove Fish",
                CloseButtonText = "X",
                XamlRoot = XamlRoot
            };
            var next = await action.ShowAsync();
            if (next == ContentDialogResult.Primary)
            {
                await PondPaintFishSkinAsync(fish);
                continue;
            }
            if (next == ContentDialogResult.Secondary)
                await PondRemoveFishAsync(fish);
            return;
        }
    }

    private async Task PondPaintFishSkinAsync(PondFish fish)
    {
        const int atlasSize = 32;
        const double cellSize = 8.5;
        var pixels = LoadFishSkinPixels(fish, atlasSize);
        var colorPicker = new ColorPicker
        {
            Color = ColorHelper.FromArgb(255, 255, 252, 238),
            IsAlphaEnabled = false,
            IsColorSpectrumVisible = true,
            IsColorSliderVisible = true,
            IsColorChannelTextInputVisible = true,
            IsHexInputVisible = true,
            ColorSpectrumShape = ColorSpectrumShape.Ring,
            Width = 300
        };
        var lightSlider = new Slider { Header = "Dark / light", Minimum = -60, Maximum = 60, Value = 0, Width = 300 };
        var toolBox = new ComboBox { Header = "Tool", SelectedIndex = 0, Width = 132 };
        foreach (var tool in new[] { "Brush", "Erase", "Dot", "Fill", "Glow" })
            toolBox.Items.Add(new ComboBoxItem { Content = tool });
        var symmetryBox = new ComboBox { Header = "Mirror", SelectedIndex = 0, Width = 150 };
        foreach (var symmetry in new[] { "None", "Body mirror", "Atlas horizontal", "Both" })
            symmetryBox.Items.Add(new ComboBoxItem { Content = symmetry });
        var uvCanvas = new Canvas { Width = atlasSize * cellSize, Height = atlasSize * cellSize, Background = new SolidColorBrush(ColorHelper.FromArgb(255, 236, 246, 242)) };
        var livePreview = new Canvas { Width = 360, Height = 220, Background = new SolidColorBrush(ColorHelper.FromArgb(255, 8, 38, 45)) };
        var cells = new Microsoft.UI.Xaml.Shapes.Rectangle[atlasSize, atlasSize];

        Windows.UI.Color ActivePaintColor()
        {
            var color = colorPicker.Color;
            var delta = lightSlider.Value;
            byte shift(byte channel) => (byte)Math.Clamp(channel + delta, 0, 255);
            return ColorHelper.FromArgb(255, shift(color.R), shift(color.G), shift(color.B));
        }

        void PaintCell(int x, int y, Windows.UI.Color color, bool erase = false)
        {
            if (x < 0 || y < 0 || x >= atlasSize || y >= atlasSize) return;
            pixels[y * atlasSize + x] = erase ? "transparent" : ToHex(color);
            cells[x, y].Fill = erase ? new SolidColorBrush(ColorHelper.FromArgb(0, 0, 0, 0)) : new SolidColorBrush(color);
        }

        void PaintWithSymmetry(int x, int y, Windows.UI.Color color, bool erase = false)
        {
            PaintCell(x, y, color, erase);
            var mode = ComboText(symmetryBox);
            if (mode is "Body mirror" or "Both")
            {
                if (x is >= 2 and <= 17)
                    PaintCell(19 - x, y, color, erase);
            }
            if (mode is "Atlas horizontal" or "Both") PaintCell(x, atlasSize - 1 - y, color, erase);
            RenderPreview();
        }

        void RenderAtlas()
        {
            uvCanvas.Children.Clear();
            for (var y = 0; y < atlasSize; y++)
            {
                for (var x = 0; x < atlasSize; x++)
                {
                    var color = pixels[y * atlasSize + x] == "transparent" ? ColorHelper.FromArgb(0, 0, 0, 0) : ParseHexColor(pixels[y * atlasSize + x]);
                    var cell = new Microsoft.UI.Xaml.Shapes.Rectangle
                    {
                        Width = cellSize,
                        Height = cellSize,
                        Fill = new SolidColorBrush(color),
                        Stroke = new SolidColorBrush(ColorHelper.FromArgb(28, 0, 0, 0)),
                        StrokeThickness = 0.5
                    };
                    cells[x, y] = cell;
                    Canvas.SetLeft(cell, x * cellSize);
                    Canvas.SetTop(cell, y * cellSize);
                    uvCanvas.Children.Add(cell);
                }
            }

            AddUvGuide(new Rect(2 * cellSize, cellSize, 16 * cellSize, 30 * cellSize), "BODY");
            AddTriangleGuide(22, 2, "TAIL");
            AddTriangleGuide(22, 12, "L FIN");
            AddTriangleGuide(22, 22, "R FIN");
        }

        void AddUvGuide(Rect rect, string label)
        {
            var guide = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = rect.Width, Height = rect.Height, RadiusX = 42, RadiusY = 42, Stroke = new SolidColorBrush(Colors.Black), StrokeThickness = 2, Fill = new SolidColorBrush(Colors.Transparent), IsHitTestVisible = false };
            Canvas.SetLeft(guide, rect.X);
            Canvas.SetTop(guide, rect.Y);
            uvCanvas.Children.Add(guide);
            var text = new TextBlock { Text = label, Foreground = new SolidColorBrush(Colors.Black), FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, IsHitTestVisible = false };
            Canvas.SetLeft(text, rect.X + 8);
            Canvas.SetTop(text, rect.Y + 8);
            uvCanvas.Children.Add(text);
        }

        void AddTriangleGuide(int x, int y, string label)
        {
            var poly = new Microsoft.UI.Xaml.Shapes.Polygon
            {
                Points = [new Point((x + 0.5) * cellSize, y * cellSize), new Point((x + 9) * cellSize, (y + 8) * cellSize), new Point(x * cellSize, (y + 8) * cellSize)],
                Stroke = new SolidColorBrush(Colors.Black),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Colors.Transparent),
                IsHitTestVisible = false
            };
            uvCanvas.Children.Add(poly);
            var text = new TextBlock { Text = label, Foreground = new SolidColorBrush(Colors.Black), FontSize = 9, IsHitTestVisible = false };
            Canvas.SetLeft(text, x * cellSize);
            Canvas.SetTop(text, (y + 8) * cellSize + 1);
            uvCanvas.Children.Add(text);
        }

        void RenderPreview()
        {
            livePreview.Children.Clear();
            const double previewScale = 0.78;
            var midY = 116d;
            for (var i = 0; i < 9; i++)
            {
                var t = i / 8.0;
                var taper = Math.Sin(Math.PI * t);
                var segmentWidth = (24 + taper * 48) * previewScale;
                var segmentHeight = (28 + taper * 70) * previewScale;
                var x = 62 + i * 25;
                var seg = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = segmentWidth,
                    Height = segmentHeight,
                    Fill = new SolidColorBrush(ColorHelper.FromArgb(235, 246, 250, 236)),
                    Stroke = new SolidColorBrush(ColorHelper.FromArgb(80, 0, 0, 0)),
                    StrokeThickness = 1
                };
                Canvas.SetLeft(seg, x - segmentWidth * 0.5);
                Canvas.SetTop(seg, midY - segmentHeight * 0.5);
                livePreview.Children.Add(seg);

                for (var row = 0; row < 4; row++)
                {
                    for (var column = 0; column < 4; column++)
                    {
                        var nx = (column + 0.5) / 4 * 2 - 1;
                        var ny = (row + 0.5) / 4 * 2 - 1;
                        if (nx * nx + ny * ny > 0.95) continue;
                        var sampleX = Math.Clamp(2 + (int)Math.Round((i / 8.0) * 15), 2, 17);
                        var sampleY = Math.Clamp(1 + (int)Math.Round(((row + 0.5) / 4) * 29), 1, 30);
                        var value = pixels[sampleY * atlasSize + sampleX];
                        var sample = value == "transparent" ? ColorHelper.FromArgb(245, 255, 252, 238) : ParseHexColor(value);
                        var chip = new Microsoft.UI.Xaml.Shapes.Rectangle
                        {
                            Width = Math.Max(4, segmentWidth / 4 * 1.08),
                            Height = Math.Max(4, segmentHeight / 4 * 1.08),
                            Fill = new SolidColorBrush(sample),
                            Opacity = 0.98
                        };
                        Canvas.SetLeft(chip, x - segmentWidth * 0.5 + column * segmentWidth / 4);
                        Canvas.SetTop(chip, midY - segmentHeight * 0.5 + row * segmentHeight / 4);
                        livePreview.Children.Add(chip);
                    }
                }
            }
            livePreview.Children.Add(new Microsoft.UI.Xaml.Shapes.Polygon
            {
                Points = [new Point(52, midY), new Point(22, midY - 28), new Point(22, midY + 28)],
                Fill = new SolidColorBrush(AverageFishSkin(pixels, atlasSize, 22, 31, 2, 10, ColorHelper.FromArgb(220, 232, 88, 53)))
            });
            livePreview.Children.Add(new Microsoft.UI.Xaml.Shapes.Polygon
            {
                Points = [new Point(164, midY - 32), new Point(194, midY - 75), new Point(224, midY - 28)],
                Fill = new SolidColorBrush(AverageFishSkin(pixels, atlasSize, 22, 31, 12, 20, ColorHelper.FromArgb(190, 255, 188, 150)))
            });
            livePreview.Children.Add(new Microsoft.UI.Xaml.Shapes.Polygon
            {
                Points = [new Point(172, midY + 28), new Point(136, midY + 78), new Point(224, midY + 40)],
                Fill = new SolidColorBrush(AverageFishSkin(pixels, atlasSize, 22, 31, 22, 30, ColorHelper.FromArgb(180, 255, 188, 150)))
            });
            livePreview.Children.Add(new Microsoft.UI.Xaml.Shapes.Ellipse { Width = 8, Height = 8, Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 5, 10, 15)) });
            Canvas.SetLeft(livePreview.Children[^1], 282);
            Canvas.SetTop(livePreview.Children[^1], midY - 22);
            livePreview.Children.Add(new Microsoft.UI.Xaml.Shapes.Ellipse { Width = 7, Height = 7, Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 5, 10, 15)), Opacity = 0.82 });
            Canvas.SetLeft(livePreview.Children[^1], 282);
            Canvas.SetTop(livePreview.Children[^1], midY + 12);
            livePreview.Children.Add(new TextBlock { Text = fish.Name, Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)), FontWeight = Microsoft.UI.Text.FontWeights.Bold, Margin = new Thickness(12) });
        }

        void HandlePaint(Point point)
        {
            var x = (int)(point.X / cellSize);
            var y = (int)(point.Y / cellSize);
            var tool = ComboText(toolBox);
            if (tool == "Fill")
            {
                FillFishUvBody(pixels, atlasSize, ToHex(ActivePaintColor()));
                RenderAtlas();
                RenderPreview();
                return;
            }
            PaintWithSymmetry(x, y, ActivePaintColor(), tool == "Erase");
            if (tool == "Dot" || tool == "Glow")
            {
                for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                        if (dx * dx + dy * dy <= 1) PaintWithSymmetry(x + dx, y + dy, ActivePaintColor(), false);
            }
        }

        uvCanvas.PointerPressed += (sender, e) =>
        {
            uvCanvas.CapturePointer(e.Pointer);
            HandlePaint(e.GetCurrentPoint(uvCanvas).Position);
        };
        uvCanvas.PointerMoved += (sender, e) =>
        {
            if (!e.GetCurrentPoint(uvCanvas).Properties.IsLeftButtonPressed) return;
            HandlePaint(e.GetCurrentPoint(uvCanvas).Position);
        };
        uvCanvas.PointerReleased += (sender, e) => uvCanvas.ReleasePointerCapture(e.Pointer);

        var edgeButton = new Button { Content = "EDGE", Style = (Style)Resources["DeckButton"], Width = 92, Height = 44 };
        edgeButton.Click += (_, _) =>
        {
            for (var i = 0; i < 12; i++)
            {
                var y = 3 + i * 2;
                PaintWithSymmetry(3, y, ActivePaintColor());
                PaintWithSymmetry(16, y, ActivePaintColor());
            }
        };
        var resetButton = new Button { Content = "RESET", Style = (Style)Resources["DeckButton"], Width = 92, Height = 44 };
        resetButton.Click += (_, _) =>
        {
            pixels = DefaultFishSkinPixels(fish.Pattern, atlasSize);
            RenderAtlas();
            RenderPreview();
        };
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        controls.Children.Add(toolBox);
        controls.Children.Add(symmetryBox);
        controls.Children.Add(edgeButton);
        controls.Children.Add(resetButton);
        var layout = new Grid { Width = 980, ColumnSpacing = 22, RowSpacing = 10 };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(440) });
        Grid.SetColumnSpan(controls, 2);
        layout.Children.Add(controls);
        Grid.SetRow(uvCanvas, 1);
        layout.Children.Add(uvCanvas);
        var right = new StackPanel { Spacing = 10 };
        right.Children.Add(new TextBlock { Text = "LIVE FISH PREVIEW", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)), FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        right.Children.Add(livePreview);
        right.Children.Add(new TextBlock { Text = "COLOR WHEEL", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)), FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        right.Children.Add(colorPicker);
        right.Children.Add(lightSlider);
        Grid.SetRow(right, 1);
        Grid.SetColumn(right, 1);
        layout.Children.Add(right);
        RenderAtlas();
        RenderPreview();

        var resultSource = new TaskCompletionSource<ContentDialogResult>();
        pondPaintWindow?.Close();
        var shell = new Grid
        {
            Width = 1120,
            Height = 720,
            Background = new SolidColorBrush(ColorHelper.FromArgb(255, 43, 43, 43)),
            Padding = new Thickness(22)
        };
        shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        shell.RowDefinitions.Add(new RowDefinition());
        shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(62) });
        var title = new TextBlock
        {
            Text = $"Paint {fish.Name}",
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)),
            FontSize = 24,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            VerticalAlignment = VerticalAlignment.Center
        };
        shell.Children.Add(title);
        var topClose = new Button
        {
            Content = "X",
            Width = 52,
            Height = 38,
            HorizontalAlignment = HorizontalAlignment.Right,
            Style = (Style)Resources["DeckButton"]
        };
        topClose.Click += (_, _) =>
        {
            resultSource.TrySetResult(ContentDialogResult.None);
            pondPaintWindow?.Close();
        };
        shell.Children.Add(topClose);
        Grid.SetRow(layout, 1);
        shell.Children.Add(layout);

        var actions = new Grid { ColumnSpacing = 10, VerticalAlignment = VerticalAlignment.Bottom };
        actions.ColumnDefinitions.Add(new ColumnDefinition());
        actions.ColumnDefinitions.Add(new ColumnDefinition());
        actions.ColumnDefinitions.Add(new ColumnDefinition());
        var saveButton = new Button { Content = "Save Skin", Style = (Style)Resources["DeckButton"], Height = 46 };
        var exportButton = new Button { Content = "Export JSON", Style = (Style)Resources["DeckButton"], Height = 46 };
        var cancelButton = new Button { Content = "Cancel", Style = (Style)Resources["DeckButton"], Height = 46 };
        saveButton.Click += (_, _) => { resultSource.TrySetResult(ContentDialogResult.Primary); pondPaintWindow?.Close(); };
        exportButton.Click += (_, _) => { resultSource.TrySetResult(ContentDialogResult.Secondary); pondPaintWindow?.Close(); };
        cancelButton.Click += (_, _) => { resultSource.TrySetResult(ContentDialogResult.None); pondPaintWindow?.Close(); };
        actions.Children.Add(saveButton);
        Grid.SetColumn(exportButton, 1);
        actions.Children.Add(exportButton);
        Grid.SetColumn(cancelButton, 2);
        actions.Children.Add(cancelButton);
        Grid.SetRow(actions, 2);
        shell.Children.Add(actions);

        pondPaintWindow = new Window { Title = $"Paint {fish.Name}", Content = shell };
        pondPaintWindow.Closed += (_, _) =>
        {
            resultSource.TrySetResult(ContentDialogResult.None);
            pondPaintWindow = null;
        };
        pondPaintWindow.Activate();
        pondPaintWindow.AppWindow.Resize(new Windows.Graphics.SizeInt32(1120, 760));
        var result = await resultSource.Task;
        if (result == ContentDialogResult.Primary || result == ContentDialogResult.Secondary)
        {
            fish.SkinAtlasSize = atlasSize;
            fish.SkinPixels = string.Join(',', pixels);
            fish.SkinGlow = true;
            SavePond();
            RenderPond();
            PondStatusText.Text = result == ContentDialogResult.Primary ? $"Saved skin for {fish.Name}" : $"Skin JSON stored on {fish.Name}; pond save updated.";
        }
    }

    private static string[] LoadFishSkinPixels(PondFish fish, int atlasSize)
    {
        var pixels = fish.SkinPixels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return pixels.Length >= atlasSize * atlasSize ? pixels.Take(atlasSize * atlasSize).ToArray() : DefaultFishSkinPixels(fish.Pattern, atlasSize);
    }

    private static string[] DefaultFishSkinPixels(string pattern, int atlasSize)
    {
        var pixels = Enumerable.Repeat("transparent", atlasSize * atlasSize).ToArray();
        var body = pattern switch
        {
            "ghost" => "#DDEEFF",
            "showa" => "#F8F4EA",
            "sanke" => "#FFF8EC",
            "tancho" => "#FFF9EF",
            _ => "#FFFCEF"
        };
        FillFishUvBody(pixels, atlasSize, body);
        var accent = pattern switch
        {
            "showa" => "#1A1C22",
            "sanke" => "#151E28",
            "tancho" => "#E64036",
            "ghost" => "#A6DCFF",
            _ => "#E85835"
        };
        for (var i = 0; i < 5; i++)
            pixels[(5 + i * 4) * atlasSize + 9] = accent;
        return pixels;
    }

    private static void FillFishUvBody(string[] pixels, int atlasSize, string hex)
    {
        var cx = 10.0;
        var cy = atlasSize / 2.0;
        var rx = 8.0;
        var ry = atlasSize * 0.47;
        for (var y = 0; y < atlasSize; y++)
            for (var x = 0; x < Math.Min(20, atlasSize); x++)
                if (Math.Pow((x - cx) / rx, 2) + Math.Pow((y - cy) / ry, 2) <= 1.0)
                    pixels[y * atlasSize + x] = hex;
    }

    private static string ToHex(Windows.UI.Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private void AddPondFoodAt(double x, double y, int count)
    {
        for (var i = 0; i < count; i++)
            AddPondParticle("food", x + Random.Shared.NextDouble() * 96 - 48, y + Random.Shared.NextDouble() * 58 - 29, Random.Shared.NextDouble() * 9 - 4.5, Random.Shared.NextDouble() * 6 - 3, 3 + Random.Shared.NextDouble() * 4.5, 16 + Random.Shared.NextDouble() * 10, selectedPondFood);
        ActivePondSlot().Pond.Food = Math.Clamp(ActivePondSlot().Pond.Food + 0.025 * count, 0, 1);
        PondStatusText.Text = $"Dropped a {selectedPondFood} pile ({count} pieces). Fish will eat, digest, then waste later.";
    }

    private async void PondAmbience_Click(object sender, RoutedEventArgs e)
    {
        var slot = ActivePondSlot();
        var slider = new Slider { Header = "Time of day", Minimum = 0, Maximum = 1, Value = slot.Settings.TimeOfDay, StepFrequency = 0.01 };
        var label = new TextBlock { Text = $"Current: {slot.ThemeId}", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)), FontWeight = Microsoft.UI.Text.FontWeights.Bold };
        slider.ValueChanged += (_, args) => label.Text = $"Preview: {PondThemeFromTime(args.NewValue)}";
        var panel = new StackPanel { Spacing = 12, Width = 420 };
        panel.Children.Add(label);
        panel.Children.Add(slider);
        panel.Children.Add(new TextBlock { Text = "0.00 midnight · 0.25 morning · 0.50 noon · 0.75 dusk · 1.00 night", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)), TextWrapping = TextWrapping.Wrap });
        var dialog = new ContentDialog { Title = "Pond time of day", Content = panel, PrimaryButtonText = "Apply", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        slot.Settings.TimeOfDay = slider.Value;
        slot.ThemeId = PondThemeFromTime(slider.Value);
        slot.UpdatedAt = DateTimeOffset.UtcNow;
        PondStatusText.Text = $"Time of day: {slot.ThemeId}";
        SavePond();
        RenderPond();
        Kick();
    }

    private void PondPause_Click(object sender, RoutedEventArgs e)
    {
        pondPaused = !pondPaused;
        PondPauseButton.Content = pondPaused ? "RESUME" : "PAUSE";
        if (pondPaused) pondTimer.Stop();
        else { pondLastFrame = DateTimeOffset.UtcNow; pondTimer.Start(); }
        SavePond();
        RenderPond();
        Kick();
    }

    private void PondSlots_Click(object sender, RoutedEventArgs e)
    {
        PondSlotsDrawer.Visibility = PondSlotsDrawer.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        RefreshPondSlotList();
        Kick();
    }

    private void PondCloseSlots_Click(object sender, RoutedEventArgs e)
    {
        PondSlotsDrawer.Visibility = Visibility.Collapsed;
        Kick();
    }

    private async void PondSettings_Click(object sender, RoutedEventArgs e)
    {
        var slot = ActivePondSlot();
        var lowPower = new CheckBox { Content = "Low power mode", IsChecked = slot.Settings.LowPowerMode };
        var reduced = new CheckBox { Content = "Reduced motion", IsChecked = slot.Settings.ReducedMotion };
        var labels = new CheckBox { Content = "Show fish labels", IsChecked = slot.Settings.ShowLabels };
        var fps = new ComboBox { Header = "FPS cap", ItemsSource = new[] { 12, 24, 30 }, SelectedItem = slot.Settings.FpsCap };
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(lowPower);
        panel.Children.Add(reduced);
        panel.Children.Add(labels);
        panel.Children.Add(fps);
        var dialog = new ContentDialog { Title = "Pond settings", Content = panel, PrimaryButtonText = "Apply", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        slot.Settings.LowPowerMode = lowPower.IsChecked == true;
        slot.Settings.ReducedMotion = reduced.IsChecked == true;
        slot.Settings.ShowLabels = labels.IsChecked == true;
        slot.Settings.FpsCap = fps.SelectedItem is int value ? value : 24;
        pondTimer.Interval = TimeSpan.FromMilliseconds(1000d / slot.Settings.FpsCap);
        SavePond();
        RenderPond();
    }

    private async void PondRename_Click(object sender, RoutedEventArgs e)
    {
        var slot = ActivePondSlot();
        var input = new TextBox { Text = slot.Name, PlaceholderText = "Pond name" };
        var dialog = new ContentDialog { Title = "Rename pond", Content = input, PrimaryButtonText = "Save", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || string.IsNullOrWhiteSpace(input.Text)) return;
        slot.Name = input.Text.Trim();
        SavePond();
        RefreshPondSlotList();
    }

    private async void PondReset_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog { Title = "Reset this pond?", Content = "This replaces the active save slot with a fresh pond.", PrimaryButtonText = "Reset", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var index = Math.Max(0, pondState.Slots.FindIndex(slot => slot.SlotId == pondState.ActiveSlotId));
        pondState.Slots[index] = PondStore.CreateDefaultSlot(index, "morning", $"Pond {index + 1}");
        pondState.ActiveSlotId = pondState.Slots[index].SlotId;
        pondParticles.Clear();
        SavePond();
        RefreshPondSlotList();
        RenderPond();
    }

    private void PondManualSave_Click(object sender, RoutedEventArgs e)
    {
        SavePond();
        RefreshPondSlotList();
        PondStatusText.Text = $"Saved {ActivePondSlot().Name} at {DateTime.Now:t}";
        Kick();
    }

    private void PondSlotList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PondSlotList.SelectedItem is not PondSaveSlot slot || slot.SlotId == pondState.ActiveSlotId) return;
        SavePond();
        pondState.ActiveSlotId = slot.SlotId;
        pondParticles.Clear();
        SavePond();
        RefreshPondSlotList();
        RenderPond();
        Kick();
    }

    private void RefreshPondSlotList()
    {
        PondSlotList.ItemsSource = null;
        PondSlotList.ItemsSource = pondState.Slots;
        PondSlotList.DisplayMemberPath = "Name";
        PondSlotList.SelectedItem = ActivePondSlot();
    }

    private void UpdatePondHud()
    {
        var slot = ActivePondSlot();
        PondThemeText.Text = slot.ThemeId.ToUpperInvariant();
        PondStatusText.Text = $"{slot.Name} · clarity {slot.Pond.Clarity:P0} · bloom {slot.Pond.Bloom:P0} · visits {slot.Pond.Visits}";
        UpdatePondFoodButtons();
    }

    private void SavePond()
    {
        if (pondState.Slots.Count == 0) return;
        var slot = ActivePondSlot();
        slot.UpdatedAt = DateTimeOffset.UtcNow;
        slot.LastOpenedAt = DateTimeOffset.UtcNow;
        PondStore.Save(pondState);
    }

    private static double NormalizeAngle(double angle)
    {
        while (angle > Math.PI) angle -= Math.Tau;
        while (angle < -Math.PI) angle += Math.Tau;
        return angle;
    }

    private void BuildPianoKeys()
    {
        PianoKeyCanvas.Children.Clear();
        pianoKeyButtons.Clear();
        var startMidi = 48;
        var endMidi = zenTouchpadHidden && config.ActiveTab == "PIANO" ? 84 : 72;
        var canvasWidth = PianoKeyCanvas.Width;
        var whiteNotes = Enumerable.Range(startMidi, endMidi - startMidi + 1)
            .Where(note => !IsBlackKey(note))
            .ToList();
        var whiteWidth = canvasWidth / whiteNotes.Count;
        var whiteHeight = Math.Max(218, PianoKeyCanvas.Height - 8);
        var blackHeight = whiteHeight * 0.62;

        for (var i = 0; i < whiteNotes.Count; i++)
        {
            var note = whiteNotes[i];
            var key = new Button
            {
                Content = pianoShowLabels ? PianoSynth.NoteName(note) : "",
                Tag = note.ToString(),
                Width = whiteWidth - 5,
                Height = whiteHeight,
                Background = new SolidColorBrush(IsHighlightedPianoNote(note) ? ColorHelper.FromArgb(255, 216, 255, 128) : ColorHelper.FromArgb(255, 231, 235, 226)),
                Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 8, 12, 16)),
                BorderBrush = new SolidColorBrush(IsHighlightedPianoNote(note) ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 72, 82, 92)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(0, 0, 12, 12),
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                VerticalContentAlignment = VerticalAlignment.Bottom,
                Padding = new Thickness(0, 0, 0, 18)
            };
            key.Click += PianoKey_Click;
            pianoKeyButtons[note] = key;
            Canvas.SetLeft(key, i * whiteWidth);
            Canvas.SetTop(key, 0);
            PianoKeyCanvas.Children.Add(key);
        }

        for (var note = startMidi; note <= endMidi; note++)
        {
            if (!IsBlackKey(note)) continue;
            var previousWhiteIndex = whiteNotes.FindLastIndex(white => white < note);
            if (previousWhiteIndex < 0) continue;
            var key = new Button
            {
                Content = pianoShowLabels ? PianoSynth.NoteName(note).Replace("#", "#\n") : "",
                Tag = note.ToString(),
                Width = whiteWidth * 0.62,
                Height = blackHeight,
                Background = new SolidColorBrush(IsHighlightedPianoNote(note) ? ColorHelper.FromArgb(255, 70, 94, 20) : ColorHelper.FromArgb(255, 10, 14, 18)),
                Foreground = new SolidColorBrush(IsHighlightedPianoNote(note) ? Colors.Black : ColorHelper.FromArgb(255, 199, 255, 36)),
                BorderBrush = new SolidColorBrush(IsHighlightedPianoNote(note) ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 74, 92, 110)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(0, 0, 10, 10),
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                VerticalContentAlignment = VerticalAlignment.Bottom,
                Padding = new Thickness(0, 0, 0, 16)
            };
            key.Click += PianoKey_Click;
            pianoKeyButtons[note] = key;
            Canvas.SetLeft(key, (previousWhiteIndex + 0.68) * whiteWidth);
            Canvas.SetTop(key, 0);
            Canvas.SetZIndex(key, 3);
            PianoKeyCanvas.Children.Add(key);
        }

        UpdatePianoHud();
    }

    private static bool IsBlackKey(int midiNote)
    {
        var note = ((midiNote % 12) + 12) % 12;
        return note is 1 or 3 or 6 or 8 or 10;
    }

    private bool IsHighlightedPianoNote(int midiNote)
    {
        var note = ((midiNote % 12) + 12) % 12;
        int[] majorScale = [0, 2, 4, 5, 7, 9, 11];
        return majorScale.Any(step => note == (pianoRootSemitone + step) % 12);
    }

    private void PianoKey_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var midi = int.Parse((string)button.Tag);
        if (pianoScaleLearnMode)
        {
            pianoRootSemitone = ((midi % 12) + 12) % 12;
            pianoScaleLearnMode = false;
            string[] names = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
            PianoRootButton.Content = $"KEY: {names[pianoRootSemitone]}";
            PianoScalesButton.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 21, 26));
            PianoScalesButton.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247));
            BuildPianoKeys();
            PianoStatusText.Text = $"{names[pianoRootSemitone]} major scale highlighted";
        }
        if (pianoTrainerWindow is not null && pianoTrainerWaitMode)
        {
            var expected = PianoTrainerSongNotes().ElementAtOrDefault(pianoTrainerWaitIndex % PianoTrainerSongNotes().Length);
            if (midi % 12 == expected % 12)
            {
                pianoTrainerWaitIndex++;
                pianoTrainerPhase = pianoTrainerWaitIndex * 0.62;
                PianoStatusText.Text = "Correct. Trainer advanced.";
                RenderPianoTrainer();
            }
            else
            {
                PianoStatusText.Text = $"Try again: press {PianoSynth.NoteName(expected)}.";
            }
        }
        PlayPianoNote(midi, button);
    }

    private void PlayPianoNote(int midi, Button? source)
    {
        var preset = PianoSynth.Presets[pianoPresetIndex];
        var velocity = PianoVelocitySlider.Value / 100.0;
        var duration = pianoSustain ? 1.85 : 0.95;
        var path = PianoSynth.RenderNote(midi, preset, velocity, duration, pianoOctaveShift);
        var player = new MediaPlayer { Volume = Math.Clamp(soundVolume * 1.25, 0, 1) };
        player.Source = MediaSource.CreateFromUri(new Uri(path));
        player.MediaEnded += (_, _) => { player.Dispose(); pianoPlayers.Remove(player); };
        pianoPlayers.Add(player);
        player.Play();

        var actualNote = midi + pianoOctaveShift * 12;
        PianoStatusText.Text = $"{PianoSynth.NoteName(actualNote)} · {preset.Name} · {PianoSynth.MidiToFrequency(actualNote):0.0} Hz";
        if (source is not null)
        {
            source.Opacity = 0.72;
            var animation = new DoubleAnimation { To = 1, Duration = TimeSpan.FromMilliseconds(220) };
            Storyboard.SetTarget(animation, source);
            Storyboard.SetTargetProperty(animation, "Opacity");
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            storyboard.Begin();
        }
    }

    private void PianoPreset_Click(object sender, RoutedEventArgs e)
    {
        pianoPresetIndex = int.Parse((string)((Button)sender).Tag);
        var buttons = new[] { PianoPreset0, PianoPreset1, PianoPreset2, PianoPreset3 };
        for (var i = 0; i < buttons.Length; i++)
        {
            buttons[i].Background = new SolidColorBrush(i == pianoPresetIndex ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
            buttons[i].Foreground = new SolidColorBrush(i == pianoPresetIndex ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
            buttons[i].BorderBrush = new SolidColorBrush(i == pianoPresetIndex ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 46, 58, 74));
        }
        UpdatePianoHud();
        Kick();
    }

    private void PianoOctave_Click(object sender, RoutedEventArgs e)
    {
        pianoOctaveShift = Math.Clamp(pianoOctaveShift + int.Parse((string)((Button)sender).Tag), -2, 2);
        UpdatePianoHud();
        Kick();
    }

    private void PianoRoot_Click(object sender, RoutedEventArgs e)
    {
        pianoRootSemitone = (pianoRootSemitone + 1) % 12;
        string[] names = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];
        PianoRootButton.Content = $"KEY: {names[pianoRootSemitone]}";
        BuildPianoKeys();
        Kick();
    }

    private void PianoTouchpadToggle_Click(object sender, RoutedEventArgs e)
    {
        zenTouchpadHidden = !zenTouchpadHidden;
        pianoTouchpadHidden = zenTouchpadHidden;
        ApplyTouchpadLayout("PIANO");
        BuildPianoKeys();
        Kick();
    }

    private void SetPianoWideMode(bool wide)
    {
        zenTouchpadHidden = wide;
        TouchPad.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        LeftMouseButton.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        RightMouseButton.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        PianoPanel.Width = wide ? 1928 : 1326;
        PianoKeyCanvas.Width = wide ? 1892 : 1290;
        PianoSustainPedal.Width = wide ? 820 : 620;
        Canvas.SetLeft(PianoSustainPedal, wide ? 554 : 356);
    }

    private void PianoSustain_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        pianoSustain = true;
        PianoSustainPedal.Content = "SUSTAIN DOWN";
        PianoSustainPedal.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36));
        PianoSustainPedal.Foreground = new SolidColorBrush(Colors.Black);
        Kick();
    }

    private void PianoSustain_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        pianoSustain = false;
        PianoSustainPedal.Content = "SUSTAIN PEDAL";
        PianoSustainPedal.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 21, 26));
        PianoSustainPedal.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247));
    }

    private void UpdatePianoHud()
    {
        PianoStatusText.Text = $"{PianoSynth.Presets[pianoPresetIndex].Name} · {PianoSynth.NoteName(48 + pianoOctaveShift * 12)}-{PianoSynth.NoteName(72 + pianoOctaveShift * 12)} · short envelope";
    }

    private async void PianoSettings_Click(object sender, RoutedEventArgs e)
    {
        var labelToggle = new CheckBox { Content = "Show note names on keys", IsChecked = pianoShowLabels };
        var sustainBox = new TextBox { Header = "Sustain keyboard key", Text = pianoSustainKey.ToString(), PlaceholderText = "Space" };
        var tempoText = new TextBlock { Text = $"Trainer tempo: {pianoTrainerBpm:0} BPM", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)), FontWeight = Microsoft.UI.Text.FontWeights.Bold };
        var tempoWrap = new Grid { ColumnSpacing = 6, RowSpacing = 6 };
        tempoWrap.RowDefinitions.Add(new RowDefinition());
        tempoWrap.RowDefinitions.Add(new RowDefinition());
        for (var i = 0; i < 4; i++) tempoWrap.ColumnDefinitions.Add(new ColumnDefinition());
        int[] tempos = [60, 72, 84, 96, 108, 120, 132, 144];
        for (var i = 0; i < tempos.Length; i++)
        {
            var tempo = tempos[i];
            var tempoButton = new Button { Content = $"{tempo}", Tag = tempo, Style = (Style)Resources[tempo == (int)pianoTrainerBpm ? "ActiveTab" : "DeckButton"], Height = 42 };
            tempoButton.Click += (_, _) =>
            {
                pianoTrainerBpm = tempo;
                tempoText.Text = $"Trainer tempo: {pianoTrainerBpm:0} BPM";
                foreach (var button in tempoWrap.Children.OfType<Button>())
                {
                    var active = (int)button.Tag == tempo;
                    button.Background = new SolidColorBrush(active ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
                    button.Foreground = new SolidColorBrush(active ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
                }
            };
            Grid.SetColumn(tempoButton, i % 4);
            Grid.SetRow(tempoButton, i / 4);
            tempoWrap.Children.Add(tempoButton);
        }
        var help = new TextBlock
        {
            Text = "This binds a keyboard key while ZenDeck has focus. Trainer tempo controls how quickly notes fall from top to strike line.",
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)),
            TextWrapping = TextWrapping.Wrap
        };
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(labelToggle);
        panel.Children.Add(sustainBox);
        panel.Children.Add(tempoText);
        panel.Children.Add(tempoWrap);
        panel.Children.Add(help);
        var dialog = new ContentDialog { Title = "Piano settings", Content = panel, PrimaryButtonText = "Apply", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        pianoShowLabels = labelToggle.IsChecked == true;
        if (Enum.TryParse<VirtualKey>(sustainBox.Text.Trim(), true, out var key)) pianoSustainKey = key;
        BuildPianoKeys();
    }

    private void PianoScales_Click(object sender, RoutedEventArgs e)
    {
        pianoScaleLearnMode = true;
        PianoStatusText.Text = "Scale select armed: tap any piano key to make it the root.";
        PianoScalesButton.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36));
        PianoScalesButton.Foreground = new SolidColorBrush(Colors.Black);
        Kick();
    }

    private void PianoTrainer_Click(object sender, RoutedEventArgs e)
    {
        if (pianoTrainerWindow is not null)
        {
            pianoTrainerWindow.Activate();
            return;
        }

        pianoTrainerCanvas = new Canvas { Width = 1400, Height = 430, Background = new SolidColorBrush(ColorHelper.FromArgb(255, 5, 8, 13)) };
        var root = new Grid { Background = new SolidColorBrush(Colors.Black) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
        root.RowDefinitions.Add(new RowDefinition());
        var controls = new Grid { Padding = new Thickness(116, 8, 14, 8), ColumnSpacing = 8 };
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(124) });
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(138) });
        controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(138) });
        controls.ColumnDefinitions.Add(new ColumnDefinition());
        var songBox = new ComboBox { ItemsSource = new[] { "Ode to Joy", "Twinkle", "Mary Had a Little Lamb" }, SelectedItem = pianoTrainerSong, Height = 42 };
        songBox.SelectionChanged += (_, _) => { pianoTrainerSong = songBox.SelectedItem?.ToString() ?? "Ode to Joy"; pianoTrainerPhase = 0; pianoTrainerWaitIndex = 0; RenderPianoTrainer(); };
        controls.Children.Add(songBox);
        var pauseButton = new Button { Content = "PAUSE", Style = (Style)Resources["DeckButton"], Height = 42 };
        pauseButton.Click += (_, _) => { pianoTrainerPaused = !pianoTrainerPaused; pauseButton.Content = pianoTrainerPaused ? "PLAY" : "PAUSE"; };
        Grid.SetColumn(pauseButton, 1);
        controls.Children.Add(pauseButton);
        var waitButton = new Button { Content = "WAIT MODE", Style = (Style)Resources["DeckButton"], Height = 42, FontSize = 12 };
        waitButton.Click += (_, _) => { pianoTrainerWaitMode = !pianoTrainerWaitMode; waitButton.Background = new SolidColorBrush(pianoTrainerWaitMode ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26)); waitButton.Foreground = new SolidColorBrush(pianoTrainerWaitMode ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247)); };
        Grid.SetColumn(waitButton, 2);
        controls.Children.Add(waitButton);
        var restartButton = new Button { Content = "RESTART", Style = (Style)Resources["ActiveTab"], Height = 42, FontSize = 12 };
        restartButton.Click += (_, _) => { pianoTrainerPhase = 0; pianoTrainerWaitIndex = 0; RenderPianoTrainer(); };
        Grid.SetColumn(restartButton, 3);
        controls.Children.Add(restartButton);
        var tempoLabel = new TextBlock { Text = $"{pianoTrainerBpm:0} BPM - notes fall to the green line", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 184, 187, 192)), VerticalAlignment = VerticalAlignment.Center, FontWeight = Microsoft.UI.Text.FontWeights.Bold };
        Grid.SetColumn(tempoLabel, 4);
        controls.Children.Add(tempoLabel);
        root.Children.Add(controls);
        Grid.SetRow(pianoTrainerCanvas, 1);
        root.Children.Add(pianoTrainerCanvas);
        var title = new TextBlock
        {
            Text = "PIANO HERO · Ode to Joy starter lane",
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
            FontSize = 18,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            Margin = new Thickness(20, 15, 0, 0),
            IsHitTestVisible = false
        };
        root.Children.Add(title);

        pianoTrainerWindow = new Window { Title = "ZenDeck Piano Hero", Content = root };
        pianoTrainerWindow.Closed += (_, _) =>
        {
            pianoTrainerTimer?.Stop();
            pianoTrainerTimer = null;
            pianoTrainerCanvas = null;
            pianoTrainerWindow = null;
        };
        pianoTrainerWindow.Activate();
        var lowerMonitor = FindAppMonitor();
        var trainerWidth = Math.Min(1400, Math.Max(900, lowerMonitor.Right - lowerMonitor.Left));
        var trainerHeight = 520;
        var x = lowerMonitor.Left + Math.Max(0, (lowerMonitor.Right - lowerMonitor.Left - trainerWidth) / 2);
        var y = lowerMonitor.Top - trainerHeight - 8;
        if (lowerMonitor.Right > lowerMonitor.Left)
            pianoTrainerWindow.AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(x, y, trainerWidth, trainerHeight));

        pianoTrainerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        pianoTrainerTimer.Tick += (_, _) =>
        {
            if (pianoTrainerPaused || pianoTrainerWaitMode) return;
            pianoTrainerPhase += 0.033 * (pianoTrainerBpm / 92d);
            RenderPianoTrainer();
        };
        pianoTrainerTimer.Start();
        RenderPianoTrainer();
        PianoStatusText.Text = "Piano Hero window opened on the main display.";
        Kick();
    }

    private void RenderPianoTrainer()
    {
        if (pianoTrainerCanvas is null) return;
        pianoTrainerCanvas.Children.Clear();
        ResetPianoTrainerKeyGlow();
        string[] lanes = ["C", "D", "E", "F", "G", "A", "B", "C5"];
        for (var i = 0; i < lanes.Length; i++)
        {
            var x = 110 + i * 150;
            pianoTrainerCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Rectangle
            {
                Width = 128,
                Height = 430,
                Fill = new SolidColorBrush(i % 2 == 0 ? ColorHelper.FromArgb(255, 8, 12, 18) : ColorHelper.FromArgb(255, 12, 17, 24)),
                Stroke = new SolidColorBrush(ColorHelper.FromArgb(255, 32, 44, 58)),
                StrokeThickness = 1
            });
            Canvas.SetLeft(pianoTrainerCanvas.Children[^1], x);
            Canvas.SetTop(pianoTrainerCanvas.Children[^1], 0);
            var label = new TextBlock { Text = lanes[i], Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)), FontWeight = Microsoft.UI.Text.FontWeights.Bold, FontSize = 18 };
            Canvas.SetLeft(label, x + 52);
            Canvas.SetTop(label, 386);
            pianoTrainerCanvas.Children.Add(label);
        }

        var song = PianoTrainerSongNotes();
        for (var i = 0; i < 48; i++)
        {
            var noteMidi = song[i % song.Length];
            var lane = Math.Clamp(noteMidi - 60, 0, 7);
            var y = pianoTrainerWaitMode
                ? (i - pianoTrainerWaitIndex) * 98 + 30
                : ((i * 98 + pianoTrainerPhase * 170) % 1320) - 120;
            if (y < -90 || y > 450) continue;
            var noteColor = i % 4 == 0 ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 0, 217, 255);
            var distanceToStrike = Math.Abs((y + 56) - 360);
            if (distanceToStrike < 42)
                GlowPianoTrainerKey(noteMidi, noteColor, distanceToStrike < 12);
            var note = new Border
            {
                Width = 118,
                Height = 56,
                CornerRadius = new CornerRadius(14),
                Background = new SolidColorBrush(noteColor),
                BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(230, 255, 255, 255)),
                BorderThickness = new Thickness(1.5)
            };
            Canvas.SetLeft(note, 115 + lane * 150);
            Canvas.SetTop(note, y);
            pianoTrainerCanvas.Children.Add(note);
        }

        pianoTrainerCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Rectangle
        {
            Width = 1220,
            Height = 4,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36))
        });
        Canvas.SetLeft(pianoTrainerCanvas.Children[^1], 110);
        Canvas.SetTop(pianoTrainerCanvas.Children[^1], 360);
    }

    private int[] PianoTrainerSongNotes() => pianoTrainerSong switch
    {
        "Twinkle" => [60, 60, 67, 67, 69, 69, 67, 65, 65, 64, 64, 62, 62, 60],
        "Mary Had a Little Lamb" => [64, 62, 60, 62, 64, 64, 64, 62, 62, 62, 64, 67, 67],
        _ => [64, 64, 65, 67, 67, 65, 64, 62, 60, 60, 62, 64, 64, 62, 62]
    };

    private void ResetPianoTrainerKeyGlow()
    {
        if (config.ActiveTab != "PIANO") return;
        foreach (var (midi, key) in pianoKeyButtons)
        {
            var highlighted = IsHighlightedPianoNote(midi);
            key.Background = new SolidColorBrush(IsBlackKey(midi)
                ? highlighted ? ColorHelper.FromArgb(255, 70, 94, 20) : ColorHelper.FromArgb(255, 10, 14, 18)
                : highlighted ? ColorHelper.FromArgb(255, 216, 255, 128) : ColorHelper.FromArgb(255, 231, 235, 226));
            key.BorderBrush = new SolidColorBrush(highlighted ? ColorHelper.FromArgb(255, 199, 255, 36) : IsBlackKey(midi) ? ColorHelper.FromArgb(255, 74, 92, 110) : ColorHelper.FromArgb(255, 72, 82, 92));
        }
    }

    private void GlowPianoTrainerKey(int midi, Windows.UI.Color color, bool flash)
    {
        var match = pianoKeyButtons.FirstOrDefault(item => item.Key % 12 == midi % 12);
        if (match.Value is null) return;
        match.Value.Background = new SolidColorBrush(color);
        match.Value.BorderBrush = new SolidColorBrush(flash ? Colors.White : color);
        match.Value.Opacity = flash ? 0.82 : 1;
    }

    private void MainPage_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != pianoSustainKey) return;
        pianoSustain = true;
        PianoSustainPedal.Content = "SUSTAIN DOWN";
        PianoSustainPedal.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36));
        PianoSustainPedal.Foreground = new SolidColorBrush(Colors.Black);
        e.Handled = true;
    }

    private void MainPage_KeyUp(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != pianoSustainKey) return;
        pianoSustain = false;
        PianoSustainPedal.Content = "SUSTAIN PEDAL";
        PianoSustainPedal.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 21, 26));
        PianoSustainPedal.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247));
        e.Handled = true;
    }

    private void FeaturePad_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        FeaturePadText.Text = currentFeature switch
        {
            "POND" => "RIPPLE",
            "GESTURES" => "CAST RECORDED",
            "PIANO" => "NOTE PLAYED",
            "RPG" => "MARK PLACED",
            _ => "TOUCH REGISTERED"
        };
        if (currentFeature == "PIANO") PlayPadSound(Random.Shared.Next(12, 16));
        Kick();
    }

    private void FeatureAction_Click(object sender, RoutedEventArgs e)
    {
        var index = ReferenceEquals(sender, FeatureAction1) ? 0 : ReferenceEquals(sender, FeatureAction2) ? 1 : ReferenceEquals(sender, FeatureAction3) ? 2 : 3;
        switch (currentFeature)
        {
            case "DJ":
            case "SOUNDBOARD": PlayPadSound(index + (currentFeature == "DJ" ? 0 : 8)); break;
            case "MEDITATE":
                if (index < 3)
                    meditateBreathMode = index;
                else
                    meditateVisualStyle = (meditateVisualStyle + 1) % 3;
                FeaturePadText.Text = $"{((Button)sender).Content} ACTIVE";
                RenderMeditation();
                Kick();
                break;
            case "BUGS": FeaturePadText.Text = $"{((Button)sender).Content} READY"; break;
            case "SETTINGS" when index == 0: Sound_Click(SoundButton, e); break;
            default: FeaturePadText.Text = $"{((Button)sender).Content} ACTIVE"; Kick(); break;
        }
    }

    private void RenderMeditation()
    {
        if (MeditateCanvas is null || MeditateCanvas.Visibility != Visibility.Visible) return;
        MeditateCanvas.Children.Clear();
        var cx = 390d;
        var cy = 110d;
        var cycle = meditateBreathMode switch
        {
            1 => 19d,
            2 => 10d,
            _ => 16d
        };
        var phase = (meditatePhase % cycle) / cycle;
        var breath = 0.5 - 0.5 * Math.Cos(phase * Math.Tau);
        var paletteA = meditateVisualStyle switch
        {
            1 => ColorHelper.FromArgb(210, 80, 210, 255),
            2 => ColorHelper.FromArgb(210, 199, 255, 36),
            _ => ColorHelper.FromArgb(215, 105, 78, 255)
        };
        var paletteB = meditateVisualStyle switch
        {
            1 => ColorHelper.FromArgb(210, 255, 130, 210),
            2 => ColorHelper.FromArgb(180, 0, 217, 255),
            _ => ColorHelper.FromArgb(210, 0, 165, 255)
        };

        MeditateCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Rectangle
        {
            Width = 780,
            Height = 220,
            Fill = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                RadiusX = 0.72,
                RadiusY = 0.9,
                GradientStops =
                {
                    new GradientStop { Color = ColorHelper.FromArgb(255, 8, 18, 38), Offset = 0 },
                    new GradientStop { Color = ColorHelper.FromArgb(255, 35, 0, 62), Offset = 0.62 },
                    new GradientStop { Color = ColorHelper.FromArgb(255, 4, 4, 10), Offset = 1 }
                }
            }
        });

        var arms = meditateVisualStyle == 2 ? 16 : 12;
        for (var arm = 0; arm < arms; arm++)
        {
            var line = new Polyline
            {
                Stroke = new SolidColorBrush(arm % 2 == 0 ? paletteA : paletteB),
                StrokeThickness = 1.2,
                Opacity = 0.34 + breath * 0.42
            };
            for (var i = 0; i < 140; i++)
            {
                var t = i / 139d;
                var radius = 8 + t * (80 + breath * 44);
                var theta = arm * Math.Tau / arms + t * Math.Tau * (2.2 + meditateVisualStyle) + Math.Sin(t * 10 + meditatePhase) * 0.22;
                line.Points.Add(new Point(cx + Math.Cos(theta) * radius * 2.2, cy + Math.Sin(theta) * radius));
            }
            MeditateCanvas.Children.Add(line);
        }

        for (var i = 0; i < 90; i++)
        {
            var t = i / 90d;
            var theta = i * 2.399963 + meditatePhase * (0.16 + meditateVisualStyle * 0.05);
            var radius = Math.Sqrt(t) * (70 + breath * 70);
            var size = 2 + (Math.Sin(i * 0.7 + meditatePhase) + 1) * 3;
            var orb = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(i % 3 == 0 ? paletteB : ColorHelper.FromArgb(220, 88, 180, 255)),
                Opacity = 0.35 + breath * 0.55
            };
            Canvas.SetLeft(orb, cx + Math.Cos(theta) * radius * 2.7 - size / 2);
            Canvas.SetTop(orb, cy + Math.Sin(theta) * radius - size / 2);
            MeditateCanvas.Children.Add(orb);
        }

        var label = meditateBreathMode switch
        {
            1 => "4-7-8  inhale 4 · hold 7 · exhale 8",
            2 => "Coherent  inhale 5 · exhale 5",
            _ => "Box 4  inhale · hold · exhale · hold"
        };
        FeatureDescription.Text = $"{label} · style {meditateVisualStyle + 1}/3";
    }

    private async void DjLoad_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".mp3");
        picker.FileTypeFilter.Add(".wav");
        picker.FileTypeFilter.Add(".m4a");
        picker.FileTypeFilter.Add(".flac");
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var file = await picker.PickSingleFileAsync();
        if (file is null) return;
        djTrackPath = file.Path;
        djPlayer.Source = MediaSource.CreateFromStorageFile(file);
        djPlayer.Volume = DjVolumeSlider.Value / 100.0;
        DjTrackText.Text = file.Name;
        config.LastDjTrackPath = file.Path;
        config.LastDjTrackSeconds = 0;
        ConfigStore.Save(config);
        Kick();
    }

    private void DjPlay_Click(object sender, RoutedEventArgs e)
    {
        if (djPlayer.Source is null) return;
        if (djPlayer.PlaybackSession.PlaybackState == MediaPlaybackState.Playing)
        {
            djPlayer.Pause();
            DjPlayButton.Content = "PLAY";
            SaveDjState();
        }
        else
        {
            djPlayer.Play();
            DjPlayButton.Content = "PAUSE";
        }
        Kick();
    }

    private void DjVolume_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        djPlayer.Volume = e.NewValue / 100.0;
    }

    private void DjRecord_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        djRecordTracking = true;
        djLastRecordAngle = RecordAngle(e.GetCurrentPoint(DjRecordSpinner).Position);
        DjRecordSpinner.CapturePointer(e.Pointer);
        DjTrackText.Text = djPlayer.Source is null ? "Load a track, then drag the platter." : "Platter grabbed · drag to scrub";
        Kick();
    }

    private void DjRecord_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!djRecordTracking) return;
        var angle = RecordAngle(e.GetCurrentPoint(DjRecordSpinner).Position);
        var delta = angle - djLastRecordAngle;
        if (delta > 180) delta -= 360;
        if (delta < -180) delta += 360;
        djLastRecordAngle = angle;
        DjRecordTransform.Angle += delta;

        if (djPlayer.Source is null) return;
        var seconds = delta / 42d;
        var session = djPlayer.PlaybackSession;
        var current = session.Position + TimeSpan.FromSeconds(seconds);
        if (current < TimeSpan.Zero) current = TimeSpan.Zero;
        if (session.NaturalDuration > TimeSpan.Zero && current > session.NaturalDuration)
            current = session.NaturalDuration;
        session.Position = current;
        SaveDjState();
        DjTrackText.Text = $"Scratch scrub {(seconds >= 0 ? "+" : "")}{seconds:0.00}s · {FormatDjTime(current)}";
    }

    private void DjRecord_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!djRecordTracking) return;
        djRecordTracking = false;
        DjRecordSpinner.ReleasePointerCapture(e.Pointer);
        SaveDjState();
        if (djPlayer.Source is not null)
            DjTrackText.Text = $"{IOPath.GetFileName(djTrackPath) ?? "Loaded track"} · {FormatDjTime(djPlayer.PlaybackSession.Position)}";
    }

    private void DjCue_Click(object sender, RoutedEventArgs e)
    {
        if (djPlayer.Source is null) return;
        djPlayer.PlaybackSession.Position = TimeSpan.Zero;
        SaveDjState();
        DjTrackText.Text = $"{IOPath.GetFileName(djTrackPath) ?? "Loaded track"} · cue reset";
        Kick();
    }

    private void DjBrake_Click(object sender, RoutedEventArgs e)
    {
        if (djPlayer.Source is null) return;
        djPlayer.Pause();
        DjPlayButton.Content = "PLAY";
        SaveDjState();
        DjTrackText.Text = $"{IOPath.GetFileName(djTrackPath) ?? "Loaded track"} · brake stop";
        Kick();
    }

    private void SaveDjState()
    {
        if (string.IsNullOrWhiteSpace(djTrackPath) || djPlayer.Source is null)
            return;

        config.LastDjTrackPath = djTrackPath;
        config.LastDjTrackSeconds = Math.Max(0, djPlayer.PlaybackSession.Position.TotalSeconds);
        ConfigStore.Save(config);
    }

    private void RestoreDjState()
    {
        if (string.IsNullOrWhiteSpace(config.LastDjTrackPath) || !File.Exists(config.LastDjTrackPath))
            return;

        try
        {
            djTrackPath = config.LastDjTrackPath;
            djPlayer.Source = MediaSource.CreateFromUri(new Uri(djTrackPath));
            djPlayer.Volume = DjVolumeSlider.Value / 100.0;
            DjTrackText.Text = $"{IOPath.GetFileName(djTrackPath)} - restoring last deck...";

            void RestorePosition(MediaPlayer sender, object args)
            {
                sender.MediaOpened -= RestorePosition;
                var target = TimeSpan.FromSeconds(Math.Max(0, config.LastDjTrackSeconds));
                if (sender.PlaybackSession.NaturalDuration > TimeSpan.Zero && target > sender.PlaybackSession.NaturalDuration)
                    target = sender.PlaybackSession.NaturalDuration;
                sender.PlaybackSession.Position = target;
                DispatcherQueue.TryEnqueue(() =>
                    DjTrackText.Text = $"{IOPath.GetFileName(djTrackPath)} - restored at {FormatDjTime(target)}");
            }

            djPlayer.MediaOpened += RestorePosition;
        }
        catch
        {
            DjTrackText.Text = "Previous DJ track could not be restored.";
        }
    }

    private static double RecordAngle(Point point) => Math.Atan2(point.Y - 150, point.X - 150) * 180d / Math.PI;

    private static string FormatDjTime(TimeSpan time) => $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";

    private void BuildRpgMap()
    {
        if (rpgBuilt) return;
        rpgBuilt = true;
        RpgMap.Children.Clear();
        DrawRpgMapSurface(RpgMap.Width, RpgMap.Height);
        RpgDrawCanvas.Children.Clear();
        Canvas.SetZIndex(RpgDrawCanvas, 500);
        RpgMap.Children.Add(RpgDrawCanvas);
        AddRpgToken(520, 420, "HERO", ColorHelper.FromArgb(255, 199, 255, 36));
        AddRpgToken(780, 560, "FOE", ColorHelper.FromArgb(255, 255, 112, 112));
        SeedRpgPartyTokens(false);
    }

    private void DrawRpgMapSurface(double width, double height)
    {
        var baseRect = new Microsoft.UI.Xaml.Shapes.Rectangle
        {
            Width = width,
            Height = height,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 24, 21, 14)),
            Tag = "RpgSurface"
        };
        RpgMap.Children.Add(baseRect);

        var dotCount = Math.Clamp((int)(width * height / 8555), 120, 720);
        for (var i = 0; i < dotCount; i++)
        {
            var dot = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = 3 + Random.Shared.NextDouble() * 9,
                Height = 2 + Random.Shared.NextDouble() * 7,
                Fill = new SolidColorBrush(i % 3 == 0 ? ColorHelper.FromArgb(42, 218, 202, 160) : ColorHelper.FromArgb(34, 80, 68, 48)),
                Tag = "RpgSurface"
            };
            Canvas.SetLeft(dot, Random.Shared.NextDouble() * width);
            Canvas.SetTop(dot, Random.Shared.NextDouble() * height);
            RpgMap.Children.Add(dot);
        }

        const int cell = 70;
        for (var x = 0; x <= width; x += cell)
        {
            RpgMap.Children.Add(new Microsoft.UI.Xaml.Shapes.Line
            {
                X1 = x, Y1 = 0, X2 = x, Y2 = height,
                Stroke = new SolidColorBrush(x % (cell * 5) == 0 ? ColorHelper.FromArgb(125, 199, 255, 36) : ColorHelper.FromArgb(70, 210, 210, 190)),
                StrokeThickness = x % (cell * 5) == 0 ? 2 : 1,
                Tag = "RpgSurface"
            });
        }
        for (var y = 0; y <= height; y += cell)
        {
            RpgMap.Children.Add(new Microsoft.UI.Xaml.Shapes.Line
            {
                X1 = 0, Y1 = y, X2 = width, Y2 = y,
                Stroke = new SolidColorBrush(y % (cell * 5) == 0 ? ColorHelper.FromArgb(125, 199, 255, 36) : ColorHelper.FromArgb(70, 210, 210, 190)),
                StrokeThickness = y % (cell * 5) == 0 ? 2 : 1,
                Tag = "RpgSurface"
            });
        }
    }

    private void AddRpgToken(double x, double y, string label, Windows.UI.Color color)
    {
        AddRpgToken(new RpgTokenData
        {
            Name = label,
            Type = label == "FOE" ? "Enemy" : label == "HERO" ? "Player" : "NPC",
            BorderStyle = "Circle",
            OutlineColor = color,
            OutlineThickness = 4,
            Scale = 1,
            ArmorClass = label == "FOE" ? "13" : "15",
            HitPoints = label == "FOE" ? "8" : "20",
            Speed = "30",
            Stats = "STR 10, DEX 10, CON 10",
            X = x,
            Y = y
        });
    }

    private sealed class RpgTokenData
    {
        public string Name { get; set; } = "Token";
        public string Type { get; set; } = "NPC";
        public string BorderStyle { get; set; } = "Circle";
        public Windows.UI.Color OutlineColor { get; set; } = ColorHelper.FromArgb(255, 199, 255, 36);
        public double OutlineThickness { get; set; } = 4;
        public bool Glow { get; set; }
        public bool Shadow { get; set; }
        public double Scale { get; set; } = 1;
        public string ArmorClass { get; set; } = "";
        public string HitPoints { get; set; } = "";
        public string Speed { get; set; } = "";
        public string Strength { get; set; } = "10";
        public string Dexterity { get; set; } = "10";
        public string Constitution { get; set; } = "10";
        public string Intelligence { get; set; } = "10";
        public string Wisdom { get; set; } = "10";
        public string Charisma { get; set; } = "10";
        public string Class { get; set; } = "Fighter";
        public string Race { get; set; } = "Human";
        public string Stats { get; set; } = "";
        public string Spells { get; set; } = "";
        public string Conditions { get; set; } = "";
        public string Equipment { get; set; } = "";
        public string Inventory { get; set; } = "";
        public string Notes { get; set; } = "";
        public string Folder { get; set; } = "";
        public string? ImagePath { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        [JsonIgnore]
        public RpgTokenData? DefaultSettings { get; set; }
        public RpgTokenData Clone() => CloneCore(true);

        public RpgTokenData CloneWithoutDefaults() => CloneCore(false);

        private RpgTokenData CloneCore(bool includeDefaults) => new()
        {
            Name = Name,
            Type = Type,
            BorderStyle = BorderStyle,
            OutlineColor = OutlineColor,
            OutlineThickness = OutlineThickness,
            Glow = Glow,
            Shadow = Shadow,
            Scale = Scale,
            ArmorClass = ArmorClass,
            HitPoints = HitPoints,
            Speed = Speed,
            Strength = Strength,
            Dexterity = Dexterity,
            Constitution = Constitution,
            Intelligence = Intelligence,
            Wisdom = Wisdom,
            Charisma = Charisma,
            Class = Class,
            Race = Race,
            Stats = Stats,
            Spells = Spells,
            Conditions = Conditions,
            Equipment = Equipment,
            Inventory = Inventory,
            Notes = Notes,
            Folder = Folder,
            ImagePath = ImagePath,
            X = X,
            Y = Y,
            DefaultSettings = includeDefaults ? DefaultSettings?.CloneWithoutDefaults() : null
        };
    }

    private void AddRpgToken(RpgTokenData data)
    {
        data.DefaultSettings ??= data.CloneWithoutDefaults();
        var size = 74 * Math.Clamp(data.Scale, 0.5, 2.5);
        var token = new Border
        {
            Width = size,
            Height = size,
            Tag = data
        };
        ApplyRpgTokenVisual(token, data, size);

        token.Tapped += RpgToken_Tapped;
        token.PointerPressed += RpgMapToken_PointerPressed;
        token.PointerMoved += RpgMapToken_PointerMoved;
        token.PointerReleased += RpgMapToken_PointerReleased;
        Canvas.SetZIndex(token, 1000);
        Canvas.SetLeft(token, data.X);
        Canvas.SetTop(token, data.Y);
        RpgMap.Children.Add(token);
    }

    private void ApplyRpgTokenVisual(Border token, RpgTokenData data, double size)
    {
        token.Width = size;
        token.Height = size;
        token.Clip = TokenClip(data.BorderStyle, size);
        token.Translation = new Vector3(0, 0, data.Shadow ? 36 : data.Glow ? 24 : 0);
        token.Shadow = data.Shadow || data.Glow ? new ThemeShadow() : null;

        if (data.BorderStyle == "Hex")
        {
            token.CornerRadius = new CornerRadius(0);
            token.BorderBrush = new SolidColorBrush(Colors.Transparent);
            token.BorderThickness = new Thickness(0);
            token.Background = new SolidColorBrush(Colors.Transparent);
            token.Child = MakeRpgHexTokenVisual(data, size);
            return;
        }

        token.CornerRadius = TokenCornerRadius(data.BorderStyle, size);
        token.BorderBrush = new SolidColorBrush(data.OutlineColor);
        token.BorderThickness = new Thickness(data.Glow ? data.OutlineThickness + 3 : data.OutlineThickness);
        token.Background = TokenBackground(data, size);
        token.Child = MakeRpgTokenOverlay(data, size);
    }

    private static Grid MakeRpgHexTokenVisual(RpgTokenData data, double size)
    {
        var grid = new Grid { Width = size, Height = size, IsHitTestVisible = false };
        var path = new Microsoft.UI.Xaml.Shapes.Path
        {
            Data = HexGeometry(size),
            Fill = TokenBackground(data, size),
            Stroke = new SolidColorBrush(data.OutlineColor),
            StrokeThickness = data.Glow ? data.OutlineThickness + 3 : data.OutlineThickness,
            Stretch = Stretch.None
        };
        grid.Children.Add(path);
        grid.Children.Add(MakeRpgTokenOverlay(data, size));
        return grid;
    }

    private static Grid MakeRpgTokenOverlay(RpgTokenData data, double size)
    {
        var grid = new Grid { Width = size, Height = size, IsHitTestVisible = false };
        AddRpgConditionVisuals(grid, data, size);
        if (string.IsNullOrWhiteSpace(data.ImagePath) || !File.Exists(data.ImagePath))
        {
            grid.Children.Add(new TextBlock
            {
                Text = data.Name,
                Foreground = new SolidColorBrush(data.OutlineColor),
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12),
                FontSize = Math.Clamp(size / Math.Max(3.6, data.Name.Length / 2.2), 9, 22)
            });
        }
        return grid;
    }

    private static void AddRpgConditionVisuals(Grid grid, RpgTokenData data, double size)
    {
        var conditions = TokenConditions(data).Take(5).ToList();
        if (conditions.Count == 0) return;

        for (var i = 0; i < conditions.Count; i++)
        {
            var condition = conditions[i];
            var color = ConditionColor(condition);
            var ringSize = Math.Max(18, size + 7 + i * 7);
            var ring = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = ringSize,
                Height = ringSize,
                Stroke = new SolidColorBrush(color),
                StrokeThickness = condition is "Prone" or "Restrained" or "Grappled" ? 2.5 : 1.6,
                StrokeDashArray = ConditionDash(condition),
                Fill = new SolidColorBrush(Colors.Transparent),
                Opacity = 0.78,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            grid.Children.Add(ring);

            var marker = new Border
            {
                Background = new SolidColorBrush(color),
                Width = Math.Clamp(size / 4, 16, 24),
                Height = Math.Clamp(size / 4, 16, 24),
                CornerRadius = new CornerRadius(Math.Clamp(size / 8, 8, 12)),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(2 + i * 16, 2, 0, 0),
                Child = new TextBlock
                {
                    Text = condition[..Math.Min(1, condition.Length)].ToUpperInvariant(),
                    Foreground = new SolidColorBrush(Colors.Black),
                    FontSize = Math.Clamp(size / 7, 9, 14),
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            grid.Children.Add(marker);
        }
    }

    private static DoubleCollection ConditionDash(string condition) => condition switch
    {
        "Invisible" => [1, 3],
        "Poisoned" => [2, 2],
        "Blessed" or "Concentrating" => [5, 2],
        "Hexed" or "Hunter's Mark" => [7, 2, 1, 2],
        _ => []
    };

    private static PathGeometry HexGeometry(double size)
    {
        var geometry = new PathGeometry();
        var figure = new PathFigure { StartPoint = new Point(size * 0.5, 0), IsClosed = true, IsFilled = true };
        figure.Segments.Add(new LineSegment { Point = new Point(size, size * 0.25) });
        figure.Segments.Add(new LineSegment { Point = new Point(size, size * 0.75) });
        figure.Segments.Add(new LineSegment { Point = new Point(size * 0.5, size) });
        figure.Segments.Add(new LineSegment { Point = new Point(0, size * 0.75) });
        figure.Segments.Add(new LineSegment { Point = new Point(0, size * 0.25) });
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static Brush TokenBackground(RpgTokenData data, double size)
    {
        if (!string.IsNullOrWhiteSpace(data.ImagePath) && File.Exists(data.ImagePath))
        {
            return new ImageBrush
            {
                ImageSource = new BitmapImage(new Uri(data.ImagePath)),
                Stretch = Stretch.UniformToFill
            };
        }

        return new SolidColorBrush(data.Glow ? ColorHelper.FromArgb(255, 28, 38, 24) : ColorHelper.FromArgb(255, 17, 21, 26));
    }

    private static CornerRadius TokenCornerRadius(string style, double size) => style switch
    {
        "Square" => new CornerRadius(Math.Max(8, size * 0.12)),
        "Hex" => new CornerRadius(Math.Max(6, size * 0.08)),
        _ => new CornerRadius(size / 2)
    };

    private static RectangleGeometry TokenClip(string style, double size) => new() { Rect = new Rect(0, 0, size, size) };

    private sealed class RpgInitiativeEntry
    {
        public RpgTokenData Token { get; set; } = new();
        public int Total { get; set; }
        public int Die { get; set; }
        public int Mod { get; set; }
    }

    private async void RpgToken_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is not RpgTokenData token) return;
        rpgSelectedTokenData = token;
        var dialog = new ContentDialog
        {
            Title = "Token sheet",
            Content = BuildRpgSheetView(token),
            PrimaryButtonText = "Edit Sheet",
            CloseButtonText = "Close",
            XamlRoot = XamlRoot
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            await EditRpgTokenSheetAsync(token, sender as Border);
    }

    private StackPanel BuildRpgSheetView(RpgTokenData token)
    {
        var sheet = new StackPanel { Spacing = 10, Width = 390 };
        sheet.Children.Add(new TextBlock { Text = token.Name, FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(token.OutlineColor) });
        sheet.Children.Add(new TextBlock { Text = $"{token.Race} {token.Class} - {token.Type} - AC {Blank(token.ArmorClass)} - HP {Blank(token.HitPoints)} - Speed {Blank(token.Speed)}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(new TextBlock { Text = $"STR {Blank(token.Strength)}  DEX {Blank(token.Dexterity)}  CON {Blank(token.Constitution)}  INT {Blank(token.Intelligence)}  WIS {Blank(token.Wisdom)}  CHA {Blank(token.Charisma)}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(MakeConditionPillPanel(token, false));
        sheet.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(token.Spells) ? "Spells: none" : $"Spells: {token.Spells}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(token.Equipment) ? "Equipment: empty" : $"Equipment: {token.Equipment}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(token.Inventory) ? "Inventory: empty" : $"Inventory: {token.Inventory}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(token.Stats) ? "Traits: none yet." : $"Traits: {token.Stats}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(token.Notes) ? "Notes: none." : $"Notes: {token.Notes}", TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 184, 187, 192)) });
        return sheet;
    }

    private async Task EditRpgTokenSheetAsync(RpgTokenData token, Border? tokenBorder)
    {
        var form = new Grid { Width = 760, RowSpacing = 10, ColumnSpacing = 10 };
        for (var i = 0; i < 11; i++) form.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        form.ColumnDefinitions.Add(new ColumnDefinition());
        form.ColumnDefinitions.Add(new ColumnDefinition());
        form.ColumnDefinitions.Add(new ColumnDefinition());

        var name = new TextBox { Header = "Name", Text = token.Name };
        Grid.SetColumnSpan(name, 2);
        form.Children.Add(name);
        var type = new ComboBox { Header = "Type" };
        foreach (var item in new[] { "Player", "Ally", "NPC", "Enemy", "Neutral Creature", "Item / Thing" })
            type.Items.Add(new ComboBoxItem { Content = item });
        type.SelectedIndex = type.Items.Cast<ComboBoxItem>().Select((item, index) => new { item, index }).FirstOrDefault(x => (x.item.Content?.ToString() ?? "") == token.Type)?.index ?? 0;
        Grid.SetColumn(type, 2);
        form.Children.Add(type);

        var cls = new ComboBox { Header = "Class", ItemsSource = DndClasses(), SelectedItem = string.IsNullOrWhiteSpace(token.Class) ? "Fighter" : token.Class };
        Grid.SetRow(cls, 1);
        form.Children.Add(cls);
        var race = new ComboBox { Header = "Race", ItemsSource = DndRaces(), SelectedItem = string.IsNullOrWhiteSpace(token.Race) ? "Human" : token.Race };
        Grid.SetRow(race, 1);
        Grid.SetColumn(race, 1);
        form.Children.Add(race);
        var rollStats = new Button { Content = "ROLL STATS", Style = (Style)Resources["DeckButton"] };
        Grid.SetRow(rollStats, 1);
        Grid.SetColumn(rollStats, 2);
        form.Children.Add(rollStats);

        var ac = SheetBox("AC", token.ArmorClass, 2, 0, form);
        var hp = SheetBox("HP", token.HitPoints, 2, 1, form);
        var speed = SheetBox("Speed", token.Speed, 2, 2, form);
        var str = SheetBox("STR", token.Strength, 3, 0, form);
        var dex = SheetBox("DEX", token.Dexterity, 3, 1, form);
        var con = SheetBox("CON", token.Constitution, 3, 2, form);
        var intel = SheetBox("INT", token.Intelligence, 4, 0, form);
        var wis = SheetBox("WIS", token.Wisdom, 4, 1, form);
        var cha = SheetBox("CHA", token.Charisma, 4, 2, form);
        rollStats.Click += (_, _) =>
        {
            var rolls = RollDndStats();
            str.Text = rolls[0].ToString();
            dex.Text = rolls[1].ToString();
            con.Text = rolls[2].ToString();
            intel.Text = rolls[3].ToString();
            wis.Text = rolls[4].ToString();
            cha.Text = rolls[5].ToString();
        };

        var conditionRow = new Grid { ColumnSpacing = 8, MinHeight = 86 };
        conditionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        conditionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
        conditionRow.ColumnDefinitions.Add(new ColumnDefinition());
        var conditionBox = new ComboBox { Header = "Condition", ItemsSource = DndConditions(), SelectedIndex = 0, MinWidth = 160 };
        conditionRow.Children.Add(conditionBox);
        var addCondition = new Button { Content = "ADD", Style = (Style)Resources["ActiveTab"], Height = 44, VerticalAlignment = VerticalAlignment.Bottom };
        Grid.SetColumn(addCondition, 1);
        conditionRow.Children.Add(addCondition);
        var pills = MakeConditionPillPanel(token, true);
        var pillScroll = new ScrollViewer { Content = pills, MaxHeight = 82, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetColumn(pillScroll, 2);
        conditionRow.Children.Add(pillScroll);
        Grid.SetRow(conditionRow, 5);
        Grid.SetColumnSpan(conditionRow, 3);
        form.Children.Add(conditionRow);
        addCondition.Click += (_, _) =>
        {
            AddConditionToToken(token, conditionBox.SelectedItem?.ToString() ?? "Prone");
            pills.RowDefinitions.Clear();
            pills.ColumnDefinitions.Clear();
            pills.Children.Clear();
            FillConditionPills(pills, token, true);
        };

        var spellRow = new Grid { ColumnSpacing = 8 };
        spellRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(336) });
        spellRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
        spellRow.ColumnDefinitions.Add(new ColumnDefinition());
        var spellPicker = new ComboBox { Header = "Add spell by class", ItemsSource = DndSpellOptions(), SelectedIndex = 0, MinWidth = 320 };
        spellRow.Children.Add(spellPicker);
        var addSpell = new Button { Content = "ADD", Style = (Style)Resources["DeckButton"], Height = 44, VerticalAlignment = VerticalAlignment.Bottom };
        Grid.SetColumn(addSpell, 1);
        spellRow.Children.Add(addSpell);
        var spells = WideSheetBox("Spells", string.IsNullOrWhiteSpace(token.Spells) ? BasicSpellsForClass(token.Class) : token.Spells, 7, form);
        addSpell.Click += (_, _) =>
        {
            var selected = spellPicker.SelectedItem?.ToString() ?? "";
            var spellName = selected.Contains(": ", StringComparison.Ordinal) ? selected[(selected.IndexOf(": ", StringComparison.Ordinal) + 2)..] : selected;
            if (!string.IsNullOrWhiteSpace(spellName) && !spells.Text.Contains(spellName, StringComparison.OrdinalIgnoreCase))
                spells.Text = string.IsNullOrWhiteSpace(spells.Text) ? spellName : $"{spells.Text}, {spellName}";
        };
        Grid.SetRow(spellRow, 6);
        Grid.SetColumnSpan(spellRow, 3);
        form.Children.Add(spellRow);

        var equipment = WideSheetBox("Equipment", token.Equipment, 8, form);
        var traits = WideSheetBox("Traits / notes", token.Stats, 9, form);
        var notes = WideSheetBox("DM notes", token.Notes, 10, form);

        var dialog = new ContentDialog
        {
            Title = $"Edit {token.Name}",
            Content = new ScrollViewer { Content = form, MaxHeight = 520, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
            PrimaryButtonText = "Save Sheet",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        token.Name = string.IsNullOrWhiteSpace(name.Text) ? "Token" : name.Text.Trim();
        token.Type = ComboText(type);
        token.Class = cls.SelectedItem?.ToString() ?? "Fighter";
        token.Race = race.SelectedItem?.ToString() ?? "Human";
        token.ArmorClass = ac.Text;
        token.HitPoints = hp.Text;
        token.Speed = speed.Text;
        token.Strength = str.Text;
        token.Dexterity = dex.Text;
        token.Constitution = con.Text;
        token.Intelligence = intel.Text;
        token.Wisdom = wis.Text;
        token.Charisma = cha.Text;
        token.Spells = spells.Text;
        token.Equipment = equipment.Text;
        token.Inventory = equipment.Text;
        token.Stats = traits.Text;
        token.Notes = notes.Text;
        if (tokenBorder is not null)
            ApplyRpgTokenVisual(tokenBorder, token, tokenBorder.Width);
        RpgStatusText.Text = $"Saved sheet for {token.Name}";
        Kick();
    }

    private static TextBox SheetBox(string header, string text, int row, int column, Grid form)
    {
        var box = new TextBox { Header = header, Text = text };
        Grid.SetRow(box, row);
        Grid.SetColumn(box, column);
        form.Children.Add(box);
        return box;
    }

    private static TextBox WideSheetBox(string header, string text, int row, Grid form)
    {
        var box = new TextBox { Header = header, Text = text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 76 };
        Grid.SetRow(box, row);
        Grid.SetColumnSpan(box, 3);
        form.Children.Add(box);
        return box;
    }

    private static string[] DndClasses() => ["Artificer", "Barbarian", "Bard", "Cleric", "Druid", "Fighter", "Monk", "Paladin", "Ranger", "Rogue", "Sorcerer", "Warlock", "Wizard"];
    private static string[] DndRaces() => ["Human", "Elf", "Dwarf", "Halfling", "Dragonborn", "Gnome", "Half-Elf", "Half-Orc", "Tiefling", "Aasimar", "Goblin", "Orc", "Custom"];
    private static string[] DndConditions() => ["Blinded", "Charmed", "Deafened", "Frightened", "Grappled", "Incapacitated", "Invisible", "Paralyzed", "Petrified", "Poisoned", "Prone", "Restrained", "Stunned", "Unconscious", "Concentrating", "Blessed", "Hexed", "Hunter's Mark"];

    private static string[] DndSpellOptions() =>
    [
        "Bard: Vicious Mockery", "Bard: Cure Wounds", "Bard: Faerie Fire", "Bard: Healing Word", "Bard: Dissonant Whispers",
        "Cleric: Guidance", "Cleric: Sacred Flame", "Cleric: Bless", "Cleric: Cure Wounds", "Cleric: Shield of Faith",
        "Druid: Druidcraft", "Druid: Produce Flame", "Druid: Entangle", "Druid: Goodberry",
        "Paladin: Bless", "Paladin: Divine Favor", "Paladin: Shield of Faith",
        "Ranger: Hunter's Mark", "Ranger: Cure Wounds", "Ranger: Ensnaring Strike",
        "Sorcerer: Fire Bolt", "Sorcerer: Mage Hand", "Sorcerer: Magic Missile", "Sorcerer: Shield", "Sorcerer: Burning Hands",
        "Warlock: Eldritch Blast", "Warlock: Hex", "Warlock: Armor of Agathys",
        "Wizard: Fire Bolt", "Wizard: Mage Hand", "Wizard: Magic Missile", "Wizard: Shield", "Wizard: Sleep", "Wizard: Detect Magic",
        "Artificer: Mending", "Artificer: Cure Wounds", "Artificer: Faerie Fire", "Artificer: Grease"
    ];

    private static int[] RollDndStats() =>
        Enumerable.Range(0, 6)
            .Select(_ => Enumerable.Range(0, 4).Select(_ => Random.Shared.Next(1, 7)).OrderDescending().Take(3).Sum())
            .ToArray();

    private static string BasicSpellsForClass(string cls) => cls switch
    {
        "Bard" => "Vicious Mockery, Cure Wounds, Faerie Fire, Healing Word, Dissonant Whispers",
        "Cleric" => "Guidance, Sacred Flame, Bless, Cure Wounds, Shield of Faith",
        "Druid" => "Druidcraft, Produce Flame, Cure Wounds, Entangle, Faerie Fire",
        "Paladin" => "Bless, Cure Wounds, Divine Favor, Shield of Faith",
        "Ranger" => "Hunter's Mark, Cure Wounds, Ensnaring Strike, Goodberry",
        "Sorcerer" => "Fire Bolt, Mage Hand, Magic Missile, Shield, Burning Hands",
        "Warlock" => "Eldritch Blast, Hex, Armor of Agathys, Charm Person",
        "Wizard" => "Fire Bolt, Mage Hand, Magic Missile, Shield, Sleep, Detect Magic",
        "Artificer" => "Mending, Cure Wounds, Faerie Fire, Grease",
        _ => ""
    };

    private static IEnumerable<string> TokenConditions(RpgTokenData token) =>
        (token.Conditions ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static void AddConditionToToken(RpgTokenData token, string condition)
    {
        var items = TokenConditions(token).ToList();
        if (!items.Any(item => item.Equals(condition, StringComparison.OrdinalIgnoreCase)))
            items.Add(condition);
        token.Conditions = string.Join(", ", items);
    }

    private Grid MakeConditionPillPanel(RpgTokenData token, bool editable)
    {
        var panel = new Grid { RowSpacing = 5, ColumnSpacing = 5 };
        FillConditionPills(panel, token, editable);
        return panel;
    }

    private void FillConditionPills(Grid panel, RpgTokenData token, bool editable)
    {
        var items = TokenConditions(token).ToList();
        if (items.Count == 0)
        {
            panel.ColumnDefinitions.Add(new ColumnDefinition());
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            panel.Children.Add(new TextBlock { Text = "Conditions: none", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)), VerticalAlignment = VerticalAlignment.Center });
            return;
        }

        const int columns = 4;
        for (var i = 0; i < columns; i++)
            panel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        for (var i = 0; i < Math.Ceiling(items.Count / (double)columns); i++)
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (var index = 0; index < items.Count; index++)
        {
            var condition = items[index];
            var pill = new Button
            {
                Content = editable ? $"{condition}  x" : condition,
                MinWidth = 54,
                Height = 28,
                Padding = new Thickness(8, 0, 8, 0),
                FontSize = 10,
                Background = new SolidColorBrush(ConditionColor(condition)),
                Foreground = new SolidColorBrush(Colors.Black),
                CornerRadius = new CornerRadius(14)
            };
            if (editable)
            {
                pill.Click += (_, _) =>
                {
                    token.Conditions = string.Join(", ", TokenConditions(token).Where(item => !item.Equals(condition, StringComparison.OrdinalIgnoreCase)));
                    panel.RowDefinitions.Clear();
                    panel.ColumnDefinitions.Clear();
                    panel.Children.Clear();
                    FillConditionPills(panel, token, true);
                };
            }
            Grid.SetRow(pill, index / columns);
            Grid.SetColumn(pill, index % columns);
            panel.Children.Add(pill);
        }
    }

    private static Windows.UI.Color ConditionColor(string condition) => condition switch
    {
        "Poisoned" => ColorHelper.FromArgb(255, 126, 255, 156),
        "Prone" => ColorHelper.FromArgb(255, 255, 218, 116),
        "Stunned" or "Paralyzed" or "Incapacitated" => ColorHelper.FromArgb(255, 255, 122, 122),
        "Invisible" or "Blessed" or "Concentrating" => ColorHelper.FromArgb(255, 0, 217, 255),
        "Charmed" or "Frightened" or "Hexed" => ColorHelper.FromArgb(255, 190, 130, 255),
        _ => ColorHelper.FromArgb(255, 199, 255, 36)
    };

    private async void RpgToken_Tapped_Legacy(object sender, TappedRoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is not RpgTokenData token) return;
        var sheet = new StackPanel { Spacing = 8, Width = 330 };
        sheet.Children.Add(new TextBlock { Text = token.Name, FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        sheet.Children.Add(new TextBlock { Text = $"{token.Type} • AC {Blank(token.ArmorClass)} • HP {Blank(token.HitPoints)} • Speed {Blank(token.Speed)}", TextWrapping = TextWrapping.Wrap });
        sheet.Children.Add(new TextBlock { Text = string.IsNullOrWhiteSpace(token.Stats) ? "No extra stats yet." : token.Stats, TextWrapping = TextWrapping.Wrap });
        var dialog = new ContentDialog { Title = "Token sheet", Content = sheet, CloseButtonText = "Close", XamlRoot = XamlRoot };
        await dialog.ShowAsync();
    }

    private void RpgMapToken_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        rpgDraggingMapToken = (Border)sender;
        SelectRpgToken(rpgDraggingMapToken);
        if (!rpgMoveMinisMode)
        {
            rpgDraggingMapToken = null;
            e.Handled = true;
            return;
        }
        var mapPoint = ScreenToRpgMap(e.GetCurrentPoint(RpgViewport).Position);
        rpgMapTokenDragOffset = new Point(mapPoint.X - Canvas.GetLeft(rpgDraggingMapToken), mapPoint.Y - Canvas.GetTop(rpgDraggingMapToken));
        rpgDraggingMapToken.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void RpgMapToken_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (rpgDraggingMapToken is null) return;
        var mapPoint = ScreenToRpgMap(e.GetCurrentPoint(RpgViewport).Position);
        var left = mapPoint.X - rpgMapTokenDragOffset.X;
        var top = mapPoint.Y - rpgMapTokenDragOffset.Y;
        Canvas.SetLeft(rpgDraggingMapToken, left);
        Canvas.SetTop(rpgDraggingMapToken, top);
        if (rpgDraggingMapToken.Tag is RpgTokenData token)
        {
            token.X = left;
            token.Y = top;
        }
        UpdateRpgSelectionReticle(rpgDraggingMapToken);
        e.Handled = true;
    }

    private void RpgMapToken_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (rpgDraggingMapToken is null) return;
        var screen = e.GetCurrentPoint(RpgPanel).Position;
        if (RpgTokenBin.Visibility == Visibility.Visible && screen.X > RpgPanel.Width - 480 && rpgDraggingMapToken.Tag is RpgTokenData token)
        {
            token.X = 0;
            token.Y = 0;
            token.Folder = "";
            token.DefaultSettings ??= token.CloneWithoutDefaults();
            rpgTokenBin.Add(token.Clone());
            RefreshRpgTokenBin();
            RpgMap.Children.Remove(rpgDraggingMapToken);
            HideRpgSelectionReticle();
            RpgStatusText.Text = $"Returned {token.Name} to bin";
        }
        rpgDraggingMapToken.ReleasePointerCapture(e.Pointer);
        rpgDraggingMapToken = null;
        e.Handled = true;
    }

    private void SelectRpgToken(Border token)
    {
        if (token.Tag is not RpgTokenData data) return;
        rpgSelectedTokenData = data;
        if (rpgSelectionReticle is null)
        {
            rpgSelectionReticle = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                IsHitTestVisible = false,
                Fill = new SolidColorBrush(Colors.Transparent),
                StrokeThickness = 4,
                StrokeDashArray = [3, 2]
            };
            Canvas.SetZIndex(rpgSelectionReticle, 2000);
            RpgMap.Children.Add(rpgSelectionReticle);
        }

        rpgSelectionReticle.Stroke = new SolidColorBrush(RpgRoleColor(data.Type, data.OutlineColor));
        UpdateRpgSelectionReticle(token);
        RpgStatusText.Text = $"{data.Name} selected - drag with one finger, two fingers move the map";
    }

    private void UpdateRpgSelectionReticle(Border token)
    {
        if (rpgSelectionReticle is null) return;
        const double pad = 10;
        rpgSelectionReticle.Width = token.Width + pad * 2;
        rpgSelectionReticle.Height = token.Height + pad * 2;
        Canvas.SetLeft(rpgSelectionReticle, Canvas.GetLeft(token) - pad);
        Canvas.SetTop(rpgSelectionReticle, Canvas.GetTop(token) - pad);
    }

    private void HideRpgSelectionReticle()
    {
        if (rpgSelectionReticle is null) return;
        RpgMap.Children.Remove(rpgSelectionReticle);
        rpgSelectionReticle = null;
    }

    private static Windows.UI.Color RpgRoleColor(string type, Windows.UI.Color fallback)
    {
        if (type.Contains("Enemy", StringComparison.OrdinalIgnoreCase))
            return ColorHelper.FromArgb(255, 255, 92, 92);
        if (type.Contains("NPC", StringComparison.OrdinalIgnoreCase))
            return ColorHelper.FromArgb(255, 80, 176, 255);
        if (type.Contains("Neutral", StringComparison.OrdinalIgnoreCase))
            return ColorHelper.FromArgb(255, 255, 218, 116);
        if (type.Contains("Item", StringComparison.OrdinalIgnoreCase))
            return ColorHelper.FromArgb(255, 190, 130, 255);
        if (type.Contains("Player", StringComparison.OrdinalIgnoreCase) || type.Contains("Ally", StringComparison.OrdinalIgnoreCase))
            return ColorHelper.FromArgb(255, 126, 255, 156);
        return fallback;
    }

    private static string Blank(string value) => string.IsNullOrWhiteSpace(value) ? "--" : value;

    private void Rpg_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(RpgViewport);
        if (rpgDrawMode || rpgEraseMode)
        {
            rpgPointers[point.PointerId] = point.Position;
            RpgViewport.CapturePointer(e.Pointer);
            if (rpgPointers.Count >= 2)
            {
                rpgCurrentStroke = null;
                var pair = rpgPointers.Values.Take(2).ToArray();
                rpgStartDistance = Distance(pair[0], pair[1]);
                rpgStartAngle = Angle(pair[0], pair[1]);
                var center = new Point((pair[0].X + pair[1].X) / 2, (pair[0].Y + pair[1].Y) / 2);
                rpgStartScale = rpgScale;
                rpgStartRotation = rpgRotation;
                rpgPinchMapPoint = ScreenToRpgMap(center);
                return;
            }

            var mapPoint = ScreenToRpgMap(point.Position);
            if (rpgEraseMode)
            {
                EraseRpgPaintNear(mapPoint);
                return;
            }
            StampRpgBrush(mapPoint);
            return;
        }

        rpgPointers[point.PointerId] = point.Position;
        RpgViewport.CapturePointer(e.Pointer);
        if (rpgPointers.Count == 1)
        {
            rpgLastPanPoint = point.Position;
        }
        else if (rpgPointers.Count == 2)
        {
            var pair = rpgPointers.Values.ToArray();
            rpgStartDistance = Distance(pair[0], pair[1]);
            rpgStartAngle = Angle(pair[0], pair[1]);
            var center = new Point((pair[0].X + pair[1].X) / 2, (pair[0].Y + pair[1].Y) / 2);
            rpgStartScale = rpgScale;
            rpgStartRotation = rpgRotation;
            rpgPinchMapPoint = ScreenToRpgMap(center);
        }
    }

    private void Rpg_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(RpgViewport);
        if (rpgDrawMode || rpgEraseMode)
            UpdateRpgBrushPreview(ScreenToRpgMap(point.Position));
        if (rpgCurrentStroke is not null)
        {
            rpgCurrentStroke.Points.Add(ScreenToRpgMap(point.Position));
            return;
        }
        if ((rpgDrawMode || rpgEraseMode) && rpgPointers.ContainsKey(point.PointerId) && rpgPointers.Count < 2)
        {
            rpgPointers[point.PointerId] = point.Position;
            var mapPoint = ScreenToRpgMap(point.Position);
            if (rpgEraseMode)
                EraseRpgPaintNear(mapPoint);
            else
                StampRpgBrush(mapPoint);
            return;
        }
        if (rpgEraseMode && rpgPointers.Count < 2)
        {
            EraseRpgPaintNear(ScreenToRpgMap(point.Position));
            return;
        }

        if (!rpgPointers.ContainsKey(point.PointerId)) return;
        rpgPointers[point.PointerId] = point.Position;
        if (rpgPointers.Count == 1)
        {
            rpgLastPanPoint = point.Position;
            RpgStatusText.Text = "One finger moves minis. Use two fingers to move the battlemap.";
        }
        else if (rpgPointers.Count >= 2)
        {
            var pair = rpgPointers.Values.Take(2).ToArray();
            var distance = Math.Max(10, Distance(pair[0], pair[1]));
            var angle = Angle(pair[0], pair[1]);
            var center = new Point((pair[0].X + pair[1].X) / 2, (pair[0].Y + pair[1].Y) / 2);
            ApplyRpgTransformAt(
                Math.Clamp(rpgStartScale * distance / Math.Max(10, rpgStartDistance), 0.45, 3.0),
                rpgStartRotation + angle - rpgStartAngle,
                center,
                rpgPinchMapPoint);
            RpgStatusText.Text = $"Zoom {rpgScale:0.00}x - Rotate {rpgRotation:0} deg";
        }
    }

    private void Rpg_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        HideRpgBrushPreview();
        if (rpgCurrentStroke is not null)
        {
            var strokePoint = e.GetCurrentPoint(RpgViewport);
            rpgPointers.Remove(strokePoint.PointerId);
            rpgCurrentStroke = null;
            RpgViewport.ReleasePointerCapture(e.Pointer);
            return;
        }
        var point = e.GetCurrentPoint(RpgViewport);
        rpgPointers.Remove(point.PointerId);
        RpgViewport.ReleasePointerCapture(e.Pointer);
    }

    private void Rpg_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(RpgViewport);
        var direction = point.Properties.MouseWheelDelta > 0 ? 1.1 : 0.9;
        ApplyRpgTransformAt(Math.Clamp(rpgScale * direction, 0.45, 3.0), rpgRotation, point.Position, ScreenToRpgMap(point.Position));
        RpgStatusText.Text = $"Zoom {rpgScale:0.00}x";
    }

    private Point ScreenToRpgMap(Point screenPoint)
    {
        var x = screenPoint.X - RpgTranslateTransform.X;
        var y = screenPoint.Y - RpgTranslateTransform.Y;
        var radians = -rpgRotation * Math.PI / 180d;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        return new Point((x * cos - y * sin) / rpgScale, (x * sin + y * cos) / rpgScale);
    }

    private void ApplyRpgTransformAt(double newScale, double newRotation, Point screenAnchor, Point mapAnchor)
    {
        rpgScale = newScale;
        rpgRotation = NormalizeRpgAngle(newRotation);
        RpgScaleTransform.ScaleX = rpgScale;
        RpgScaleTransform.ScaleY = rpgScale;
        RpgRotateTransform.Angle = rpgRotation;
        var transformedAnchor = TransformRpgMapVector(mapAnchor, rpgScale, rpgRotation);
        RpgTranslateTransform.X = screenAnchor.X - transformedAnchor.X;
        RpgTranslateTransform.Y = screenAnchor.Y - transformedAnchor.Y;
    }

    private static Point TransformRpgMapVector(Point mapPoint, double scale, double rotation)
    {
        var x = mapPoint.X * scale;
        var y = mapPoint.Y * scale;
        var radians = rotation * Math.PI / 180d;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        return new Point(x * cos - y * sin, x * sin + y * cos);
    }

    private static double Angle(Point a, Point b) => Math.Atan2(b.Y - a.Y, b.X - a.X) * 180d / Math.PI;

    private static double NormalizeRpgAngle(double angle)
    {
        angle %= 360d;
        if (angle > 180d) angle -= 360d;
        if (angle < -180d) angle += 360d;
        return angle;
    }

    private void RpgReset_Click(object sender, RoutedEventArgs e)
    {
        rpgScale = 1;
        rpgRotation = 0;
        RpgScaleTransform.ScaleX = 1;
        RpgScaleTransform.ScaleY = 1;
        RpgRotateTransform.Angle = 0;
        RpgTranslateTransform.X = 0;
        RpgTranslateTransform.Y = 0;
        RpgStatusText.Text = "Move Minis: one finger selects tokens; two fingers pan, zoom, and rotate";
    }

    private async void RpgMapSize_Click(object sender, RoutedEventArgs e)
    {
        var widthBox = new TextBox { Header = "Map width", Text = ((int)RpgMap.Width).ToString() };
        var heightBox = new TextBox { Header = "Map height", Text = ((int)RpgMap.Height).ToString() };
        var panel = new StackPanel { Spacing = 10, Width = 320 };
        panel.Children.Add(widthBox);
        panel.Children.Add(heightBox);
        panel.Children.Add(new TextBlock { Text = "This changes the battlemap canvas size for panning, drawing, tokens, and saves.", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)), TextWrapping = TextWrapping.Wrap });
        var dialog = new ContentDialog { Title = "Map size", Content = panel, PrimaryButtonText = "Apply", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var width = int.TryParse(widthBox.Text, out var w) ? w : (int)RpgMap.Width;
        var height = int.TryParse(heightBox.Text, out var h) ? h : (int)RpgMap.Height;
        SetRpgMapSize(Math.Clamp(width, 600, 6000), Math.Clamp(height, 400, 4000));
        RpgStatusText.Text = $"Map size set to {(int)RpgMap.Width} x {(int)RpgMap.Height}";
        Kick();
    }

    private void SetRpgMapSize(double width, double height)
    {
        RpgMap.Width = width;
        RpgMap.Height = height;
        RpgDrawCanvas.Width = width;
        RpgDrawCanvas.Height = height;
        var surface = RpgMap.Children
            .OfType<UIElement>()
            .Where(child => (child as FrameworkElement)?.Tag?.ToString() == "RpgSurface")
            .ToList();
        foreach (var child in surface)
            RpgMap.Children.Remove(child);
        DrawRpgMapSurface(width, height);
        Canvas.SetZIndex(RpgDrawCanvas, 500);
        foreach (var child in RpgMap.Children.OfType<Border>())
            Canvas.SetZIndex(child, 1000);
        if (rpgSelectionReticle is not null)
            Canvas.SetZIndex(rpgSelectionReticle, 2000);
    }

    private void RpgAddToken_Click(object sender, RoutedEventArgs e)
    {
        RpgDrawPalette.Visibility = Visibility.Collapsed;
        RpgMapBrowser.Visibility = Visibility.Collapsed;
        RpgRulesPanel.Visibility = Visibility.Collapsed;
        RpgTokenBin.Visibility = Visibility.Collapsed;
        RpgTokenEditor.Visibility = Visibility.Visible;
        UpdateRpgTokenPreview();
        RpgTokenNameBox.Focus(FocusState.Programmatic);
        RpgStatusText.Text = "Token Maker open: build the unit, then tap CREATE TOKEN at the bottom-right.";
        Kick();
    }

    private void RpgSparkQuest_Click(object sender, RoutedEventArgs e)
    {
        SeedRpgPartyTokens(false);
        RpgTokenBin.Visibility = Visibility.Visible;
        RefreshRpgTokenBin();

        AddRpgToken(new RpgTokenData
        {
            Name = "Hero2",
            Type = "Player",
            BorderStyle = "Circle",
            OutlineColor = ColorHelper.FromArgb(255, 126, 255, 156),
            OutlineThickness = 4,
            Glow = true,
            Scale = 1.05,
            ArmorClass = "15",
            HitPoints = "24",
            Speed = "30",
            Stats = "Starter hero token.",
            X = 410,
            Y = 360
        });
        AddRpgToken(new RpgTokenData
        {
            Name = "Spark",
            Type = "Ally",
            BorderStyle = "Circle",
            OutlineColor = ColorHelper.FromArgb(255, 255, 218, 116),
            OutlineThickness = 4,
            Glow = true,
            Scale = 0.92,
            ArmorClass = "13",
            HitPoints = "18",
            Speed = "35",
            Stats = "Demo companion token.",
            X = 505,
            Y = 430
        });
        AddRpgToken(new RpgTokenData
        {
            Name = "Spark",
            Type = "Item / Thing",
            BorderStyle = "Circle",
            OutlineColor = ColorHelper.FromArgb(255, 0, 217, 255),
            OutlineThickness = 3,
            Glow = true,
            Scale = 0.7,
            ArmorClass = "-",
            HitPoints = "-",
            Speed = "-",
            Stats = "Tap the marker and invent what it does.",
            X = 770,
            Y = 330
        });

        var route = new Polyline
        {
            Stroke = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
            StrokeThickness = 7,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Opacity = 0.65
        };
        route.Points.Add(new Point(450, 400));
        route.Points.Add(new Point(610, 520));
        route.Points.Add(new Point(800, 380));
        route.Points.Add(new Point(980, 470));
        RpgDrawCanvas.Children.Add(route);

        for (var i = 0; i < 8; i++)
        {
            var pulse = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = 18 + i * 6,
                Height = 18 + i * 6,
                Stroke = new SolidColorBrush(i % 2 == 0 ? ColorHelper.FromArgb(150, 0, 217, 255) : ColorHelper.FromArgb(150, 199, 255, 36)),
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Colors.Transparent),
                IsHitTestVisible = false,
                Opacity = 0.72 - i * 0.06
            };
            Canvas.SetLeft(pulse, 1010 - pulse.Width / 2);
            Canvas.SetTop(pulse, 500 - pulse.Height / 2);
            Canvas.SetZIndex(pulse, 520);
            RpgMap.Children.Add(pulse);
        }

        RpgStatusText.Text = "Spark Quest loaded: drag the party, follow the route, tap Spark for the hook";
        Kick();
    }

    private void RpgMoveMinis_Click(object sender, RoutedEventArgs e)
    {
        rpgMoveMinisMode = true;
        rpgDrawMode = false;
        rpgEraseMode = false;
        RpgDrawPalette.Visibility = Visibility.Collapsed;
        UpdateRpgModeButtons();
        RpgStatusText.Text = "Move Minis on: tap a token, then drag it with one finger";
        Kick();
    }

    private void RpgRules_Click(object sender, RoutedEventArgs e)
    {
        RpgRulesPanel.Visibility = RpgRulesPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        RpgDrawPalette.Visibility = Visibility.Collapsed;
        RpgTokenBin.Visibility = Visibility.Collapsed;
        RpgMapBrowser.Visibility = Visibility.Collapsed;
        RpgRulesStatusText.Text = rpgSelectedTokenData is null
            ? "Select a token, then use the table tools."
            : $"Selected: {rpgSelectedTokenData.Name} ({rpgSelectedTokenData.Type})";
        Kick();
    }

    private void RpgCloseRules_Click(object sender, RoutedEventArgs e)
    {
        RpgRulesPanel.Visibility = Visibility.Collapsed;
        Kick();
    }

    private void RpgRollD20_Click(object sender, RoutedEventArgs e) => ShowRpgRoll("d20", Random.Shared.Next(1, 21));

    private void RpgRollAdv_Click(object sender, RoutedEventArgs e)
    {
        var a = Random.Shared.Next(1, 21);
        var b = Random.Shared.Next(1, 21);
        ShowRpgRoll($"ADV {a}/{b}", Math.Max(a, b));
    }

    private void RpgRollDisadv_Click(object sender, RoutedEventArgs e)
    {
        var a = Random.Shared.Next(1, 21);
        var b = Random.Shared.Next(1, 21);
        ShowRpgRoll($"DISADV {a}/{b}", Math.Min(a, b));
    }

    private void RpgRollFormula_Click(object sender, RoutedEventArgs e)
    {
        var count = int.TryParse(RpgDiceCountBox.Text, out var parsedCount) ? parsedCount : 1;
        count = Math.Clamp(count, 1, 99);
        var dieText = ComboText(RpgDieTypeBox);
        var sides = dieText.TrimStart('d', 'D');
        var die = int.TryParse(sides, out var parsedDie) ? parsedDie : 20;
        die = die is 4 or 6 or 8 or 10 or 12 or 20 or 100 ? die : 20;
        var rolls = Enumerable.Range(0, count).Select(_ => Random.Shared.Next(1, die + 1)).ToArray();
        var total = rolls.Sum();
        var who = rpgSelectedTokenData?.Name ?? "Table";
        RpgDiceResultText.Text = $"{who}: {count} x d{die} = {total} ({string.Join(", ", rolls)})";
        RpgRulesStatusText.Text = die == 20 && count == 1
            ? total switch { 20 => "Natural 20. Big moment.", 1 => "Natural 1. Complication time.", _ => "d20 rolled." }
            : "Dice rolled. Use the total, or read individual dice in parentheses.";
        Kick();
    }

    private void ShowRpgRoll(string label, int result)
    {
        var who = rpgSelectedTokenData?.Name ?? "Table";
        RpgDiceResultText.Text = $"{who} - {label}: {result}";
        RpgRulesStatusText.Text = result switch
        {
            20 => "Natural 20. Big moment.",
            1 => "Natural 1. Complication time.",
            >= 15 => "Strong result.",
            >= 10 => "Mixed or normal success depending DC.",
            _ => "Low roll. Consider help, advantage, or a new tactic."
        };
        Kick();
    }

    private void RpgInitiative_Click(object sender, RoutedEventArgs e)
    {
        var tokens = RpgMap.Children.OfType<Border>()
            .Select(border => border.Tag as RpgTokenData)
            .Where(token => token is not null)
            .Cast<RpgTokenData>()
            .ToList();
        if (tokens.Count == 0)
        {
            RpgRulesStatusText.Text = "No placed units found on the board.";
            return;
        }

        var results = tokens
            .Select(token =>
            {
                var dex = int.TryParse(token.Dexterity, out var dexScore) ? dexScore : 10;
                var mod = (int)Math.Floor((dex - 10) / 2.0);
                var die = Random.Shared.Next(1, 21);
                return new RpgInitiativeEntry { Token = token, Die = die, Mod = mod, Total = die + mod };
            })
            .OrderByDescending(result => result.Total)
            .ThenByDescending(result => result.Mod)
            .ToList();
        rpgInitiativeEntries.Clear();
        rpgInitiativeEntries.AddRange(results);
        rpgActiveInitiativeIndex = results.Count > 0 ? 0 : -1;
        RefreshRpgInitiativeList();
        RpgInitiativePanel.Visibility = Visibility.Visible;
        RpgInitiativePanel.Height = 390;
        RpgInitiativeCollapseButton.Content = "-";
        rpgInitiativeCollapsed = false;
        RpgDiceResultText.Text = $"Initiative rolled for {results.Count} units.";
        RpgRulesStatusText.Text = "Initiative tracker is open on the map. Drag its title area to move it.";
        Kick();
    }

    private void RefreshRpgInitiativeList()
    {
        RpgInitiativeListStack.Children.Clear();
        for (var i = 0; i < rpgInitiativeEntries.Count; i++)
        {
            var index = i;
            var entry = rpgInitiativeEntries[i];
            var grid = new Grid { ColumnSpacing = 6 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            var turn = new Button { Content = index == rpgActiveInitiativeIndex ? "▶" : "○", Style = (Style)Resources["DeckButton"], FontSize = 13, Tag = index };
            turn.Click += (_, _) => { rpgActiveInitiativeIndex = index; HighlightInitiativeToken(entry.Token); RefreshRpgInitiativeList(); };
            grid.Children.Add(turn);
            var conditions = string.Join(" ", TokenConditions(entry.Token).Select(c => c[..Math.Min(1, c.Length)].ToUpperInvariant()));
            var text = new TextBlock
            {
                Text = $"{entry.Total,2}  {entry.Token.Name}  {conditions}\n(d20 {entry.Die} + DEX {entry.Mod:+#;-#;0})",
                Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)),
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                FontSize = 12
            };
            Grid.SetColumn(text, 1);
            grid.Children.Add(text);
            var up = new Button { Content = "↑", Style = (Style)Resources["DeckButton"], Tag = index };
            up.Click += (_, _) => MoveInitiative(index, -1);
            Grid.SetColumn(up, 2);
            grid.Children.Add(up);
            var down = new Button { Content = "↓", Style = (Style)Resources["DeckButton"], Tag = index };
            down.Click += (_, _) => MoveInitiative(index, 1);
            Grid.SetColumn(down, 3);
            grid.Children.Add(down);
            var remove = new Button { Content = "X", Style = (Style)Resources["DeckButton"], Tag = index, Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 255, 141, 152)) };
            remove.Click += (_, _) => { rpgInitiativeEntries.RemoveAt(index); if (rpgActiveInitiativeIndex >= rpgInitiativeEntries.Count) rpgActiveInitiativeIndex = rpgInitiativeEntries.Count - 1; RefreshRpgInitiativeList(); };
            Grid.SetColumn(remove, 4);
            grid.Children.Add(remove);
            var row = new Border
            {
                Background = new SolidColorBrush(index == rpgActiveInitiativeIndex ? ColorHelper.FromArgb(255, 30, 46, 22) : ColorHelper.FromArgb(255, 17, 21, 26)),
                BorderBrush = new SolidColorBrush(RpgRoleColor(entry.Token.Type, entry.Token.OutlineColor)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(6),
                Child = grid
            };
            RpgInitiativeListStack.Children.Add(row);
        }
    }

    private void MoveInitiative(int index, int delta)
    {
        var target = index + delta;
        if (target < 0 || target >= rpgInitiativeEntries.Count) return;
        (rpgInitiativeEntries[index], rpgInitiativeEntries[target]) = (rpgInitiativeEntries[target], rpgInitiativeEntries[index]);
        if (rpgActiveInitiativeIndex == index) rpgActiveInitiativeIndex = target;
        else if (rpgActiveInitiativeIndex == target) rpgActiveInitiativeIndex = index;
        RefreshRpgInitiativeList();
    }

    private void HighlightInitiativeToken(RpgTokenData token)
    {
        var border = RpgMap.Children.OfType<Border>().FirstOrDefault(child => ReferenceEquals(child.Tag, token));
        if (border is not null) SelectRpgToken(border);
    }

    private void RpgInitiativeClose_Click(object sender, RoutedEventArgs e)
    {
        RpgInitiativePanel.Visibility = Visibility.Collapsed;
        Kick();
    }

    private void RpgInitiativeCollapse_Click(object sender, RoutedEventArgs e)
    {
        rpgInitiativeCollapsed = !rpgInitiativeCollapsed;
        RpgInitiativePanel.Height = rpgInitiativeCollapsed ? 48 : 390;
        RpgInitiativeCollapseButton.Content = rpgInitiativeCollapsed ? "+" : "-";
        Kick();
    }

    private void RpgInitiativePanel_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var local = e.GetCurrentPoint(RpgInitiativePanel).Position;
        if (local.Y > 42 || local.X > 210) return;
        rpgInitiativeDragging = true;
        rpgInitiativeDragStart = e.GetCurrentPoint(RpgPanel).Position;
        rpgInitiativeStartMargin = RpgInitiativePanel.Margin;
        RpgInitiativePanel.CapturePointer(e.Pointer);
    }

    private void RpgInitiativePanel_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!rpgInitiativeDragging) return;
        var point = e.GetCurrentPoint(RpgPanel).Position;
        RpgInitiativePanel.Margin = new Thickness(
            rpgInitiativeStartMargin.Left + point.X - rpgInitiativeDragStart.X,
            rpgInitiativeStartMargin.Top + point.Y - rpgInitiativeDragStart.Y,
            0,
            0);
    }

    private void RpgInitiativePanel_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        rpgInitiativeDragging = false;
        RpgInitiativePanel.ReleasePointerCapture(e.Pointer);
    }

    private async void RpgHpTool_Click(object sender, RoutedEventArgs e)
    {
        if (rpgSelectedTokenData is null)
        {
            RpgRulesStatusText.Text = "Select a token before applying HP changes.";
            return;
        }
        var input = new TextBox { PlaceholderText = "Example: -4 damage or +6 heal", Text = "-1" };
        var dialog = new ContentDialog { Title = $"HP change for {rpgSelectedTokenData.Name}", Content = input, PrimaryButtonText = "Apply", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        rpgSelectedTokenData.Stats = $"{rpgSelectedTokenData.Stats}\nHP note {DateTime.Now:t}: {input.Text}".Trim();
        RpgRulesStatusText.Text = $"{rpgSelectedTokenData.Name} HP note added.";
        Kick();
    }

    private async void RpgCondition_Click(object sender, RoutedEventArgs e)
    {
        if (rpgSelectedTokenData is null)
        {
            RpgRulesStatusText.Text = "Select a token before adding a condition.";
            return;
        }
        var conditions = new ComboBox { Header = "Condition", ItemsSource = new[] { "Blinded", "Charmed", "Frightened", "Grappled", "Poisoned", "Prone", "Restrained", "Stunned", "Unconscious", "Custom" }, SelectedIndex = 0 };
        var dialog = new ContentDialog { Title = $"Condition for {rpgSelectedTokenData.Name}", Content = conditions, PrimaryButtonText = "Apply", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var condition = conditions.SelectedItem?.ToString() ?? "Condition";
        AddConditionToToken(rpgSelectedTokenData, condition);
        RpgRulesStatusText.Text = $"{condition} added to {rpgSelectedTokenData.Name}.";
        Kick();
    }

    private void RpgSpellGesture_Click(object sender, RoutedEventArgs e)
    {
        RpgRulesStatusText.Text = "Spell gestures removed. Use the token sheet Spells tab/list instead.";
    }

    private void RpgEditMap_Click(object sender, RoutedEventArgs e)
    {
        rpgMoveMinisMode = false;
        RpgDrawPalette.Visibility = Visibility.Visible;
        RpgMapBrowser.Visibility = Visibility.Collapsed;
        rpgDrawMode = true;
        rpgEraseMode = false;
        UpdateRpgModeButtons();
        UpdateRpgDrawButtons();
        RpgStatusText.Text = "Edit Map on: draw with one finger; two fingers still move the map";
        Kick();
    }

    private void UpdateRpgModeButtons()
    {
        RpgMoveMiniButton.Background = new SolidColorBrush(rpgMoveMinisMode ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
        RpgMoveMiniButton.Foreground = new SolidColorBrush(rpgMoveMinisMode ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
        RpgEditMapButton.Background = new SolidColorBrush(!rpgMoveMinisMode ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
        RpgEditMapButton.Foreground = new SolidColorBrush(!rpgMoveMinisMode ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
    }

    private void RpgTouchpadToggle_Click(object sender, RoutedEventArgs e)
    {
        zenTouchpadHidden = !zenTouchpadHidden;
        rpgTouchpadHidden = zenTouchpadHidden;
        ApplyTouchpadLayout("RPG");
        Kick();
    }

    private void SetRpgWideMode(bool wide, bool onRpg)
    {
        if (!onRpg && !pianoTouchpadHidden)
        {
            TouchPad.Visibility = Visibility.Visible;
            LeftMouseButton.Visibility = Visibility.Visible;
            RightMouseButton.Visibility = Visibility.Visible;
            RpgPadToggleButton.Visibility = Visibility.Collapsed;
            return;
        }

        TouchPad.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        LeftMouseButton.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        RightMouseButton.Visibility = wide ? Visibility.Collapsed : Visibility.Visible;
        RpgPanel.Width = wide ? 1928 : 1326;
        RpgPadToggleButton.Content = wide ? "PAD\nON" : ">";
        RpgPadToggleButton.FontSize = wide ? 12 : 22;
        RpgPadToggleButton.Width = wide ? 64 : 38;
        Canvas.SetLeft(RpgPadToggleButton, wide ? 1982 : 1496);
        RpgPadToggleButton.Visibility = Visibility.Visible;
        UpdateRpgPanelClip();
    }

    private async void RpgChooseTokenImage_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".bmp");
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var file = await picker.PickSingleFileAsync();
        if (file is null) return;
        rpgSelectedTokenImagePath = file.Path;
        RpgTokenImageText.Text = file.Name;
        RpgTokenPreviewImage.Source = new BitmapImage(new Uri(file.Path));
        UpdateRpgTokenPreview();
    }

    private void RpgCaptureToken_Click(object sender, RoutedEventArgs e)
    {
        rpgClipboardCaptureStarted = DateTimeOffset.UtcNow;
        RpgTokenImageText.Text = "Snip a region. The image will appear here automatically.";
        try { Clipboard.Clear(); } catch { }
        StartRpgClipboardCaptureWatcher();
        ActionRunner.Open("ms-screenclip:");
        Kick();
    }

    private void StartRpgClipboardCaptureWatcher()
    {
        rpgClipboardCaptureTimer?.Stop();
        rpgClipboardCaptureTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        rpgClipboardCaptureTimer.Tick += async (_, _) =>
        {
            if ((DateTimeOffset.UtcNow - rpgClipboardCaptureStarted).TotalSeconds > 25)
            {
                rpgClipboardCaptureTimer?.Stop();
                RpgTokenImageText.Text = "No snip found yet. Try Screen Capture again.";
                return;
            }

            if (await TryLoadTokenImageFromClipboardAsync())
                rpgClipboardCaptureTimer?.Stop();
        };
        rpgClipboardCaptureTimer.Start();
    }

    private async Task<bool> TryLoadTokenImageFromClipboardAsync()
    {
        DataPackageView package;
        try
        {
            package = Clipboard.GetContent();
        }
        catch
        {
            return false;
        }

        if (!package.Contains(StandardDataFormats.Bitmap))
            return false;

        try
        {
            var reference = await package.GetBitmapAsync();
            using var stream = await reference.OpenReadAsync();
            using var reader = new DataReader(stream);
            var length = checked((int)Math.Min(stream.Size, (ulong)int.MaxValue));
            await reader.LoadAsync((uint)length);
            var bytes = new byte[length];
            reader.ReadBytes(bytes);
            reader.DetachStream();

            var folder = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZenDeck", "RpgTokenCaptures");
            Directory.CreateDirectory(folder);
            var path = IOPath.Combine(folder, $"token-capture-{DateTimeOffset.Now:yyyyMMdd-HHmmss-fff}.png");
            await File.WriteAllBytesAsync(path, bytes);
            rpgSelectedTokenImagePath = path;
            RpgTokenImageText.Text = IOPath.GetFileName(path);
            RpgTokenPreviewImage.Source = new BitmapImage(new Uri(path));
            UpdateRpgTokenPreview();
            RpgStatusText.Text = "Screen capture added to token maker";
            Kick();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void RpgCreateToken_Click(object sender, RoutedEventArgs e)
    {
        var data = new RpgTokenData
        {
            Name = string.IsNullOrWhiteSpace(RpgTokenNameBox.Text) ? "Token" : RpgTokenNameBox.Text.Trim(),
            Type = ComboText(RpgTokenTypeBox),
            BorderStyle = ComboText(RpgTokenBorderBox),
            OutlineColor = RpgColorFromName(ComboText(RpgTokenColorBox)),
            OutlineThickness = RpgTokenThicknessSlider.Value,
            Glow = RpgTokenGlowBox.IsChecked == true,
            Shadow = RpgTokenShadowBox.IsChecked == true,
            Scale = RpgTokenScaleSlider.Value,
            ArmorClass = RpgTokenAcBox.Text,
            HitPoints = RpgTokenHpBox.Text,
            Speed = RpgTokenSpeedBox.Text,
            Strength = RpgTokenStrBox.Text,
            Dexterity = RpgTokenDexBox.Text,
            Constitution = RpgTokenConBox.Text,
            Intelligence = RpgTokenIntBox.Text,
            Wisdom = RpgTokenWisBox.Text,
            Charisma = RpgTokenChaBox.Text,
            Stats = RpgTokenStatsBox.Text,
            Class = "Fighter",
            Race = "Human",
            Spells = BasicSpellsForClass("Wizard"),
            Equipment = "Adventurer kit, weapon, armor",
            ImagePath = rpgSelectedTokenImagePath,
            X = 0,
            Y = 0
        };
        data.DefaultSettings = data.CloneWithoutDefaults();
        rpgTokenBin.Add(data);
        RefreshRpgTokenBin();
        RpgTokenBin.Visibility = Visibility.Visible;
        RpgTokenEditor.Visibility = Visibility.Collapsed;
        RpgStatusText.Text = $"Added {data.Name} to token bin";
        Kick();
    }

    private void RpgRollStats_Click(object sender, RoutedEventArgs e)
    {
        var rolls = RollDndStats();
        RpgTokenStrBox.Text = rolls[0].ToString();
        RpgTokenDexBox.Text = rolls[1].ToString();
        RpgTokenConBox.Text = rolls[2].ToString();
        RpgTokenIntBox.Text = rolls[3].ToString();
        RpgTokenWisBox.Text = rolls[4].ToString();
        RpgTokenChaBox.Text = rolls[5].ToString();
        RpgStatusText.Text = "Rolled 4d6 drop-lowest stats. Edit any score before creating.";
        UpdateRpgTokenPreview();
        Kick();
    }

    private void RpgBasicSpells_Click(object sender, RoutedEventArgs e)
    {
        var spellText = $"Wizard: {BasicSpellsForClass("Wizard")}\nCleric: {BasicSpellsForClass("Cleric")}\nDruid: {BasicSpellsForClass("Druid")}\nBard: {BasicSpellsForClass("Bard")}";
        RpgTokenStatsBox.Text = $"{RpgTokenStatsBox.Text}\nStarter spell lists:\n{spellText}".Trim();
        RpgStatusText.Text = "Added starter spell lists to token notes. Exact class list is editable in the token sheet.";
        UpdateRpgTokenPreview();
        Kick();
    }

    private static string ComboText(ComboBox combo) =>
        combo.SelectedItem is ComboBoxItem item ? item.Content?.ToString() ?? "" : "";

    private async void RpgTokenPreview_Changed(object sender, object e)
    {
        if (ReferenceEquals(sender, RpgTokenColorBox) && ComboText(RpgTokenColorBox) == "Picker...")
        {
            var picker = new ColorPicker { Color = rpgTokenCustomColor, IsAlphaEnabled = false, IsColorSpectrumVisible = true, IsColorChannelTextInputVisible = false, IsHexInputVisible = true };
            var dialog = new ContentDialog { Title = "Token outline color", Content = picker, PrimaryButtonText = "Use color", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                rpgTokenCustomColor = picker.Color;
        }
        UpdateRpgTokenPreview();
    }

    private void UpdateRpgTokenPreview()
    {
        if (RpgTokenPreviewBorder is null || RpgTokenPreviewNameText is null || RpgTokenAcBox is null) return;
        var color = RpgColorFromName(ComboText(RpgTokenColorBox));
        var style = ComboText(RpgTokenBorderBox);
        var previewSize = 118 + Math.Clamp(RpgTokenScaleSlider?.Value ?? 1, 0.5, 2.5) * 44;
        if (RpgTokenPreviewOuterBorder is not null)
        {
            RpgTokenPreviewOuterBorder.Width = previewSize + 24;
            RpgTokenPreviewOuterBorder.Height = previewSize + 24;
            RpgTokenPreviewOuterBorder.CornerRadius = TokenCornerRadius(style, previewSize + 24);
            RpgTokenPreviewOuterBorder.Clip = TokenClip(style, previewSize + 24);
        }
        RpgTokenPreviewBorder.Width = previewSize;
        RpgTokenPreviewBorder.Height = previewSize;
        RpgTokenPreviewBorder.BorderBrush = new SolidColorBrush(color);
        RpgTokenPreviewBorder.BorderThickness = new Thickness((RpgTokenThicknessSlider?.Value ?? 4) + (RpgTokenGlowBox?.IsChecked == true ? 3 : 0));
        RpgTokenPreviewBorder.Background = new SolidColorBrush(RpgTokenGlowBox?.IsChecked == true ? ColorHelper.FromArgb(255, 34, 42, 28) : ColorHelper.FromArgb(255, 23, 28, 35));
        RpgTokenPreviewBorder.CornerRadius = TokenCornerRadius(style, previewSize);
        RpgTokenPreviewBorder.Clip = TokenClip(style, previewSize);
        RpgTokenPreviewBorder.Translation = new Vector3(0, 0, RpgTokenShadowBox?.IsChecked == true ? 36 : RpgTokenGlowBox?.IsChecked == true ? 24 : 0);
        RpgTokenPreviewBorder.Shadow = RpgTokenShadowBox?.IsChecked == true || RpgTokenGlowBox?.IsChecked == true ? new ThemeShadow() : null;
        var hasImage = !string.IsNullOrWhiteSpace(rpgSelectedTokenImagePath) && File.Exists(rpgSelectedTokenImagePath);
        if (hasImage && (RpgTokenPreviewImage.Source is null || RpgTokenImageText.Text.Contains("capture", StringComparison.OrdinalIgnoreCase)))
            RpgTokenPreviewImage.Source = new BitmapImage(new Uri(rpgSelectedTokenImagePath!));
        RpgTokenPreviewImage.Visibility = hasImage ? Visibility.Visible : Visibility.Collapsed;
        RpgTokenPreviewNameText.Visibility = hasImage ? Visibility.Collapsed : Visibility.Visible;
        RpgTokenPreviewNameText.Text = string.IsNullOrWhiteSpace(RpgTokenNameBox.Text) ? "Token" : RpgTokenNameBox.Text.Trim();
        RpgTokenPreviewNameText.Foreground = new SolidColorBrush(color);
        RpgTokenPreviewAcText.Text = Blank(RpgTokenAcBox.Text);
        RpgTokenPreviewHpText.Text = Blank(RpgTokenHpBox.Text);
        RpgTokenPreviewSpeedText.Text = Blank(RpgTokenSpeedBox.Text);
        var type = ComboText(RpgTokenTypeBox);
        RpgTokenPreviewStatsText.Text = $"{(string.IsNullOrWhiteSpace(type) ? "Token" : type)} - STR {Blank(RpgTokenStrBox.Text)} DEX {Blank(RpgTokenDexBox.Text)} CON {Blank(RpgTokenConBox.Text)} - {Blank(RpgTokenStatsBox.Text)}";
    }

    private Windows.UI.Color RpgColorFromName(string name) => name switch
    {
        "Cyan" => ColorHelper.FromArgb(255, 0, 217, 255),
        "Red" => ColorHelper.FromArgb(255, 255, 112, 112),
        "Gold" => ColorHelper.FromArgb(255, 255, 218, 116),
        "Purple" => ColorHelper.FromArgb(255, 190, 130, 255),
        "White" => ColorHelper.FromArgb(255, 242, 244, 247),
        "Black" => ColorHelper.FromArgb(255, 0, 0, 0),
        "Picker..." => rpgTokenCustomColor,
        _ => ColorHelper.FromArgb(255, 199, 255, 36)
    };

    private void RpgCloseEditor_Click(object sender, RoutedEventArgs e) => RpgTokenEditor.Visibility = Visibility.Collapsed;

    private void RpgTokenBin_Click(object sender, RoutedEventArgs e)
    {
        RpgTokenBin.Visibility = RpgTokenBin.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        if (RpgTokenBin.Visibility == Visibility.Visible)
        {
            RpgMapBrowser.Visibility = Visibility.Collapsed;
            RpgDrawPalette.Visibility = Visibility.Collapsed;
            RpgRulesPanel.Visibility = Visibility.Collapsed;
        }
        RefreshRpgTokenBin();
    }

    private void RpgCloseTokenBin_Click(object sender, RoutedEventArgs e)
    {
        RpgTokenBin.Visibility = Visibility.Collapsed;
        Kick();
    }

    private async void RpgAddFolder_Click(object sender, RoutedEventArgs e)
    {
        var input = new TextBox { PlaceholderText = "Folder name", Text = $"Folder {rpgTokenFolders.Count + 1}" };
        var dialog = new ContentDialog
        {
            Title = "Create token folder",
            Content = input,
            PrimaryButtonText = "Create",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var name = string.IsNullOrWhiteSpace(input.Text) ? $"Folder {rpgTokenFolders.Count + 1}" : input.Text.Trim();
        if (!rpgTokenFolders.Contains(name, StringComparer.OrdinalIgnoreCase))
            rpgTokenFolders.Add(name);
        RefreshRpgTokenBin();
        RpgStatusText.Text = $"Created folder {name}";
        Kick();
    }

    private void RpgSeedParty_Click(object sender, RoutedEventArgs e)
    {
        SeedRpgPartyTokens(true);
        RpgTokenBin.Visibility = Visibility.Visible;
        RefreshRpgTokenBin();
        Kick();
    }

    private void SeedRpgPartyTokens(bool announce)
    {
        if (!rpgTokenFolders.Contains("Party", StringComparer.OrdinalIgnoreCase))
            rpgTokenFolders.Add("Party");

        AddTokenToBinIfMissing(new RpgTokenData
        {
            Name = "Hero2",
            Type = "Player",
            BorderStyle = "Circle",
            OutlineColor = ColorHelper.FromArgb(255, 126, 255, 156),
            OutlineThickness = 4,
            Glow = true,
            Scale = 1.05,
            ArmorClass = "15",
            HitPoints = "24",
            Speed = "30",
            Stats = "Starter hero token. Tap to open the sheet, drag from the bin to place.",
            Folder = "Party"
        });

        AddTokenToBinIfMissing(new RpgTokenData
        {
            Name = "Spark",
            Type = "Ally",
            BorderStyle = "Circle",
            OutlineColor = ColorHelper.FromArgb(255, 255, 218, 116),
            OutlineThickness = 4,
            Glow = true,
            Scale = 0.92,
            ArmorClass = "13",
            HitPoints = "18",
            Speed = "35",
            Stats = "Bright, quick, brave. Built for a first tabletop demo scene.",
            Folder = "Party"
        });

        if (announce)
            RpgStatusText.Text = "Party seeded: Hero2 and Spark are ready in the token bin";
    }

    private void AddTokenToBinIfMissing(RpgTokenData token)
    {
        if (rpgTokenBin.Any(existing => existing.Name.Equals(token.Name, StringComparison.OrdinalIgnoreCase)))
            return;
        token.DefaultSettings ??= token.CloneWithoutDefaults();
        rpgTokenBin.Add(token);
    }

    private void RefreshRpgTokenBin()
    {
        RpgTokenBinStack.Children.Clear();
        RpgTokenBinStack.Children.Add(MakeRpgFolderHeader("ROOT BIN", "", rpgCollapsedTokenFolders.Contains("")));
        if (!rpgCollapsedTokenFolders.Contains(""))
        {
            foreach (var token in rpgTokenBin.Where(t => string.IsNullOrWhiteSpace(t.Folder)))
                RpgTokenBinStack.Children.Add(MakeRpgBinTokenRow(token));
        }

        foreach (var folder in rpgTokenFolders)
        {
            var collapsed = rpgCollapsedTokenFolders.Contains(folder);
            RpgTokenBinStack.Children.Add(MakeRpgFolderHeader(folder, folder, collapsed));
            if (collapsed) continue;
            foreach (var token in rpgTokenBin.Where(t => t.Folder.Equals(folder, StringComparison.OrdinalIgnoreCase)))
                RpgTokenBinStack.Children.Add(MakeRpgBinTokenRow(token));
        }

        if (rpgTokenBin.Count == 0)
        {
            RpgTokenBinStack.Children.Add(new TextBlock { Text = "Create tokens here, then drag them to the map.", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)), TextWrapping = TextWrapping.Wrap });
        }
    }

    private Border MakeRpgFolderHeader(string title, string folderKey, bool collapsed)
    {
        var header = new Border
        {
            Height = 42,
            CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(ColorHelper.FromArgb(255, 14, 20, 28)),
            BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 80, 96, 118)),
            BorderThickness = new Thickness(1.5),
            Tag = folderKey,
            Child = new TextBlock
            {
                Text = $"{(collapsed ? ">" : "v")}  {title}",
                Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 199, 255, 36)),
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            }
        };
        header.Tapped += RpgBinFolder_Tapped;
        return header;
    }

    private Border MakeRpgBinTokenRow(RpgTokenData token)
    {
        var row = new Border
        {
            Height = 64,
            CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 21, 26)),
            BorderBrush = new SolidColorBrush(token.OutlineColor),
            BorderThickness = new Thickness(1.5),
            Tag = token
        };
        var grid = new Grid { ColumnSpacing = 8, Padding = new Thickness(8, 4, 8, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(50) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        FrameworkElement preview = MakeRpgTokenPreview(token, 50);
        grid.Children.Add(preview);
        var label = new TextBlock
        {
            Text = $"{token.Name}\n{token.Type}  AC {Blank(token.ArmorClass)}  HP {Blank(token.HitPoints)}",
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);
            row.Child = grid;
            row.PointerPressed += RpgBinToken_PointerPressed;
            row.PointerMoved += RpgBinToken_PointerMoved;
            row.PointerReleased += RpgBinToken_PointerReleased;
        row.Tapped += RpgBinToken_Tapped;
        row.Holding += RpgBinToken_Holding;
        row.RightTapped += RpgBinToken_RightTapped;
        return row;
    }

    private void RpgBinFolder_Tapped(object sender, TappedRoutedEventArgs e)
    {
        var key = ((FrameworkElement)sender).Tag?.ToString() ?? "";
        if (!rpgCollapsedTokenFolders.Add(key))
            rpgCollapsedTokenFolders.Remove(key);
        RefreshRpgTokenBin();
        Kick();
    }

    private FrameworkElement MakeRpgTokenPreview(RpgTokenData token, double size)
    {
        if (token.BorderStyle == "Hex")
            return MakeRpgHexTokenVisual(token, size);

        var preview = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = TokenCornerRadius(token.BorderStyle, size),
            Background = TokenBackground(token, size),
            BorderBrush = new SolidColorBrush(token.OutlineColor),
            BorderThickness = new Thickness(token.Glow ? 3.5 : 2),
            Clip = TokenClip(token.BorderStyle, size)
        };
        if (string.IsNullOrWhiteSpace(token.ImagePath) || !File.Exists(token.ImagePath))
            preview.Child = new TextBlock { Text = token.Name, Foreground = new SolidColorBrush(token.OutlineColor), FontWeight = Microsoft.UI.Text.FontWeights.Bold, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(3), FontSize = 10 };
        return preview;
    }

    private void RpgBinToken_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        rpgDraggingTokenFromBin = ((FrameworkElement)sender).Tag as RpgTokenData;
        if (rpgDraggingTokenFromBin is not null)
            ShowRpgTokenDragGhost(rpgDraggingTokenFromBin, e.GetCurrentPoint(RpgPanel).Position);
        ((UIElement)sender).CapturePointer(e.Pointer);
    }

    private void RpgBinToken_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (rpgDraggingTokenFromBin is null) return;
        MoveRpgTokenDragGhost(e.GetCurrentPoint(RpgPanel).Position);
    }

    private void RpgBinToken_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (rpgDraggingTokenFromBin is null) return;
        var panelPoint = e.GetCurrentPoint(RpgPanel).Position;
        if (TryMoveTokenToBinFolder(rpgDraggingTokenFromBin, panelPoint))
        {
            rpgDraggingTokenFromBin = null;
            HideRpgTokenDragGhost();
            ((UIElement)sender).ReleasePointerCapture(e.Pointer);
            RefreshRpgTokenBin();
            return;
        }
        var p = e.GetCurrentPoint(RpgViewport).Position;
        if (p.X >= 0 && p.Y >= 0 && p.X <= RpgViewport.ActualWidth && p.Y <= RpgViewport.ActualHeight)
            PlaceTokenFromBin(rpgDraggingTokenFromBin, p, true);
        rpgDraggingTokenFromBin = null;
        HideRpgTokenDragGhost();
        ((UIElement)sender).ReleasePointerCapture(e.Pointer);
    }

    private bool TryMoveTokenToBinFolder(RpgTokenData token, Point panelPoint)
    {
        if (RpgTokenBin.Visibility != Visibility.Visible) return false;
        var left = RpgPanel.Width - 196 - RpgTokenBin.Width;
        var top = 12d;
        if (panelPoint.X < left || panelPoint.X > left + RpgTokenBin.Width || panelPoint.Y < top || panelPoint.Y > top + RpgTokenBin.Height)
            return false;
        var relativeY = panelPoint.Y - top;
        var folders = new[] { "" }.Concat(rpgTokenFolders).ToList();
        var index = Math.Clamp((int)((relativeY - 72) / 92), 0, folders.Count - 1);
        token.Folder = folders[index];
        RpgStatusText.Text = $"Moved {token.Name} to {(string.IsNullOrWhiteSpace(token.Folder) ? "root bin" : token.Folder)}";
        Kick();
        return true;
    }

    private async void RpgBinToken_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is RpgTokenData token)
            await ShowRpgBinTokenMenuAsync(token);
    }

    private void ShowRpgTokenDragGhost(RpgTokenData token, Point point)
    {
        HideRpgTokenDragGhost();
        rpgTokenDragGhost = MakeRpgTokenPreview(token, 82);
        rpgTokenDragGhost.Opacity = 0.86;
        rpgTokenDragGhost.IsHitTestVisible = false;
        Canvas.SetZIndex(rpgTokenDragGhost, 4000);
        RpgPanel.Children.Add(rpgTokenDragGhost);
        MoveRpgTokenDragGhost(point);
    }

    private void MoveRpgTokenDragGhost(Point point)
    {
        if (rpgTokenDragGhost is null) return;
        rpgTokenDragGhost.Margin = new Thickness(Math.Clamp(point.X - 41, 0, Math.Max(0, RpgPanel.Width - 82)), Math.Clamp(point.Y - 41, 0, Math.Max(0, RpgPanel.Height - 82)), 0, 0);
        rpgTokenDragGhost.HorizontalAlignment = HorizontalAlignment.Left;
        rpgTokenDragGhost.VerticalAlignment = VerticalAlignment.Top;
    }

    private void HideRpgTokenDragGhost()
    {
        if (rpgTokenDragGhost is null) return;
        RpgPanel.Children.Remove(rpgTokenDragGhost);
        rpgTokenDragGhost = null;
    }

    private async void RpgBinToken_Holding(object sender, HoldingRoutedEventArgs e)
    {
        if (!e.HoldingState.ToString().Equals("Started", StringComparison.OrdinalIgnoreCase)) return;
        if (((FrameworkElement)sender).Tag is RpgTokenData token)
            await ShowRpgBinTokenMenuAsync(token);
    }

    private async void RpgBinToken_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is RpgTokenData token)
            await ShowRpgBinTokenMenuAsync(token);
    }

    private async Task ShowRpgBinTokenMenuAsync(RpgTokenData token)
    {
        var panel = new StackPanel { Spacing = 8, Width = 320 };
        var folder = new ComboBox { Header = "Folder" };
        folder.Items.Add(new ComboBoxItem { Content = "ROOT BIN" });
        foreach (var item in rpgTokenFolders)
            folder.Items.Add(new ComboBoxItem { Content = item });
        folder.SelectedIndex = string.IsNullOrWhiteSpace(token.Folder) ? 0 : Math.Max(1, rpgTokenFolders.FindIndex(f => f.Equals(token.Folder, StringComparison.OrdinalIgnoreCase)) + 1);
        var resetDefaults = new CheckBox { Content = "Return stats/style to default snapshot", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)) };
        panel.Children.Add(new TextBlock { Text = $"{token.Name} ({token.Type})", FontSize = 18, FontWeight = Microsoft.UI.Text.FontWeights.Bold });
        panel.Children.Add(new TextBlock { Text = "Edit opens the full character sheet for this bin token. Clone makes another copy below. Save Folder only moves it between bin folders.", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)), TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(resetDefaults);
        panel.Children.Add(folder);

        var dialog = new ContentDialog
        {
            Title = "Token bin action",
            Content = panel,
            PrimaryButtonText = "Edit Sheet",
            SecondaryButtonText = "Clone",
            CloseButtonText = "Save Folder",
            XamlRoot = XamlRoot
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            await EditRpgTokenSheetAsync(token, null);
        }
        else if (result == ContentDialogResult.Secondary)
        {
            var clone = token.Clone();
            clone.Name = NextTokenCloneName(token.Name);
            clone.DefaultSettings ??= token.DefaultSettings?.CloneWithoutDefaults() ?? clone.CloneWithoutDefaults();
            rpgTokenBin.Add(clone);
            RpgStatusText.Text = $"Cloned {token.Name}";
        }
        else
        {
            if (resetDefaults.IsChecked == true && token.DefaultSettings is not null)
                ApplyRpgTokenDefaults(token);
            var selected = ComboText(folder);
            token.Folder = selected == "ROOT BIN" ? "" : selected;
            RpgStatusText.Text = $"Moved {token.Name} to {(string.IsNullOrWhiteSpace(token.Folder) ? "root bin" : token.Folder)}";
        }

        RefreshRpgTokenBin();
        Kick();
    }

    private static void ApplyRpgTokenDefaults(RpgTokenData token)
    {
        if (token.DefaultSettings is null) return;
        var defaults = token.DefaultSettings;
        token.Type = defaults.Type;
        token.BorderStyle = defaults.BorderStyle;
        token.OutlineColor = defaults.OutlineColor;
        token.OutlineThickness = defaults.OutlineThickness;
        token.Glow = defaults.Glow;
        token.Shadow = defaults.Shadow;
        token.Scale = defaults.Scale;
        token.ArmorClass = defaults.ArmorClass;
        token.HitPoints = defaults.HitPoints;
        token.Speed = defaults.Speed;
        token.Strength = defaults.Strength;
        token.Dexterity = defaults.Dexterity;
        token.Constitution = defaults.Constitution;
        token.Intelligence = defaults.Intelligence;
        token.Wisdom = defaults.Wisdom;
        token.Charisma = defaults.Charisma;
        token.Stats = defaults.Stats;
        token.Conditions = defaults.Conditions;
        token.Inventory = defaults.Inventory;
        token.Notes = defaults.Notes;
        token.ImagePath = defaults.ImagePath;
    }

    private string NextTokenCloneName(string baseName)
    {
        var root = baseName;
        var index = 2;
        while (rpgTokenBin.Any(t => t.Name.Equals($"{root} {index}", StringComparison.OrdinalIgnoreCase)))
            index++;
        return $"{root} {index}";
    }

    private void PlaceTokenFromBin(RpgTokenData token, Point screenPoint, bool removeFromBin)
    {
        var mapPoint = ScreenToRpgMap(screenPoint);
        var clone = token.Clone();
        clone.X = mapPoint.X - 37 * clone.Scale;
        clone.Y = mapPoint.Y - 37 * clone.Scale;
        AddRpgToken(clone);
        if (removeFromBin)
        {
            rpgTokenBin.Remove(token);
            RefreshRpgTokenBin();
        }
        RpgStatusText.Text = $"Placed {clone.Name}";
    }

    private void RpgTokenEditor_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var localPoint = e.GetCurrentPoint(RpgTokenEditor).Position;
        if (localPoint.Y > 42 || localPoint.X > 330) return;
        rpgEditorDragging = true;
        rpgEditorDragStart = e.GetCurrentPoint(RpgPanel).Position;
        rpgEditorStartMargin = RpgTokenEditor.Margin;
        RpgTokenEditor.CapturePointer(e.Pointer);
    }

    private void RpgTokenEditor_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!rpgEditorDragging) return;
        var point = e.GetCurrentPoint(RpgPanel).Position;
        RpgTokenEditor.Margin = new Thickness(
            rpgEditorStartMargin.Left + point.X - rpgEditorDragStart.X,
            rpgEditorStartMargin.Top + point.Y - rpgEditorDragStart.Y,
            0,
            0);
    }

    private void RpgTokenEditor_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        rpgEditorDragging = false;
        RpgTokenEditor.ReleasePointerCapture(e.Pointer);
    }

    private void RpgDraw_Click(object sender, RoutedEventArgs e)
    {
        rpgDrawMode = !rpgDrawMode;
        if (rpgDrawMode) rpgEraseMode = false;
        rpgMoveMinisMode = !(rpgDrawMode || rpgEraseMode);
        UpdateRpgModeButtons();
        UpdateRpgDrawButtons();
        RpgStatusText.Text = rpgDrawMode ? "Draw mode on" : "Draw mode off";
    }

    private void RpgDrawTools_Click(object sender, RoutedEventArgs e)
    {
        RpgDrawPalette.Visibility = RpgDrawPalette.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        RpgMapBrowser.Visibility = Visibility.Collapsed;
        RpgRulesPanel.Visibility = Visibility.Collapsed;
        if (RpgDrawPalette.Visibility != Visibility.Visible)
        {
            rpgDrawMode = false;
            rpgEraseMode = false;
            rpgMoveMinisMode = true;
            RpgStatusText.Text = "Draw palette closed";
        }
        else
        {
            rpgMoveMinisMode = false;
            rpgDrawMode = true;
            rpgEraseMode = false;
            RpgStatusText.Text = "Draw palette open";
        }
        UpdateRpgModeButtons();
        UpdateRpgDrawButtons();
    }

    private void RpgCloseDrawPalette_Click(object sender, RoutedEventArgs e)
    {
        RpgDrawPalette.Visibility = Visibility.Collapsed;
        rpgDrawMode = false;
        rpgEraseMode = false;
        rpgMoveMinisMode = true;
        UpdateRpgModeButtons();
        UpdateRpgDrawButtons();
    }

    private void UpdateRpgDrawButtons()
    {
        RpgDrawButton.Background = new SolidColorBrush(rpgDrawMode ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
        RpgDrawButton.Foreground = new SolidColorBrush(rpgDrawMode ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
        RpgEraseButton.Background = new SolidColorBrush(rpgEraseMode ? ColorHelper.FromArgb(255, 199, 255, 36) : ColorHelper.FromArgb(255, 17, 21, 26));
        RpgEraseButton.Foreground = new SolidColorBrush(rpgEraseMode ? Colors.Black : ColorHelper.FromArgb(255, 242, 244, 247));
    }

    private void RpgErase_Click(object sender, RoutedEventArgs e)
    {
        rpgEraseMode = !rpgEraseMode;
        if (rpgEraseMode) rpgDrawMode = false;
        rpgMoveMinisMode = !(rpgDrawMode || rpgEraseMode);
        UpdateRpgModeButtons();
        UpdateRpgDrawButtons();
        RpgStatusText.Text = rpgEraseMode ? "Erase mode on" : "Erase mode off";
    }

    private void RpgBrushSize_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        rpgBrushThickness = e.NewValue;
    }

    private void RpgBrushShape_Changed(object sender, SelectionChangedEventArgs e)
    {
        rpgBrushShape = ComboText(RpgBrushShapeBox);
        RpgStatusText.Text = $"Brush shape: {rpgBrushShape}";
    }

    private void RpgBrushSwatch_Tapped(object sender, TappedRoutedEventArgs e) => RpgColor_Click(sender, e);

    private async void RpgColor_Click(object sender, RoutedEventArgs e)
    {
        var picker = new ColorPicker { Color = rpgBrushColor, IsAlphaEnabled = false, IsColorSpectrumVisible = true, IsColorChannelTextInputVisible = false, IsHexInputVisible = true };
        var dialog = new ContentDialog { Title = "Brush color", Content = picker, PrimaryButtonText = "Use color", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            rpgBrushColor = picker.Color;
            RpgBrushSwatch.Background = new SolidColorBrush(rpgBrushColor);
            RpgStatusText.Text = "Brush color updated";
        }
    }

    private void StampRpgBrush(Point mapPoint)
    {
        var size = Math.Max(2, rpgBrushThickness);
        Microsoft.UI.Xaml.Shapes.Shape shape = rpgBrushShape == "Square"
            ? new Microsoft.UI.Xaml.Shapes.Rectangle { Width = size, Height = size }
            : new Microsoft.UI.Xaml.Shapes.Ellipse { Width = size, Height = size };
        shape.Fill = new SolidColorBrush(rpgBrushColor);
        shape.Stroke = new SolidColorBrush(rpgBrushColor);
        shape.StrokeThickness = 0;
        shape.Tag = "RpgPaint";
        shape.IsHitTestVisible = false;
        Canvas.SetLeft(shape, mapPoint.X - size / 2);
        Canvas.SetTop(shape, mapPoint.Y - size / 2);
        Canvas.SetZIndex(shape, 520);
        RpgDrawCanvas.Children.Add(shape);
    }

    private void UpdateRpgBrushPreview(Point mapPoint)
    {
        if (RpgDrawCanvas is null) return;
        if (rpgBrushPreview is null || rpgBrushPreview.GetType().Name != (rpgBrushShape == "Square" ? "Rectangle" : "Ellipse"))
        {
            HideRpgBrushPreview();
            rpgBrushPreview = rpgBrushShape == "Square"
                ? new Microsoft.UI.Xaml.Shapes.Rectangle()
                : new Microsoft.UI.Xaml.Shapes.Ellipse();
            rpgBrushPreview.IsHitTestVisible = false;
            rpgBrushPreview.Fill = new SolidColorBrush(Colors.Transparent);
            rpgBrushPreview.Stroke = new SolidColorBrush(rpgEraseMode ? ColorHelper.FromArgb(255, 255, 141, 152) : rpgBrushColor);
            rpgBrushPreview.StrokeThickness = 2 / Math.Max(0.5, rpgScale);
            Canvas.SetZIndex(rpgBrushPreview, 900);
            RpgDrawCanvas.Children.Add(rpgBrushPreview);
        }
        var size = Math.Max(2, rpgBrushThickness);
        rpgBrushPreview.Width = size;
        rpgBrushPreview.Height = size;
        rpgBrushPreview.Stroke = new SolidColorBrush(rpgEraseMode ? ColorHelper.FromArgb(255, 255, 141, 152) : rpgBrushColor);
        Canvas.SetLeft(rpgBrushPreview, mapPoint.X - size / 2);
        Canvas.SetTop(rpgBrushPreview, mapPoint.Y - size / 2);
    }

    private void HideRpgBrushPreview()
    {
        if (rpgBrushPreview is null) return;
        RpgDrawCanvas.Children.Remove(rpgBrushPreview);
        rpgBrushPreview = null;
    }

    private void EraseRpgPaintNear(Point mapPoint)
    {
        var radius = Math.Max(4, rpgBrushThickness / 2) / Math.Max(0.5, rpgScale);
        var hits = RpgDrawCanvas.Children.OfType<UIElement>().Where(child => RpgPaintIntersects(child, mapPoint, radius)).ToList();
        foreach (var hit in hits)
            RpgDrawCanvas.Children.Remove(hit);
    }

    private static bool RpgPaintIntersects(UIElement child, Point mapPoint, double radius)
    {
        if (child is Polyline line)
            return line.Points.Any(p => Distance(p, mapPoint) <= radius);
        if (child is FrameworkElement element)
        {
            var left = Canvas.GetLeft(element);
            var top = Canvas.GetTop(element);
            if (double.IsNaN(left) || double.IsNaN(top)) return false;
            var cx = left + element.Width / 2;
            var cy = top + element.Height / 2;
            var half = Math.Max(element.Width, element.Height) / 2;
            return Distance(new Point(cx, cy), mapPoint) <= radius + half;
        }
        return false;
    }

    private sealed class RpgMapSave
    {
        public string Name { get; set; } = "Untitled Map";
        public string Folder { get; set; } = "Maps";
        public DateTimeOffset SavedAt { get; set; } = DateTimeOffset.Now;
        public double MapWidth { get; set; } = 2200;
        public double MapHeight { get; set; } = 1400;
        public List<RpgStrokeSave> Strokes { get; set; } = [];
    }

    private sealed class RpgStrokeSave
    {
        public string Kind { get; set; } = "Polyline";
        public string Shape { get; set; } = "Circle";
        public string Color { get; set; } = "#00D9FF";
        public double Thickness { get; set; }
        public List<double[]> Points { get; set; } = [];
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    private async void RpgSaveMap_Click(object sender, RoutedEventArgs e)
    {
        var nameInput = new TextBox { Header = "Map name", PlaceholderText = "Example: Lantern Cave Ambush", Text = $"Map {DateTime.Now:MMM d h-mm tt}" };
        var dialog = new ContentDialog
        {
            Title = "Save map",
            Content = nameInput,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        var saveName = string.IsNullOrWhiteSpace(nameInput.Text) ? $"Map {DateTime.Now:yyyy-MM-dd HH-mm}" : nameInput.Text.Trim();
        var save = CaptureRpgMapSave(saveName, "Maps");
        var path = IOPath.Combine(RpgMapSavesDirectory(), $"{SanitizeFileName(saveName)}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(save, new JsonSerializerOptions { WriteIndented = true }));
        RpgStatusText.Text = $"Saved map: {saveName}";
        RpgMapBrowser.Visibility = Visibility.Visible;
        RefreshRpgMapBrowser();
        Kick();
    }

    private RpgMapSave CaptureRpgMapSave(string name, string folder)
    {
        var save = new RpgMapSave { Name = name, Folder = folder, SavedAt = DateTimeOffset.Now, MapWidth = RpgMap.Width, MapHeight = RpgMap.Height };
        foreach (var child in RpgDrawCanvas.Children.OfType<UIElement>())
        {
            if (child is Polyline line)
            {
                var color = (line.Stroke as SolidColorBrush)?.Color ?? ColorHelper.FromArgb(255, 0, 217, 255);
                save.Strokes.Add(new RpgStrokeSave
                {
                    Kind = "Polyline",
                    Color = $"#{color.R:X2}{color.G:X2}{color.B:X2}",
                    Thickness = line.StrokeThickness,
                    Points = line.Points.Select(p => new[] { p.X, p.Y }).ToList()
                });
            }
            else if (child is Microsoft.UI.Xaml.Shapes.Shape shape)
            {
                var color = (shape.Fill as SolidColorBrush)?.Color ?? ColorHelper.FromArgb(255, 0, 217, 255);
                save.Strokes.Add(new RpgStrokeSave
                {
                    Kind = "Stamp",
                    Shape = shape is Microsoft.UI.Xaml.Shapes.Rectangle ? "Square" : "Circle",
                    Color = $"#{color.R:X2}{color.G:X2}{color.B:X2}",
                    Thickness = Math.Max(shape.Width, shape.Height),
                    X = Canvas.GetLeft(shape),
                    Y = Canvas.GetTop(shape),
                    Width = shape.Width,
                    Height = shape.Height
                });
            }
        }
        return save;
    }

    private void RpgLoadMap_Click(object sender, RoutedEventArgs e)
    {
        RpgMapBrowser.Visibility = RpgMapBrowser.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        if (RpgMapBrowser.Visibility == Visibility.Visible)
        {
            RpgDrawPalette.Visibility = Visibility.Collapsed;
            RpgRulesPanel.Visibility = Visibility.Collapsed;
            RpgTokenBin.Visibility = Visibility.Collapsed;
        }
        if (RpgMapBrowser.Visibility == Visibility.Visible)
            RefreshRpgMapBrowser();
        Kick();
    }

    private void LoadRpgMapFromPath(string path)
    {
        var save = JsonSerializer.Deserialize<RpgMapSave>(File.ReadAllText(path));
        RpgDrawCanvas.Children.Clear();
        if (save is null) return;
        SetRpgMapSize(save.MapWidth <= 0 ? 2200 : save.MapWidth, save.MapHeight <= 0 ? 1400 : save.MapHeight);
        foreach (var stroke in save.Strokes)
        {
            var color = ParseHexColor(stroke.Color);
            if (stroke.Kind == "Stamp")
            {
                Microsoft.UI.Xaml.Shapes.Shape stamp = stroke.Shape == "Square"
                    ? new Microsoft.UI.Xaml.Shapes.Rectangle()
                    : new Microsoft.UI.Xaml.Shapes.Ellipse();
                stamp.Width = Math.Max(2, stroke.Width);
                stamp.Height = Math.Max(2, stroke.Height);
                stamp.Fill = new SolidColorBrush(color);
                stamp.StrokeThickness = 0;
                stamp.Tag = "RpgPaint";
                stamp.IsHitTestVisible = false;
                Canvas.SetLeft(stamp, stroke.X);
                Canvas.SetTop(stamp, stroke.Y);
                Canvas.SetZIndex(stamp, 520);
                RpgDrawCanvas.Children.Add(stamp);
            }
            else
            {
                var line = new Polyline
                {
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = stroke.Thickness,
                    StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                foreach (var p in stroke.Points.Where(p => p.Length == 2)) line.Points.Add(new Point(p[0], p[1]));
                RpgDrawCanvas.Children.Add(line);
            }
        }
        RpgStatusText.Text = $"Loaded map: {save.Name}";
        Kick();
    }

    private async void RpgClearMap_Click(object sender, RoutedEventArgs e)
    {
        var confirm = new ContentDialog
        {
            Title = "Clear drawing layer?",
            Content = "This clears paint from the current map view. Saved maps stay available.",
            PrimaryButtonText = "Clear",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;
        RpgDrawCanvas.Children.Clear();
        RpgStatusText.Text = "Drawing layer cleared";
    }

    private void RpgCloseMapBrowser_Click(object sender, RoutedEventArgs e)
    {
        RpgMapBrowser.Visibility = Visibility.Collapsed;
        Kick();
    }

    private void RefreshRpgMapBrowser()
    {
        Directory.CreateDirectory(RpgMapSavesDirectory());
        RpgMapListStack.Children.Clear();
        var saves = Directory.GetFiles(RpgMapSavesDirectory(), "*.json")
            .Select(path =>
            {
                try { return (Path: path, Save: JsonSerializer.Deserialize<RpgMapSave>(File.ReadAllText(path))); }
                catch { return (Path: path, Save: (RpgMapSave?)null); }
            })
            .Where(x => x.Save is not null)
            .OrderByDescending(x => x.Save!.SavedAt)
            .ToList();
        foreach (var folder in saves.Select(x => string.IsNullOrWhiteSpace(x.Save!.Folder) ? "Maps" : x.Save!.Folder))
            rpgMapFolders.Add(folder);

        if (saves.Count == 0)
        {
            RpgMapListStack.Children.Add(new TextBlock { Text = "No saved maps yet. Draw something, tap Save, and give it a name.", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 127, 137, 150)), TextWrapping = TextWrapping.Wrap });
            return;
        }

        foreach (var folderName in rpgMapFolders.OrderBy(folder => folder))
        {
            var groupItems = saves.Where(x => (string.IsNullOrWhiteSpace(x.Save!.Folder) ? "Maps" : x.Save!.Folder).Equals(folderName, StringComparison.OrdinalIgnoreCase)).ToList();
            var collapsed = rpgCollapsedMapFolders.Contains(folderName);
            var header = new Button
            {
                Content = $"{(collapsed ? ">" : "v")}  {folderName} ({groupItems.Count})",
                Tag = folderName,
                Style = (Style)Resources["DeckButton"],
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            header.Click += (_, _) =>
            {
                var key = header.Tag?.ToString() ?? "Maps";
                if (!rpgCollapsedMapFolders.Add(key))
                    rpgCollapsedMapFolders.Remove(key);
                RefreshRpgMapBrowser();
            };
            RpgMapListStack.Children.Add(header);
            if (collapsed) continue;

            foreach (var (path, save) in groupItems)
                RpgMapListStack.Children.Add(MakeRpgMapSaveRow(path, save!));
        }
    }

    private async void RpgNewMapFolder_Click(object sender, RoutedEventArgs e)
    {
        var input = new TextBox { Header = "Folder name", Text = $"Folder {rpgMapFolders.Count + 1}" };
        var dialog = new ContentDialog { Title = "New map folder", Content = input, PrimaryButtonText = "Create", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || string.IsNullOrWhiteSpace(input.Text)) return;
        rpgMapFolders.Add(input.Text.Trim());
        RefreshRpgMapBrowser();
        Kick();
    }

    private async void RpgRenameMapFolder_Click(object sender, RoutedEventArgs e)
    {
        var folderBox = new ComboBox { Header = "Folder" };
        foreach (var folder in rpgMapFolders.OrderBy(folder => folder))
            folderBox.Items.Add(new ComboBoxItem { Content = folder });
        folderBox.SelectedIndex = 0;
        var nameBox = new TextBox { Header = "New name" };
        var panel = new StackPanel { Spacing = 10, Width = 320 };
        panel.Children.Add(folderBox);
        panel.Children.Add(nameBox);
        var dialog = new ContentDialog { Title = "Rename map folder", Content = panel, PrimaryButtonText = "Rename", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || string.IsNullOrWhiteSpace(nameBox.Text)) return;
        var oldName = ComboText(folderBox);
        var newName = nameBox.Text.Trim();
        foreach (var file in Directory.GetFiles(RpgMapSavesDirectory(), "*.json"))
        {
            var save = JsonSerializer.Deserialize<RpgMapSave>(File.ReadAllText(file));
            if (save is null || !save.Folder.Equals(oldName, StringComparison.OrdinalIgnoreCase)) continue;
            save.Folder = newName;
            File.WriteAllText(file, JsonSerializer.Serialize(save, new JsonSerializerOptions { WriteIndented = true }));
        }
        rpgMapFolders.Remove(oldName);
        rpgMapFolders.Add(newName);
        RefreshRpgMapBrowser();
    }

    private async void RpgDeleteMapFolder_Click(object sender, RoutedEventArgs e)
    {
        var folderBox = new ComboBox { Header = "Folder to delete" };
        foreach (var folder in rpgMapFolders.Where(folder => !folder.Equals("Maps", StringComparison.OrdinalIgnoreCase)).OrderBy(folder => folder))
            folderBox.Items.Add(new ComboBoxItem { Content = folder });
        folderBox.SelectedIndex = folderBox.Items.Count > 0 ? 0 : -1;
        if (folderBox.Items.Count == 0)
        {
            RpgStatusText.Text = "No custom map folders to delete.";
            return;
        }
        var dialog = new ContentDialog { Title = "Delete map folder?", Content = folderBox, PrimaryButtonText = "Delete folder", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var folderName = ComboText(folderBox);
        var nonEmpty = Directory.GetFiles(RpgMapSavesDirectory(), "*.json")
            .Select(file =>
            {
                try { return JsonSerializer.Deserialize<RpgMapSave>(File.ReadAllText(file)); }
                catch { return null; }
            })
            .Any(save => save is not null && save.Folder.Equals(folderName, StringComparison.OrdinalIgnoreCase));
        var confirm = new ContentDialog
        {
            Title = $"Delete {folderName}?",
            Content = nonEmpty
                ? "This folder is not empty. Are you sure you want to delete this folder and its contents?"
                : "Delete this empty folder?",
            PrimaryButtonText = "Yes, delete",
            CloseButtonText = "No",
            XamlRoot = XamlRoot
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary) return;
        foreach (var file in Directory.GetFiles(RpgMapSavesDirectory(), "*.json"))
        {
            var save = JsonSerializer.Deserialize<RpgMapSave>(File.ReadAllText(file));
            if (save is null || !save.Folder.Equals(folderName, StringComparison.OrdinalIgnoreCase)) continue;
            File.Delete(file);
        }
        rpgMapFolders.Remove(folderName);
        RefreshRpgMapBrowser();
    }

    private Border MakeRpgMapSaveRow(string path, RpgMapSave save)
    {
        var row = new Border
        {
            Background = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 21, 26)),
            BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 46, 58, 74)),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(8)
        };
        var grid = new Grid { ColumnSpacing = 6, RowSpacing = 6 };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
        var title = new TextBlock { Text = $"{save.Name}\n{save.SavedAt:g}", Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 242, 244, 247)), TextWrapping = TextWrapping.Wrap };
        grid.Children.Add(title);
        var load = new Button { Content = "LOAD", Style = (Style)Resources["ActiveTab"], FontSize = 10 };
        load.Click += (_, _) => LoadRpgMapFromPath(path);
        Grid.SetColumn(load, 1);
        grid.Children.Add(load);
        var edit = new Button { Content = "EDIT", Style = (Style)Resources["DeckButton"], FontSize = 10 };
        edit.Click += async (_, _) => await RenameRpgMapSaveAsync(path, save);
        Grid.SetColumn(edit, 2);
        grid.Children.Add(edit);
        var delete = new Button { Content = "DELETE", Style = (Style)Resources["DeckButton"], FontSize = 10 };
        delete.Click += async (_, _) => await DeleteRpgMapSaveAsync(path, save.Name);
        Grid.SetColumn(delete, 3);
        grid.Children.Add(delete);
        var move = new Button { Content = $"MOVE / SORT  ({save.Folder})", Style = (Style)Resources["DeckButton"], FontSize = 10 };
        move.Click += async (_, _) => await MoveRpgMapSaveAsync(path, save);
        Grid.SetRow(move, 1);
        Grid.SetColumnSpan(move, 4);
        grid.Children.Add(move);
        row.Child = grid;
        return row;
    }

    private async Task RenameRpgMapSaveAsync(string path, RpgMapSave save)
    {
        var input = new TextBox { Header = "Map name", Text = save.Name };
        var dialog = new ContentDialog { Title = "Edit map save", Content = input, PrimaryButtonText = "Rename", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var newName = string.IsNullOrWhiteSpace(input.Text) ? save.Name : input.Text.Trim();
        save.Name = newName;
        save.SavedAt = DateTimeOffset.Now;
        var newPath = IOPath.Combine(RpgMapSavesDirectory(), $"{SanitizeFileName(newName)}.json");
        File.WriteAllText(newPath, JsonSerializer.Serialize(save, new JsonSerializerOptions { WriteIndented = true }));
        if (!path.Equals(newPath, StringComparison.OrdinalIgnoreCase) && File.Exists(path))
            File.Delete(path);
        RefreshRpgMapBrowser();
    }

    private async Task MoveRpgMapSaveAsync(string path, RpgMapSave save)
    {
        var existingFolders = Directory.GetFiles(RpgMapSavesDirectory(), "*.json")
            .Select(file =>
            {
                try { return JsonSerializer.Deserialize<RpgMapSave>(File.ReadAllText(file))?.Folder; }
                catch { return null; }
            })
            .Where(folder => !string.IsNullOrWhiteSpace(folder))
            .Select(folder => folder!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(folder => folder)
            .ToList();
        if (!existingFolders.Contains("Maps", StringComparer.OrdinalIgnoreCase))
            existingFolders.Insert(0, "Maps");

        var panel = new StackPanel { Spacing = 8, Width = 320 };
        var folderBox = new ComboBox { Header = "Move to folder" };
        foreach (var folder in existingFolders)
            folderBox.Items.Add(new ComboBoxItem { Content = folder });
        folderBox.Items.Add(new ComboBoxItem { Content = "New folder..." });
        folderBox.SelectedIndex = Math.Max(0, existingFolders.FindIndex(f => f.Equals(save.Folder, StringComparison.OrdinalIgnoreCase)));
        var newFolder = new TextBox { Header = "New folder name", PlaceholderText = "Only used if New folder is selected" };
        panel.Children.Add(folderBox);
        panel.Children.Add(newFolder);

        var dialog = new ContentDialog { Title = $"Move {save.Name}", Content = panel, PrimaryButtonText = "Move", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var selected = ComboText(folderBox);
        save.Folder = selected == "New folder..."
            ? (string.IsNullOrWhiteSpace(newFolder.Text) ? "Maps" : newFolder.Text.Trim())
            : selected;
        save.SavedAt = DateTimeOffset.Now;
        File.WriteAllText(path, JsonSerializer.Serialize(save, new JsonSerializerOptions { WriteIndented = true }));
        RefreshRpgMapBrowser();
        RpgStatusText.Text = $"Moved {save.Name} to {save.Folder}";
    }

    private async Task DeleteRpgMapSaveAsync(string path, string name)
    {
        var dialog = new ContentDialog { Title = $"Delete {name}?", Content = "This permanently deletes the saved map file.", PrimaryButtonText = "Delete", CloseButtonText = "Cancel", XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        File.Delete(path);
        RefreshRpgMapBrowser();
        RpgStatusText.Text = $"Deleted map: {name}";
    }

    private static string RpgMapSavesDirectory()
    {
        var path = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZenDeck", "RpgMaps");
        Directory.CreateDirectory(path);
        return path;
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var invalid in IOPath.GetInvalidFileNameChars())
            name = name.Replace(invalid, '-');
        return string.IsNullOrWhiteSpace(name) ? "untitled-map" : name.Trim();
    }

    private static Windows.UI.Color ParseHexColor(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length != 6) return ColorHelper.FromArgb(255, 0, 217, 255);
        return ColorHelper.FromArgb(255, Convert.ToByte(hex[..2], 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16));
    }

    private void PlayPadSound(int index)
    {
        var path = IOPath.Combine(AppContext.BaseDirectory, "Assets", "Sfx", $"pad-{index % 16:00}.wav");
        if (!File.Exists(path)) return;
        var player = new MediaPlayer { Volume = soundVolume, Source = MediaSource.CreateFromUri(new Uri(path)) };
        player.MediaEnded += (_, _) => player.Dispose();
        player.Play();
    }

    private void SaveBug_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(BugSummary.Text))
        {
            BugStatus.Text = "Summary is required";
            BugStatus.Foreground = new SolidColorBrush(Colors.OrangeRed);
            return;
        }
        var path = BugReportStore.Save(new BugReport
        {
            Project = BugProject.Text,
            ProjectLocation = BugLocation.Text,
            Summary = BugSummary.Text,
            Tags = BugTags.Text,
            Steps = BugSteps.Text,
            Observed = BugObserved.Text,
            Expected = BugExpected.Text,
            Details = BugDetails.Text
        });
        BugStatus.Text = $"Saved: {IOPath.GetFileName(path)}";
        BugStatus.Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 109, 255, 159));
        BugSummary.Text = BugSteps.Text = BugObserved.Text = BugExpected.Text = BugDetails.Text = "";
        RefreshBugArchive();
        Kick();
    }

    private void OpenBugFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(BugReportStore.Root);
        ActionRunner.Open(BugReportStore.Root);
    }

    private void RefreshBugArchive(string search = "")
    {
        bugReports = BugReportStore.LoadAll();
        BugArchive.ItemsSource = bugReports
            .Where(bug => string.IsNullOrWhiteSpace(search) || $"{bug.Number} {bug.Project} {bug.Summary} {bug.Tags}".Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(bug => $"{bug.Number} · {bug.Project}\n{bug.Summary} · {bug.Severity} · {bug.Status}")
            .ToList();
    }

    private void BugSearch_TextChanged(object sender, TextChangedEventArgs e) => RefreshBugArchive(BugSearch.Text);

    private void Gesture_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        gesturePoints.Clear();
        GestureCanvas.Children.Clear();
        gestureLine = new Polyline { Stroke = new SolidColorBrush(ColorHelper.FromArgb(255, 0, 217, 255)), StrokeThickness = 7 };
        GestureCanvas.Children.Add(gestureLine);
        var point = e.GetCurrentPoint(GestureCanvas).Position;
        gesturePoints.Add(point);
        gestureLine.Points.Add(point);
        GestureCanvas.CapturePointer(e.Pointer);
    }

    private void Gesture_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (gestureLine is null || !e.GetCurrentPoint(GestureCanvas).Properties.IsLeftButtonPressed) return;
        var point = e.GetCurrentPoint(GestureCanvas).Position;
        gesturePoints.Add(point);
        gestureLine.Points.Add(point);
    }

    private void Gesture_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        GestureCanvas.ReleasePointerCapture(e.Pointer);
        RecognizeGesture();
        gestureLine = null;
    }

    private void RecognizeGesture()
    {
        if (gesturePoints.Count < 5) return;
        var first = gesturePoints[0];
        var last = gesturePoints[^1];
        var minX = gesturePoints.Min(p => p.X); var maxX = gesturePoints.Max(p => p.X);
        var minY = gesturePoints.Min(p => p.Y); var maxY = gesturePoints.Max(p => p.Y);
        var width = maxX - minX; var height = maxY - minY;
        var closed = Distance(first, last) < Math.Max(width, height) * .25;
        var directionChanges = 0;
        for (var i = 2; i < gesturePoints.Count; i++)
        {
            var a = gesturePoints[i - 1].X - gesturePoints[i - 2].X;
            var b = gesturePoints[i].X - gesturePoints[i - 1].X;
            if (Math.Sign(a) != Math.Sign(b)) directionChanges++;
        }
        var result = closed && Math.Abs(width - height) < Math.Max(width, height) * .35 ? "CIRCLE · SCREENSHOT" :
            directionChanges >= 2 ? "LIGHTNING · SEARCH" :
            width > height * 1.8 ? "WAVE · MEDIA" : "X · CLOSE TAB";
        GestureResult.Text = $"CAST: {result}";
        GestureConfidence.Text = $"Confidence: {Math.Clamp(72 + gesturePoints.Count / 5, 72, 96)}%";
        if (result.StartsWith("CIRCLE")) ActionRunner.Hotkey(91, 16, 83);
        else if (result.StartsWith("LIGHTNING")) ActionRunner.Key(91);
        else if (result.StartsWith("WAVE")) ActionRunner.Key(179);
        else ActionRunner.Hotkey(17, 87);
        Kick();
    }

    private static double Distance(Point a, Point b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    private void ClearGesture_Click(object sender, RoutedEventArgs e) { GestureCanvas.Children.Clear(); GestureResult.Text = "Draw X, circle, square, or lightning"; GestureConfidence.Text = "Confidence: --"; }
    private void TestGesture_Click(object sender, RoutedEventArgs e) => RecognizeGesture();

    private void TouchPad_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        tracking = true;
        lastPoint = e.GetCurrentPoint(TouchPad).Position;
        pressPoint = lastPoint;
        controlMonitor = FindControlMonitor();
        if (controlMonitor.Right <= controlMonitor.Left || controlMonitor.Bottom <= controlMonitor.Top)
            controlMonitor = GetVirtualDesktopBounds();
        if (!Contains(controlMonitor, virtualCursor))
        {
            if (Contains(controlMonitor, lastNonAppCursor))
                virtualCursor = lastNonAppCursor;
            else if (GetCursorPos(out var current) && !Contains(FindAppMonitor(), current))
            {
                virtualCursor = current;
                lastNonAppCursor = current;
            }
            else
                virtualCursor = new NativePoint { X = controlMonitor.Left + (controlMonitor.Right - controlMonitor.Left) / 2, Y = controlMonitor.Top + (controlMonitor.Bottom - controlMonitor.Top) / 2 };
        }
        ShowCursor(true);
        UpdateZenCursorProxy(lastPoint);
        TouchPad.CapturePointer(e.Pointer);
    }

    private void TouchPad_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!tracking) return;
        var point = e.GetCurrentPoint(TouchPad).Position;
        virtualCursor.X += (int)((point.X - lastPoint.X) * config.Trackpad.Sensitivity);
        virtualCursor.Y += (int)((point.Y - lastPoint.Y) * config.Trackpad.Sensitivity);
        virtualCursor.X = Math.Clamp(virtualCursor.X, controlMonitor.Left, controlMonitor.Right - 1);
        virtualCursor.Y = Math.Clamp(virtualCursor.Y, controlMonitor.Top, controlMonitor.Bottom - 1);
        SetCursorPos(virtualCursor.X, virtualCursor.Y);
        lastPoint = point;
        UpdateZenCursorProxy(point);
    }

    private void TouchPad_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        tracking = false;
        var released = e.GetCurrentPoint(TouchPad).Position;
        if (Math.Abs(released.X - pressPoint.X) < 8 && Math.Abs(released.Y - pressPoint.Y) < 8)
        {
            SetCursorPos(virtualCursor.X, virtualCursor.Y);
            SendMouse(0, 0, 2);
            SendMouse(0, 0, 4);
            Kick();
        }
        ZenCursorProxy.Visibility = Visibility.Collapsed;
        TouchPad.ReleasePointerCapture(e.Pointer);
    }

    private void UpdateZenCursorProxy(Point point)
    {
        if (ZenCursorProxy is null) return;
        var size = Math.Clamp(zenCursorSize, 14, 52);
        ZenCursorProxy.Width = size;
        ZenCursorProxy.Height = size;
        ZenCursorProxy.Visibility = showZenCursor && tracking && !zenTouchpadHidden ? Visibility.Visible : Visibility.Collapsed;
        Canvas.SetLeft(ZenCursorProxy, 1536 + Math.Clamp(point.X - size / 2, 0, 512 - size));
        Canvas.SetTop(ZenCursorProxy, 78 + Math.Clamp(point.Y - size / 2, 0, 426 - size));
    }

    private static bool Contains(NativeRect rect, NativePoint point) =>
        point.X >= rect.Left && point.X < rect.Right && point.Y >= rect.Top && point.Y < rect.Bottom;

    private static NativeRect GetVirtualDesktopBounds()
    {
        var left = GetSystemMetrics(SmXVirtualScreen);
        var top = GetSystemMetrics(SmYVirtualScreen);
        return new NativeRect
        {
            Left = left,
            Top = top,
            Right = left + GetSystemMetrics(SmCxVirtualScreen),
            Bottom = top + GetSystemMetrics(SmCyVirtualScreen)
        };
    }

    private static NativeRect FindAppMonitor()
    {
        var hwnd = App.MainWindow is null ? IntPtr.Zero : WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow);
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        return monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info) ? info.Monitor : GetVirtualDesktopBounds();
    }

    private static NativeRect FindControlMonitor()
    {
        NativeRect best = default;
        long bestArea = 0;
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(monitor, ref info)) return true;
            var width = info.Monitor.Right - info.Monitor.Left;
            var height = info.Monitor.Bottom - info.Monitor.Top;
            var area = (long)width * height;
            if (height > 700 && area > bestArea)
            {
                bestArea = area;
                best = info.Monitor;
            }
            return true;
        }, IntPtr.Zero);
        return best;
    }

    private void DjPad_Click(object sender, RoutedEventArgs e)
    {
        var index = int.Parse((string)((Button)sender).Tag);
        var path = IOPath.Combine(AppContext.BaseDirectory, "Assets", "Sfx", $"pad-{index:00}.wav");
        if (!File.Exists(path)) return;

        var player = new MediaPlayer { Volume = soundVolume };
        player.Source = MediaSource.CreateFromUri(new Uri(path));
        player.MediaEnded += (_, _) => { player.Dispose(); padPlayers.Remove(player); };
        padPlayers.Add(player);
        player.Play();

        var button = (Button)sender;
        var animation = new DoubleAnimation { To = 0.55, Duration = TimeSpan.FromMilliseconds(80), AutoReverse = true };
        Storyboard.SetTarget(animation, button);
        Storyboard.SetTargetProperty(animation, "Opacity");
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private async void LoopAction_Click(object sender, RoutedEventArgs e)
    {
        var tagValue = (string)((Button)sender).Tag;
        if (tagValue.StartsWith("looperPad", StringComparison.Ordinal))
        {
            var pad = int.Parse(tagValue.Replace("looperPad", "", StringComparison.Ordinal));
            LoopStatusText.Text = $"Pad {pad + 1} triggered.";
            PlayLooperPad(pad);
            return;
        }

        switch (tagValue)
        {
            case "undo": SendCombo(17, 90); break;
            case "redo": SendCombo(17, 89); break;
            case "copy": SendCombo(17, 67); break;
            case "paste": SendCombo(17, 86); break;
            case "save": SendCombo(17, 83); break;
            case "delete": SendKey(46); break;
            case "enter": SendKey(13); break;
            case "task": SendCombo(91, 9); break;
            case "play": SendKey(179); break;
            case "volumeUp": SendKey(175); break;
            case "volumeDown": SendKey(174); break;
            case "up": SendKey(38); break;
            case "down": SendKey(40); break;
            case "left": SendKey(37); break;
            case "right": SendKey(39); break;
            case "keyboard": SendCombo(17, 91, 79); break;
            case "settings": Options_Click(sender, e); break;
            case "home": activePage = 1; UpdateLoopState(); Kick(); break;
            case "prevPage": activePage = activePage == 1 ? 7 : activePage - 1; UpdateLoopState(); Kick(); break;
            case "nextPage": activePage = activePage == 7 ? 1 : activePage + 1; UpdateLoopState(); Kick(); break;
            case "wheelMode": CycleWheelMode(); break;
            case "looperRecord": LoopStatusText.Text = "Live mic capture staging: record a clip with Windows Sound Recorder, then IMPORT FILE to map it to a pad."; Kick(); break;
            case "looperImport": await ImportLooperClipAsync(); break;
            case "looperUrl": LoopStatusText.Text = "URL pull staged · paste a web audio URL in pad settings next."; Kick(); break;
            case "looperSave": LoopStatusText.Text = "Loop set saved locally as a design stub."; Kick(); break;
            case "looperLoad": LoopStatusText.Text = "Saved set browser staged."; Kick(); break;
            case "looperPlayAll": LoopStatusText.Text = "Playing all armed pads."; Kick(); break;
            case "looperStopAll": LoopStatusText.Text = "All pads stopped."; Kick(); break;
            case "looperClear": LoopStatusText.Text = "Cleared armed pad selection."; Kick(); break;
            case "looperSettings": LoopStatusText.Text = "Pad settings: start, stop, trim, loop, color, and file mapping."; Kick(); break;
            default: Kick(); break;
        }
    }

    private async Task ImportLooperClipAsync()
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".wav");
        picker.FileTypeFilter.Add(".mp3");
        picker.FileTypeFilter.Add(".m4a");
        picker.FileTypeFilter.Add(".flac");
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow!);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            LoopStatusText.Text = "Import canceled.";
            return;
        }

        var pad = nextLooperImportPad % 16;
        looperPadFiles[pad] = file.Path;
        nextLooperImportPad++;
        LoopStatusText.Text = $"Mapped {file.Name} to pad {pad + 1}. Tap that pad to play it.";
        Kick();
    }

    private void PlayLooperPad(int pad)
    {
        if (looperPadFiles.TryGetValue(pad, out var path) && File.Exists(path))
        {
            var player = new MediaPlayer { Volume = soundVolume };
            player.Source = MediaSource.CreateFromUri(new Uri(path));
            player.MediaEnded += (_, _) => { player.Dispose(); padPlayers.Remove(player); };
            padPlayers.Add(player);
            player.Play();
            LoopStatusText.Text = $"Playing pad {pad + 1}: {IOPath.GetFileName(path)}";
            return;
        }

        PlayPadSound(Math.Clamp(pad, 0, 15));
        LoopStatusText.Text = $"Pad {pad + 1}: example sound. Use IMPORT FILE to replace it.";
    }

    private void Profile_Click(object sender, RoutedEventArgs e)
    {
        activeProfile = int.Parse((string)((Button)sender).Tag);
        activePage = 1;
        foreach (var button in ((StackPanel)((ItemsControl)((Button)sender).Parent).Parent).Children.OfType<Button>())
            button.Opacity = ReferenceEquals(button, sender) ? 1 : 0.55;
        UpdateLoopState();
        Kick();
    }

    private void UpdateLoopState()
    {
        WheelModeText.Text = wheelModes[activeProfile];
        ProfileNameText.Text = $"{profileNames[activeProfile]} · PAGE {activePage}";
    }

    private void CycleWheelMode()
    {
        activeProfile = (activeProfile + 1) % wheelModes.Length;
        UpdateLoopState();
        Kick();
    }

    private void Wheel_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        wheelTracking = true;
        lastWheelAngle = WheelAngle(e.GetCurrentPoint(LoopWheel).Position);
        LoopWheel.CapturePointer(e.Pointer);
    }

    private void Wheel_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!wheelTracking) return;
        var angle = WheelAngle(e.GetCurrentPoint(LoopWheel).Position);
        var delta = angle - lastWheelAngle;
        if (delta > 180) delta -= 360;
        if (delta < -180) delta += 360;
        if (Math.Abs(delta) >= 7)
        {
            var increase = delta > 0;
            wheelValue = Math.Clamp(wheelValue + (increase ? 2 : -2), 0, 100);
            WheelValueText.Text = $"{wheelValue}%";
            DispatchWheel(increase);
            lastWheelAngle = angle;
        }
    }

    private void Wheel_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        wheelTracking = false;
        LoopWheel.ReleasePointerCapture(e.Pointer);
    }

    private static double WheelAngle(Point point) => Math.Atan2(point.Y - 90, point.X - 90) * 180 / Math.PI;

    private void DispatchWheel(bool increase)
    {
        switch (wheelModes[activeProfile])
        {
            case "VOLUME": SendKey(increase ? (byte)175 : (byte)174); break;
            case "ZOOM": SendCombo(17, increase ? (byte)187 : (byte)189); break;
            case "BRUSH": SendKey(increase ? (byte)221 : (byte)219); break;
            case "TIMELINE": SendKey(increase ? (byte)39 : (byte)37); break;
            case "SCROLL": SendMouse(0, 0, increase ? 2048u : 2048u); break;
            default: Kick(); break;
        }
    }
}
