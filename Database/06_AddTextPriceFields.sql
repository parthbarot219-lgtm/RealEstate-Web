-- ============================================================
-- MIGRATION: Add text fields for price/rent/budget (Step 2C)
-- Run this ONCE in SSMS against JayMatajiGroupsCRM
-- Safe to run again (each ALTER checks IF NOT EXISTS)
-- ============================================================

USE JayMatajiGroupsCRM;
GO

-- ============================================================
-- Customers table: add budget text fields
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Customers') AND name = 'BudgetMinText')
BEGIN
    ALTER TABLE Customers ADD BudgetMinText NVARCHAR(50) NULL;
    PRINT 'Added Customers.BudgetMinText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Customers') AND name = 'BudgetMaxText')
BEGIN
    ALTER TABLE Customers ADD BudgetMaxText NVARCHAR(50) NULL;
    PRINT 'Added Customers.BudgetMaxText';
END
GO

-- ============================================================
-- CustomerRequirements table: add budget text fields
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CustomerRequirements') AND name = 'BudgetMinText')
BEGIN
    ALTER TABLE CustomerRequirements ADD BudgetMinText NVARCHAR(50) NULL;
    PRINT 'Added CustomerRequirements.BudgetMinText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CustomerRequirements') AND name = 'BudgetMaxText')
BEGIN
    ALTER TABLE CustomerRequirements ADD BudgetMaxText NVARCHAR(50) NULL;
    PRINT 'Added CustomerRequirements.BudgetMaxText';
END
GO

-- ============================================================
-- Properties table: add price/rent text fields
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Properties') AND name = 'ExpectedPriceText')
BEGIN
    ALTER TABLE Properties ADD ExpectedPriceText NVARCHAR(50) NULL;
    PRINT 'Added Properties.ExpectedPriceText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Properties') AND name = 'MaintenanceChargesText')
BEGIN
    ALTER TABLE Properties ADD MaintenanceChargesText NVARCHAR(50) NULL;
    PRINT 'Added Properties.MaintenanceChargesText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Properties') AND name = 'ExpectedRentText')
BEGIN
    ALTER TABLE Properties ADD ExpectedRentText NVARCHAR(50) NULL;
    PRINT 'Added Properties.ExpectedRentText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Properties') AND name = 'SecurityDepositText')
BEGIN
    ALTER TABLE Properties ADD SecurityDepositText NVARCHAR(50) NULL;
    PRINT 'Added Properties.SecurityDepositText';
END
GO

-- ============================================================
-- CustomerEnquiries table: add budget text fields
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CustomerEnquiries') AND name = 'BudgetFromText')
BEGIN
    ALTER TABLE CustomerEnquiries ADD BudgetFromText NVARCHAR(50) NULL;
    PRINT 'Added CustomerEnquiries.BudgetFromText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('CustomerEnquiries') AND name = 'BudgetToText')
BEGIN
    ALTER TABLE CustomerEnquiries ADD BudgetToText NVARCHAR(50) NULL;
    PRINT 'Added CustomerEnquiries.BudgetToText';
END
GO

-- ============================================================
-- PropertyEnquiries table: add price/rent text fields
-- ============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'ExpectedPriceText')
BEGIN
    ALTER TABLE PropertyEnquiries ADD ExpectedPriceText NVARCHAR(50) NULL;
    PRINT 'Added PropertyEnquiries.ExpectedPriceText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'MaintenanceChargesText')
BEGIN
    ALTER TABLE PropertyEnquiries ADD MaintenanceChargesText NVARCHAR(50) NULL;
    PRINT 'Added PropertyEnquiries.MaintenanceChargesText';
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'ExpectedRentText')
BEGIN
    ALTER TABLE PropertyEnquiries ADD ExpectedRentText NVARCHAR(50) NULL;
    PRINT 'Added PropertyEnquiries.ExpectedRentText';
END
GO

-- ============================================================
-- Verify new columns
-- ============================================================

PRINT '=== Verification: New text columns ===';

SELECT 'Customers' AS TableName, COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Customers' AND COLUMN_NAME LIKE '%Text'
UNION ALL
SELECT 'CustomerRequirements', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'CustomerRequirements' AND COLUMN_NAME LIKE '%Text'
UNION ALL
SELECT 'Properties', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Properties' AND COLUMN_NAME LIKE '%Text'
UNION ALL
SELECT 'CustomerEnquiries', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'CustomerEnquiries' AND COLUMN_NAME LIKE '%Text'
UNION ALL
SELECT 'PropertyEnquiries', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'PropertyEnquiries' AND COLUMN_NAME LIKE '%Text'
ORDER BY TableName, COLUMN_NAME;

PRINT 'Migration complete.';
GO  