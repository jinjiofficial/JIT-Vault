using System.Text;

namespace JitVault.Desktop;

internal sealed partial class Shell
{
    private static readonly WindowsKeyProtector UserKeys = new();
    private bool selectedLocal, creating;

    private sealed class AccessFields(Shell shell, bool create, bool local)
    {
        private readonly PasswordBox master = Secret(shell.T("Master password", "마스터 비밀번호"));
        private readonly PasswordBox confirm = Secret(shell.T("Confirm master password", "마스터 비밀번호 확인"));
        private readonly CheckBox noPassword = new()
        {
            Content = shell.T("Use Windows without a master password", "마스터 비밀번호 없이 사용"),
            IsChecked = local
        };

        internal event Action<bool>? ModeChanged;
        internal bool WindowsOnly => noPassword.IsChecked == true;
        internal PasswordBox SubmitField => create ? confirm : master;
        internal StackPanel View { get; } = Stack(12);

        internal void Build()
        {
            var fields = Stack(12, master);
            if (create)
            {
                View.Children.Add(noPassword);
                fields.Children.Add(confirm);
                fields.Children.Add(shell.Label(shell.T(
                    "Minimum 4 characters. Short passwords are easy to guess. Use 12 or more. Lost passwords cannot be recovered.",
                    "4자 이상 입력하세요. 짧은 비밀번호는 추측하기 쉬워 12자 이상을 권장합니다. 분실 시 복구할 수 없습니다."), 13, shell.Muted));
            }
            var warning = shell.Label(shell.T(
                "Encrypted for this Windows profile. Anyone using this signed-in account can open it. Backups may be unreadable on another PC or after reinstalling Windows.",
                "이 Windows 계정으로 암호화합니다. 로그인된 계정에서는 누구나 열 수 있습니다. 다른 PC나 Windows 재설치 후에는 백업도 열지 못할 수 있습니다."), 14, shell.Muted);
            var info = shell.Card(Stack(8, Row(8, Icon("shield", shell.Accent),
                shell.Label(shell.T("Windows account", "Windows 계정 보호"), 14, shell.Accent, 600)), warning), 14);
            View.Children.Add(fields);
            View.Children.Add(info);
            void Refresh()
            {
                Clear();
                fields.Visibility = WindowsOnly ? Visibility.Collapsed : Visibility.Visible;
                info.Visibility = WindowsOnly ? Visibility.Visible : Visibility.Collapsed;
                ModeChanged?.Invoke(WindowsOnly);
            }
            noPassword.Checked += (_, _) => Refresh();
            noPassword.Unchecked += (_, _) => Refresh();
            View.Unloaded += (_, _) => Clear();
            master.Loaded += (_, _) => { if (!WindowsOnly) master.Focus(FocusState.Programmatic); };
            Refresh();
        }

        internal void SetEnabled(bool enabled)
        {
            master.IsEnabled = confirm.IsEnabled = noPassword.IsEnabled = enabled;
        }

        internal void Clear() => master.Password = confirm.Password = "";

        internal string? Validate()
        {
            if (WindowsOnly) return null;
            if (master.Password.Length == 0)
                return shell.T("Enter your master password.", "마스터 비밀번호를 입력하세요.");
            if (create && master.Password.EnumerateRunes().Count() < VaultSession.MinimumPasswordLength)
                return shell.T("Enter at least 4 characters.", "마스터 비밀번호는 4자 이상 입력하세요.");
            if (create && master.Password != confirm.Password)
                return shell.T("Passwords do not match.", "두 비밀번호가 일치하지 않습니다.");
            return null;
        }

        internal byte[] TakePassword()
        {
            var bytes = WindowsOnly ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(master.Password);
            Clear();
            return bytes;
        }
    }

    private AccessFields Access(bool create, bool local)
    {
        var fields = new AccessFields(this, create, local);
        fields.Build();
        return fields;
    }

    private string AccessError(Exception error, bool local) =>
        local && error is UnlockException
        ? T("Check the original Windows profile and file integrity.", "원래 사용한 Windows 계정과 파일 손상 여부를 확인하세요.")
        : Error(error);

    private async void ProtectedCopy()
    {
        var source = vault;
        if (source == null || dialog != null) return;
        var path = await PickFile(true, true);
        if (source != vault || path == null) return;
        if (File.Exists(path)) { Notify(T("Choose a new file name.", "새 파일 이름을 선택하세요.")); return; }

        var fields = Access(true, false);
        var warning = Label("", 13, Danger);
        fields.ModeChanged += _ => warning.Text = "";
        var box = dialog = Dialog(T("New encrypted copy", "새 암호화 복사본"), "shield",
            Stack(12, Label(T("The original stays open and unchanged. The copy uses its own key.",
                "원본은 그대로 열어 두고 새 키로 복사본을 만듭니다."), 14, Muted),
                Label(Path.GetFileName(path), 14, Accent, 600), fields.View, warning), T("Create copy", "복사본 만들기"));
        box.PrimaryButtonClick += (_, args) =>
        {
            if (source != vault) return;
            args.Cancel = true;
            if (fields.Validate() is string message) { warning.Text = message; return; }
            try
            {
                // Serialize access to the source with lock, save and close on the owner thread.
                using var copy = fields.WindowsOnly
                    ? VaultSession.CreateLocal(path, UserKeys, source)
                    : VaultSession.Create(path, fields.TakePassword(), source);
                args.Cancel = false;
            }
            catch (Exception e) when (e is UnlockException or IOException or InvalidDataException or UnauthorizedAccessException)
            { warning.Text = AccessError(e, fields.WindowsOnly); }
        };
        var result = await box.ShowAsync();
        fields.Clear();
        if (dialog == box) dialog = null;
        if (vault == source && result == ContentDialogResult.Primary)
            Notify(T("Copy created. The original is still open.", "복사본을 만들었습니다. 현재 열린 보관함은 원본입니다."));
    }
}
