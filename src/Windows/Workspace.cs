namespace JitVault.Desktop;

internal sealed partial class Shell
{
    private enum Section { Accounts, Generator, Activity, Settings }
    private Section section;
    private string Caption(Section value) => value switch
    {
        Section.Accounts => T("Passwords", "비밀번호"),
        Section.Generator => T("Generator", "비밀번호 생성기"),
        Section.Activity => T("Activity", "활동 기록"),
        _ => T("Settings", "설정")
    };

    private void ShowPage(Section target, int selected = 0)
    {
        if (vault == null) return;
        section = target;
        Button Nav(Section value, string symbol) =>
            ButtonFor(Caption(value), symbol, () => ShowPage(value), value == section ? "active" : "nav");
        var fileName = Label(Path.GetFileNameWithoutExtension(vault.FilePath), 16, BarText, 600);
        fileName.MaxLines = 2;
        fileName.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolTipService.SetToolTip(fileName, vault.FilePath);
        var identity = Stack(5, Eyebrow(vault.IsLocal ? T("WINDOWS USER", "Windows 계정 보호") : T("LOCAL VAULT", "로컬 보관함"), Accent), fileName);
        identity.Margin = new Thickness(14, 10, 8, 26);
        var sidebar = Rows(identity, Scroll(Stack(5, Nav(Section.Accounts, "key"), Nav(Section.Generator, "dice"),
            Nav(Section.Activity, "time"), ButtonFor(T("Backup", "백업"), "backup", Backup, "nav"))),
            Stack(5, Nav(Section.Settings, "settings"), new Border { Height = 1, Background = Line, Margin = new Thickness(8) },
                ButtonFor(T("Lock vault", "잠그기"), "lock", Lock, "nav")));
        sidebar.Background = BarFill;
        sidebar.Padding = new Thickness(12, 16, 12, 20);

        var head = Split(Label(Caption(target), 29, null, 650),
            target == Section.Accounts ? ButtonFor(T("Add entry", "항목 추가"), "plus", () => Edit(null), "primary") :
            ButtonFor(T("Switch theme", "테마 전환"), dark ? "sun" : "moon", () => Change(false), small: true));
        head.Margin = new Thickness(0, 0, 0, 20);
        var workspace = Rows(head, target switch
        {
            Section.Accounts => Accounts(selected),
            Section.Generator => Generator(),
            Section.Activity => History(),
            _ => Settings()
        });
        workspace.Padding = new Thickness(24, 22, 24, 22);
        Display(Split(sidebar, workspace, 0, 192));
    }

    private async void Backup()
    {
        var session = vault;
        if (session == null) return;
        var path = await PickFile(true, true);
        if (session != vault || path == null) return;
        if (File.Exists(path)) { Notify(T("Choose a new file name.", "새 파일 이름을 선택하세요.")); return; }
        if (TrySave(() => session.Backup(path))) Notify(T("Encrypted backup created.", "암호화된 백업을 만들었습니다."));
    }

    private Grid Accounts(int selected)
    {
        var session = vault!;
        var search = new TextBox
        {
            PlaceholderText = T("Search accounts", "계정 검색"), CornerRadius = new CornerRadius(9),
            IsSpellCheckEnabled = false, IsTextPredictionEnabled = false, MinHeight = 38
        };
        AutomationProperties.SetName(search, search.PlaceholderText);
        var count = Eyebrow("");
        // A bounded page of concrete controls avoids binding and selecting a virtualized
        // ListView while the unlock view is still attached. No password is a row property.
        const int pageSize = 40;
        var rows = Stack(3);
        var scroll = Scroll(rows);
        var paging = new Border { Visibility = Visibility.Collapsed };
        var matches = Array.Empty<int>();
        int start = 0;
        Button? highlighted = null;
        var detail = new Border();
        var heading = Stack(16, search, count);
        heading.Margin = new Thickness(5, 5, 5, 12);
        var column = Card(Rows(heading, scroll, paging), 11);
        var grid = Split(column, Scroll(detail), 18, 310);
        grid.ColumnDefinitions[0].Width = new GridLength(0.73, GridUnitType.Star);
        grid.ColumnDefinitions[0].MinWidth = 190;

        void Select(int index, Button button)
        {
            if (session != vault || index < 0 || index >= session.Entries.Count) return;
            if (highlighted != null)
            {
                highlighted.Background = Surface;
                highlighted.BorderBrush = Surface;
            }
            highlighted = button;
            button.Background = Tint;
            button.BorderBrush = Accent;
            detail.Child = Details(index);
            if (detail.IsLoaded) Fade(detail);
        }

        void Populate(int wanted)
        {
            if (session != vault) return;
            var entries = session.Entries;
            rows.Children.Clear();
            highlighted = null;
            paging.Child = null;
            paging.Visibility = Visibility.Collapsed;
            if (matches.Length == 0)
            {
                bool empty = entries.Count == 0;
                var message = Stack(14, Icon(empty ? "key" : "search", Accent, 34),
                    Label(empty ? T("No passwords yet", "아직 비밀번호가 없습니다") : T("No results", "검색 결과가 없습니다"), 19, null, 600),
                    Label(empty ? T("Add your first account to this vault.", "첫 번째 계정을 추가해 보세요.") :
                        T("Try another service or username.", "다른 서비스명이나 사용자명을 입력하세요."), 14, Muted));
                message.HorizontalAlignment = H.Center;
                foreach (FrameworkElement item in message.Children) item.HorizontalAlignment = H.Center;
                if (empty) message.Children.Add(ButtonFor(T("Add entry", "항목 추가"), "plus", () => Edit(null)));
                detail.Child = Card(message, 28);
                return;
            }

            start = Math.Clamp(wanted, 0, matches.Length - 1) / pageSize * pageSize;
            int end = Math.Min(start + pageSize, matches.Length);
            for (int position = start; position < end; position++)
            {
                int index = matches[position];
                var row = AccountButton(entries[index]);
                row.Click += (_, _) => Select(index, row);
                rows.Children.Add(row);
                if (position == wanted) Select(index, row);
            }
            if (matches.Length > pageSize)
            {
                var prev = ButtonFor(T("Previous", "이전"), "back", () => Populate(start - pageSize), small: true);
                var next = ButtonFor(T("Next", "다음"), "arrow", () => Populate(start + pageSize), small: true);
                prev.IsEnabled = start > 0;
                next.IsEnabled = end < matches.Length;
                paging.Child = Split(Label($"{start + 1}–{end}", 12, Muted), Row(2, prev, next), 2);
                paging.Visibility = Visibility.Visible;
            }
            if (scroll.IsLoaded) scroll.ChangeView(null, 0, null, true);
        }

        void Filter(int index)
        {
            if (session != vault) return;
            matches = session.Search(search.Text).ToArray();
            count.Text = T($"ACCOUNTS   {matches.Length}", $"계정   {matches.Length}");
            Populate(Math.Max(0, Array.IndexOf(matches, index)));
        }

        Filter(selected);
        if (selected > 0 && highlighted is Button selectedRow)
            selectedRow.Loaded += (_, _) => { if (highlighted == selectedRow) selectedRow.StartBringIntoView(); };
        search.TextChanged += (_, _) => Filter(-1);
        return grid;
    }

    private Button AccountButton(Entry entry)
    {
        var initial = Label(System.Globalization.StringInfo.GetNextTextElement(entry.Site).ToUpperInvariant(),
            16, Ink(0x72F5FB), 600);
        initial.HorizontalAlignment = H.Center;
        var badge = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(11),
            Background = Ink(0x204657), Child = initial };
        var name = Label(entry.Site, 15, null, 600);
        var user = Label(entry.Username, 12, Muted);
        name.TextWrapping = user.TextWrapping = TextWrapping.NoWrap;
        name.TextTrimming = user.TextTrimming = TextTrimming.CharacterEllipsis;
        var row = new Button
        {
            Content = Split(badge, Stack(2, name, user), 12, 36),
            HorizontalAlignment = H.Stretch, HorizontalContentAlignment = H.Stretch,
            BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(7),
            Padding = new Thickness(10, 10, 8, 10), Background = Surface, BorderBrush = Surface
        };
        row.Resources["ButtonBackgroundPointerOver"] = Tint;
        row.Resources["ButtonBackgroundPressed"] = Line;
        AutomationProperties.SetName(row, entry.Site);
        return row;
    }

    private StackPanel Details(int index)
    {
        var owner = vault!;
        var item = owner.Entries[index];
        var mark = new Border { Width = 54, Height = 54, CornerRadius = new CornerRadius(16), Background = Tint,
            HorizontalAlignment = H.Left, Child = Icon("key", Accent, 27) };
        var top = Split(mark, Row(6, ButtonFor(T("Edit", "수정"), "edit", () => Edit(index), small: true),
            ButtonFor(T("Delete", "삭제"), "delete", () => Delete(index), "danger", true)));
        var user = Stack(6, Label(T("Username / email", "사용자 이름 / 이메일"), 13, Muted),
            Label(item.Username.Length == 0 ? "—" : item.Username, 16, null, 600));
        var content = Stack(20, top, Label(item.Site, 24, null, 650),
            new Border { Height = 1, Background = Line },
            item.Username.Length == 0 ? user : Split(user, ButtonFor(T("Copy username", "사용자 이름 복사"), "copy",
                () => { if (owner == vault) Copy(owner.Entries[index].Username, false); }, small: true)),
            Stack(6, Label(T("Password", "비밀번호"), 13, Muted), Label("••••••••••••", 18, null, 600)),
            ButtonFor(T("Copy password", "비밀번호 복사"), "copy", () => { if (owner == vault) Copy(owner.Entries[index].Password, true); }, "primary"));
        var hint = Label(T("Clipboard clears after 30 seconds", "복사 후 30초 뒤 클립보드 삭제"), 12, Muted);
        hint.HorizontalAlignment = H.Center;
        return Stack(12, Card(content), hint);
    }

    private ScrollViewer Settings()
    {
        var body = Stack(16,
            Card(Stack(20, Eyebrow(T("APPEARANCE", "화면"), Accent),
                Split(Label(T("Language", "언어"), 16), ButtonFor(T("한국어", "English"), "settings", () => Change(true))),
                Split(Label(T("Theme", "화면 모드"), 16), ButtonFor(dark ? T("Light", "라이트") : T("Dark", "다크"),
                    dark ? "sun" : "moon", () => Change(false))))),
            Card(Stack(18, Eyebrow(T("SECURITY", "보안"), Accent),
                Split(Label(T("Automatic lock", "자동 잠금")), Label(T("5 min idle", "미사용 5분 후"), 14, Muted)),
                Split(Label(T("Clear clipboard", "클립보드 삭제")), Label(T("30 seconds", "30초 후"), 14, Muted)),
                Split(Label(T("Encryption", "암호화")), Label(vault!.IsLocal ? "DPAPI   /   AES-256-GCM" : "Argon2id   /   AES-256-GCM", 14, Muted)),
                Label(vault.IsLocal
                    ? T("Backups need this Windows profile. For another PC, make a new copy with a master password.",
                        "백업도 이 Windows 계정에 연결됩니다. 다른 PC로 옮기려면 마스터 비밀번호가 있는 복사본을 만드세요.")
                    : T("To change the master password or use Windows protection, create a separate copy.",
                        "마스터 비밀번호를 바꾸거나 Windows 계정으로 보호하려면 복사본을 만드세요."), 13, Muted),
                ButtonFor(T("New copy with different protection", "보호 방식을 선택해 복사본 만들기"), "shield", ProtectedCopy),
                ButtonFor(T("Back up encrypted vault", "암호화된 보관함 백업"), "backup", Backup))),
            Label("JIT STUDIO     /     JIT VAULT     1.1.2", 12, Muted));
        return Scroll(body);
    }

    private ScrollViewer History()
    {
        string Describe(string action) => action switch
        {
            "vault_created" => T("Vault created", "보관함 생성"),
            "vault_unlocked" => T("Unlocked", "잠금 해제"),
            "vault_locked" => T("Locked", "잠금"),
            "entry_added" => T("Entry added", "항목 추가"),
            "entry_edited" => T("Entry updated", "항목 수정"),
            "entry_deleted" => T("Entry removed", "항목 삭제"),
            "password_copied" => T("Password copied", "비밀번호 복사"),
            _ => T("Other event", "기타 활동")
        };
        var panel = Stack(16, Eyebrow(T("LAST 100 EVENTS   /   LOCAL TIME", "최근 100개 기록   /   현지 시각"), Accent));
        foreach (var evt in vault!.Audit.Reverse())
            panel.Children.Add(Split(Row(12, Icon("time", Muted, 17), Label(Describe(evt.Action))),
                Label(evt.At.ToLocalTime().ToString("yyyy-MM-dd   HH:mm:ss"), 13, Muted)));
        return Scroll(Card(panel));
    }

    private ScrollViewer Generator()
    {
        var length = Label("20", 18, Accent, 650);
        var slider = new Slider { Minimum = 12, Maximum = 64, Value = 20, StepFrequency = 1 };
        AutomationProperties.SetName(slider, T("Length", "길이"));
        var secret = Secret(T("Generated password", "생성된 비밀번호"));
        secret.Password = PasswordGenerator.Generate();
        secret.Unloaded += (_, _) => secret.Password = "";
        secret.IsTabStop = false;
        secret.IsHitTestVisible = false;
        slider.ValueChanged += (_, _) =>
        {
            length.Text = ((int)slider.Value).ToString();
            secret.Password = PasswordGenerator.Generate((int)slider.Value);
        };
        return Scroll(Card(Stack(18,
            Split(Label(T("Length", "길이"), 17, null, 600), length), slider,
            Label(T("Uppercase, lowercase, digits and symbols", "대문자, 소문자, 숫자, 기호 포함"), 14, Muted),
            secret, ButtonFor(T("Generate again", "다시 생성"), "dice", () => secret.Password = PasswordGenerator.Generate((int)slider.Value)),
            ButtonFor(T("Copy password", "비밀번호 복사"), "copy", () => Copy(secret.Password, false), "primary")), 26));
    }
}
