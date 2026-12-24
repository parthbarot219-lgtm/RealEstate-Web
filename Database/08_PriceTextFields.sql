-- Rerunnable migration: preserve raw price/budget text and keep numeric columns for calculations.
SET NOCOUNT ON;
GO

IF COL_LENGTH('dbo.Customers', 'BudgetMinText') IS NULL
	ALTER TABLE dbo.Customers ADD BudgetMinText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Customers', 'BudgetMaxText') IS NULL
	ALTER TABLE dbo.Customers ADD BudgetMaxText NVARCHAR(50) NULL;

IF COL_LENGTH('dbo.CustomerRequirements', 'BudgetMinText') IS NULL
	ALTER TABLE dbo.CustomerRequirements ADD BudgetMinText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.CustomerRequirements', 'BudgetMaxText') IS NULL
	ALTER TABLE dbo.CustomerRequirements ADD BudgetMaxText NVARCHAR(50) NULL;

IF COL_LENGTH('dbo.CustomerEnquiries', 'BudgetFromText') IS NULL
	ALTER TABLE dbo.CustomerEnquiries ADD BudgetFromText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.CustomerEnquiries', 'BudgetToText') IS NULL
	ALTER TABLE dbo.CustomerEnquiries ADD BudgetToText NVARCHAR(50) NULL;

IF COL_LENGTH('dbo.Properties', 'MaintenanceCharges') IS NULL
	ALTER TABLE dbo.Properties ADD MaintenanceCharges DECIMAL(10,2) NULL;
IF COL_LENGTH('dbo.Properties', 'SecurityDeposit') IS NULL
	ALTER TABLE dbo.Properties ADD SecurityDeposit DECIMAL(15,2) NULL;
IF COL_LENGTH('dbo.PropertyEnquiries', 'MaintenanceCharges') IS NULL
	ALTER TABLE dbo.PropertyEnquiries ADD MaintenanceCharges DECIMAL(10,2) NULL;
IF COL_LENGTH('dbo.PropertyEnquiries', 'PropertyPurpose') IS NULL
	ALTER TABLE dbo.PropertyEnquiries ADD PropertyPurpose NVARCHAR(50) NULL;

IF COL_LENGTH('dbo.Properties', 'ExpectedPriceText') IS NULL
	ALTER TABLE dbo.Properties ADD ExpectedPriceText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Properties', 'ExpectedRentText') IS NULL
	ALTER TABLE dbo.Properties ADD ExpectedRentText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Properties', 'MaintenanceChargesText') IS NULL
	ALTER TABLE dbo.Properties ADD MaintenanceChargesText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Properties', 'SecurityDepositText') IS NULL
	ALTER TABLE dbo.Properties ADD SecurityDepositText NVARCHAR(50) NULL;

IF COL_LENGTH('dbo.PropertyEnquiries', 'ExpectedPriceText') IS NULL
	ALTER TABLE dbo.PropertyEnquiries ADD ExpectedPriceText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.PropertyEnquiries', 'ExpectedRentText') IS NULL
	ALTER TABLE dbo.PropertyEnquiries ADD ExpectedRentText NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.PropertyEnquiries', 'MaintenanceChargesText') IS NULL
	ALTER TABLE dbo.PropertyEnquiries ADD MaintenanceChargesText NVARCHAR(50) NULL;
GO

UPDATE dbo.Customers SET BudgetMinText = CONVERT(NVARCHAR(50), BudgetMin)
WHERE BudgetMinText IS NULL AND BudgetMin IS NOT NULL;
UPDATE dbo.Customers SET BudgetMaxText = CONVERT(NVARCHAR(50), BudgetMax)
WHERE BudgetMaxText IS NULL AND BudgetMax IS NOT NULL;
UPDATE dbo.CustomerRequirements SET BudgetMinText = CONVERT(NVARCHAR(50), BudgetMin)
WHERE BudgetMinText IS NULL AND BudgetMin IS NOT NULL;
UPDATE dbo.CustomerRequirements SET BudgetMaxText = CONVERT(NVARCHAR(50), BudgetMax)
WHERE BudgetMaxText IS NULL AND BudgetMax IS NOT NULL;
UPDATE dbo.CustomerEnquiries SET BudgetFromText = CONVERT(NVARCHAR(50), BudgetFrom)
WHERE BudgetFromText IS NULL AND BudgetFrom IS NOT NULL;
UPDATE dbo.CustomerEnquiries SET BudgetToText = CONVERT(NVARCHAR(50), BudgetTo)
WHERE BudgetToText IS NULL AND BudgetTo IS NOT NULL;
UPDATE dbo.Properties SET ExpectedPriceText = CONVERT(NVARCHAR(50), ExpectedPrice)
WHERE ExpectedPriceText IS NULL AND ExpectedPrice IS NOT NULL;
UPDATE dbo.Properties SET ExpectedRentText = CONVERT(NVARCHAR(50), ExpectedRent)
WHERE ExpectedRentText IS NULL AND ExpectedRent IS NOT NULL;
UPDATE dbo.Properties SET MaintenanceChargesText = CONVERT(NVARCHAR(50), MaintenanceCharges)
WHERE MaintenanceChargesText IS NULL AND MaintenanceCharges IS NOT NULL;
UPDATE dbo.Properties SET SecurityDepositText = CONVERT(NVARCHAR(50), SecurityDeposit)
WHERE SecurityDepositText IS NULL AND SecurityDeposit IS NOT NULL;
UPDATE dbo.PropertyEnquiries
SET PropertyPurpose = CASE
    WHEN IsRental = 1 AND ExpectedPrice IS NOT NULL AND ExpectedPrice > 0 THEN N'For Sale & Rent'
    WHEN IsRental = 1 THEN N'For Rent'
    WHEN ExpectedRent IS NOT NULL AND ExpectedRent > 0 THEN N'For Sale & Rent'
    ELSE N'For Sale'
END
WHERE PropertyPurpose IS NULL;
UPDATE dbo.PropertyEnquiries SET ExpectedPriceText = CONVERT(NVARCHAR(50), ExpectedPrice)
WHERE ExpectedPriceText IS NULL AND ExpectedPrice IS NOT NULL;
UPDATE dbo.PropertyEnquiries SET ExpectedRentText = CONVERT(NVARCHAR(50), ExpectedRent)
WHERE ExpectedRentText IS NULL AND ExpectedRent IS NOT NULL;
UPDATE dbo.PropertyEnquiries SET MaintenanceChargesText = CONVERT(NVARCHAR(50), MaintenanceCharges)
WHERE MaintenanceChargesText IS NULL AND MaintenanceCharges IS NOT NULL;
GO

ALTER PROCEDURE dbo.sp_GetAllPropertyEnquiries
	@Status NVARCHAR(20) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	SELECT pe.*,
		(SELECT COUNT(*) FROM dbo.PropertyEnquiryPhotos pep WHERE pep.EnquiryId = pe.EnquiryId) AS PhotoCount
	FROM dbo.PropertyEnquiries pe
	WHERE (@Status IS NULL OR pe.Status = @Status)
	ORDER BY pe.SubmittedAt DESC;
END;
GO
