namespace JitVault.Core;

/// <summary>Platform boundary for the Windows user-bound file format.</summary>
public interface ILocalKeyProtector
{
    byte[] Wrap(ReadOnlySpan<byte> key);
    void Unwrap(ReadOnlySpan<byte> wrapped, Span<byte> key);
}
