-- ============================================================
-- JAY MATAJI GROUPS - STORED PROCEDURES
-- ============================================================
USE JayMatajiGroupsCRM;
GO

-- ============================================================
-- SP: Admin
-- ============================================================
CREATE OR ALTER PROCEDURE sp_AdminLogin
    @Username NVARCHAR(100),
    @PasswordHash NVARCHAR(256)
AS
BEGIN
    SELECT AdminId, Username, FullName, Email, Mobile
    FROM Admin
    WHERE Username = @Username AND PasswordHash = @PasswordHash;
END
GO

-- ============================================================
-- SP: Dashboard Stats
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetDashboardStats
AS
BEGIN
    SELECT
        (SELECT COUNT(*) FROM Customers) AS TotalCustomers,
        (SELECT COUNT(*) FROM CustomerRequirements WHERE Status = 'Active') AS ActiveRequirements,
        (SELECT COUNT(*) FROM Properties WHERE Availability = 'Available' AND IsApproved = 1) AS AvailableProperties,
        (SELECT COUNT(*) FROM MatchingHistory WHERE CAST(CreatedAt AS DATE) >= DATEADD(DAY,-30,GETDATE())) AS RecentMatches,
        (SELECT COUNT(*) FROM Customers WHERE CreatedAt >= DATEADD(DAY,-7,GETDATE())) AS NewLeads,
        (SELECT COUNT(*) FROM FollowUps WHERE FollowUpDate = CAST(GETDATE() AS DATE) AND Status = 'Pending') AS TodaysFollowUps,
        (SELECT COUNT(*) FROM Deals WHERE DealStatus = 'Closed') AS ClosedDeals,
        (SELECT ISNULL(SUM(TotalBrokerage),0) FROM Deals WHERE DealStatus = 'Closed') AS TotalBrokerage,
        (SELECT ISNULL(SUM(CompanyCommission),0) FROM Deals WHERE DealStatus = 'Closed') AS CompanyEarnings;
END
GO

-- ============================================================
-- SP: Recent Activity
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetRecentActivity
    @TopN INT = 15
AS
BEGIN
    SELECT TOP (@TopN) LogId, ActivityType, Description, EntityType, EntityId, CreatedAt
    FROM ActivityLogs
    ORDER BY CreatedAt DESC;
END
GO

-- ============================================================
-- SPs: Customers
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetAllCustomers
    @SearchTerm NVARCHAR(200) = NULL,
    @CustomerType NVARCHAR(20) = NULL,
    @Status NVARCHAR(50) = NULL,
    @LeadSource NVARCHAR(100) = NULL
AS
BEGIN
    SELECT c.*, b.Name AS BrokerName
    FROM Customers c
    LEFT JOIN Brokers b ON c.AssignedBrokerId = b.BrokerId
    WHERE (
        @SearchTerm IS NULL OR
        c.FullName LIKE '%' + @SearchTerm + '%' OR
        c.Mobile LIKE '%' + @SearchTerm + '%' OR
        c.Email LIKE '%' + @SearchTerm + '%' OR
        c.CustomerCode LIKE '%' + @SearchTerm + '%'
    )
    AND (@CustomerType IS NULL OR c.CustomerType = @CustomerType)
    AND (@Status IS NULL OR c.Status = @Status)
    AND (@LeadSource IS NULL OR c.LeadSource = @LeadSource)
    ORDER BY c.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_GetCustomerById
    @CustomerId INT
AS
BEGIN
    SELECT c.*, b.Name AS BrokerName
    FROM Customers c
    LEFT JOIN Brokers b ON c.AssignedBrokerId = b.BrokerId
    WHERE c.CustomerId = @CustomerId;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertCustomer
    @FullName NVARCHAR(200), @Mobile NVARCHAR(20), @WhatsApp NVARCHAR(20),
    @Email NVARCHAR(200), @CustomerType NVARCHAR(20), @PreferredLocation NVARCHAR(500),
    @BudgetMin DECIMAL(15,2), @BudgetMax DECIMAL(15,2), @PropertyType NVARCHAR(100),
    @BHK NVARCHAR(50), @AreaRequirement NVARCHAR(100), @Furnishing NVARCHAR(50),
    @Purpose NVARCHAR(200), @SpecialRequirements NVARCHAR(1000),
    @LeadSource NVARCHAR(100), @FollowUpDate DATE, @Status NVARCHAR(50),
    @AssignedBrokerId INT, @IsDirectCustomer BIT, @Notes NVARCHAR(1000)
AS
BEGIN
    INSERT INTO Customers (FullName, Mobile, WhatsApp, Email, CustomerType, PreferredLocation,
        BudgetMin, BudgetMax, PropertyType, BHK, AreaRequirement, Furnishing, Purpose,
        SpecialRequirements, LeadSource, FollowUpDate, Status, AssignedBrokerId, IsDirectCustomer, Notes)
    VALUES (@FullName, @Mobile, @WhatsApp, @Email, @CustomerType, @PreferredLocation,
        @BudgetMin, @BudgetMax, @PropertyType, @BHK, @AreaRequirement, @Furnishing, @Purpose,
        @SpecialRequirements, @LeadSource, @FollowUpDate, @Status, @AssignedBrokerId, @IsDirectCustomer, @Notes);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Customer Added', 'New customer added: ' + @FullName, 'Customer', @NewId);

    SELECT @NewId AS NewCustomerId;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdateCustomer
    @CustomerId INT,
    @FullName NVARCHAR(200), @Mobile NVARCHAR(20), @WhatsApp NVARCHAR(20),
    @Email NVARCHAR(200), @CustomerType NVARCHAR(20), @PreferredLocation NVARCHAR(500),
    @BudgetMin DECIMAL(15,2), @BudgetMax DECIMAL(15,2), @PropertyType NVARCHAR(100),
    @BHK NVARCHAR(50), @AreaRequirement NVARCHAR(100), @Furnishing NVARCHAR(50),
    @Purpose NVARCHAR(200), @SpecialRequirements NVARCHAR(1000),
    @LeadSource NVARCHAR(100), @FollowUpDate DATE, @Status NVARCHAR(50),
    @AssignedBrokerId INT, @IsDirectCustomer BIT, @Notes NVARCHAR(1000)
AS
BEGIN
    UPDATE Customers SET
        FullName = @FullName, Mobile = @Mobile, WhatsApp = @WhatsApp,
        Email = @Email, CustomerType = @CustomerType, PreferredLocation = @PreferredLocation,
        BudgetMin = @BudgetMin, BudgetMax = @BudgetMax, PropertyType = @PropertyType,
        BHK = @BHK, AreaRequirement = @AreaRequirement, Furnishing = @Furnishing,
        Purpose = @Purpose, SpecialRequirements = @SpecialRequirements,
        LeadSource = @LeadSource, FollowUpDate = @FollowUpDate, Status = @Status,
        AssignedBrokerId = @AssignedBrokerId, IsDirectCustomer = @IsDirectCustomer,
        Notes = @Notes, UpdatedAt = GETDATE()
    WHERE CustomerId = @CustomerId;

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Customer Updated', 'Customer updated: ' + @FullName, 'Customer', @CustomerId);
END
GO

CREATE OR ALTER PROCEDURE sp_DeleteCustomer
    @CustomerId INT
AS
BEGIN
    DECLARE @Name NVARCHAR(200);
    SELECT @Name = FullName FROM Customers WHERE CustomerId = @CustomerId;

    DELETE FROM Customers WHERE CustomerId = @CustomerId;

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Customer Deleted', 'Customer deleted: ' + ISNULL(@Name,''), 'Customer', @CustomerId);
END
GO

-- ============================================================
-- SPs: Customer Requirements
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetRequirementsByCustomer
    @CustomerId INT
AS
BEGIN
    SELECT * FROM CustomerRequirements WHERE CustomerId = @CustomerId ORDER BY CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertRequirement
    @CustomerId INT, @Location NVARCHAR(500), @PropertyType NVARCHAR(100),
    @BudgetMin DECIMAL(15,2), @BudgetMax DECIMAL(15,2),
    @AreaMin DECIMAL(10,2), @AreaMax DECIMAL(10,2),
    @BHK NVARCHAR(50), @Facing NVARCHAR(50), @FloorPreference NVARCHAR(100),
    @Furnishing NVARCHAR(50), @OtherRequirements NVARCHAR(1000)
AS
BEGIN
    INSERT INTO CustomerRequirements (CustomerId, Location, PropertyType, BudgetMin, BudgetMax,
        AreaMin, AreaMax, BHK, Facing, FloorPreference, Furnishing, OtherRequirements)
    VALUES (@CustomerId, @Location, @PropertyType, @BudgetMin, @BudgetMax,
        @AreaMin, @AreaMax, @BHK, @Facing, @FloorPreference, @Furnishing, @OtherRequirements);

    SELECT SCOPE_IDENTITY() AS NewRequirementId;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdateRequirement
    @RequirementId INT, @Location NVARCHAR(500), @PropertyType NVARCHAR(100),
    @BudgetMin DECIMAL(15,2), @BudgetMax DECIMAL(15,2),
    @AreaMin DECIMAL(10,2), @AreaMax DECIMAL(10,2),
    @BHK NVARCHAR(50), @Facing NVARCHAR(50), @FloorPreference NVARCHAR(100),
    @Furnishing NVARCHAR(50), @OtherRequirements NVARCHAR(1000), @Status NVARCHAR(20)
AS
BEGIN
    UPDATE CustomerRequirements SET
        Location = @Location, PropertyType = @PropertyType,
        BudgetMin = @BudgetMin, BudgetMax = @BudgetMax,
        AreaMin = @AreaMin, AreaMax = @AreaMax,
        BHK = @BHK, Facing = @Facing, FloorPreference = @FloorPreference,
        Furnishing = @Furnishing, OtherRequirements = @OtherRequirements,
        Status = @Status, UpdatedAt = GETDATE()
    WHERE RequirementId = @RequirementId;
END
GO

CREATE OR ALTER PROCEDURE sp_DeleteRequirement
    @RequirementId INT
AS
BEGIN
    DELETE FROM CustomerRequirements WHERE RequirementId = @RequirementId;
END
GO

-- ============================================================
-- SPs: Properties
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetAllProperties
    @SearchTerm NVARCHAR(200) = NULL,
    @PropertyType NVARCHAR(100) = NULL,
    @Location NVARCHAR(200) = NULL,
    @Availability NVARCHAR(20) = NULL,
    @BHK NVARCHAR(50) = NULL,
    @PriceMin DECIMAL(15,2) = NULL,
    @PriceMax DECIMAL(15,2) = NULL
AS
BEGIN
    SELECT p.*,
        (SELECT TOP 1 FilePath FROM PropertyPhotos WHERE PropertyId = p.PropertyId AND IsPrimary = 1) AS PrimaryPhoto,
        b.Name AS BrokerName
    FROM Properties p
    LEFT JOIN Brokers b ON p.AssignedBrokerId = b.BrokerId
    WHERE p.IsApproved = 1
    AND (@SearchTerm IS NULL OR
         p.PropertyCode LIKE '%' + @SearchTerm + '%' OR
         p.OwnerName LIKE '%' + @SearchTerm + '%' OR
         p.Location LIKE '%' + @SearchTerm + '%' OR
         p.Address LIKE '%' + @SearchTerm + '%')
    AND (@PropertyType IS NULL OR p.PropertyType = @PropertyType)
    AND (@Location IS NULL OR p.Location LIKE '%' + @Location + '%')
    AND (@Availability IS NULL OR p.Availability = @Availability)
    AND (@BHK IS NULL OR p.BHK = @BHK)
    AND (@PriceMin IS NULL OR p.ExpectedPrice >= @PriceMin)
    AND (@PriceMax IS NULL OR p.ExpectedPrice <= @PriceMax)
    ORDER BY p.DateAdded DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_GetPropertyById
    @PropertyId INT
AS
BEGIN
    SELECT p.*, b.Name AS BrokerName
    FROM Properties p
    LEFT JOIN Brokers b ON p.AssignedBrokerId = b.BrokerId
    WHERE p.PropertyId = @PropertyId;

    SELECT * FROM PropertyPhotos WHERE PropertyId = @PropertyId ORDER BY IsPrimary DESC, SortOrder;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertProperty
    @OwnerName NVARCHAR(200), @OwnerMobile NVARCHAR(20), @OwnerWhatsApp NVARCHAR(20),
    @OwnerEmail NVARCHAR(200), @Location NVARCHAR(500), @Address NVARCHAR(1000),
    @PropertyType NVARCHAR(100), @BHK NVARCHAR(50), @CarpetArea DECIMAL(10,2),
    @BuiltUpArea DECIMAL(10,2), @ExpectedPrice DECIMAL(15,2), @IsRental BIT,
    @ExpectedRent DECIMAL(10,2), @Facing NVARCHAR(50), @Floor NVARCHAR(50),
    @TotalFloors INT, @Furnishing NVARCHAR(50), @ParkingType NVARCHAR(50),
    @AgeOfProperty INT, @VideoLink NVARCHAR(500), @Description NVARCHAR(2000),
    @Availability NVARCHAR(20), @IsDirectOwner BIT, @AssignedBrokerId INT
AS
BEGIN
    INSERT INTO Properties (OwnerName, OwnerMobile, OwnerWhatsApp, OwnerEmail, Location, Address,
        PropertyType, BHK, CarpetArea, BuiltUpArea, ExpectedPrice, IsRental, ExpectedRent,
        Facing, Floor, TotalFloors, Furnishing, ParkingType, AgeOfProperty, VideoLink,
        Description, Availability, IsDirectOwner, AssignedBrokerId, IsApproved)
    VALUES (@OwnerName, @OwnerMobile, @OwnerWhatsApp, @OwnerEmail, @Location, @Address,
        @PropertyType, @BHK, @CarpetArea, @BuiltUpArea, @ExpectedPrice, @IsRental, @ExpectedRent,
        @Facing, @Floor, @TotalFloors, @Furnishing, @ParkingType, @AgeOfProperty, @VideoLink,
        @Description, @Availability, @IsDirectOwner, @AssignedBrokerId, 1);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Property Added', 'New property added in ' + @Location, 'Property', @NewId);

    SELECT @NewId AS NewPropertyId;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdateProperty
    @PropertyId INT,
    @OwnerName NVARCHAR(200), @OwnerMobile NVARCHAR(20), @OwnerWhatsApp NVARCHAR(20),
    @OwnerEmail NVARCHAR(200), @Location NVARCHAR(500), @Address NVARCHAR(1000),
    @PropertyType NVARCHAR(100), @BHK NVARCHAR(50), @CarpetArea DECIMAL(10,2),
    @BuiltUpArea DECIMAL(10,2), @ExpectedPrice DECIMAL(15,2), @IsRental BIT,
    @ExpectedRent DECIMAL(10,2), @Facing NVARCHAR(50), @Floor NVARCHAR(50),
    @TotalFloors INT, @Furnishing NVARCHAR(50), @ParkingType NVARCHAR(50),
    @AgeOfProperty INT, @VideoLink NVARCHAR(500), @Description NVARCHAR(2000),
    @Availability NVARCHAR(20), @IsDirectOwner BIT, @AssignedBrokerId INT
AS
BEGIN
    UPDATE Properties SET
        OwnerName = @OwnerName, OwnerMobile = @OwnerMobile, OwnerWhatsApp = @OwnerWhatsApp,
        OwnerEmail = @OwnerEmail, Location = @Location, Address = @Address,
        PropertyType = @PropertyType, BHK = @BHK, CarpetArea = @CarpetArea,
        BuiltUpArea = @BuiltUpArea, ExpectedPrice = @ExpectedPrice, IsRental = @IsRental,
        ExpectedRent = @ExpectedRent, Facing = @Facing, Floor = @Floor,
        TotalFloors = @TotalFloors, Furnishing = @Furnishing, ParkingType = @ParkingType,
        AgeOfProperty = @AgeOfProperty, VideoLink = @VideoLink, Description = @Description,
        Availability = @Availability, IsDirectOwner = @IsDirectOwner,
        AssignedBrokerId = @AssignedBrokerId, UpdatedAt = GETDATE()
    WHERE PropertyId = @PropertyId;

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Property Updated', 'Property updated: ' + CAST(@PropertyId AS NVARCHAR), 'Property', @PropertyId);
END
GO

CREATE OR ALTER PROCEDURE sp_DeleteProperty
    @PropertyId INT
AS
BEGIN
    DELETE FROM Properties WHERE PropertyId = @PropertyId;
    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Property Deleted', 'Property deleted: ' + CAST(@PropertyId AS NVARCHAR), 'Property', @PropertyId);
END
GO

-- ============================================================
-- SPs: Brokers
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetAllBrokers
    @SearchTerm NVARCHAR(200) = NULL,
    @Status NVARCHAR(20) = NULL,
    @BrokerType NVARCHAR(50) = NULL
AS
BEGIN
    SELECT * FROM Brokers
    WHERE (@SearchTerm IS NULL OR
           Name LIKE '%' + @SearchTerm + '%' OR
           Mobile LIKE '%' + @SearchTerm + '%' OR
           AgencyName LIKE '%' + @SearchTerm + '%' OR
           BrokerCode LIKE '%' + @SearchTerm + '%')
    AND (@Status IS NULL OR Status = @Status)
    AND (@BrokerType IS NULL OR BrokerType = @BrokerType)
    ORDER BY Name;
END
GO

CREATE OR ALTER PROCEDURE sp_GetBrokerById
    @BrokerId INT
AS
BEGIN
    SELECT * FROM Brokers WHERE BrokerId = @BrokerId;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertBroker
    @Name NVARCHAR(200), @AgencyName NVARCHAR(200), @Mobile NVARCHAR(20),
    @WhatsApp NVARCHAR(20), @Email NVARCHAR(200), @Address NVARCHAR(500),
    @AreaCovered NVARCHAR(500), @BrokerType NVARCHAR(50),
    @CommissionType NVARCHAR(20), @CommissionValue DECIMAL(10,4),
    @BankName NVARCHAR(200), @AccountNumber NVARCHAR(50), @IFSC NVARCHAR(20),
    @UPIId NVARCHAR(100), @Status NVARCHAR(20), @Notes NVARCHAR(1000)
AS
BEGIN
    INSERT INTO Brokers (Name, AgencyName, Mobile, WhatsApp, Email, Address, AreaCovered,
        BrokerType, CommissionType, CommissionValue, BankName, AccountNumber, IFSC, UPIId, Status, Notes)
    VALUES (@Name, @AgencyName, @Mobile, @WhatsApp, @Email, @Address, @AreaCovered,
        @BrokerType, @CommissionType, @CommissionValue, @BankName, @AccountNumber, @IFSC, @UPIId, @Status, @Notes);

    SELECT SCOPE_IDENTITY() AS NewBrokerId;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdateBroker
    @BrokerId INT,
    @Name NVARCHAR(200), @AgencyName NVARCHAR(200), @Mobile NVARCHAR(20),
    @WhatsApp NVARCHAR(20), @Email NVARCHAR(200), @Address NVARCHAR(500),
    @AreaCovered NVARCHAR(500), @BrokerType NVARCHAR(50),
    @CommissionType NVARCHAR(20), @CommissionValue DECIMAL(10,4),
    @BankName NVARCHAR(200), @AccountNumber NVARCHAR(50), @IFSC NVARCHAR(20),
    @UPIId NVARCHAR(100), @Status NVARCHAR(20), @Notes NVARCHAR(1000)
AS
BEGIN
    UPDATE Brokers SET
        Name = @Name, AgencyName = @AgencyName, Mobile = @Mobile, WhatsApp = @WhatsApp,
        Email = @Email, Address = @Address, AreaCovered = @AreaCovered,
        BrokerType = @BrokerType, CommissionType = @CommissionType, CommissionValue = @CommissionValue,
        BankName = @BankName, AccountNumber = @AccountNumber, IFSC = @IFSC, UPIId = @UPIId,
        Status = @Status, Notes = @Notes, UpdatedAt = GETDATE()
    WHERE BrokerId = @BrokerId;
END
GO

CREATE OR ALTER PROCEDURE sp_DeleteBroker
    @BrokerId INT
AS
BEGIN
    DELETE FROM Brokers WHERE BrokerId = @BrokerId;
END
GO

-- ============================================================
-- SPs: Follow-ups
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetFollowUps
    @Filter NVARCHAR(20) = 'Today'  -- Today / Upcoming / Completed / All
AS
BEGIN
    SELECT f.*, c.FullName AS CustomerName, c.Mobile AS CustomerMobile,
           c.WhatsApp AS CustomerWhatsApp, c.CustomerType
    FROM FollowUps f
    INNER JOIN Customers c ON f.CustomerId = c.CustomerId
    WHERE
        (@Filter = 'Today' AND f.FollowUpDate = CAST(GETDATE() AS DATE) AND f.Status = 'Pending') OR
        (@Filter = 'Upcoming' AND f.FollowUpDate > CAST(GETDATE() AS DATE) AND f.Status = 'Pending') OR
        (@Filter = 'Completed' AND f.Status = 'Completed') OR
        (@Filter = 'Missed' AND f.FollowUpDate < CAST(GETDATE() AS DATE) AND f.Status = 'Pending') OR
        (@Filter = 'All')
    ORDER BY f.FollowUpDate, f.FollowUpTime;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertFollowUp
    @CustomerId INT, @FollowUpDate DATE, @FollowUpTime TIME,
    @CallNotes NVARCHAR(2000), @Status NVARCHAR(20), @NextFollowUpDate DATE
AS
BEGIN
    INSERT INTO FollowUps (CustomerId, FollowUpDate, FollowUpTime, CallNotes, Status, NextFollowUpDate)
    VALUES (@CustomerId, @FollowUpDate, @FollowUpTime, @CallNotes, @Status, @NextFollowUpDate);

    -- Update customer's follow up date
    IF @NextFollowUpDate IS NOT NULL
        UPDATE Customers SET FollowUpDate = @NextFollowUpDate, UpdatedAt = GETDATE()
        WHERE CustomerId = @CustomerId;

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Follow-up Added', 'Follow-up scheduled for customer ID ' + CAST(@CustomerId AS NVARCHAR), 'Customer', @CustomerId);

    SELECT SCOPE_IDENTITY() AS NewFollowUpId;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdateFollowUpStatus
    @FollowUpId INT, @Status NVARCHAR(20), @CallNotes NVARCHAR(2000), @NextFollowUpDate DATE
AS
BEGIN
    UPDATE FollowUps SET Status = @Status, CallNotes = @CallNotes,
        NextFollowUpDate = @NextFollowUpDate, UpdatedAt = GETDATE()
    WHERE FollowUpId = @FollowUpId;
END
GO

-- ============================================================
-- SPs: Deals & Brokerage
-- ============================================================
CREATE OR ALTER PROCEDURE sp_InsertDeal
    @CustomerId INT, @PropertyId INT, @RequirementId INT,
    @DealAmount DECIMAL(15,2), @BrokeragePercent DECIMAL(5,2),
    @TotalBrokerage DECIMAL(15,2), @WhoPaysBrokerage NVARCHAR(20),
    @BuyerBrokerageAmt DECIMAL(15,2), @SellerBrokerageAmt DECIMAL(15,2),
    @CompanyCommission DECIMAL(15,2), @DealDate DATE, @DealStatus NVARCHAR(20), @Notes NVARCHAR(1000)
AS
BEGIN
    INSERT INTO Deals (CustomerId, PropertyId, RequirementId, DealAmount, BrokeragePercent,
        TotalBrokerage, WhoPaysBrokerage, BuyerBrokerageAmt, SellerBrokerageAmt,
        CompanyCommission, DealDate, DealStatus, Notes)
    VALUES (@CustomerId, @PropertyId, @RequirementId, @DealAmount, @BrokeragePercent,
        @TotalBrokerage, @WhoPaysBrokerage, @BuyerBrokerageAmt, @SellerBrokerageAmt,
        @CompanyCommission, @DealDate, @DealStatus, @Notes);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    -- Mark property as sold
    IF @DealStatus = 'Closed'
        UPDATE Properties SET Availability = 'Sold', UpdatedAt = GETDATE() WHERE PropertyId = @PropertyId;

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Deal Created', 'New deal created for ₹' + CAST(@DealAmount AS NVARCHAR), 'Deal', @NewId);

    SELECT @NewId AS NewDealId;
END
GO

CREATE OR ALTER PROCEDURE sp_GetDealById
    @DealId INT
AS
BEGIN
    SELECT d.*,
        c.FullName AS CustomerName, c.Mobile AS CustomerMobile,
        p.PropertyCode, p.Location AS PropertyLocation, p.BHK, p.ExpectedPrice,
        p.PropertyType
    FROM Deals d
    INNER JOIN Customers c ON d.CustomerId = c.CustomerId
    INNER JOIN Properties p ON d.PropertyId = p.PropertyId
    WHERE d.DealId = @DealId;

    SELECT db.*, b.Name AS BrokerName, b.Mobile AS BrokerMobile
    FROM DealBrokerage db
    INNER JOIN Brokers b ON db.BrokerId = b.BrokerId
    WHERE db.DealId = @DealId;
END
GO

CREATE OR ALTER PROCEDURE sp_GetAllDeals
AS
BEGIN
    SELECT d.*,
        c.FullName AS CustomerName,
        p.PropertyCode, p.Location AS PropertyLocation,
        p.BHK, p.PropertyType
    FROM Deals d
    INNER JOIN Customers c ON d.CustomerId = c.CustomerId
    INNER JOIN Properties p ON d.PropertyId = p.PropertyId
    ORDER BY d.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertDealBrokerage
    @DealId INT, @BrokerId INT, @ChainSide NVARCHAR(20),
    @CommissionType NVARCHAR(20), @CommissionValue DECIMAL(10,4), @CommissionAmount DECIMAL(15,2)
AS
BEGIN
    INSERT INTO DealBrokerage (DealId, BrokerId, ChainSide, CommissionType, CommissionValue, CommissionAmount)
    VALUES (@DealId, @BrokerId, @ChainSide, @CommissionType, @CommissionValue, @CommissionAmount);
END
GO

CREATE OR ALTER PROCEDURE sp_RecordBrokerPayment
    @BrokerageId INT, @DealId INT, @BrokerId INT,
    @PaymentAmount DECIMAL(15,2), @PaymentDate DATE,
    @PaymentMode NVARCHAR(50), @TransactionRef NVARCHAR(200), @Notes NVARCHAR(500)
AS
BEGIN
    INSERT INTO BrokerPayments (BrokerageId, DealId, BrokerId, PaymentAmount, PaymentDate, PaymentMode, TransactionRef, Notes)
    VALUES (@BrokerageId, @DealId, @BrokerId, @PaymentAmount, @PaymentDate, @PaymentMode, @TransactionRef, @Notes);

    UPDATE DealBrokerage
    SET PaidAmount = PaidAmount + @PaymentAmount,
        Status = CASE
            WHEN (PaidAmount + @PaymentAmount) >= CommissionAmount THEN 'Paid'
            WHEN (PaidAmount + @PaymentAmount) > 0 THEN 'Partial'
            ELSE 'Pending' END
    WHERE BrokerageId = @BrokerageId;
END
GO

-- ============================================================
-- SPs: Property Matching
-- ============================================================
CREATE OR ALTER PROCEDURE sp_GetPropertiesForMatching
    @RequirementId INT
AS
BEGIN
    DECLARE @Location NVARCHAR(500), @PropertyType NVARCHAR(100),
            @BudgetMin DECIMAL(15,2), @BudgetMax DECIMAL(15,2),
            @AreaMin DECIMAL(10,2), @AreaMax DECIMAL(10,2),
            @BHK NVARCHAR(50), @Furnishing NVARCHAR(50), @Facing NVARCHAR(50);

    SELECT @Location = Location, @PropertyType = PropertyType,
           @BudgetMin = BudgetMin, @BudgetMax = BudgetMax,
           @AreaMin = AreaMin, @AreaMax = AreaMax,
           @BHK = BHK, @Furnishing = Furnishing, @Facing = Facing
    FROM CustomerRequirements WHERE RequirementId = @RequirementId;

    SELECT p.*,
        (SELECT TOP 1 FilePath FROM PropertyPhotos WHERE PropertyId = p.PropertyId AND IsPrimary = 1) AS PrimaryPhoto
    FROM Properties p
    WHERE p.Availability = 'Available' AND p.IsApproved = 1
    AND (p.Location LIKE '%' + @Location + '%' OR @Location IS NULL)
    AND (p.PropertyType = @PropertyType OR @PropertyType IS NULL)
    ORDER BY p.DateAdded DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_SaveMatchingHistory
    @RequirementId INT, @PropertyId INT, @MatchPercent INT, @MatchReasons NVARCHAR(1000)
AS
BEGIN
    IF NOT EXISTS (SELECT 1 FROM MatchingHistory WHERE RequirementId = @RequirementId AND PropertyId = @PropertyId)
    BEGIN
        INSERT INTO MatchingHistory (RequirementId, PropertyId, MatchPercent, MatchReasons)
        VALUES (@RequirementId, @PropertyId, @MatchPercent, @MatchReasons);
    END
    ELSE
    BEGIN
        UPDATE MatchingHistory SET MatchPercent = @MatchPercent, MatchReasons = @MatchReasons, CreatedAt = GETDATE()
        WHERE RequirementId = @RequirementId AND PropertyId = @PropertyId;
    END
END
GO

CREATE OR ALTER PROCEDURE sp_MarkWhatsAppShared
    @MatchId INT
AS
BEGIN
    UPDATE MatchingHistory SET IsSharedViaWhatsApp = 1, SharedAt = GETDATE()
    WHERE MatchId = @MatchId;
END
GO

-- ============================================================
-- SPs: Public Enquiries
-- ============================================================
CREATE OR ALTER PROCEDURE sp_InsertCustomerEnquiry
    @FullName NVARCHAR(200), @Mobile NVARCHAR(20), @WhatsApp NVARCHAR(20),
    @Email NVARCHAR(200), @Purpose NVARCHAR(20), @PropertyType NVARCHAR(100),
    @PreferredLocation NVARCHAR(500), @BudgetFrom DECIMAL(15,2), @BudgetTo DECIMAL(15,2),
    @BHK NVARCHAR(50), @AreaRequired NVARCHAR(100), @Furnishing NVARCHAR(50),
    @Facing NVARCHAR(50), @AdditionalRequirements NVARCHAR(1000),
    @PreferredContactTime NVARCHAR(100), @IPAddress NVARCHAR(50)
AS
BEGIN
    INSERT INTO CustomerEnquiries (FullName, Mobile, WhatsApp, Email, Purpose, PropertyType,
        PreferredLocation, BudgetFrom, BudgetTo, BHK, AreaRequired, Furnishing, Facing,
        AdditionalRequirements, PreferredContactTime, IPAddress)
    VALUES (@FullName, @Mobile, @WhatsApp, @Email, @Purpose, @PropertyType,
        @PreferredLocation, @BudgetFrom, @BudgetTo, @BHK, @AreaRequired, @Furnishing, @Facing,
        @AdditionalRequirements, @PreferredContactTime, @IPAddress);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Enquiry Received', 'New customer enquiry from ' + @FullName, 'CustomerEnquiry', @NewId);

    SELECT @NewId AS NewEnquiryId;
END
GO

CREATE OR ALTER PROCEDURE sp_GetAllCustomerEnquiries
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SELECT * FROM CustomerEnquiries
    WHERE (@Status IS NULL OR Status = @Status)
    ORDER BY SubmittedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdateCustomerEnquiryStatus
    @EnquiryId INT, @Status NVARCHAR(20), @AdminNotes NVARCHAR(500)
AS
BEGIN
    UPDATE CustomerEnquiries SET Status = @Status, AdminNotes = @AdminNotes, ReviewedAt = GETDATE()
    WHERE EnquiryId = @EnquiryId;
END
GO

CREATE OR ALTER PROCEDURE sp_InsertPropertyEnquiry
    @SubmitterName NVARCHAR(200), @Mobile NVARCHAR(20), @WhatsApp NVARCHAR(20),
    @Email NVARCHAR(200), @SubmitterType NVARCHAR(20), @PropertyType NVARCHAR(100),
    @Location NVARCHAR(500), @Address NVARCHAR(1000), @BHK NVARCHAR(50),
    @CarpetArea DECIMAL(10,2), @BuiltUpArea DECIMAL(10,2), @ExpectedPrice DECIMAL(15,2),
    @IsRental BIT, @ExpectedRent DECIMAL(10,2), @Facing NVARCHAR(50), @Floor NVARCHAR(50),
    @Furnishing NVARCHAR(50), @VideoLink NVARCHAR(500), @Description NVARCHAR(2000),
    @BrokerChainDetails NVARCHAR(1000), @IPAddress NVARCHAR(50)
AS
BEGIN
    INSERT INTO PropertyEnquiries (SubmitterName, Mobile, WhatsApp, Email, SubmitterType,
        PropertyType, Location, Address, BHK, CarpetArea, BuiltUpArea, ExpectedPrice, IsRental,
        ExpectedRent, Facing, Floor, Furnishing, VideoLink, Description, BrokerChainDetails, IPAddress)
    VALUES (@SubmitterName, @Mobile, @WhatsApp, @Email, @SubmitterType,
        @PropertyType, @Location, @Address, @BHK, @CarpetArea, @BuiltUpArea, @ExpectedPrice, @IsRental,
        @ExpectedRent, @Facing, @Floor, @Furnishing, @VideoLink, @Description, @BrokerChainDetails, @IPAddress);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
    VALUES ('Property Enquiry Received', 'New property enquiry from ' + @SubmitterName, 'PropertyEnquiry', @NewId);

    SELECT @NewId AS NewEnquiryId;
END
GO

CREATE OR ALTER PROCEDURE sp_GetAllPropertyEnquiries
    @Status NVARCHAR(20) = NULL
AS
BEGIN
    SELECT pe.*, COUNT(pep.PhotoId) AS PhotoCount
    FROM PropertyEnquiries pe
    LEFT JOIN PropertyEnquiryPhotos pep ON pe.EnquiryId = pep.EnquiryId
    WHERE (@Status IS NULL OR pe.Status = @Status)
    GROUP BY pe.EnquiryId, pe.EnquiryCode, pe.SubmitterName, pe.Mobile, pe.WhatsApp, pe.Email,
        pe.SubmitterType, pe.PropertyType, pe.Location, pe.Address, pe.BHK, pe.CarpetArea,
        pe.BuiltUpArea, pe.ExpectedPrice, pe.IsRental, pe.ExpectedRent, pe.Facing, pe.Floor,
        pe.Furnishing, pe.VideoLink, pe.Description, pe.BrokerChainDetails, pe.Status,
        pe.ConvertedPropertyId, pe.AdminNotes, pe.SubmittedAt, pe.ReviewedAt, pe.IPAddress
    ORDER BY pe.SubmittedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_UpdatePropertyEnquiryStatus
    @EnquiryId INT, @Status NVARCHAR(20), @AdminNotes NVARCHAR(500)
AS
BEGIN
    UPDATE PropertyEnquiries SET Status = @Status, AdminNotes = @AdminNotes, ReviewedAt = GETDATE()
    WHERE EnquiryId = @EnquiryId;
END
GO

-- ============================================================
-- SPs: Reports
-- ============================================================
CREATE OR ALTER PROCEDURE sp_ReportBrokerDeals
    @BrokerId INT = NULL,
    @DateFrom DATE = NULL,
    @DateTo DATE = NULL
AS
BEGIN
    SELECT d.DealCode, d.DealDate, d.DealAmount, d.TotalBrokerage, d.DealStatus,
        c.FullName AS CustomerName, p.Location AS PropertyLocation, p.BHK,
        b.Name AS BrokerName, db.ChainSide, db.CommissionAmount, db.PaidAmount, db.Status AS PayStatus
    FROM DealBrokerage db
    INNER JOIN Deals d ON db.DealId = d.DealId
    INNER JOIN Customers c ON d.CustomerId = c.CustomerId
    INNER JOIN Properties p ON d.PropertyId = p.PropertyId
    INNER JOIN Brokers b ON db.BrokerId = b.BrokerId
    WHERE (@BrokerId IS NULL OR db.BrokerId = @BrokerId)
    AND (@DateFrom IS NULL OR d.DealDate >= @DateFrom)
    AND (@DateTo IS NULL OR d.DealDate <= @DateTo)
    ORDER BY d.DealDate DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_ReportPendingBrokerage
AS
BEGIN
    SELECT b.Name AS BrokerName, b.Mobile, b.BrokerCode,
        COUNT(db.BrokerageId) AS TotalDeals,
        SUM(db.CommissionAmount) AS TotalCommission,
        SUM(db.PaidAmount) AS TotalPaid,
        SUM(db.PendingAmount) AS TotalPending
    FROM DealBrokerage db
    INNER JOIN Brokers b ON db.BrokerId = b.BrokerId
    WHERE db.Status != 'Paid'
    GROUP BY b.BrokerId, b.Name, b.Mobile, b.BrokerCode
    ORDER BY SUM(db.PendingAmount) DESC;
END
GO

CREATE OR ALTER PROCEDURE sp_ReportCompanyEarnings
    @DateFrom DATE = NULL,
    @DateTo DATE = NULL
AS
BEGIN
    SELECT d.DealCode, d.DealDate, d.DealAmount, d.TotalBrokerage,
        d.CompanyCommission, d.DealStatus,
        c.FullName AS CustomerName,
        p.Location AS PropertyLocation, p.PropertyType, p.BHK
    FROM Deals d
    INNER JOIN Customers c ON d.CustomerId = c.CustomerId
    INNER JOIN Properties p ON d.PropertyId = p.PropertyId
    WHERE d.DealStatus = 'Closed'
    AND (@DateFrom IS NULL OR d.DealDate >= @DateFrom)
    AND (@DateTo IS NULL OR d.DealDate <= @DateTo)
    ORDER BY d.DealDate DESC;
END
GO

PRINT 'All stored procedures created successfully.';
GO
