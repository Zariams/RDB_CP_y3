using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace InfrastructureLayer.Security;

public static class MySqlAesEncryption
{
    public static byte[] EncryptRequired(string plainText, string key)
    {
        if (plainText is null)
        {
            throw new ArgumentNullException(nameof(plainText));
        }

        return EncryptInternal(plainText, key);
    }

    public static byte[]? EncryptOptional(string? plainText, string key)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return null;
        }

        return EncryptInternal(plainText, key);
    }

    public static string DecryptRequired(byte[] cipherText, string key)
    {
        if (cipherText is null)
        {
            throw new ArgumentNullException(nameof(cipherText));
        }

        return DecryptInternal(cipherText, key);
    }

    public static string? DecryptOptional(byte[]? cipherText, string key)
    {
        if (cipherText is null || cipherText.Length == 0)
        {
            return null;
        }

        return DecryptInternal(cipherText, key);
    }

    private static byte[] EncryptInternal(string plainText, string key)
    {
        using var aes = CreateAes(key);
        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        return encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
    }

    private static string DecryptInternal(byte[] cipherText, string key)
    {
        using var aes = CreateAes(key);
        using var decryptor = aes.CreateDecryptor();
        var decryptedBytes = decryptor.TransformFinalBlock(cipherText, 0, cipherText.Length);
        return Encoding.UTF8.GetString(decryptedBytes);
    }

    private static Aes CreateAes(string key)
    {
        var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = DeriveKey(key);
        return aes;
    }

    private static byte[] DeriveKey(string key)
    {
        using var sha512 = SHA512.Create();
        var hash = sha512.ComputeHash(Encoding.UTF8.GetBytes(key ?? string.Empty));
        return hash.Take(32).ToArray();
    }
}

