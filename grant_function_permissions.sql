-- Grant EXECUTE permission on fn_get_enc_key function to teacher_user
-- This allows teacher_user to use the encryption key function for decrypting student data

-- Grant permission for teacher_user from any host (%)
GRANT EXECUTE ON FUNCTION `default`.`fn_get_enc_key` TO 'teacher_user'@'%';

-- If the user is defined with a specific host (e.g., localhost), uncomment and use this instead:
-- GRANT EXECUTE ON FUNCTION `default`.`fn_get_enc_key` TO 'teacher_user'@'localhost';

-- Flush privileges to ensure the changes take effect immediately
FLUSH PRIVILEGES;

-- Verify the permission was granted (optional - run as a user with SHOW GRANTS permission)
-- SHOW GRANTS FOR 'teacher_user'@'%';


