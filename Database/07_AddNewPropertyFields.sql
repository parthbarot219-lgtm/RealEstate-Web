-- ============================================================
-- MIGRATION 07 – New Property Fields
-- Run after RUN_ALL_MIGRATIONS.sql
-- Safe: checks IF NOT EXISTS before every ALTER
-- No data is deleted or modified except back-fills.
-- ============================================================
USE JayMatajiGroupsCRM;
GO

-- ---- Properties table ----
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='PropertyTitle')
BEGIN ALTER TABLE Properties ADD PropertyTitle NVARCHAR(300) NULL; PRINT 'Added Properties.PropertyTitle'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='PlotArea')
BEGIN ALTER TABLE Properties ADD PlotArea DECIMAL(10,2) NULL; PRINT 'Added Properties.PlotArea'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='AreaUnit')
BEGIN ALTER TABLE Properties ADD AreaUnit NVARCHAR(20) NOT NULL CONSTRAINT DF_Prop_AreaUnit DEFAULT 'Sqft'; PRINT 'Added Properties.AreaUnit'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='PriceUnit')
BEGIN ALTER TABLE Properties ADD PriceUnit NVARCHAR(20) NOT NULL CONSTRAINT DF_Prop_PriceUnit DEFAULT 'Direct'; PRINT 'Added Properties.PriceUnit'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='PriceType')
BEGIN ALTER TABLE Properties ADD PriceType NVARCHAR(20) NOT NULL CONSTRAINT DF_Prop_PriceType DEFAULT 'Total'; PRINT 'Added Properties.PriceType'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='PriceNegotiable')
BEGIN ALTER TABLE Properties ADD PriceNegotiable BIT NOT NULL CONSTRAINT DF_Prop_PriceNeg DEFAULT 0; PRINT 'Added Properties.PriceNegotiable'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Properties') AND name='MaintenanceCharges')
BEGIN ALTER TABLE Properties ADD MaintenanceCharges DECIMAL(10,2) NULL; PRINT 'Added Properties.MaintenanceCharges'; END
GO

-- ---- PropertyEnquiries table ----
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='PropertyTitle')
BEGIN ALTER TABLE PropertyEnquiries ADD PropertyTitle NVARCHAR(300) NULL; PRINT 'Added PropertyEnquiries.PropertyTitle'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='PlotArea')
BEGIN ALTER TABLE PropertyEnquiries ADD PlotArea DECIMAL(10,2) NULL; PRINT 'Added PropertyEnquiries.PlotArea'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='AreaUnit')
BEGIN ALTER TABLE PropertyEnquiries ADD AreaUnit NVARCHAR(20) NOT NULL CONSTRAINT DF_PE_AreaUnit DEFAULT 'Sqft'; PRINT 'Added PropertyEnquiries.AreaUnit'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='PriceUnit')
BEGIN ALTER TABLE PropertyEnquiries ADD PriceUnit NVARCHAR(20) NOT NULL CONSTRAINT DF_PE_PriceUnit DEFAULT 'Direct'; PRINT 'Added PropertyEnquiries.PriceUnit'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='PriceType')
BEGIN ALTER TABLE PropertyEnquiries ADD PriceType NVARCHAR(20) NOT NULL CONSTRAINT DF_PE_PriceType DEFAULT 'Total'; PRINT 'Added PropertyEnquiries.PriceType'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='PriceNegotiable')
BEGIN ALTER TABLE PropertyEnquiries ADD PriceNegotiable BIT NOT NULL CONSTRAINT DF_PE_PriceNeg DEFAULT 0; PRINT 'Added PropertyEnquiries.PriceNegotiable'; END
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='MaintenanceCharges')
BEGIN ALTER TABLE PropertyEnquiries ADD MaintenanceCharges DECIMAL(10,2) NULL; PRINT 'Added PropertyEnquiries.MaintenanceCharges'; END
GO

-- ---- Update sp_InsertPropertyEnquiry to include all new fields ----
CREATE OR ALTER PROCEDURE sp_InsertPropertyEnquiry
    @SubmitterName      NVARCHAR(200),
    @Mobile             NVARCHAR(20),
    @WhatsApp           NVARCHAR(20),
    @Email              NVARCHAR(200),
    @SubmitterType      NVARCHAR(20),
    @PropertyTitle      NVARCHAR(300),
    @PropertyType       NVARCHAR(100),
    @Location           NVARCHAR(500),
    @Address            NVARCHAR(1000),
    @BHK                NVARCHAR(50),
    @CarpetArea         DECIMAL(10,2),
    @BuiltUpArea        DECIMAL(10,2),
    @PlotArea           DECIMAL(10,2),
    @AreaUnit           NVARCHAR(20),
    @ExpectedPrice      DECIMAL(15,2),
    @PriceUnit          NVARCHAR(20),
    @PriceType          NVARCHAR(20),
    @PriceNegotiable    BIT,
    @MaintenanceCharges DECIMAL(10,2),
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
        PropertyTitle, PropertyType, Location, Address, BHK,
        CarpetArea, BuiltUpArea, PlotArea, AreaUnit,
        ExpectedPrice, PriceUnit, PriceType, PriceNegotiable, MaintenanceCharges,
        IsRental, ExpectedRent,
        Facing, Floor, TotalFloors, Furnishing, ParkingType, AgeOfProperty,
        VideoLink, Description, BrokerChainDetails, IPAddress)
    VALUES (
        @SubmitterName, @Mobile, @WhatsApp, @Email, @SubmitterType,
        @PropertyTitle, @PropertyType, @Location, @Address, @BHK,
        @CarpetArea, @BuiltUpArea, @PlotArea, @AreaUnit,
        @ExpectedPrice, @PriceUnit, @PriceType, @PriceNegotiable, @MaintenanceCharges,
        @IsRental, @ExpectedRent,
        @Facing, @Floor, @TotalFloors, @Furnishing, @ParkingType, @AgeOfProperty,
        @VideoLink, @Description, @BrokerChainDetails, @IPAddress);

    DECLARE @NewId INT = SCOPE_IDENTITY();
    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Property Enquiry Received', 'New property enquiry from ' + @SubmitterName, 'PropertyEnquiry', @NewId);
    SELECT @NewId AS NewEnquiryId;
END
GO

-- ---- Update sp_GetAllPropertyEnquiries GROUP BY with all columns ----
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
        pe.SubmitterType, pe.PropertyTitle, pe.PropertyType, pe.Location, pe.Address, pe.BHK,
        pe.CarpetArea, pe.BuiltUpArea, pe.PlotArea, pe.AreaUnit,
        pe.ExpectedPrice, pe.PriceUnit, pe.PriceType, pe.PriceNegotiable, pe.MaintenanceCharges,
        pe.IsRental, pe.ExpectedRent,
        pe.Facing, pe.Floor, pe.TotalFloors, pe.Furnishing, pe.ParkingType, pe.AgeOfProperty,
        pe.VideoLink, pe.Description, pe.BrokerChainDetails, pe.Status,
        pe.ConvertedPropertyId, pe.AdminNotes, pe.SubmittedAt, pe.ReviewedAt, pe.IPAddress
    ORDER BY pe.SubmittedAt DESC;
END
GO

PRINT 'Migration 07 complete.';
GO
