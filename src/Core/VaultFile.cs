using System.Security.Cryptography;

namespace JitVault.Core;

public sealed class ChangedFileException() : IOException("The vault has changed on disk.");

internal static class VaultFile
{
    internal static byte[] Read(string path)
    {
        using var input = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (input.Length is <= 0 or > VaultFormat.MaxBytes) throw new InvalidDataException();
        var bytes = new byte[input.Length];
        input.ReadExactly(bytes);
        return bytes;
    }

    internal static byte[] Verified(string path, byte[] expected)
    {
        var bytes = Read(path);
        if (!SHA256.HashData(bytes).AsSpan().SequenceEqual(expected)) throw new ChangedFileException();
        return bytes;
    }

    internal static void Write(string path, byte[] bytes, byte[]? expected = null)
    {
        string temp = Path.Combine(Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        // CreateNew also prevents deletion of a pre-existing file at the lock path.
        using var lease = new FileStream(path + ".lockfile", FileMode.CreateNew, FileAccess.Write,
            FileShare.None, 1, FileOptions.DeleteOnClose);
        var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (output)
            {
                output.Write(bytes);
                output.Flush(flushToDisk: true);
            }
            if (expected is null) File.Move(temp, path, overwrite: false);
            else
            {
                Verified(path, expected);
                File.Replace(temp, path, null);
            }
        }
        finally
        {
            try { File.Delete(temp); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
