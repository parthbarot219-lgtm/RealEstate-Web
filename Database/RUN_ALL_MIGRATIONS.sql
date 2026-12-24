-- =============================================================
-- JAY MATAJI GROUPS CRM – COMPLETE MIGRATION SCRIPT
-- Run this ONCE in SSMS against your JayMatajiGroupsCRM database.
-- Safe to run on a database that already has some of these changes.
-- Every ALTER checks IF NOT EXISTS first. No data is deleted.
-- =============================================================

USE JayMatajiGroupsCRM;
GO

-- =============================================================
-- MIGRATION 04 – Properties table: PropertyPurpose, SecurityDeposit, LeaseDuration
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Properties') AND name = 'PropertyPurpose')
BEGIN
    ALTER TABLE Properties
        ADD PropertyPurpose NVARCHAR(30) NOT NULL
            CONSTRAINT DF_Properties_PropertyPurpose DEFAULT 'For Sale';
    PRINT '04 – Added Properties.PropertyPurpose';
END
ELSE PRINT '04 – PropertyPurpose already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Properties') AND name = 'SecurityDeposit')
BEGIN
    ALTER TABLE Properties ADD SecurityDeposit DECIMAL(15,2) NULL;
    PRINT '04 – Added Properties.SecurityDeposit';
END
ELSE PRINT '04 – SecurityDeposit already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Properties') AND name = 'LeaseDuration')
BEGIN
    ALTER TABLE Properties ADD LeaseDuration NVARCHAR(100) NULL;
    PRINT '04 – Added Properties.LeaseDuration';
END
ELSE PRINT '04 – LeaseDuration already exists, skipped.';
GO

-- Back-fill PropertyPurpose from IsRental flag for any existing rows
UPDATE Properties
SET PropertyPurpose = CASE
    WHEN IsRental = 1 AND (ExpectedPrice IS NULL OR ExpectedPrice = 0) THEN 'For Rent'
    WHEN IsRental = 1 AND ExpectedPrice > 0 THEN 'For Sale & Rent'
    WHEN IsRental = 0 AND ExpectedRent IS NOT NULL AND ExpectedRent > 0 THEN 'For Sale & Rent'
    ELSE 'For Sale'
END
WHERE PropertyPurpose = 'For Sale';
PRINT '04 – PropertyPurpose back-fill done.';
GO

-- =============================================================
-- MIGRATION 05 – PropertyPhotos and PropertyEnquiryPhotos: ImageKit columns
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyPhotos') AND name = 'IkFileId')
BEGIN
    ALTER TABLE PropertyPhotos ADD IkFileId NVARCHAR(200) NULL;
    PRINT '05 – Added PropertyPhotos.IkFileId';
END
ELSE PRINT '05 – PropertyPhotos.IkFileId already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyPhotos') AND name = 'IkFileUrl')
BEGIN
    ALTER TABLE PropertyPhotos ADD IkFileUrl NVARCHAR(1000) NULL;
    PRINT '05 – Added PropertyPhotos.IkFileUrl';
END
ELSE PRINT '05 – PropertyPhotos.IkFileUrl already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyPhotos') AND name = 'FileType')
BEGIN
    ALTER TABLE PropertyPhotos ADD FileType NVARCHAR(10) NOT NULL
        CONSTRAINT DF_PropertyPhotos_FileType DEFAULT 'image';
    PRINT '05 – Added PropertyPhotos.FileType';
END
ELSE PRINT '05 – PropertyPhotos.FileType already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiryPhotos') AND name = 'IkFileId')
BEGIN
    ALTER TABLE PropertyEnquiryPhotos ADD IkFileId NVARCHAR(200) NULL;
    PRINT '05 – Added PropertyEnquiryPhotos.IkFileId';
END
ELSE PRINT '05 – PropertyEnquiryPhotos.IkFileId already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiryPhotos') AND name = 'IkFileUrl')
BEGIN
    ALTER TABLE PropertyEnquiryPhotos ADD IkFileUrl NVARCHAR(1000) NULL;
    PRINT '05 – Added PropertyEnquiryPhotos.IkFileUrl';
END
ELSE PRINT '05 – PropertyEnquiryPhotos.IkFileUrl already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiryPhotos') AND name = 'FileType')
BEGIN
    ALTER TABLE PropertyEnquiryPhotos ADD FileType NVARCHAR(10) NOT NULL
        CONSTRAINT DF_PropertyEnquiryPhotos_FileType DEFAULT 'image';
    PRINT '05 – Added PropertyEnquiryPhotos.FileType';
END
ELSE PRINT '05 – PropertyEnquiryPhotos.FileType already exists, skipped.';
GO

-- =============================================================
-- MIGRATION 06 – PropertyEnquiries table: TotalFloors, ParkingType, AgeOfProperty
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'TotalFloors')
BEGIN
    ALTER TABLE PropertyEnquiries ADD TotalFloors INT NULL;
    PRINT '06 – Added PropertyEnquiries.TotalFloors';
END
ELSE PRINT '06 – TotalFloors already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'ParkingType')
BEGIN
    ALTER TABLE PropertyEnquiries ADD ParkingType NVARCHAR(50) NULL;
    PRINT '06 – Added PropertyEnquiries.ParkingType';
END
ELSE PRINT '06 – ParkingType already exists, skipped.';
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'AgeOfProperty')
BEGIN
    ALTER TABLE PropertyEnquiries ADD AgeOfProperty INT NULL;
    PRINT '06 – Added PropertyEnquiries.AgeOfProperty';
END
ELSE PRINT '06 – AgeOfProperty already exists, skipped.';
GO

-- =============================================================
-- MIGRATION 08 – Preserve raw budget/price text
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Customers') AND name = 'BudgetMinText')
    ALTER TABLE Customers ADD BudgetMinText NVARCHAR(50) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('Customers') AND name = 'BudgetMaxText')
    ALTER TABLE Customers ADD BudgetMaxText NVARCHAR(50) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('CustomerRequirements') AND name = 'BudgetMinText')
    ALTER TABLE CustomerRequirements ADD BudgetMinText NVARCHAR(50) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('CustomerRequirements') AND name = 'BudgetMaxText')
    ALTER TABLE CustomerRequirements ADD BudgetMaxText NVARCHAR(50) NULL;
GO

UPDATE Customers SET BudgetMinText = CONVERT(NVARCHAR(50), BudgetMin)
WHERE BudgetMinText IS NULL AND BudgetMin IS NOT NULL;
UPDATE Customers SET BudgetMaxText = CONVERT(NVARCHAR(50), BudgetMax)
WHERE BudgetMaxText IS NULL AND BudgetMax IS NOT NULL;
UPDATE CustomerRequirements SET BudgetMinText = CONVERT(NVARCHAR(50), BudgetMin)
WHERE BudgetMinText IS NULL AND BudgetMin IS NOT NULL;
UPDATE CustomerRequirements SET BudgetMaxText = CONVERT(NVARCHAR(50), BudgetMax)
WHERE BudgetMaxText IS NULL AND BudgetMax IS NOT NULL;
GO

-- =============================================================
-- UPDATE STORED PROCEDURES
-- =============================================================

-- sp_InsertPropertyEnquiry: add TotalFloors, ParkingType, AgeOfProperty
CREATE OR ALTER PROCEDURE sp_InsertPropertyEnquiry
    @SubmitterName      NVARCHAR(200),
    @Mobile             NVARCHAR(20),
    @WhatsApp           NVARCHAR(20),
    @Email              NVARCHAR(200),
    @SubmitterType      NVARCHAR(20),
    @PropertyType       NVARCHAR(100),
    @Location           NVARCHAR(500),
    @Address            NVARCHAR(1000),
    @BHK                NVARCHAR(50),
    @CarpetArea         DECIMAL(10,2),
    @BuiltUpArea        DECIMAL(10,2),
    @ExpectedPrice      DECIMAL(15,2),
    @IsRental           BIT,
    @ExpectedRent       DECIMAL(10,2),
    @Facing             NVARCHAR(50),
    @Floor              NVARCHAR(50),
    @TotalFloors        INT,
    @Furnishing         NVARCHAR(50),
    @ParkingType        NVARCHAR(50),
    @AgeOfProperty      INT,
    @VideoLink          NVARCHAR(500),
    @Description        NVARCHAR(2000),
    @BrokerChainDetails NVARCHAR(1000),
    @IPAddress          NVARCHAR(50)
AS
BEGIN
    INSERT INTO PropertyEnquiries (
        SubmitterName, Mobile, WhatsApp, Email, SubmitterType,
        PropertyType, Location, Address, BHK,
        CarpetArea, BuiltUpArea, ExpectedPrice, IsRental, ExpectedRent,
        Facing, Floor, TotalFloors, Furnishing, ParkingType, AgeOfProperty,
        VideoLink, Description, BrokerChainDetails, IPAddress)
    VALUES (
        @SubmitterName, @Mobile, @WhatsApp, @Email, @SubmitterType,
        @PropertyType, @Location, @Address, @BHK,
        @CarpetArea, @BuiltUpArea, @ExpectedPrice, @IsRental, @ExpectedRent,
        @Facing, @Floor, @TotalFloors, @Furnishing, @ParkingType, @AgeOfProperty,
        @VideoLink, @Description, @BrokerChainDetails, @IPAddress);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Property Enquiry Received',
            'New property enquiry from ' + @SubmitterName,
            'PropertyEnquiry', @NewId);

    SELECT @NewId AS NewEnquiryId;
END
GO

-- sp_GetAllPropertyEnquiries: updated GROUP BY with new columns
CREATE OR ALTER PROCEDURE sp_GetAllPropertyEnquiries
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SELECT pe.*, COUNT(pep.PhotoId) AS PhotoCount
    FROM PropertyEnquiries pe
    LEFT JOIN PropertyEnquiryPhotos pep ON pe.EnquiryId = pep.EnquiryId
    WHERE (@Status IS NULL OR pe.Status = @Status)
    GROUP BY
        pe.EnquiryId, pe.EnquiryCode, pe.SubmitterName, pe.Mobile, pe.WhatsApp, pe.Email,
        pe.SubmitterType, pe.PropertyType, pe.Location, pe.Address, pe.BHK,
        pe.CarpetArea, pe.BuiltUpArea, pe.ExpectedPrice, pe.IsRental, pe.ExpectedRent,
        pe.Facing, pe.Floor, pe.TotalFloors, pe.Furnishing, pe.ParkingType, pe.AgeOfProperty,
        pe.VideoLink, pe.Description, pe.BrokerChainDetails, pe.Status,
        pe.ConvertedPropertyId, pe.AdminNotes, pe.SubmittedAt, pe.ReviewedAt, pe.IPAddress
    ORDER BY pe.SubmittedAt DESC;
END
GO

PRINT '=== ALL MIGRATIONS COMPLETE ===';
PRINT 'Your database now has all required columns and stored procedures.';
GO

-- =============================================================
-- VERIFY – check columns exist
-- =============================================================
SELECT 'Properties' AS TableName, COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Properties'
  AND COLUMN_NAME IN ('PropertyPurpose','SecurityDeposit','LeaseDuration')

UNION ALL

SELECT 'PropertyPhotos', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'PropertyPhotos'
  AND COLUMN_NAME IN ('IkFileId','IkFileUrl','FileType')

UNION ALL

SELECT 'PropertyEnquiryPhotos', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'PropertyEnquiryPhotos'
  AND COLUMN_NAME IN ('IkFileId','IkFileUrl','FileType')

UNION ALL

SELECT 'PropertyEnquiries', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'PropertyEnquiries'
  AND COLUMN_NAME IN ('TotalFloors','ParkingType','AgeOfProperty')

UNION ALL

SELECT 'Customers', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Customers'
  AND COLUMN_NAME IN ('BudgetMinText','BudgetMaxText')

UNION ALL

SELECT 'CustomerRequirements', COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'CustomerRequirements'
  AND COLUMN_NAME IN ('BudgetMinText','BudgetMaxText');
GO
