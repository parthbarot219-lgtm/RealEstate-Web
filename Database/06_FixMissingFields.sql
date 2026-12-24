-- ============================================================
-- MIGRATION 06 – Fix Missing Fields in PropertyEnquiries
-- Safe to run on existing databases. No data is deleted.
-- Run once in SSMS against JayMatajiGroupsCRM.
-- ============================================================
USE JayMatajiGroupsCRM;
GO

-- 1. Add TotalFloors if missing
IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'TotalFloors')
BEGIN
    ALTER TABLE PropertyEnquiries ADD TotalFloors INT NULL;
    PRINT 'Added PropertyEnquiries.TotalFloors';
END
ELSE PRINT 'TotalFloors already exists – skipped.';
GO

-- 2. Add ParkingType if missing
IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'ParkingType')
BEGIN
    ALTER TABLE PropertyEnquiries ADD ParkingType NVARCHAR(50) NULL;
    PRINT 'Added PropertyEnquiries.ParkingType';
END
ELSE PRINT 'ParkingType already exists – skipped.';
GO

-- 3. Add AgeOfProperty if missing
IF NOT EXISTS (SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('PropertyEnquiries') AND name = 'AgeOfProperty')
BEGIN
    ALTER TABLE PropertyEnquiries ADD AgeOfProperty INT NULL;
    PRINT 'Added PropertyEnquiries.AgeOfProperty';
END
ELSE PRINT 'AgeOfProperty already exists – skipped.';
GO

-- 4. Update sp_InsertPropertyEnquiry to include the three new fields
CREATE OR ALTER PROCEDURE sp_InsertPropertyEnquiry
    @SubmitterName   NVARCHAR(200),
    @Mobile          NVARCHAR(20),
    @WhatsApp        NVARCHAR(20),
    @Email           NVARCHAR(200),
    @SubmitterType   NVARCHAR(20),
    @PropertyType    NVARCHAR(100),
    @Location        NVARCHAR(500),
    @Address         NVARCHAR(1000),
    @BHK             NVARCHAR(50),
    @CarpetArea      DECIMAL(10,2),
    @BuiltUpArea     DECIMAL(10,2),
    @ExpectedPrice   DECIMAL(15,2),
    @IsRental        BIT,
    @ExpectedRent    DECIMAL(10,2),
    @Facing          NVARCHAR(50),
    @Floor           NVARCHAR(50),
    @TotalFloors     INT,
    @Furnishing      NVARCHAR(50),
    @ParkingType     NVARCHAR(50),
    @AgeOfProperty   INT,
    @VideoLink       NVARCHAR(500),
    @Description     NVARCHAR(2000),
    @BrokerChainDetails NVARCHAR(1000),
    @IPAddress       NVARCHAR(50)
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

-- 5. Update sp_GetAllPropertyEnquiries GROUP BY to include new columns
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

PRINT 'Migration 06 complete.';
GO
