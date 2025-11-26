using System;
using System.Collections.Generic;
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
            return string.Empty;
        }

        if (cipherText.Length == 0)
        {
            return string.Empty;
        }

        // Validate key is not empty
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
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
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return string.Empty;
        }
        catch (InvalidOperationException)
        {
            // Wrapped exception from DecryptWithKeySize - return empty string
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return string.Empty;
        }
        catch (ArgumentException)
        {
            // Invalid arguments (e.g., empty key, invalid ciphertext format)
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return string.Empty;
        }
        catch (Exception)
        {
            // Any other decryption error - return empty string
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return string.Empty;
        }
    }

    public static string? DecryptOptional(byte[]? cipherText, string key)
    {
        if (cipherText is null || cipherText.Length == 0)
        {
            return null;
        }

        // Validate key is not empty
        if (string.IsNullOrWhiteSpace(key))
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
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return null;
        }
        catch (InvalidOperationException)
        {
            // Wrapped exception - return null
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return null;
        }
        catch (ArgumentException)
        {
            // Invalid arguments - return null
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
            return null;
        }
        catch (Exception)
        {
            // Any other decryption error - return null
            // IMPORTANT: Do not rethrow - this prevents EF Core from retrying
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
        if (cipherText == null || cipherText.Length == 0)
        {
            return string.Empty;
        }

        // MySQL's fn_get_enc_key() returns SHA2('StrongKey234560978!@#', 512) = 64 bytes
        // MySQL's AES_ENCRYPT uses the key bytes directly:
        // - For AES-128: uses first 16 bytes of the key
        // - For AES-256: uses first 32 bytes of the key
        // MySQL's default is AES-128, but it can be configured to use AES-256
        // Try both key sizes to handle both cases
        
        // Try AES-128 first (MySQL's default)
        try
        {
            return DecryptWithKeySize(cipherText, key, 128);
        }
        catch (CryptographicException)
        {
            // If AES-128 fails, try AES-256 (in case MySQL is configured for AES-256)
            try
            {
                return DecryptWithKeySize(cipherText, key, 256);
            }
            catch (CryptographicException)
            {
                // Both key sizes failed - throw to be caught by DecryptRequired
                throw;
            }
            catch (InvalidOperationException)
            {
                // Wrapped exception - rethrow to be caught by DecryptRequired
                throw;
            }
            catch (ArgumentException)
            {
                // Invalid arguments - wrap and rethrow
                throw new CryptographicException("Decryption failed: invalid arguments.");
            }
        }
        catch (InvalidOperationException)
        {
            // Wrapped exception from DecryptWithKeySize - rethrow to be caught by DecryptRequired
            throw;
        }
        catch (ArgumentException)
        {
            // Invalid arguments - wrap and rethrow
            throw new CryptographicException("Decryption failed: invalid arguments.");
        }
    }

    private static string DecryptWithKeySize(byte[] cipherText, string key, int keySize)
    {
        if (cipherText == null || cipherText.Length == 0)
        {
            return string.Empty;
        }

        // MySQL's AES_ENCRYPT may store data with or without a length prefix depending on version
        // Strategy: Try all possible formats (no prefix, 1-byte prefix, 2-byte prefix)
        // and use the first one that successfully decrypts
        
        // Try decrypting with different prefix formats
        var candidates = GetDecryptionCandidates(cipherText);
        Exception? lastException = null;
        
        foreach (var candidate in candidates)
        {
            if (candidate.Length % 16 != 0)
            {
                continue; // Skip if not block-aligned
            }

            try
            {
                return DecryptWithKeySizeInternal(candidate, key, keySize);
            }
            catch (CryptographicException ex)
            {
                // This format didn't work, try the next one
                lastException = ex;
                continue;
            }
            catch (ArgumentException ex)
            {
                // Invalid arguments (e.g., wrong key size, invalid ciphertext format)
                lastException = ex;
                continue;
            }
            catch (Exception ex)
            {
                // Any other exception - try next candidate
                lastException = ex;
                continue;
            }
        }

        // If all attempts failed, throw an exception with details
        var message = $"Failed to decrypt data with key size {keySize}. Tried {candidates.Count} candidate format(s).";
        if (lastException != null)
        {
            throw new CryptographicException(message, lastException);
        }
        throw new CryptographicException(message);
    }

    private static List<byte[]> GetDecryptionCandidates(byte[] cipherText)
    {
        var candidates = new List<byte[]>();

        // MySQL 5.7.4+ stores AES_ENCRYPT data without length prefix - just raw ciphertext
        // Try the data as-is first (most common case)
        if (cipherText.Length % 16 == 0 && cipherText.Length > 0)
        {
            candidates.Add(cipherText);
        }

        // Try trimming trailing zeros (VARBINARY padding)
        byte[] trimmed = TrimTrailingZeros(cipherText);
        if (trimmed != cipherText && trimmed.Length % 16 == 0 && trimmed.Length > 0)
        {
            candidates.Add(trimmed);
        }

        // Try with 1-byte prefix stripped (older MySQL versions)
        if (cipherText.Length > 1 && (cipherText.Length - 1) % 16 == 0)
        {
            var candidate1 = new byte[cipherText.Length - 1];
            Array.Copy(cipherText, 1, candidate1, 0, candidate1.Length);
            candidates.Add(candidate1);
        }

        // Try with 2-byte prefix stripped (older MySQL versions with longer data)
        if (cipherText.Length > 2 && (cipherText.Length - 2) % 16 == 0)
        {
            var candidate2 = new byte[cipherText.Length - 2];
            Array.Copy(cipherText, 2, candidate2, 0, candidate2.Length);
            candidates.Add(candidate2);
        }

        // If no block-aligned candidates found, return the original (will fail but preserves error)
        if (candidates.Count == 0)
        {
            candidates.Add(cipherText);
        }

        return candidates;
    }

    private static byte[] TrimTrailingZeros(byte[] data)
    {
        if (data == null || data.Length == 0)
        {
            return data ?? Array.Empty<byte>();
        }

        // Find the last non-zero byte
        int lastNonZero = data.Length - 1;
        while (lastNonZero >= 0 && data[lastNonZero] == 0)
        {
            lastNonZero--;
        }

        // If all zeros, return empty array
        if (lastNonZero < 0)
        {
            return Array.Empty<byte>();
        }

        // Return trimmed array
        if (lastNonZero == data.Length - 1)
        {
            return data; // No trailing zeros
        }

        var trimmed = new byte[lastNonZero + 1];
        Array.Copy(data, 0, trimmed, 0, trimmed.Length);
        return trimmed;
    }

    private static string DecryptWithKeySizeInternal(byte[] cipherText, string key, int keySize)
    {
        try
        {
            using var aes = CreateAes(key, keySize);
            using var decryptor = aes.CreateDecryptor();
            
            // TransformFinalBlock automatically handles PKCS7 padding removal
            // If padding is invalid, it means the key is wrong or data is corrupted
            var decryptedBytes = decryptor.TransformFinalBlock(cipherText, 0, cipherText.Length);
            return Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (CryptographicException ex) when (ex.Message.Contains("Padding") || ex.Message.Contains("padding"))
        {
            // "Padding is invalid" means the key is wrong or data is corrupted
            // Re-throw to be handled by DecryptInternal (which will try AES-256 if AES-128 fails)
            // or DecryptRequired (which will return empty string)
            throw;
        }
        catch (CryptographicException)
        {
            // Other cryptographic exceptions - re-throw to be handled by DecryptInternal/DecryptRequired
            throw;
        }
        catch (ArgumentException)
        {
            // Invalid arguments (e.g., wrong key size, invalid ciphertext format)
            // Wrap as CryptographicException to be handled consistently
            throw new CryptographicException("Decryption failed: invalid arguments.");
        }
        catch (Exception ex)
        {
            // Any other exception - wrap as CryptographicException to be handled consistently
            throw new CryptographicException("Decryption failed due to an unexpected error.", ex);
        }
    }

    private static Aes CreateAes(string key, int keySize = 256)
    {
        var aes = Aes.Create();
        aes.KeySize = keySize;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = DeriveKey(key, keySize);
        // IV is not used in ECB mode, but we set it to zero to be explicit
        aes.IV = new byte[16];
        return aes;
    }

    private static byte[] DeriveKey(string key, int keySize = 256)
    {
        var keyLength = keySize / 8;
        
        // This method should never throw - all validation is done in DecryptRequired/DecryptOptional
        // If key is null/empty, DecryptRequired returns empty string before calling DecryptInternal
        // which calls this method. But we add a safety check anyway.
        if (string.IsNullOrWhiteSpace(key))
        {
            // Return a default key (all zeros) - this will cause decryption to fail gracefully
            // The failure will be caught in DecryptRequired and return empty string
            return new byte[keyLength];
        }

        // MySQL's fn_get_enc_key() returns SHA2('StrongKey234560978!@#', 512)
        // MySQL's SHA2 function treats the string as UTF-8 bytes
        // MySQL's AES_ENCRYPT uses the key bytes directly, taking the first N bytes
        // where N is the key size (16 for AES-128, 32 for AES-256)
        // We need to compute SHA2-512 (which is SHA512 in .NET) of the plain text key
        // IMPORTANT: MySQL uses UTF-8 encoding for string literals, so we use Encoding.UTF8
        using var sha512 = SHA512.Create();
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var hash = sha512.ComputeHash(keyBytes);
        
        // For AES-128, use first 16 bytes; for AES-256, use first 32 bytes
        // This matches MySQL's behavior where it uses the first N bytes of the SHA2-512 hash
        // MySQL's AES_ENCRYPT by default uses AES-128, so it takes the first 16 bytes
        var derivedKey = new byte[keyLength];
        Array.Copy(hash, 0, derivedKey, 0, keyLength);
        return derivedKey;
    }
}

