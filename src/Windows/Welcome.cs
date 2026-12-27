using Microsoft.Windows.Storage.Pickers;
using Microsoft.UI.Xaml.Shapes;
using System.Text;

namespace JitVault.Desktop;

internal sealed partial class Shell
{
    private UIElement Emblem()
    {
        var dial = new Grid { Width = 320, Height = 320 };
        foreach (int diameter in new[] { 310, 258, 196 })
        {
            var ring = new Ellipse { Width = diameter, Height = diameter, Stroke = Ink(0x205064), StrokeThickness = 1 };
            if (diameter == 258) ring.StrokeDashArray = new DoubleCollection { 2, 7 };
            dial.Children.Add(ring);
        }
        for (int i = 0; i < 60; i++)
        {
            var tick = new Border
            {
                Width = i % 5 == 0 ? 2 : 1, Height = i % 5 == 0 ? 12 : 5,
                CornerRadius = new CornerRadius(2), Background = i % 5 == 0 ? Cyan : Ink(0x417183),
                VerticalAlignment = V.Top, HorizontalAlignment = H.Center, Margin = new Thickness(0, 15, 0, 0),
                RenderTransform = new RotateTransform { CenterY = 145, CenterX = 1, Angle = i * 6 }
            };
            dial.Children.Add(tick);
        }
        dial.Children.Add(new Ellipse { Width = 166, Height = 166, Fill = Ink(0x0E3547), Stroke = Ink(0x217284) });
        dial.Children.Add(Icon("logo", Cyan, 96));
        return new Viewbox { Child = dial, MaxWidth = 320, MaxHeight = 320, Margin = new Thickness(32, 12, 32, 24) };
    }

    private void Welcome()
    {
        var word = Label("JIT VAULT", 31, Ink(0xF1FDFF), 700);
        word.CharacterSpacing = 70;
        var brand = Stack(8, word, Label(T("Your passwords, on your device.", "내 기기에만 보관하는 비밀번호"), 15, Ink(0xA6C3CF)));
        brand.HorizontalAlignment = H.Center;
        word.HorizontalAlignment = H.Center;
        brand.Children[1].SetValue(FrameworkElement.HorizontalAlignmentProperty, H.Center);
        brand.Margin = new Thickness(20, 0, 20, 42);
        var left = Rows(Eyebrow(""), Emblem(), brand);
        left.Background = Navy;
        left.Padding = new Thickness(10, 24, 10, 24);

        var tools = Row(8, ButtonFor(T("한국어", "English"), "settings", () => Change(true)),
            ButtonFor(T("Switch theme", "테마 전환"), dark ? "sun" : "moon", () => Change(false), small: true));
        tools.HorizontalAlignment = H.Right;
        var body = Stack(18);
        body.Width = 340;
        body.HorizontalAlignment = H.Center;
        body.VerticalAlignment = V.Center;
        var controls = Rows(tools, Scroll(body), Split(Eyebrow("JIT STUDIO"), Label("v1.1.0", 12, Muted)));
        controls.Padding = new Thickness(22, 18, 22, 22);
        var frame = Split(left, controls, 0, 400);
        frame.ColumnDefinitions[0].Width = new GridLength(0.84, GridUnitType.Star);
        frame.ColumnDefinitions[1].MinWidth = 390;
        Display(frame);

        void Form(string path, bool create)
        {
            body.Children.Clear();
            var master = Secret(T("Master password", "마스터 비밀번호"));
            var confirm = Secret(T("Confirm master password", "마스터 비밀번호 확인"));
            var warning = Label("", 13, Danger);
            warning.Visibility = Visibility.Collapsed;
            void Warn(string text)
            {
                warning.Text = text;
                warning.Visibility = Visibility.Visible;
            }
            async void Submit()
            {
                if (busy) return;
                if (master.Password.Length == 0)
                {
                    Warn(T("Enter your master password.", "마스터 비밀번호를 입력하세요."));
                    return;
                }
                if (create && master.Password.EnumerateRunes().Count() < 12)
                {
                    Warn(T("Use at least 12 characters for a new vault.", "새 마스터 비밀번호는 12자 이상 입력하세요."));
                    return;
                }
                if (create && master.Password != confirm.Password)
                {
                    Warn(T("Passwords do not match.", "두 비밀번호가 일치하지 않습니다."));
                    return;
                }
                busy = true;
                controls.IsHitTestVisible = false;
                foreach (var b in tools.Children.OfType<Button>()) b.IsEnabled = false;
                var bytes = Encoding.UTF8.GetBytes(master.Password);
                master.Password = confirm.Password = "";
                master.IsEnabled = confirm.IsEnabled = false;
                warning.Foreground = Accent;
                Warn(T("Working…", "처리 중…"));
                try
                {
                    var opened = await Task.Run(() => create ? VaultSession.Create(path, bytes) : VaultSession.Open(path, bytes));
                    if (closed) { opened.Dispose(); return; }
                    vault = opened;
                    selectedPath = path;
                    lastInput = Environment.TickCount64;
                    ShowPage(Section.Accounts);
                }
                catch (Exception error) when (error is UnlockException or IOException or UnauthorizedAccessException)
                {
                    warning.Foreground = Danger;
                    Warn(create && File.Exists(path) ? T("Choose a new file name.", "새 파일 이름을 선택하세요.") : Error(error));
                }
                finally
                {
                    busy = false;
                    master.IsEnabled = confirm.IsEnabled = true;
                    controls.IsHitTestVisible = true;
                    foreach (var b in tools.Children.OfType<Button>()) b.IsEnabled = true;
                }
            }
            var back = ButtonFor(T("Back", "뒤로"), "back", ReturnHome, small: true);
            back.HorizontalAlignment = H.Left;
            body.Children.Add(back);
            body.Children.Add(Stack(6, Label(create ? T("Create vault", "보관함 만들기") : T("Unlock vault", "잠금 해제"), 30, null, 650),
                Label(System.IO.Path.GetFileName(path), 14, Accent, 600)));
            body.Children.Add(master);
            if (create)
            {
                body.Children.Add(confirm);
                body.Children.Add(Label(T("12+ characters. A lost master password cannot be recovered.",
                    "12자 이상 입력하세요. 잊어버린 마스터 비밀번호는 복구할 수 없습니다."), 13, Muted));
            }
            body.Children.Add(warning);
            body.Children.Add(ButtonFor(create ? T("Create vault", "보관함 만들기") : T("Unlock", "잠금 해제"), "arrow", Submit, "primary"));
            (create ? confirm : master).KeyDown += (_, e) => { if (e.Key == Windows.System.VirtualKey.Enter) Submit(); };
            master.Unloaded += (_, _) => master.Password = confirm.Password = "";
            master.Loaded += (_, _) => master.Focus(FocusState.Programmatic);
            Fade(body);
        }

        async void Pick(bool create)
        {
            string? path = await PickFile(create);
            if (closed || path == null) return;
            if (create && File.Exists(path)) { Notify(T("Choose a new file name.", "새 파일 이름을 선택하세요.")); return; }
            Form(path, create);
        }
        body.Children.Add(Eyebrow(T("LOCAL VAULT", "로컬 보관함"), Accent));
        body.Children.Add(Stack(9, Label(T("Your vault", "보관함 시작하기"), 34, null, 650),
            Label(T("Open an encrypted file or create a vault on this device.", "기존 파일을 열거나 새 보관함을 만드세요."), 15, Muted)));
        body.Children.Add(new Border { Height = 1 });
        body.Children.Add(ButtonFor(T("Open vault", "보관함 열기"), "folder", () => Pick(false),
            selectedPath == null ? "primary" : ""));
        body.Children.Add(ButtonFor(T("Create a vault", "새 보관함 만들기"), "plus", () => Pick(true)));
        body.Children.Add(Row(8, Icon("shield", Muted, 16), Label("Argon2id   /   AES-256-GCM", 12, Muted)));
        if (selectedPath != null) Form(selectedPath, false);
        void ReturnHome()
        {
            if (busy) return;
            selectedPath = null;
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
