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

        try
        {
            return DecryptInternal(cipherText, key);
        }
        catch (CryptographicException)
        {
            // Invalid encrypted data - return empty string for required fields
            // This can happen if data was encrypted with a different key or is corrupted
            // Logging should be done at a higher level if needed
            return string.Empty;
        }
        catch (Exception)
        {
            // Any other decryption error - return empty string
            return string.Empty;
        }
    }

    public static string? DecryptOptional(byte[]? cipherText, string key)
    {
        if (cipherText is null || cipherText.Length == 0)
        {
            return null;
        }

        try
        {
            return DecryptInternal(cipherText, key);
        }
        catch (CryptographicException)
        {
            // Invalid encrypted data - return null instead of throwing
            return null;
        }
        catch (Exception)
        {
            // Any other decryption error - return null
            return null;
        }
    }

    private static byte[] EncryptInternal(string plainText, string key)
    {
        // Use AES-256 for new encryptions (consistent with current implementation)
        using var aes = CreateAes(key, 256);
        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        return encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
    }

    private static string DecryptInternal(byte[] cipherText, string key)
    {
        // Try AES-256 first (current implementation)
        try
        {
            return DecryptWithKeySize(cipherText, key, 256);
        }
        catch (CryptographicException)
        {
            // If AES-256 fails, try AES-128 (MySQL's default)
            // This handles cases where data was encrypted with MySQL's AES_ENCRYPT
            // which may use AES-128 depending on MySQL version
            try
            {
                return DecryptWithKeySize(cipherText, key, 128);
            }
            catch
            {
                // Re-throw the original exception if both fail
                throw;
            }
        }
    }

    private static string DecryptWithKeySize(byte[] cipherText, string key, int keySize)
    {
        using var aes = CreateAes(key, keySize);
        using var decryptor = aes.CreateDecryptor();
        var decryptedBytes = decryptor.TransformFinalBlock(cipherText, 0, cipherText.Length);
        return Encoding.UTF8.GetString(decryptedBytes);
    }

    private static Aes CreateAes(string key, int keySize = 256)
    {
        var aes = Aes.Create();
        aes.KeySize = keySize;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = DeriveKey(key, keySize);
        return aes;
    }

    private static byte[] DeriveKey(string key, int keySize = 256)
    {
        using var sha512 = SHA512.Create();
        var hash = sha512.ComputeHash(Encoding.UTF8.GetBytes(key ?? string.Empty));
        // For AES-128, use first 16 bytes; for AES-256, use first 32 bytes
        var keyLength = keySize / 8;
        return hash.Take(keyLength).ToArray();
    }
}

