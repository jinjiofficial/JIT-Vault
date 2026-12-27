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
                AppWindow.Resize(new(820, 570));
                ShowPage(Section.Accounts);
                await Render("compact");
                lastInput -= 300001;
                Tick();
                if (vault != null) throw new Exception("Idle lock failed");
                await Render("relocked");
                File.AppendAllText(log, "PASS\n");
            }
            catch (Exception e) { File.AppendAllText(log, e.ToString()); }
            Close();
        };
    }
}
