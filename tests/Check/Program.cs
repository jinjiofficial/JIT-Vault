using System.Text;
using System.Text.Json.Nodes;
using JitVault.Core;

var root = args.Length == 0 ? Directory.CreateTempSubdirectory().FullName : args[0];
byte[] Password() => Encoding.UTF8.GetBytes("테스트🌊 pass phrase!");
int passed = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    Console.WriteLine($"PASS {++passed} {label}");
}
void Reject<T>(Action action, string label) where T : Exception
{
    try { action(); }
    catch (T) { Check(true, label); return; }
    throw new Exception("Expected rejection: " + label);
}

try
{
    if (args.Length != 0)
    {
        var old = Path.Combine(root, "old.jvault");
        using var original = VaultSession.Open(old, Password());
        Check(original.Entries.Single() == new Entry("한글", "tester", "abc 🔒") &&
            original.Audit[0].Action == "vault_created", "Python -> C#");
        original.Save(new("added", "other", "값"));
        original.Lock();
    }
    var shortFile = Path.Combine(root, "four.jvault");
    foreach (var invalid in new[] { "", "123", "가나다", "a🔥b" })
    {
        var bytes = Encoding.UTF8.GetBytes(invalid);
        Reject<UnlockException>(() => VaultSession.Create(shortFile, bytes), "minimum 4 Unicode characters");
        Check(!File.Exists(shortFile) && bytes.All(b => b == 0), "no file, input wiped");
    }
    using (var four = VaultSession.Create(shortFile, "1234"u8.ToArray()))
        four.Save(new("Demo", "user", "only-in-vault"));
    Check(!VaultSession.UsesWindowsProtection(shortFile), "recognize password mode");
    Reject<UnlockException>(() => VaultSession.Open(shortFile, "1235"u8.ToArray()), "wrong four characters");
    using (var four = VaultSession.Open(shortFile, "1234"u8.ToArray()))
        Check(four.Entries.Single().Site == "Demo", "four-digit master password");

    if (OperatingSystem.IsWindows())
    {
        var user = new JitVault.Desktop.WindowsKeyProtector();
        var localPath = Path.Combine(root, "windows.jvault");
        var another = Path.Combine(root, "another.jvault");
        var copyPath = Path.Combine(root, "copy.jvault");
        var corrupt = Path.Combine(root, "damaged.jvault");
        var restored = Path.Combine(root, "portable.jvault");
        using var source = VaultSession.Open(shortFile, "1234"u8.ToArray());
        var original = File.ReadAllBytes(shortFile);
        using (var local = VaultSession.CreateLocal(localPath, user, source))
        {
            Check(source.Entries.SequenceEqual(local.Entries) && File.ReadAllBytes(shortFile).SequenceEqual(original),
                "password -> Windows copy without touching source");
            Reject<IOException>(() => VaultSession.CreateLocal(shortFile, user, source), "cannot overwrite");
            local.Save(new("Local", "me", "private-example"));
            local.Backup(copyPath);
            Check(File.ReadAllBytes(copyPath).SequenceEqual(File.ReadAllBytes(localPath)), "encrypted local backup");
            local.Lock();
            Check(local.Entries.Count == 0, "local lock clears state");
        }
        var text = File.ReadAllText(localPath);
        var env = JsonNode.Parse(text)!;
        Check(VaultSession.UsesWindowsProtection(localPath) && !text.Contains("private-example")
            && !text.Contains("only-in-vault") && env["kdf"] == null && env["wrapped_key"] != null,
            "user-bound file contains no plaintext entry or password header");
        using (var other = VaultSession.CreateLocal(another, user))
        {
            var otherEnv = JsonNode.Parse(File.ReadAllBytes(another))!;
            Check(otherEnv["wrapped_key"]!.ToString() != env["wrapped_key"]!.ToString(), "distinct wrapped keys");
            otherEnv["wrapped_key"] = env["wrapped_key"]!.DeepClone();
            File.WriteAllText(corrupt, otherEnv.ToJsonString());
            Reject<UnlockException>(() => VaultSession.OpenLocal(corrupt, user), "mixed keys rejected");
        }
        foreach (var field in new[] { "wrapped_key", "nonce", "ciphertext" })
        {
            var obj = JsonNode.Parse(text)!;
            var bytes = Convert.FromBase64String(obj[field]!.ToString());
            bytes[^1] ^= 1;
            obj[field] = Convert.ToBase64String(bytes);
            File.WriteAllText(corrupt, obj.ToJsonString());
            Reject<UnlockException>(() => VaultSession.OpenLocal(corrupt, user), "tampered " + field);
        }
        Reject<UnlockException>(() => VaultSession.OpenLocal(shortFile, user), "no local fallback");
        Reject<UnlockException>(() => VaultSession.Open(localPath, []), "no empty password fallback");
        Check(File.ReadAllText(localPath) == text, "failed open leaves local file intact");
        using var openedLocal = VaultSession.OpenLocal(localPath, user);
        Check(openedLocal.Entries.Count == 2 && openedLocal.Entries[1].Password == "private-example", "DPAPI reopen");
        using var localBackup = VaultSession.OpenLocal(copyPath, user);
        Check(localBackup.Entries.SequenceEqual(openedLocal.Entries), "DPAPI restore with same user");
        using (var portable = VaultSession.Create(restored, "새암호🌊"u8.ToArray(), openedLocal))
            Check(portable.Entries.Count == 2 && !portable.IsLocal, "Windows -> password copy");
        using var readBack = VaultSession.Open(restored, "새암호🌊"u8.ToArray());
        Check(readBack.Entries.SequenceEqual(openedLocal.Entries), "four Unicode characters round-trip");
    }
    var path = Path.Combine(root, "new.jvault");
    var backup = path + ".bak";
    var pw = Password();
    using var v = VaultSession.Create(path, pw);
    Check(pw.All(b => b == 0), "input wiped");
    var before = JsonNode.Parse(File.ReadAllBytes(path))!;
    v.Save(new("Site", "email", "cleartext-sample"));
    var after = JsonNode.Parse(File.ReadAllBytes(path))!;
    Check(before["salt"]!.ToString() == after["salt"]!.ToString() &&
        before["nonce"]!.ToString() != after["nonce"]!.ToString(), "salt stable, nonce renewed");
    Check(!File.ReadAllText(path).Contains("cleartext-sample"), "no password in envelope");
    v.Save(new("Second", "", "123"));
    Check(v.Search("MAIL").Single() == 0 && v.Search("second").Single() == 1, "search");
    v.Delete(1);
    v.Save(new("수정", "tester", "🔒"), 0);
    v.RecordCopy();
    Check(v.Audit.Last().Action == "password_copied", "copy audit");
    for (int i = 0; i < 101; i++) v.RecordCopy();
    Check(v.Audit.Count == 100, "bounded audit");
    v.Backup(backup);
    Check(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(backup)), "opaque backup");
    Reject<IOException>(() => v.Backup(path), "no self backup");
    Reject<IOException>(() => v.Backup(backup), "no overwrite");
    Reject<IOException>(() => VaultSession.Create(path, Password()), "create collision");
    using (var restored = VaultSession.Open(backup, Password()))
        Check(restored.Entries.Single() == v.Entries.Single(), "restore encrypted backup");
    File.WriteAllText(path + ".lockfile", "busy");
    var stable = File.ReadAllBytes(path);
    Reject<IOException>(() => v.Delete(0), "writer busy");
    Check(v.Entries.Count == 1 && File.ReadAllBytes(path).SequenceEqual(stable), "no partial commit");
    File.Delete(path + ".lockfile");
    v.Lock();
    Check(v.Entries.Count == 0 && v.Audit.Count == 0, "lock");
    Reject<ObjectDisposedException>(() => v.RecordCopy(), "session closed");
    using var opened = VaultSession.Open(path, Password());
    Check(opened.Entries.Single() == new Entry("수정", "tester", "🔒"), "edit, delete, reopen");
    var good = File.ReadAllBytes(path);
    var wrong = "wrong"u8.ToArray();
    Reject<UnlockException>(() => VaultSession.Open(path, wrong), "wrong password");
    Check(wrong.All(b => b == 0) && File.ReadAllBytes(path).SequenceEqual(good), "failure atomicity");
    var broken = Path.Combine(root, "broken.jvault");
    foreach (var key in new[] { "nonce", "salt", "ciphertext" })
    {
        var obj = JsonNode.Parse(good)!;
        var bytes = Convert.FromBase64String(obj[key]!.ToString());
        bytes[^1] ^= 1;
        obj[key] = Convert.ToBase64String(bytes);
        File.WriteAllText(broken, obj.ToJsonString());
        Reject<UnlockException>(() => VaultSession.Open(broken, Password()), "altered " + key);
    }
    after["kdf"]!["memory_cost"] = int.MaxValue;
    File.WriteAllText(broken, after.ToJsonString());
    Reject<UnlockException>(() => VaultSession.Open(broken, Password()), "reject unsupported profile");
    File.WriteAllBytes(broken, good[..100]);
    Reject<UnlockException>(() => VaultSession.Open(broken, Password()), "truncated");
    File.WriteAllText(broken, """{"format":"JIT-VAULT-1","kdf":null}""");
    Reject<UnlockException>(() => VaultSession.Open(broken, Password()), "invalid header");
    using (var oversize = File.Create(broken)) oversize.SetLength(16 * 1024 * 1024 + 1);
    Reject<UnlockException>(() => VaultSession.Open(broken, Password()), "size limit");
    using var next = VaultSession.Open(path, Password());
    Reject<ChangedFileException>(() => opened.Delete(0), "stale writer");
    Check(opened.Entries.Count == 1 && !Directory.EnumerateFiles(root, "*.tmp").Any(), "rollback + cleanup");
    Reject<ChangedFileException>(opened.Lock, "stale lock");
    Check(opened.Entries.Count == 0, "lock even on write failure");
    next.Lock();
    Reject<ArgumentOutOfRangeException>(() => PasswordGenerator.Generate(11), "short generator input");
    Check(Enumerable.Range(0, 200).Select(_ => PasswordGenerator.Generate()).All(p =>
        p.Length == 20 && p.Any(char.IsLower) && p.Any(char.IsUpper) && p.Any(char.IsDigit) &&
        p.Any(c => !char.IsLetterOrDigit(c))), "generator classes");
}
finally { if (args.Length == 0) Directory.Delete(root, true); }
