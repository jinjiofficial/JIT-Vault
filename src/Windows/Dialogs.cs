namespace JitVault.Desktop;

internal sealed partial class Shell
{
    private ContentDialog Dialog(string title, string symbol, FrameworkElement body, string action, bool danger = false)
    {
        var box = new ContentDialog
        {
            Title = Row(12, Icon(symbol, danger ? Danger : Accent, 25), Label(title, 21, null, 650)),
            Content = body, CloseButtonText = T("Cancel", "취소"), PrimaryButtonText = action,
            RequestedTheme = root.RequestedTheme, XamlRoot = root.XamlRoot,
            CornerRadius = new CornerRadius(18), Background = Surface,
            DefaultButton = danger ? ContentDialogButton.Close : ContentDialogButton.Primary
        };
        box.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, _) => Activity()), true);
        box.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, _) => Activity()), true);
        box.Resources["ContentDialogBackground"] = Surface;
        box.Resources["ContentDialogCornerRadius"] = new CornerRadius(18);
        box.Resources["AccentFillColorDefaultBrush"] = danger ? Danger : Cyan;
        box.Resources["TextOnAccentFillColorPrimaryBrush"] = Navy;
        return box;
    }

    private async void Edit(int? index)
    {
        if (vault == null || dialog != null) return;
        var session = vault;
        var current = index is int i ? session.Entries[i] : null;
        TextBox Field(string title, string? initial) => new()
        {
            Header = title, Text = initial ?? "", IsSpellCheckEnabled = false, IsTextPredictionEnabled = false,
            MinHeight = 42, CornerRadius = new CornerRadius(9)
        };
        var site = Field(T("Site or service", "사이트 또는 서비스"), current?.Site);
        var user = Field(T("Username / email", "사용자 이름 / 이메일"), current?.Username);
        var password = Secret(T("Password", "비밀번호"));
        password.Password = current?.Password ?? "";
        var error = Label("", 13, Danger);
        var content = Stack(14, site, user, password,
            ButtonFor(T("Generate 20 characters", "20자 비밀번호 생성"), "dice",
                () => password.Password = PasswordGenerator.Generate()), error);
        var box = dialog = Dialog(current == null ? T("New entry", "항목 추가") : T("Edit entry", "항목 수정"),
            "key", content, T("Save", "저장"));
        box.PrimaryButtonClick += (_, args) =>
        {
            if (session != vault) return;
            args.Cancel = true;
            if (string.IsNullOrWhiteSpace(site.Text) || password.Password.Length == 0)
            {
                error.Text = T("Enter a site and password.", "사이트와 비밀번호를 입력하세요.");
                return;
            }
            try
            {
                session.Save(new Entry(site.Text, user.Text, password.Password), index);
                args.Cancel = false;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
            { error.Text = Error(e); }
        };
        var result = await box.ShowAsync();
        password.Password = user.Text = site.Text = "";
        if (dialog == box) dialog = null;
        if (session == vault && result == ContentDialogResult.Primary)
            ShowPage(Section.Accounts, index ?? session.Entries.Count - 1);
    }

    private async void Delete(int index)
    {
        if (vault == null || dialog != null) return;
        var session = vault;
        var content = Stack(12, Label(session.Entries[index].Site, 17, null, 600),
            Label(T("Only an earlier backup can restore this entry.", "이전 백업이 있어야 복구할 수 있습니다."), 14, Muted));
        var box = dialog = Dialog(T("Delete entry?", "항목을 삭제할까요?"), "delete", content, T("Delete", "삭제"), true);
        var result = await box.ShowAsync();
        if (dialog == box) dialog = null;
        if (session == vault && result == ContentDialogResult.Primary && TrySave(() => session.Delete(index)))
            ShowPage(Section.Accounts, Math.Min(index, session.Entries.Count - 1));
    }
}
