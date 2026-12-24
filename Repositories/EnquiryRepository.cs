using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;

namespace JayMatajiGroups.Repositories
{
    public class EnquiryRepository
    {
        private readonly DbContext _db;
        public EnquiryRepository(DbContext db) => _db = db;

        // ---- Customer Enquiries ----
        public async Task<int> InsertCustomerEnquiryAsync(CustomerEnquiry e)
        {
            using var conn = _db.CreateConnection();
            return await conn.QuerySingleAsync<int>(
                @"SET NOCOUNT ON;
                  DECLARE @NewEnquiry TABLE (NewEnquiryId INT);
                  BEGIN TRY
                      BEGIN TRANSACTION;
                      INSERT INTO @NewEnquiry (NewEnquiryId)
                      EXEC dbo.sp_InsertCustomerEnquiry
                          @FullName, @Mobile, @WhatsApp, @Email, @Purpose, @PropertyType,
                          @PreferredLocation, @BudgetFrom, @BudgetTo, @BHK, @AreaRequired,
                          @Furnishing, @Facing, @AdditionalRequirements, @PreferredContactTime, @IPAddress;
                      DECLARE @EnquiryId INT = (SELECT NewEnquiryId FROM @NewEnquiry);
                      UPDATE dbo.CustomerEnquiries
                      SET BudgetFromText = @BudgetFromText, BudgetToText = @BudgetToText
                      WHERE EnquiryId = @EnquiryId;
                      COMMIT TRANSACTION;
                      SELECT @EnquiryId;
                  END TRY
                  BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                  END CATCH;",
                new
                {
                    e.FullName, e.Mobile, e.WhatsApp, e.Email, e.Purpose, e.PropertyType,
                    e.PreferredLocation, e.BudgetFrom, e.BudgetTo, e.BHK, e.AreaRequired,
                    e.Furnishing, e.Facing, e.AdditionalRequirements, e.PreferredContactTime,
                    e.IPAddress, e.BudgetFromText, e.BudgetToText
                });
        }

        public async Task<IEnumerable<CustomerEnquiry>> GetAllCustomerEnquiriesAsync(string? status = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<CustomerEnquiry>("sp_GetAllCustomerEnquiries",
                new { Status = status }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<CustomerEnquiry?> GetCustomerEnquiryByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<CustomerEnquiry>(
                "SELECT * FROM CustomerEnquiries WHERE EnquiryId = @EnquiryId", new { EnquiryId = id });
        }

        public async Task UpdateCustomerEnquiryStatusAsync(int id, string status, string? notes)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_UpdateCustomerEnquiryStatus",
                new { EnquiryId = id, Status = status, AdminNotes = notes },
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task MarkCustomerEnquiryConvertedAsync(int enquiryId, int customerId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE CustomerEnquiries SET Status = 'Converted', ConvertedCustomerId = @CustomerId, ReviewedAt = GETDATE() WHERE EnquiryId = @EnquiryId",
                new { CustomerId = customerId, EnquiryId = enquiryId });
        }

        // ---- Property Enquiries ----
        public async Task<int> InsertPropertyEnquiryAsync(PropertyEnquiry e)
        {
            using var conn = _db.CreateConnection();
            return await conn.QuerySingleAsync<int>(
                @"SET NOCOUNT ON;
                  DECLARE @InsertedEnquiry TABLE (EnquiryId INT);
                  BEGIN TRY
                      BEGIN TRANSACTION;
                      INSERT INTO dbo.PropertyEnquiries (
                          SubmitterName, Mobile, WhatsApp, Email, SubmitterType,
                          PropertyType, Location, Address, BHK, PropertyPurpose,
                          CarpetArea, BuiltUpArea, ExpectedPrice, ExpectedPriceText,
                          IsRental, ExpectedRent, ExpectedRentText,
                          Facing, Floor, TotalFloors, Furnishing, ParkingType, AgeOfProperty,
                          VideoLink, Description, BrokerChainDetails, IPAddress)
                      OUTPUT INSERTED.EnquiryId INTO @InsertedEnquiry
                      VALUES (
                          @SubmitterName, @Mobile, @WhatsApp, @Email, @SubmitterType,
                          @PropertyType, @Location, @Address, @BHK, @PropertyPurpose,
                          @CarpetArea, @BuiltUpArea, @ExpectedPrice, @ExpectedPriceText,
                          @IsRental, @ExpectedRent, @ExpectedRentText,
                          @Facing, @Floor, @TotalFloors, @Furnishing, @ParkingType, @AgeOfProperty,
                          @VideoLink, @Description, @BrokerChainDetails, @IPAddress);
                      DECLARE @Id INT = (SELECT EnquiryId FROM @InsertedEnquiry);
                      IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PropertyEnquiries') AND name = 'PropertyTitle')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PropertyEnquiries') AND name = 'PlotArea')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PropertyEnquiries') AND name = 'AreaUnit')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PropertyEnquiries') AND name = 'PriceUnit')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PropertyEnquiries') AND name = 'PriceType')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PropertyEnquiries') AND name = 'PriceNegotiable')
                      BEGIN
                          EXEC sys.sp_executesql
                              N'UPDATE dbo.PropertyEnquiries SET PropertyTitle = @PropertyTitle, PlotArea = @PlotArea,
                                  AreaUnit = @AreaUnit, PriceUnit = @PriceUnit, PriceType = @PriceType,
                                  PriceNegotiable = @PriceNegotiable WHERE EnquiryId = @Id',
                              N'@PropertyTitle NVARCHAR(300), @PlotArea DECIMAL(10,2), @AreaUnit NVARCHAR(20),
                                @PriceUnit NVARCHAR(20), @PriceType NVARCHAR(20), @PriceNegotiable BIT, @Id INT',
                              @PropertyTitle = @PropertyTitle, @PlotArea = @PlotArea, @AreaUnit = @AreaUnit,
                              @PriceUnit = @PriceUnit, @PriceType = @PriceType,
                              @PriceNegotiable = @PriceNegotiable, @Id = @Id;
                      END;
                      UPDATE dbo.PropertyEnquiries
                      SET MaintenanceCharges = @MaintenanceCharges, MaintenanceChargesText = @MaintenanceChargesText
                      WHERE EnquiryId = @Id;
                      INSERT INTO dbo.ActivityLogs (ActivityType, Description, EntityType, EntityId)
                      VALUES ('Property Enquiry Received', @ActivityDescription, 'PropertyEnquiry', @Id);
                      COMMIT TRANSACTION;
                      SELECT @Id;
                  END TRY
                  BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                  END CATCH;",
                new
                {
                    e.SubmitterName, e.Mobile,
                    WhatsApp      = (string?)e.WhatsApp,
                    Email         = (string?)e.Email,
                    SubmitterType = (string?)e.SubmitterType,
                    PropertyType  = (string?)e.PropertyType,
                    e.Location,
                    Address       = (string?)e.Address,
                    BHK           = (string?)e.BHK,
                    e.PropertyPurpose,
                    CarpetArea    = (decimal?)e.CarpetArea,
                    BuiltUpArea   = (decimal?)e.BuiltUpArea,
                    ExpectedPrice = (decimal?)e.ExpectedPrice,
                    e.ExpectedPriceText,
                    e.IsRental,
                    ExpectedRent  = (decimal?)e.ExpectedRent,
                    e.ExpectedRentText,
                    Facing        = (string?)e.Facing,
                    Floor         = (string?)e.Floor,
                    TotalFloors   = (int?)e.TotalFloors,
                    Furnishing    = (string?)e.Furnishing,
                    ParkingType   = (string?)e.ParkingType,
                    AgeOfProperty = (int?)e.AgeOfProperty,
                    VideoLink     = (string?)e.VideoLink,
                    Description   = (string?)e.Description,
                    BrokerChainDetails = (string?)e.BrokerChainDetails,
                    IPAddress     = (string?)e.IPAddress,
                    PropertyTitle = (string?)e.PropertyTitle,
                    PlotArea      = (decimal?)e.PlotArea,
                    AreaUnit      = e.AreaUnit ?? "Sqft",
                    PriceUnit     = e.PriceUnit ?? "Direct",
                    PriceType     = e.PriceType ?? "Total",
                    e.PriceNegotiable,
                    MaintenanceCharges = (decimal?)e.MaintenanceCharges,
                    e.MaintenanceChargesText,
                    ActivityDescription = "New property enquiry from " + e.SubmitterName
                });
        }

        public async Task<IEnumerable<PropertyEnquiry>> GetAllPropertyEnquiriesAsync(string? status = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<PropertyEnquiry>("sp_GetAllPropertyEnquiries",
                new { Status = status }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<PropertyEnquiry?> GetPropertyEnquiryByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            var enquiry = await conn.QueryFirstOrDefaultAsync<PropertyEnquiry>(
                "SELECT * FROM PropertyEnquiries WHERE EnquiryId = @EnquiryId", new { EnquiryId = id });
            if (enquiry != null)
            {
                enquiry.Photos = (await conn.QueryAsync<PropertyEnquiryPhoto>(
                    "SELECT * FROM PropertyEnquiryPhotos WHERE EnquiryId = @EnquiryId ORDER BY PhotoId",
                    new { EnquiryId = id })).ToList();
            }
            return enquiry;
        }

        public async Task UpdatePropertyEnquiryStatusAsync(int id, string status, string? notes)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_UpdatePropertyEnquiryStatus",
                new { EnquiryId = id, Status = status, AdminNotes = notes },
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task MarkPropertyEnquiryConvertedAsync(int enquiryId, int propertyId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE PropertyEnquiries SET Status = 'Converted', ConvertedPropertyId = @PropertyId, ReviewedAt = GETDATE() WHERE EnquiryId = @EnquiryId",
                new { PropertyId = propertyId, EnquiryId = enquiryId });
        }

        public async Task<int> AddEnquiryPhotoAsync(PropertyEnquiryPhoto photo)
        {
            using var conn = _db.CreateConnection();
            return await conn.QuerySingleAsync<int>(
                @"INSERT INTO PropertyEnquiryPhotos
                    (EnquiryId, FileName, FilePath, IkFileId, IkFileUrl, FileType)
                  OUTPUT INSERTED.PhotoId
                  VALUES
                    (@EnquiryId, @FileName, @FilePath, @IkFileId, @IkFileUrl, @FileType)",
                photo);
        }
    }
}
