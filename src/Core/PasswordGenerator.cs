using System.Security.Cryptography;
namespace JitVault.Core;

public static class PasswordGenerator
{
    private static readonly string[] Groups =
        ["abcdefghijklmnopqrstuvwxyz", "ABCDEFGHIJKLMNOPQRSTUVWXYZ", "0123456789", "!@#$%^&*()-_=+[]{}"];
    private static readonly string Alphabet = string.Concat(Groups);

    public static string Generate(int length = 20)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 12);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, 128);
        return string.Create(length, 0, static (buffer, _) =>
        {
            for (int i = 0; i < buffer.Length; i++)
            {
                string group = i < Groups.Length ? Groups[i] : Alphabet;
                buffer[i] = group[RandomNumberGenerator.GetInt32(group.Length)];
            }
            RandomNumberGenerator.Shuffle(buffer);
        });
    }
}
