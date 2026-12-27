using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;

namespace JitVault.Desktop;

// Opt-in, separate test build only. Never reads an existing vault or the clipboard.
internal sealed partial class Shell
{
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
                File.AppendAllText(log, "PASS\n");
            }
            catch (Exception e) { File.AppendAllText(log, e.ToString()); }
            Close();
        };
    }
}
