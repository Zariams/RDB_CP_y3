-- Test script to verify fn_get_enc_key() and encryption/decryption
-- Run this in MySQL to verify the encryption key and test decryption

-- 1. Test the function directly
SELECT fn_get_enc_key() AS KeyBytes, LENGTH(fn_get_enc_key()) AS KeyLength;
-- Should return 64 bytes (512 bits / 8 = 64 bytes)

-- 2. Test SHA2-512 of the plain text key (should match fn_get_enc_key())
SELECT SHA2('StrongKey234560978!@#', 512) AS SHA2Hash, 
       LENGTH(SHA2('StrongKey234560978!@#', 512)) AS HashLength;
-- Should return the same 64 bytes as fn_get_enc_key()

-- 3. Test encryption and decryption with a known value
SET @test_key = fn_get_enc_key();
SET @test_value = 'TestValue123';
SET @encrypted = AES_ENCRYPT(@test_value, @test_key);
SET @decrypted = CAST(AES_DECRYPT(@encrypted, @test_key) AS CHAR(50));

SELECT @test_value AS OriginalValue,
       @encrypted AS EncryptedBytes,
       HEX(@encrypted) AS EncryptedHex,
       LENGTH(@encrypted) AS EncryptedLength,
       @decrypted AS DecryptedValue,
       CASE WHEN @test_value = @decrypted THEN 'SUCCESS' ELSE 'FAILED' END AS TestResult;
-- DecryptedValue should match OriginalValue, TestResult should be 'SUCCESS'

-- 4. Test with actual student data (if you have any)
-- Replace 1 with an actual student ID
SELECT 
    Id,
    FirstName AS EncryptedFirstName,
    HEX(FirstName) AS EncryptedFirstNameHex,
    LENGTH(FirstName) AS EncryptedFirstNameLength,
    CAST(AES_DECRYPT(FirstName, fn_get_enc_key()) AS CHAR(25)) AS DecryptedFirstName,
    LastName AS EncryptedLastName,
    HEX(LastName) AS EncryptedLastNameHex,
    CAST(AES_DECRYPT(LastName, fn_get_enc_key()) AS CHAR(25)) AS DecryptedLastName
FROM student
WHERE Id = 1
LIMIT 1;

-- 5. Get the first 16 bytes of the key (for AES-128)
SELECT 
    fn_get_enc_key() AS FullKey,
    LEFT(fn_get_enc_key(), 16) AS AES128Key,
    LENGTH(LEFT(fn_get_enc_key(), 16)) AS AES128KeyLength,
    HEX(LEFT(fn_get_enc_key(), 16)) AS AES128KeyHex;

-- 6. Get the first 32 bytes of the key (for AES-256)
SELECT 
    fn_get_enc_key() AS FullKey,
    LEFT(fn_get_enc_key(), 32) AS AES256Key,
    LENGTH(LEFT(fn_get_enc_key(), 32)) AS AES256KeyLength,
    HEX(LEFT(fn_get_enc_key(), 32)) AS AES256KeyHex;


