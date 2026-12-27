using Microsoft.UI.Windowing;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using System.Runtime.InteropServices;
using System.Globalization;

namespace JitVault.Desktop;

internal sealed partial class Shell : Window
{
    private readonly Grid bar = new() { Height = 38 };
    private readonly Grid root = new();
    private readonly Border page = new();
    private readonly Border toast = new() { VerticalAlignment = V.Bottom, HorizontalAlignment = H.Center,
        CornerRadius = new CornerRadius(12), Margin = new Thickness(20), Padding = new Thickness(18, 12, 18, 12),
        Visibility = Visibility.Collapsed, IsHitTestVisible = false };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private long lastInput, toastUntil, clearAt;
    private uint copied;
    private bool ko = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";
    private bool dark = true, closed, busy;
    private VaultSession? vault;
    private ContentDialog? dialog;
    private string? selectedPath;
    private string T(string en, string kr) => ko ? kr : en;

    public Shell()
    {
        Title = "JIT VAULT";
        Content = root;
        ExtendsContentIntoTitleBar = true;
        root.Children.Add(Rows(bar, page));
        root.Children.Add(toast);
        SetTitleBar(bar);
        var bounds = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        double scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        int width = Math.Min(bounds.Width, (int)(1140 * scale));
        int height = Math.Min(bounds.Height, (int)(754 * scale));
        AppWindow.MoveAndResize(new(bounds.X + (bounds.Width - width) / 2, bounds.Y + (bounds.Height - height) / 2, width, height));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = Math.Min(width, (int)(790 * scale));
            presenter.PreferredMinimumHeight = Math.Min(height, (int)(510 * scale));
        }

        LoadPreferences();
        root.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => Activity()), true);
        root.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler((_, _) => Activity()), true);
        root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, e) =>
        {
            Activity();
            if (vault != null && e.Key == VirtualKey.L &&
                Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
                    .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down))
            {
                e.Handled = true;
                Lock();
            }
        }), true);
        timer.Tick += (_, _) => Tick();
        timer.Start();
        Closed += (_, _) =>
        {
            closed = true;
            timer.Stop();
            Lock();
        };
        Welcome();
        RunViewChecks();
    }

    partial void RunViewChecks();

    private static string Preferences => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "JIT STUDIO", "Vault", "appearance.txt");

    private void LoadPreferences()
    {
        try
        {
            if (!File.Exists(Preferences)) return;
            var text = File.ReadAllText(Preferences);
            ko = text.StartsWith("ko", StringComparison.Ordinal);
            dark = text.EndsWith("dark", StringComparison.Ordinal);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private void Change(bool language)
    {
        if (language) ko = !ko;
        else dark = !dark;
        if (vault == null) Welcome();
        else ShowPage(section);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Preferences)!);
            File.WriteAllText(Preferences, T("en ", "ko ") + (dark ? "dark" : "light"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { Notify(T("Could not save preferences.", "설정을 저장할 수 없습니다.")); }
    }

    private void ApplyTitleTheme()
    {
        var title = AppWindow.TitleBar;
        bar.Background = BarFill;
        bar.Children.Clear();
        var brand = Row(9, Icon("logo", Accent, 19), Label("JIT VAULT", 13, BarText, 650));
        brand.Margin = new Thickness(18, 0, 0, 0);
        bar.Children.Add(brand);
        title.BackgroundColor = title.InactiveBackgroundColor = BarFill.Color;
        title.ButtonBackgroundColor = title.ButtonInactiveBackgroundColor = BarFill.Color;
        title.ButtonForegroundColor = title.ForegroundColor = BarText.Color;
        title.InactiveForegroundColor = title.ButtonInactiveForegroundColor = Muted.Color;
        title.ButtonHoverBackgroundColor = Tint.Color;
        title.ButtonHoverForegroundColor = TextInk.Color;
        title.ButtonPressedBackgroundColor = Line.Color;
        title.ButtonPressedForegroundColor = TextInk.Color;
    }

    private void Display(FrameworkElement view)
    {
        root.RequestedTheme = dark ? ElementTheme.Dark : ElementTheme.Light;
        root.Background = Paper;
        ApplyTitleTheme();
        toast.Visibility = Visibility.Collapsed;
        page.Child = view;
        Fade(view);
    }

    private void Notify(string message)
    {
        toast.Background = Cyan;
        toast.Child = Label(message, 14, Navy, 600);
        toast.Visibility = Visibility.Visible;
        toastUntil = Environment.TickCount64 + 3600;
        Fade(toast);
    }

    private void Activity()
    {
        long now = Environment.TickCount64;
        if (vault != null && now - lastInput >= 300000) Lock();
        lastInput = now;
    }

    private void Tick()
    {
        long now = Environment.TickCount64;
        if (now >= toastUntil) toast.Visibility = Visibility.Collapsed;
        if (copied != 0 && now >= clearAt) ClearCopy();
        if (vault != null && now - lastInput >= 300000) Lock();
    }

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    private void ClearCopy()
    {
        if (copied == 0) return;
        try
        {
            if (GetClipboardSequenceNumber() == copied) Clipboard.Clear();
            copied = 0;
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or InvalidOperationException) { clearAt = Environment.TickCount64 + 1000; }
    }

    private void Copy(string value, bool audit)
    {
        if (vault == null || string.IsNullOrEmpty(value)) return;
        try
        {
            var package = new DataPackage();
            package.SetText(value);
            if (!Clipboard.SetContentWithOptions(package, new ClipboardContentOptions
                { IsAllowedInHistory = false, IsRoamable = false })) throw new COMException();
            copied = GetClipboardSequenceNumber();
            clearAt = Environment.TickCount64 + 30000;
            Notify(T("Copied · Clears in 30 seconds", "복사했습니다 · 30초 후 삭제됩니다"));
            if (audit) TrySave(vault.RecordCopy);
        }
        catch (Exception e) when (e is COMException or UnauthorizedAccessException or InvalidOperationException) { Notify(T("Clipboard unavailable.", "클립보드를 사용할 수 없습니다.")); }
    }

    private string Error(Exception e) => e switch
    {
        UnlockException => T("Check the master password or file integrity.", "마스터 비밀번호 또는 파일 손상을 확인하세요."),
        ChangedFileException => T("File changed. Lock and reopen the vault.", "파일이 변경되었습니다. 잠근 뒤 다시 열어 주세요."),
        _ => T("Could not write or open the file. Check access, free space and file name.",
               "파일을 열거나 저장할 수 없습니다. 권한, 디스크 공간, 파일 이름을 확인하세요.")
    };

    private bool TrySave(Action action)
    {
        try { action(); return true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        { Notify(Error(e)); return false; }
    }

    private void Lock()
    {
        var previous = vault;
        vault = null;
        dialog?.Hide();
        dialog = null;
        ClearCopy();
        if (closed)
        {
            page.Child = null;
            if (previous != null)
            {
                try { previous.Lock(); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { }
            }
            return;
        }
        Welcome();
        if (previous != null) TrySave(previous.Lock);
    }
}
