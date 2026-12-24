-- ============================================================
-- FIX ADMIN PASSWORD
-- Run this in SSMS to fix the login issue immediately
-- Password will be: Admin@123
-- ============================================================

USE JayMatajiGroupsCRM;
GO

-- Check if admin row exists
IF EXISTS (SELECT 1 FROM Admin WHERE Username = 'admin')
BEGIN
    -- Update with the correct hash
    UPDATE Admin 
    SET PasswordHash = 'e86f78a8a3caf0b60d8e74e5942aa6d86dc150cd3c03338aef25b7d2d7e3acc7'
    WHERE Username = 'admin';
    PRINT 'Admin password updated successfully. Use: admin / Admin@123';
END
ELSE
BEGIN
    -- Insert if row doesn't exist
    INSERT INTO Admin (Username, PasswordHash, FullName, Email, Mobile)
    VALUES ('admin', 'e86f78a8a3caf0b60d8e74e5942aa6d86dc150cd3c03338aef25b7d2d7e3acc7',
            'Jay Mataji Admin', 'admin@jaymataji.com', '9999999999');
    PRINT 'Admin user created. Use: admin / Admin@123';
END
GO

-- Verify
SELECT AdminId, Username, FullName, 
       LEFT(PasswordHash, 20) + '...' AS HashPreview
FROM Admin;
GO
