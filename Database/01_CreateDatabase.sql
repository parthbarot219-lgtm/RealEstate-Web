-- ============================================================
-- JAY MATAJI GROUPS - CRM DATABASE CREATION SCRIPT
-- Run this in SSMS against your SQL Server instance
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'JayMatajiGroupsCRM')
BEGIN
    CREATE DATABASE JayMatajiGroupsCRM;
END
GO

USE JayMatajiGroupsCRM;
GO

-- ============================================================
-- TABLE: Admin
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Admin')
CREATE TABLE Admin (
    AdminId     INT IDENTITY(1,1) PRIMARY KEY,
    Username    NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(256) NOT NULL,
    FullName    NVARCHAR(200) NOT NULL,
    Email       NVARCHAR(200),
    Mobile      NVARCHAR(20),
    CreatedAt   DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: Brokers
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Brokers')
CREATE TABLE Brokers (
    BrokerId        INT IDENTITY(1,1) PRIMARY KEY,
    BrokerCode      AS ('BRK' + RIGHT('0000' + CAST(BrokerId AS NVARCHAR), 4)) PERSISTED,
    Name            NVARCHAR(200) NOT NULL,
    AgencyName      NVARCHAR(200),
    Mobile          NVARCHAR(20) NOT NULL,
    WhatsApp        NVARCHAR(20),
    Email           NVARCHAR(200),
    Address         NVARCHAR(500),
    AreaCovered     NVARCHAR(500),
    BrokerType      NVARCHAR(50),   -- Individual / Agency / Franchise
    CommissionType  NVARCHAR(20) DEFAULT 'Percentage', -- Percentage / Fixed
    CommissionValue DECIMAL(10,4) DEFAULT 0,
    BankName        NVARCHAR(200),
    AccountNumber   NVARCHAR(50),
    IFSC            NVARCHAR(20),
    UPIId           NVARCHAR(100),
    Status          NVARCHAR(20) DEFAULT 'Active', -- Active / Inactive
    Notes           NVARCHAR(1000),
    CreatedAt       DATETIME DEFAULT GETDATE(),
    UpdatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: Customers
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Customers')
CREATE TABLE Customers (
    CustomerId      INT IDENTITY(1,1) PRIMARY KEY,
    CustomerCode    AS ('CUST' + RIGHT('0000' + CAST(CustomerId AS NVARCHAR), 4)) PERSISTED,
    FullName        NVARCHAR(200) NOT NULL,
    Mobile          NVARCHAR(20) NOT NULL,
    WhatsApp        NVARCHAR(20),
    Email           NVARCHAR(200),
    CustomerType    NVARCHAR(20) NOT NULL, -- Buyer / Seller / Tenant / Investor
    PreferredLocation NVARCHAR(500),
    BudgetMin       DECIMAL(15,2),
    BudgetMinText   NVARCHAR(50),
    BudgetMax       DECIMAL(15,2),
    BudgetMaxText   NVARCHAR(50),
    PropertyType    NVARCHAR(100),
    BHK             NVARCHAR(50),
    AreaRequirement NVARCHAR(100),
    Furnishing      NVARCHAR(50),
    Purpose         NVARCHAR(200),
    SpecialRequirements NVARCHAR(1000),
    LeadSource      NVARCHAR(100),   -- Walk-in / Website / Referral / Social Media / Other
    FollowUpDate    DATE,
    Status          NVARCHAR(50) DEFAULT 'Active', -- Active / Cold / Hot / Closed / Lost
    AssignedBrokerId INT REFERENCES Brokers(BrokerId),
    IsDirectCustomer BIT DEFAULT 1,
    Notes           NVARCHAR(1000),
    CreatedAt       DATETIME DEFAULT GETDATE(),
    UpdatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: CustomerRequirements
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CustomerRequirements')
CREATE TABLE CustomerRequirements (
    RequirementId   INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId      INT NOT NULL REFERENCES Customers(CustomerId) ON DELETE CASCADE,
    Location        NVARCHAR(500) NOT NULL,
    PropertyType    NVARCHAR(100),
    BudgetMin       DECIMAL(15,2),
    BudgetMinText   NVARCHAR(50),
    BudgetMax       DECIMAL(15,2),
    BudgetMaxText   NVARCHAR(50),
    AreaMin         DECIMAL(10,2),
    AreaMax         DECIMAL(10,2),
    BHK             NVARCHAR(50),
    Facing          NVARCHAR(50),
    FloorPreference NVARCHAR(100),
    Furnishing      NVARCHAR(50),
    OtherRequirements NVARCHAR(1000),
    Status          NVARCHAR(20) DEFAULT 'Active', -- Active / Fulfilled / Cancelled
    CreatedAt       DATETIME DEFAULT GETDATE(),
    UpdatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: Properties
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Properties')
CREATE TABLE Properties (
    PropertyId      INT IDENTITY(1,1) PRIMARY KEY,
    PropertyCode    AS ('PROP' + RIGHT('0000' + CAST(PropertyId AS NVARCHAR), 4)) PERSISTED,
    OwnerName       NVARCHAR(200) NOT NULL,
    OwnerMobile     NVARCHAR(20) NOT NULL,
    OwnerWhatsApp   NVARCHAR(20),
    OwnerEmail      NVARCHAR(200),
    Location        NVARCHAR(500) NOT NULL,
    Address         NVARCHAR(1000),
    PropertyType    NVARCHAR(100) NOT NULL,  -- Flat / Row House / Plot / Shop / Office / Villa
    BHK             NVARCHAR(50),
    CarpetArea      DECIMAL(10,2),
    BuiltUpArea     DECIMAL(10,2),
    ExpectedPrice   DECIMAL(15,2),
    IsRental        BIT DEFAULT 0,
    ExpectedRent    DECIMAL(10,2),
    Facing          NVARCHAR(50),
    Floor           NVARCHAR(50),
    TotalFloors     INT,
    Furnishing      NVARCHAR(50),
    ParkingType     NVARCHAR(50),
    AgeOfProperty   INT,
    VideoLink       NVARCHAR(500),
    Description     NVARCHAR(2000),
    Availability    NVARCHAR(20) DEFAULT 'Available', -- Available / Hold / Sold / Rented
    IsDirectOwner   BIT DEFAULT 1,
    AssignedBrokerId INT REFERENCES Brokers(BrokerId),
    IsApproved      BIT DEFAULT 1,
    DateAdded       DATETIME DEFAULT GETDATE(),
    UpdatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: PropertyPhotos
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PropertyPhotos')
CREATE TABLE PropertyPhotos (
    PhotoId         INT IDENTITY(1,1) PRIMARY KEY,
    PropertyId      INT NOT NULL REFERENCES Properties(PropertyId) ON DELETE CASCADE,
    FileName        NVARCHAR(500) NOT NULL,
    FilePath        NVARCHAR(1000) NOT NULL,
    IsPrimary       BIT DEFAULT 0,
    SortOrder       INT DEFAULT 0,
    UploadedAt      DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: CustomerBrokerChain
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CustomerBrokerChain')
CREATE TABLE CustomerBrokerChain (
    ChainId         INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId      INT NOT NULL REFERENCES Customers(CustomerId) ON DELETE CASCADE,
    BrokerId        INT NOT NULL REFERENCES Brokers(BrokerId),
    ChainOrder      INT NOT NULL,  -- 1 = closest to customer, higher = closer to company
    CommissionType  NVARCHAR(20) DEFAULT 'Percentage',
    CommissionValue DECIMAL(10,4) DEFAULT 0,
    Notes           NVARCHAR(500),
    CreatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: PropertyBrokerChain
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PropertyBrokerChain')
CREATE TABLE PropertyBrokerChain (
    ChainId         INT IDENTITY(1,1) PRIMARY KEY,
    PropertyId      INT NOT NULL REFERENCES Properties(PropertyId) ON DELETE CASCADE,
    BrokerId        INT NOT NULL REFERENCES Brokers(BrokerId),
    ChainOrder      INT NOT NULL,
    CommissionType  NVARCHAR(20) DEFAULT 'Percentage',
    CommissionValue DECIMAL(10,4) DEFAULT 0,
    Notes           NVARCHAR(500),
    CreatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: Deals
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Deals')
CREATE TABLE Deals (
    DealId          INT IDENTITY(1,1) PRIMARY KEY,
    DealCode        AS ('DEAL' + RIGHT('0000' + CAST(DealId AS NVARCHAR), 4)) PERSISTED,
    CustomerId      INT NOT NULL REFERENCES Customers(CustomerId),
    PropertyId      INT NOT NULL REFERENCES Properties(PropertyId),
    RequirementId   INT REFERENCES CustomerRequirements(RequirementId),
    DealAmount      DECIMAL(15,2) NOT NULL,
    BrokeragePercent DECIMAL(5,2) DEFAULT 2.0,
    TotalBrokerage  DECIMAL(15,2),
    WhoPaysBrokerage NVARCHAR(20) DEFAULT 'Buyer', -- Buyer / Seller / Both
    BuyerBrokerageAmt  DECIMAL(15,2) DEFAULT 0,
    SellerBrokerageAmt DECIMAL(15,2) DEFAULT 0,
    CompanyCommission  DECIMAL(15,2) DEFAULT 0,
    DealDate        DATE DEFAULT CAST(GETDATE() AS DATE),
    DealStatus      NVARCHAR(20) DEFAULT 'Closed', -- Negotiation / Closed / Cancelled
    Notes           NVARCHAR(1000),
    CreatedAt       DATETIME DEFAULT GETDATE(),
    UpdatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: DealBrokerage (per broker distribution)
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DealBrokerage')
CREATE TABLE DealBrokerage (
    BrokerageId     INT IDENTITY(1,1) PRIMARY KEY,
    DealId          INT NOT NULL REFERENCES Deals(DealId) ON DELETE CASCADE,
    BrokerId        INT NOT NULL REFERENCES Brokers(BrokerId),
    ChainSide       NVARCHAR(20) NOT NULL,  -- Customer / Property
    CommissionType  NVARCHAR(20) DEFAULT 'Fixed',
    CommissionValue DECIMAL(10,4),
    CommissionAmount DECIMAL(15,2) NOT NULL,
    PaidAmount      DECIMAL(15,2) DEFAULT 0,
    PendingAmount   AS (CommissionAmount - PaidAmount) PERSISTED,
    Status          NVARCHAR(20) DEFAULT 'Pending', -- Pending / Partial / Paid
    CreatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: BrokerPayments
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'BrokerPayments')
CREATE TABLE BrokerPayments (
    PaymentId       INT IDENTITY(1,1) PRIMARY KEY,
    BrokerageId     INT NOT NULL REFERENCES DealBrokerage(BrokerageId),
    DealId          INT NOT NULL REFERENCES Deals(DealId),
    BrokerId        INT NOT NULL REFERENCES Brokers(BrokerId),
    PaymentAmount   DECIMAL(15,2) NOT NULL,
    PaymentDate     DATE NOT NULL,
    PaymentMode     NVARCHAR(50),  -- Cash / NEFT / IMPS / UPI / Cheque
    TransactionRef  NVARCHAR(200),
    Notes           NVARCHAR(500),
    CreatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: FollowUps
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FollowUps')
CREATE TABLE FollowUps (
    FollowUpId      INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId      INT NOT NULL REFERENCES Customers(CustomerId) ON DELETE CASCADE,
    FollowUpDate    DATE NOT NULL,
    FollowUpTime    TIME,
    CallNotes       NVARCHAR(2000),
    Status          NVARCHAR(20) DEFAULT 'Pending', -- Pending / Completed / Missed / Rescheduled
    NextFollowUpDate DATE,
    CreatedAt       DATETIME DEFAULT GETDATE(),
    UpdatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: MatchingHistory
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MatchingHistory')
CREATE TABLE MatchingHistory (
    MatchId         INT IDENTITY(1,1) PRIMARY KEY,
    RequirementId   INT NOT NULL REFERENCES CustomerRequirements(RequirementId),
    PropertyId      INT NOT NULL REFERENCES Properties(PropertyId),
    MatchPercent    INT NOT NULL,
    MatchReasons    NVARCHAR(1000),
    IsSharedViaWhatsApp BIT DEFAULT 0,
    SharedAt        DATETIME,
    CreatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: CustomerEnquiries (Public Form)
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CustomerEnquiries')
CREATE TABLE CustomerEnquiries (
    EnquiryId       INT IDENTITY(1,1) PRIMARY KEY,
    EnquiryCode     AS ('ENQ' + RIGHT('00000' + CAST(EnquiryId AS NVARCHAR), 5)) PERSISTED,
    FullName        NVARCHAR(200) NOT NULL,
    Mobile          NVARCHAR(20) NOT NULL,
    WhatsApp        NVARCHAR(20),
    Email           NVARCHAR(200),
    Purpose         NVARCHAR(20),     -- Buy / Rent / Investment
    PropertyType    NVARCHAR(100),
    PreferredLocation NVARCHAR(500),
    BudgetFrom      DECIMAL(15,2),
    BudgetTo        DECIMAL(15,2),
    BHK             NVARCHAR(50),
    AreaRequired    NVARCHAR(100),
    Furnishing      NVARCHAR(50),
    Facing          NVARCHAR(50),
    AdditionalRequirements NVARCHAR(1000),
    PreferredContactTime NVARCHAR(100),
    Status          NVARCHAR(20) DEFAULT 'New',  -- New / Reviewed / Approved / Rejected / Converted
    ConvertedCustomerId INT REFERENCES Customers(CustomerId),
    AdminNotes      NVARCHAR(500),
    SubmittedAt     DATETIME DEFAULT GETDATE(),
    ReviewedAt      DATETIME,
    IPAddress       NVARCHAR(50)
);
GO

-- ============================================================
-- TABLE: PropertyEnquiries (Public Form)
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PropertyEnquiries')
CREATE TABLE PropertyEnquiries (
    EnquiryId       INT IDENTITY(1,1) PRIMARY KEY,
    EnquiryCode     AS ('PENQ' + RIGHT('00000' + CAST(EnquiryId AS NVARCHAR), 5)) PERSISTED,
    SubmitterName   NVARCHAR(200) NOT NULL,
    Mobile          NVARCHAR(20) NOT NULL,
    WhatsApp        NVARCHAR(20),
    Email           NVARCHAR(200),
    SubmitterType   NVARCHAR(20),  -- Owner / Broker
    PropertyType    NVARCHAR(100),
    Location        NVARCHAR(500) NOT NULL,
    Address         NVARCHAR(1000),
    BHK             NVARCHAR(50),
    CarpetArea      DECIMAL(10,2),
    BuiltUpArea     DECIMAL(10,2),
    ExpectedPrice   DECIMAL(15,2),
    IsRental        BIT DEFAULT 0,
    ExpectedRent    DECIMAL(10,2),
    Facing          NVARCHAR(50),
    Floor           NVARCHAR(50),
    Furnishing      NVARCHAR(50),
    VideoLink       NVARCHAR(500),
    Description     NVARCHAR(2000),
    BrokerChainDetails NVARCHAR(1000),
    Status          NVARCHAR(20) DEFAULT 'New',  -- New / Reviewed / Approved / Rejected / Converted
    ConvertedPropertyId INT REFERENCES Properties(PropertyId),
    AdminNotes      NVARCHAR(500),
    SubmittedAt     DATETIME DEFAULT GETDATE(),
    ReviewedAt      DATETIME,
    IPAddress       NVARCHAR(50)
);
GO

-- ============================================================
-- TABLE: PropertyEnquiryPhotos
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PropertyEnquiryPhotos')
CREATE TABLE PropertyEnquiryPhotos (
    PhotoId         INT IDENTITY(1,1) PRIMARY KEY,
    EnquiryId       INT NOT NULL REFERENCES PropertyEnquiries(EnquiryId) ON DELETE CASCADE,
    FileName        NVARCHAR(500) NOT NULL,
    FilePath        NVARCHAR(1000) NOT NULL,
    UploadedAt      DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- TABLE: ActivityLogs
-- ============================================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ActivityLogs')
CREATE TABLE ActivityLogs (
    LogId           INT IDENTITY(1,1) PRIMARY KEY,
    ActivityType    NVARCHAR(100) NOT NULL,
    Description     NVARCHAR(1000) NOT NULL,
    EntityType      NVARCHAR(50),   -- Customer / Property / Deal / Enquiry
    EntityId        INT,
    CreatedAt       DATETIME DEFAULT GETDATE()
);
GO

-- ============================================================
-- INDEXES
-- ============================================================
CREATE INDEX IX_Customers_Mobile ON Customers(Mobile);
CREATE INDEX IX_Customers_Status ON Customers(Status);
CREATE INDEX IX_Customers_CustomerType ON Customers(CustomerType);
CREATE INDEX IX_Properties_Location ON Properties(Location);
CREATE INDEX IX_Properties_Availability ON Properties(Availability);
CREATE INDEX IX_Properties_PropertyType ON Properties(PropertyType);
CREATE INDEX IX_CustomerRequirements_CustomerId ON CustomerRequirements(CustomerId);
CREATE INDEX IX_FollowUps_CustomerId ON FollowUps(CustomerId);
CREATE INDEX IX_FollowUps_FollowUpDate ON FollowUps(FollowUpDate);
CREATE INDEX IX_Deals_CustomerId ON Deals(CustomerId);
CREATE INDEX IX_Deals_PropertyId ON Deals(PropertyId);
CREATE INDEX IX_MatchingHistory_RequirementId ON MatchingHistory(RequirementId);
CREATE INDEX IX_CustomerEnquiries_Status ON CustomerEnquiries(Status);
CREATE INDEX IX_PropertyEnquiries_Status ON PropertyEnquiries(Status);
CREATE INDEX IX_ActivityLogs_CreatedAt ON ActivityLogs(CreatedAt);
GO

PRINT 'All tables and indexes created successfully.';
GO
