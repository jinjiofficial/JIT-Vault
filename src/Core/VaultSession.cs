using System.Security.Cryptography;
using System.Text.Json;

namespace JitVault.Core;

public sealed class UnlockException() : Exception("Check the master password or file integrity.");

/// <summary>Single-owner unlocked state. Supply a fresh UTF-8 password buffer, consumed on every path.</summary>
public sealed class VaultSession : IDisposable
{
    private readonly byte[] key = GC.AllocateArray<byte>(32, pinned: true);
    private readonly byte[] keyInfo; // Password salt or Windows-protected random data key.
    public bool IsLocal { get; }
    public const int MinimumPasswordLength = 4;
    private byte[]? fingerprint;
    private Contents data = new([], []);
    private bool closed;
    public string FilePath { get; }
    public IReadOnlyList<Entry> Entries => Array.AsReadOnly(data.Entries);
    public IReadOnlyList<AuditEvent> Audit => Array.AsReadOnly(data.Audit);

    private VaultSession(string path, byte[] keyInfo, bool local)
    {
        FilePath = Path.GetFullPath(path);
        this.keyInfo = keyInfo;
        IsLocal = local;
    }

    public static bool UsesWindowsProtection(string path)
    {
        try { return VaultFormat.IsLocal(VaultFile.Read(path)); }
        catch (Exception e) when (e is InvalidDataException or JsonException) { throw new UnlockException(); }
    }

    public static VaultSession Open(string path, byte[] password) => Start(path, password, false, null, null);
    public static VaultSession Create(string path, byte[] password, VaultSession? source = null) =>
        Start(path, password, true, null, source);

    public static VaultSession CreateLocal(string path, ILocalKeyProtector protector, VaultSession? source = null) =>
        Start(path, [], true, protector ?? throw new ArgumentNullException(nameof(protector)), source);
    public static VaultSession OpenLocal(string path, ILocalKeyProtector protector) =>
        Start(path, [], false, protector ?? throw new ArgumentNullException(nameof(protector)), null);

    private static VaultSession Start(string path, byte[] password, bool create,
        ILocalKeyProtector? protector, VaultSession? source)
    {
        VaultSession? session = null;
        try
        {
            byte[]? file = create ? null : VaultFile.Read(path);
            EncryptedPayload? payload = null;
            if (protector is null)
            {
                if (create)
                {
                    var remaining = password.AsSpan();
                    int count = 0;
                    while (!remaining.IsEmpty)
                    {
                        if (System.Text.Rune.DecodeFromUtf8(remaining, out _, out int used) != System.Buffers.OperationStatus.Done)
                            throw new InvalidDataException();
                        remaining = remaining[used..];
                        count++;
                    }
                    if (count < MinimumPasswordLength) throw new InvalidDataException();
                }
                var e = file is null ? null : VaultFormat.Parse(file);
                session = new VaultSession(path, e?.Salt ?? RandomNumberGenerator.GetBytes(16), false);
                VaultFormat.Derive(password, session.keyInfo, session.key);
                CryptographicOperations.ZeroMemory(password);
                if (e != null) payload = new(e.Nonce, e.Ciphertext);
            }
            else if (file is null)
            {
                Span<byte> fresh = stackalloc byte[32];
                try
                {
                    RandomNumberGenerator.Fill(fresh);
                    var wrapped = protector.Wrap(fresh);
                    if (wrapped.Length is 0 or > 4096) throw new CryptographicException();
                    session = new VaultSession(path, wrapped, true);
                    fresh.CopyTo(session.key);
                }
                finally { CryptographicOperations.ZeroMemory(fresh); }
            }
            else
            {
                var e = VaultFormat.ParseLocal(file);
                session = new VaultSession(path, e.WrappedKey, true);
                protector.Unwrap(e.WrappedKey, session.key);
                payload = new(e.Nonce, e.Ciphertext);
            }
            if (payload != null)
            {
                session.data = VaultFormat.Decode(payload, session.key, session.IsLocal);
                session.fingerprint = SHA256.HashData(file!);
            }
            if (source != null)
            {
                ObjectDisposedException.ThrowIf(source.closed, source);
                VaultFile.Verified(source.FilePath, source.fingerprint!);
                session.data = source.data;
            }
            session.Commit(session.data, create ? "vault_created" : "vault_unlocked");
            return session;
        }
        catch (Exception error)
        {
            session?.Dispose();
            if (error is JsonException or InvalidDataException or CryptographicException or FormatException)
                throw new UnlockException();
            throw;
        }
        finally { CryptographicOperations.ZeroMemory(password); }
    }

    private void Commit(Contents next, string action)
    {
        ObjectDisposedException.ThrowIf(closed, this);
        next = next.WithEvent(action);
        var bytes = VaultFormat.Encode(next, key, keyInfo, IsLocal);
        var hash = SHA256.HashData(bytes);
        VaultFile.Write(FilePath, bytes, fingerprint);
        fingerprint = hash;
        data = next;
    }

    public void Save(Entry entry, int? index = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(entry.Site);
        ArgumentNullException.ThrowIfNull(entry.Username);
        ArgumentException.ThrowIfNullOrEmpty(entry.Password);
        var entries = data.Entries.ToList();
        if (index is int i) entries[i] = entry;
        else entries.Add(entry);
        Commit(data with { Entries = [.. entries] }, index is null ? "entry_added" : "entry_edited");
    }

    public void Delete(int index)
    {
        var entries = data.Entries.ToList();
        entries.RemoveAt(index);
        Commit(data with { Entries = [.. entries] }, "entry_deleted");
    }

    public IEnumerable<int> Search(string query)
    {
        query = query.Trim();
        var entries = data.Entries;
        return Enumerable.Range(0, entries.Length).Where(i =>
            entries[i].Site.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            entries[i].Username.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    public void RecordCopy() => Commit(data, "password_copied");

    public void Backup(string target)
    {
        ObjectDisposedException.ThrowIf(closed, this);
        VaultFile.Write(Path.GetFullPath(target), VaultFile.Verified(FilePath, fingerprint!));
    }

    public void Lock()
    {
        if (closed) return;
        try { Commit(data, "vault_locked"); }
        finally { Dispose(); }
    }

    public void Dispose()
    {
        closed = true;
        CryptographicOperations.ZeroMemory(key);
        data = new([], []);
    }
}
