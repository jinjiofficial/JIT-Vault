using System.Security.Cryptography;
using System.Text.Json;

namespace JitVault.Core;

public sealed class UnlockException() : Exception("Check the master password or file integrity.");

/// <summary>Single-owner unlocked state. Supply a fresh UTF-8 password buffer, consumed on every path.</summary>
public sealed class VaultSession : IDisposable
{
    private readonly byte[] key = GC.AllocateArray<byte>(32, pinned: true);
    private readonly byte[] salt;
    private byte[]? fingerprint;
    private Contents data = new([], []);
    private bool closed;
    public string FilePath { get; }
    public IReadOnlyList<Entry> Entries => Array.AsReadOnly(data.Entries);
    public IReadOnlyList<AuditEvent> Audit => Array.AsReadOnly(data.Audit);

    private VaultSession(string path, byte[] salt)
    {
        FilePath = Path.GetFullPath(path);
        this.salt = salt;
    }

    public static VaultSession Open(string path, byte[] password) => Start(path, password, false);
    public static VaultSession Create(string path, byte[] password) => Start(path, password, true);

    private static VaultSession Start(string path, byte[] password, bool create)
    {
        VaultSession? session = null;
        try
        {
            byte[]? file = create ? null : VaultFile.Read(path);
            Envelope? envelope = file is null ? null : VaultFormat.Parse(file);
            session = new VaultSession(path, envelope?.Salt ?? RandomNumberGenerator.GetBytes(16));
            VaultFormat.Derive(password, session.salt, session.key);
            CryptographicOperations.ZeroMemory(password);
            if (envelope is not null)
            {
                session.data = VaultFormat.Decode(envelope, session.key);
                session.fingerprint = SHA256.HashData(file!);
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
        var bytes = VaultFormat.Encode(next, key, salt);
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
