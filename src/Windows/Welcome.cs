using Microsoft.Windows.Storage.Pickers;
using Microsoft.UI.Xaml.Shapes;

namespace JitVault.Desktop;

internal sealed partial class Shell
{
    private UIElement Emblem()
    {
        var dial = new Grid { Width = 320, Height = 320 };
        foreach (int diameter in new[] { 310, 258, 196 })
        {
            var ring = new Ellipse { Width = diameter, Height = diameter, Stroke = dark ? Ink(0x205064) : Ink(0xA4CDDA), StrokeThickness = 1 };
            if (diameter == 258) ring.StrokeDashArray = new DoubleCollection { 2, 7 };
            dial.Children.Add(ring);
        }
        for (int i = 0; i < 60; i++)
        {
            var tick = new Border
            {
                Width = i % 5 == 0 ? 2 : 1, Height = i % 5 == 0 ? 12 : 5,
                CornerRadius = new CornerRadius(2), Background = i % 5 == 0 ? Accent : Ink(0x53889B),
                VerticalAlignment = V.Top, HorizontalAlignment = H.Center, Margin = new Thickness(0, 15, 0, 0),
                RenderTransform = new RotateTransform { CenterY = 145, CenterX = 1, Angle = i * 6 }
            };
            dial.Children.Add(tick);
        }
        dial.Children.Add(new Ellipse { Width = 166, Height = 166, Fill = dark ? Ink(0x0E3547) : Surface, Stroke = dark ? Ink(0x217284) : Ink(0x8ACBD7) });
        dial.Children.Add(Icon("logo", Accent, 96));
        return new Viewbox { Child = dial, MaxWidth = 320, MaxHeight = 320, Margin = new Thickness(32, 12, 32, 24) };
    }

    private void Welcome()
    {
        var word = Label("JIT VAULT", 31, BarText, 700);
        word.CharacterSpacing = 70;
        var brand = Stack(8, word, Label(T("Your passwords, on your device.", "내 기기에만 보관하는 비밀번호"), 15, Muted));
        brand.HorizontalAlignment = H.Center;
        word.HorizontalAlignment = H.Center;
        brand.Children[1].SetValue(FrameworkElement.HorizontalAlignmentProperty, H.Center);
        brand.Margin = new Thickness(20, 0, 20, 42);
        var left = Rows(Eyebrow(""), Emblem(), brand);
        left.Background = BarFill;
        left.Padding = new Thickness(10, 24, 10, 24);

        var tools = Row(8, ButtonFor(T("한국어", "English"), "settings", () => Change(true)),
            ButtonFor(T("Switch theme", "테마 전환"), dark ? "sun" : "moon", () => Change(false), small: true));
        tools.HorizontalAlignment = H.Right;
        var body = Stack(18);
        body.Width = 340;
        body.HorizontalAlignment = H.Center;
        body.VerticalAlignment = V.Center;
        var controls = Rows(tools, Scroll(body), Split(Eyebrow("JIT STUDIO"), Label("v1.1.1", 12, Muted)));
        controls.Padding = new Thickness(22, 18, 22, 22);
        var frame = Split(left, controls, 0, 400);
        frame.ColumnDefinitions[0].Width = new GridLength(0.84, GridUnitType.Star);
        frame.ColumnDefinitions[1].MinWidth = 390;
        Display(frame);

        void Form(string path, bool create)
        {
            body.Children.Clear();
            body.Spacing = 13;
            var fields = Access(create, selectedLocal);
            var warning = Label("", 13, Danger);
            warning.Visibility = Visibility.Collapsed;
            fields.ModeChanged += useWindows =>
            {
                selectedLocal = useWindows;
                warning.Visibility = Visibility.Collapsed;
            };
            void Warn(string text)
            {
                warning.Text = text;
                warning.Visibility = Visibility.Visible;
            }
            async void Submit()
            {
                if (busy) return;
                if (fields.Validate() is string message) { Warn(message); return; }
                bool local = fields.WindowsOnly;
                busy = true;
                controls.IsHitTestVisible = false;
                foreach (var b in tools.Children.OfType<Button>()) b.IsEnabled = false;
                var bytes = fields.TakePassword();
                fields.View.Visibility = Visibility.Collapsed;
                warning.Foreground = Accent;
                Warn(T("Working…", "처리 중…"));
                try
                {
                    var opened = await Task.Run(() => local
                        ? (create ? VaultSession.CreateLocal(path, UserKeys) : VaultSession.OpenLocal(path, UserKeys))
                        : (create ? VaultSession.Create(path, bytes) : VaultSession.Open(path, bytes)));
                    if (closed) { opened.Dispose(); return; }
                    vault = opened;
                    selectedPath = path;
                    selectedLocal = opened.IsLocal;
                    creating = false;
                    lastInput = Environment.TickCount64;
                    ShowPage(Section.Accounts);
                }
                catch (Exception error) when (error is UnlockException or IOException or UnauthorizedAccessException)
                {
                    warning.Foreground = Danger;
                    Warn(create && File.Exists(path) ? T("Choose a new file name.", "새 파일 이름을 선택하세요.") : AccessError(error, local));
                }
                finally
                {
                    busy = false;
                    fields.View.Visibility = Visibility.Visible;
                    controls.IsHitTestVisible = true;
                    foreach (var b in tools.Children.OfType<Button>()) b.IsEnabled = true;
                }
            }
            var back = ButtonFor(T("Back", "뒤로"), "back", ReturnHome, small: true);
            back.HorizontalAlignment = H.Left;
            body.Children.Add(back);
            body.Children.Add(Stack(6, Label(create ? T("Create vault", "보관함 만들기") : T("Unlock vault", "잠금 해제"), 30, null, 650),
                Label(System.IO.Path.GetFileName(path), 14, Accent, 600)));
            body.Children.Add(fields.View);
            body.Children.Add(warning);
            var action = create ? T("Create vault", "보관함 만들기") :
                selectedLocal ? T("Open with Windows", "Windows 계정으로 열기") : T("Unlock", "잠금 해제");
            body.Children.Add(ButtonFor(action, "arrow", Submit, "primary"));
            fields.SubmitField.KeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Enter) Submit(); };
            Fade(body);
        }

        async void Pick(bool create)
        {
            string? path = await PickFile(create);
            if (closed || path == null) return;
            if (create && File.Exists(path)) { Notify(T("Choose a new file name.", "새 파일 이름을 선택하세요.")); return; }
            try
            {
                selectedLocal = !create && VaultSession.UsesWindowsProtection(path);
                selectedPath = path;
                creating = create;
                Form(path, create);
            }
            catch (Exception error) when (error is UnlockException or IOException or UnauthorizedAccessException)
            { Notify(Error(error)); }
        }
        body.Children.Add(Eyebrow(T("LOCAL VAULT", "로컬 보관함"), Accent));
        body.Children.Add(Stack(9, Label(T("Your vault", "보관함 시작하기"), 34, null, 650),
            Label(T("Open an encrypted file or create a vault on this device.", "기존 파일을 열거나 새 보관함을 만드세요."), 15, Muted)));
        body.Children.Add(new Border { Height = 1 });
        body.Children.Add(ButtonFor(T("Open vault", "보관함 열기"), "folder", () => Pick(false),
            selectedPath == null ? "primary" : ""));
        body.Children.Add(ButtonFor(T("Create a vault", "새 보관함 만들기"), "plus", () => Pick(true)));
        body.Children.Add(Row(8, Icon("shield", Muted, 16), Label("AES-256-GCM   /   Argon2id · DPAPI", 12, Muted)));
        if (selectedPath != null) Form(selectedPath, creating);
        void ReturnHome()
        {
            if (busy) return;
            selectedPath = null;
            selectedLocal = creating = false;
            this.Welcome();
        }
    }

    private static PasswordBox Secret(string label)
    {
        var field = new PasswordBox { Header = label, CornerRadius = new CornerRadius(9), MinHeight = 42,
            PasswordRevealMode = PasswordRevealMode.Peek };
        AutomationProperties.SetName(field, label);
        return field;
    }

    private FileSavePicker SavePicker(bool backup)
    {
        var picker = new FileSavePicker(AppWindow.Id) { SuggestedFileName = backup ? "Vault-backup" : "Vault",
            DefaultFileExtension = ".jvault" };
        picker.FileTypeChoices.Add("JIT VAULT", new List<string> { ".jvault" });
        return picker;
    }

    private async Task<string?> PickFile(bool save, bool backup = false)
    {
        try
        {
            if (save)
            {
                var picker = SavePicker(backup);
                return (await picker.PickSaveFileAsync())?.Path;
            }
            var open = new FileOpenPicker(AppWindow.Id);
            open.FileTypeFilter.Add(".jvault");
            return (await open.PickSingleFileAsync())?.Path;
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or ArgumentException or UnauthorizedAccessException)
        { Notify(T("Could not select a file.", "파일을 선택할 수 없습니다.")); return null; }
    }
}
