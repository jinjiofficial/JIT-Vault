using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;

namespace JitVault.Desktop;

// Opt-in, separate test build only. Never reads an existing vault or the clipboard.
internal sealed partial class Shell
{
    private AccessFields? testFields;
    private Action? testSubmit;
    private bool simulateViewError;
    private VaultSession? failedSession;

    partial void OnUnlockForm(AccessFields fields, Action submit)
    {
        testFields = fields;
        testSubmit = submit;
    }

    partial void BeforeAccountDisplay()
    {
        if (!simulateViewError) return;
        simulateViewError = false;
        failedSession = vault;
        throw new InvalidOperationException("Simulated UI failure");
    }

    private async Task TestSubmit(string password, bool expectSuccess)
    {
        await Task.Delay(150);
        testFields!.SubmitField.Password = password;
        testSubmit!();
        if (!busy) throw new Exception("Submit never started");
        testSubmit!(); // Double-click while the worker is still running.
        for (int i = 0; busy && i < 500; i++) await Task.Delay(20);
        if (busy || (vault != null) != expectSuccess || testFields.SubmitField.Password.Length != 0)
            throw new Exception("Unexpected unlock result");
    }

    partial void RunViewChecks()
    {
        root.Loaded += async (_, _) =>
        {
            var folder = Directory.CreateTempSubdirectory("jit-view-");
            string log = Path.Combine(folder.FullName, "result.txt");
            File.WriteAllText(log, "Start\n");
            async Task Render(string name)
            {
                await Task.Delay(450);
                root.UpdateLayout();
                var bitmap = new RenderTargetBitmap();
                await bitmap.RenderAsync(root);
                var pixels = await bitmap.GetPixelsAsync();
                if (bitmap.PixelWidth < 600 || pixels.Length == 0) throw new Exception("Empty render");
                using var fs = File.Create(Path.Combine(folder.FullName, name + ".png"));
                using var stream = fs.AsRandomAccessStream();
                var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
                encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
                    (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, pixels.ToArray());
                await encoder.FlushAsync();
                File.AppendAllText(log, name + "\n");
            }
            try
            {
                _ = SavePicker(false);
                _ = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(AppWindow.Id);
                ko = true;
                dark = true;
                Welcome();
                await Render("welcome");
                // Exercise the same submission delegate as the button, before any
                // empty-vault account page has been initialized.
                selectedPath = Path.Combine(folder.FullName, "기존 파일 01.jvault");
                using (var fixture = VaultSession.Create(selectedPath, "4217"u8.ToArray()))
                {
                    fixture.Save(new Entry("한글 🔑", "", "sample"));
                    fixture.Save(new Entry("Studio", "test@example.org", "sample"));
                }
                selectedLocal = VaultSession.UsesWindowsProtection(selectedPath);
                Welcome();
                var before = File.ReadAllBytes(selectedPath);
                await TestSubmit("1111", false);
                using (File.Create(selectedPath + ".lockfile", 64, FileOptions.DeleteOnClose))
                    await TestSubmit("4217", false);
                if (!before.SequenceEqual(File.ReadAllBytes(selectedPath)))
                    throw new Exception("Failed unlock changed original");
                await TestSubmit("4217", true);
                if (vault!.Entries.Count != 2) throw new Exception("Missing accounts");
                await Render("populated");
                Lock();
                simulateViewError = true;
                await TestSubmit("4217", false);
                if (failedSession == null || failedSession.Entries.Count != 0)
                    throw new Exception("Unexpected retained session");
                await Render("failure");
                await TestSubmit("4217", true);
                for (int i = 0; i < 42; i++) vault!.Save(new Entry("Account " + i, "test", "demo"));
                Lock();
                await TestSubmit("4217", true);
                await Render("many");
                ShowPage(Section.Accounts, 43);
                await Render("last");
                Lock();
                selectedPath = Path.Combine(folder.FullName, "Studio.jvault");
                creating = true;
                Welcome();
                await Render("create");
                var sample = Access(true, false);
                var choice = (CheckBox)sample.View.Children[0];
                var inputPanel = (StackPanel)sample.View.Children[1];
                var input = (PasswordBox)inputPanel.Children[0];
                var confirm = (PasswordBox)inputPanel.Children[1];
                input.Password = confirm.Password = "123";
                if (sample.Validate() == null) throw new Exception("Short password accepted");
                input.Password = "1234";
                if (sample.Validate() == null) throw new Exception("Mismatch accepted");
                confirm.Password = "1234";
                if (sample.Validate() != null) throw new Exception("Four digits rejected");
                choice.IsChecked = true;
                if (!sample.WindowsOnly || sample.Validate() != null || input.Password.Length != 0 ||
                    confirm.Password.Length != 0 || inputPanel.Visibility != Visibility.Collapsed)
                    throw new Exception("Switch did not clear the password fields");
                choice.IsChecked = false;
                if (sample.Validate() == null || inputPanel.Visibility != Visibility.Visible)
                    throw new Exception("Switch did not restore master password validation");
                if (AppWindow.TitleBar.ButtonBackgroundColor != Navy.Color) throw new Exception("Dark title");
                selectedLocal = true;
                Welcome();
                await Render("create-local");
                creating = false;
                dark = false;
                Welcome();
                await Render("unlock-local");
                if (AppWindow.TitleBar.ButtonBackgroundColor != BarFill.Color || BarFill.Color == Navy.Color)
                    throw new Exception("Light title");
                selectedLocal = false;
                dark = true;
                Welcome();
                await Render("unlock");
                vault = await Task.Run(() => VaultSession.Create(selectedPath, "synthetic demo only"u8.ToArray()));
                lastInput = Environment.TickCount64;
                ShowPage(Section.Accounts);
                await Render("empty");
                foreach (var name in new[] { "JIT Studio", "디자인 연구소", "Atlas Books", "Field Notes", "Workshop", "Archive" })
                    vault.Save(new Entry(name, "alex@example.org", "sample"));
                ShowPage(Section.Accounts);
                await Render("accounts");
                var form = Dialog("항목 추가", "key", Stack(12, Secret("비밀번호")), "저장");
                if (form.PrimaryButtonText != "저장") throw new Exception("Invalid form");
                dark = false;
                ko = false;
                ShowPage(Section.Accounts);
                await Render("light");
                dark = true;
                ko = true;
                ShowPage(Section.Activity);
                await Render("history");
                ShowPage(Section.Generator);
                await Render("generator");
                dark = false;
                ko = false;
                ShowPage(Section.Settings);
                await Render("settings");
                ko = true;
                ShowPage(Section.Settings);
                await Render("settings-ko");
                ko = false;
                AppWindow.Resize(new(820, 570));
                ShowPage(Section.Accounts);
                await Render("compact");
                lastInput -= 300001;
                Tick();
                if (vault != null) throw new Exception("Idle lock failed");
                await Render("relocked");
                selectedPath = Path.Combine(folder.FullName, "Local.jvault");
                selectedLocal = true;
                vault = VaultSession.CreateLocal(selectedPath, UserKeys);
                lastInput = Environment.TickCount64;
                ShowPage(Section.Settings);
                await Render("local-settings");
                lastInput -= 300001;
                Tick();
                if (vault != null) throw new Exception("Local lock failed");
                await Render("local-relocked");
                await TestSubmit("", true);
                if (!vault!.IsLocal) throw new Exception("Expected Windows protection");
                Lock();
                File.AppendAllText(log, "PASS\n");
            }
            catch (Exception e) { File.AppendAllText(log, e.ToString()); }
            Close();
        };
    }
}
