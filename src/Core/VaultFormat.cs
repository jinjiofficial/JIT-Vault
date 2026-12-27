using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace JitVault.Core;

public sealed record Entry(string Site, string Username, string Password)
{
    public override string ToString() => "[Entry]";
}

public sealed record AuditEvent(DateTimeOffset At, string Action);

internal sealed record Contents(Entry[] Entries, AuditEvent[] Audit)
{
    internal Contents WithEvent(string action) => this with
    {
        Audit = [.. Audit.TakeLast(99), new(DateTimeOffset.UtcNow, action)]
    };
}

internal sealed record Kdf(string Name, int TimeCost, int MemoryCost, int Parallelism, int HashLen);
internal sealed record EncryptedPayload(byte[] Nonce, byte[] Ciphertext);
internal sealed record LocalEnvelope(string Format, byte[] WrappedKey, byte[] Nonce, byte[] Ciphertext);
internal sealed record Envelope(string Format, Kdf Kdf, byte[] Salt, byte[] Nonce, byte[] Ciphertext);

internal static class VaultFormat
{
    internal const int MaxBytes = 16 * 1024 * 1024;
    private const string Format = "JIT-VAULT-1";
    private const string LocalFormat = "JIT-VAULT-WINDOWS-1";
    private const int Tag = 16;
    private static ReadOnlySpan<byte> Aad(bool local) => local
        ? "JIT VAULT Windows DPAPI CurrentUser v1"u8 : "JIT VAULT encrypted vault v1"u8;
    private static readonly Kdf Profile = new("argon2id", 3, 65536, 2, 32);
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 8
    };

    // This is only a UI hint. The selected mode is validated again against the bytes we actually open.
    internal static bool IsLocal(byte[] file)
    {
        using var doc = JsonDocument.Parse(file, new JsonDocumentOptions { MaxDepth = 8 });
        return doc.RootElement.ValueKind == JsonValueKind.Object &&
            doc.RootElement.TryGetProperty("format", out var format) &&
            format.ValueKind == JsonValueKind.String && format.ValueEquals(LocalFormat);
    }

    internal static LocalEnvelope ParseLocal(byte[] file)
    {
        var e = JsonSerializer.Deserialize<LocalEnvelope>(file, Json);
        if (e is null || e.Format != LocalFormat || e.WrappedKey.Length is 0 or > 4096 ||
            e.Nonce.Length != 12 || e.Ciphertext.Length <= Tag)
            throw new InvalidDataException();
        return e;
    }

    internal static Envelope Parse(byte[] file)
    {
        var e = JsonSerializer.Deserialize<Envelope>(file, Json);
        // Never allocate KDF resources based on untrusted header values.
        if (e is null || e.Format != Format || e.Kdf != Profile || e.Salt.Length != 16 ||
            e.Nonce.Length != 12 || e.Ciphertext.Length <= Tag)
            throw new InvalidDataException();
        return e;
    }

    internal static void Derive(byte[] password, byte[] salt, byte[] key)
    {
        if (password.Length == 0) throw new InvalidDataException();
        var config = new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithVersion(Argon2Parameters.Version13).WithSalt(salt)
            .WithIterations(Profile.TimeCost).WithMemoryAsKB(Profile.MemoryCost)
            .WithParallelism(Profile.Parallelism).Build();
        var generator = new Argon2BytesGenerator();
        generator.Init(config);
        generator.GenerateBytes(password, key);
    }

    internal static Contents Decode(EncryptedPayload e, byte[] key, bool local)
    {
        var plain = new byte[e.Ciphertext.Length - Tag];
        try
        {
            using var aes = new AesGcm(key, Tag);
            aes.Decrypt(e.Nonce, e.Ciphertext.AsSpan(0, plain.Length),
                e.Ciphertext.AsSpan(plain.Length), plain, Aad(local));
            var data = JsonSerializer.Deserialize<Contents>(plain, Json);
            if (data is null || data.Entries.Any(x => x is null) || data.Audit.Any(x => x is null))
                throw new InvalidDataException();
            return data;
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    internal static byte[] Encode(Contents data, byte[] key, byte[] keyInfo, bool local)
    {
        byte[] nonce = RandomNumberGenerator.GetBytes(12);
        byte[] plain = JsonSerializer.SerializeToUtf8Bytes(data, Json);
        try
        {
            byte[] cipher = new byte[plain.Length + Tag];
            using var aes = new AesGcm(key, Tag);
            aes.Encrypt(nonce, plain, cipher.AsSpan(0, plain.Length), cipher.AsSpan(plain.Length), Aad(local));
            var file = local
                ? JsonSerializer.SerializeToUtf8Bytes(new LocalEnvelope(LocalFormat, keyInfo, nonce, cipher), Json)
                : JsonSerializer.SerializeToUtf8Bytes(new Envelope(Format, Profile, keyInfo, nonce, cipher), Json);
            if (file.Length > MaxBytes) throw new IOException("Vault size limit exceeded.");
            return file;
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }
}
