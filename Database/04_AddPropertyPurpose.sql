-- ============================================================
-- MIGRATION: Add PropertyPurpose, SecurityDeposit, LeaseDuration
-- Run this ONCE in SSMS against JayMatajiGroupsCRM
-- Safe to run again (checks existence before altering)
-- ============================================================

USE JayMatajiGroupsCRM;
GO

-- 1. PropertyPurpose  ("For Sale" | "For Rent" | "For Sale & Rent")
IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Properties') AND name = 'PropertyPurpose'
)
BEGIN
    ALTER TABLE Properties
        ADD PropertyPurpose NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Properties_PropertyPurpose DEFAULT 'For Sale';
    PRINT 'Added PropertyPurpose column.';
END
ELSE
    PRINT 'PropertyPurpose already exists – skipped.';
GO

-- 2. SecurityDeposit
IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Properties') AND name = 'SecurityDeposit'
)
BEGIN
    ALTER TABLE Properties ADD SecurityDeposit DECIMAL(15,2) NULL;
    PRINT 'Added SecurityDeposit column.';
END
ELSE
    PRINT 'SecurityDeposit already exists – skipped.';
GO

-- 3. LeaseDuration
IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Properties') AND name = 'LeaseDuration'
)
BEGIN
    ALTER TABLE Properties ADD LeaseDuration NVARCHAR(100) NULL;
    PRINT 'Added LeaseDuration column.';
END
ELSE
    PRINT 'LeaseDuration already exists – skipped.';
GO

-- 4. Back-fill existing rows from IsRental flag
UPDATE Properties
SET PropertyPurpose =
    CASE
        WHEN IsRental = 1 AND (ExpectedPrice IS NULL OR ExpectedPrice = 0) THEN 'For Rent'
        WHEN IsRental = 1 AND ExpectedPrice > 0                            THEN 'For Sale & Rent'
        WHEN IsRental = 0 AND ExpectedRent  IS NOT NULL AND ExpectedRent > 0 THEN 'For Sale & Rent'
        ELSE 'For Sale'
    END
WHERE PropertyPurpose = 'For Sale';
PRINT 'Back-fill done.';
GO

-- 5. Verify
SELECT TOP 10
    PropertyId, PropertyCode, PropertyPurpose,
    ExpectedPrice, IsRental, ExpectedRent, SecurityDeposit, LeaseDuration
FROM Properties ORDER BY PropertyId;
GO
