using System.Runtime.Versioning;
using System.Security.Cryptography;
using JitVault.Core;

namespace JitVault.Desktop;

[SupportedOSPlatform("windows")]
internal sealed class WindowsKeyProtector : ILocalKeyProtector
{
    // Public domain separation, not an embedded application secret.
    private static ReadOnlySpan<byte> Context => "JIT STUDIO/JIT VAULT/Windows user key/v1"u8;

    public byte[] Wrap(ReadOnlySpan<byte> key) =>
        ProtectedData.Protect(key, DataProtectionScope.CurrentUser, Context);

    public void Unwrap(ReadOnlySpan<byte> wrapped, Span<byte> key)
    {
        if (!ProtectedData.TryUnprotect(wrapped, DataProtectionScope.CurrentUser, key,
            out var written, Context) || written != key.Length)
            throw new CryptographicException();
    }
}
