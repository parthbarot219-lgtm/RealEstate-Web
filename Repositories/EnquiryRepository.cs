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
            var result = await conn.QueryFirstOrDefaultAsync<dynamic>("sp_InsertCustomerEnquiry",
                new
                {
                    e.FullName, e.Mobile, e.WhatsApp, e.Email, e.Purpose, e.PropertyType,
                    e.PreferredLocation, e.BudgetFrom, e.BudgetTo, e.BHK, e.AreaRequired,
                    e.Furnishing, e.Facing, e.AdditionalRequirements, e.PreferredContactTime, e.IPAddress
                }, commandType: System.Data.CommandType.StoredProcedure);
            return result?.NewEnquiryId ?? 0;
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

            // Use inline SQL so the INSERT works regardless of which stored procedure
            // version is currently deployed in the database.
            // New columns (PropertyTitle, PlotArea, etc.) are inserted only when they
            // already exist – the INSERT list must match the SP/table in the DB.
            // After running migration 07, this will include all new fields.
            var newId = await conn.QuerySingleAsync<int>(
                @"INSERT INTO PropertyEnquiries (
                    SubmitterName, Mobile, WhatsApp, Email, SubmitterType,
                    PropertyType, Location, Address, BHK,
                    CarpetArea, BuiltUpArea, ExpectedPrice,
                    IsRental, ExpectedRent,
                    Facing, Floor, TotalFloors,
                    Furnishing, ParkingType, AgeOfProperty,
                    VideoLink, Description, BrokerChainDetails, IPAddress)
                  VALUES (
                    @SubmitterName, @Mobile, @WhatsApp, @Email, @SubmitterType,
                    @PropertyType, @Location, @Address, @BHK,
                    @CarpetArea, @BuiltUpArea, @ExpectedPrice,
                    @IsRental, @ExpectedRent,
                    @Facing, @Floor, @TotalFloors,
                    @Furnishing, @ParkingType, @AgeOfProperty,
                    @VideoLink, @Description, @BrokerChainDetails, @IPAddress);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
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
                    CarpetArea    = (decimal?)e.CarpetArea,
                    BuiltUpArea   = (decimal?)e.BuiltUpArea,
                    ExpectedPrice = (decimal?)e.ExpectedPrice,
                    e.IsRental,
                    ExpectedRent  = (decimal?)e.ExpectedRent,
                    Facing        = (string?)e.Facing,
                    Floor         = (string?)e.Floor,
                    TotalFloors   = (int?)e.TotalFloors,
                    Furnishing    = (string?)e.Furnishing,
                    ParkingType   = (string?)e.ParkingType,
                    AgeOfProperty = (int?)e.AgeOfProperty,
                    VideoLink     = (string?)e.VideoLink,
                    Description   = (string?)e.Description,
                    BrokerChainDetails = (string?)e.BrokerChainDetails,
                    IPAddress     = (string?)e.IPAddress
                });

            // Log activity
            await conn.ExecuteAsync(
                @"INSERT INTO ActivityLogs (ActivityType, Description, EntityType, EntityId)
                  VALUES ('Property Enquiry Received', @Desc, 'PropertyEnquiry', @Id)",
                new { Desc = "New property enquiry from " + e.SubmitterName, Id = newId });

            // Try to update the new optional columns if they exist in this DB deployment.
            // Uses a safe conditional UPDATE so it won't fail on old databases.
            try
            {
                await conn.ExecuteAsync(
                    @"IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('PropertyEnquiries') AND name='PropertyTitle')
                      BEGIN
                        UPDATE PropertyEnquiries SET
                            PropertyTitle       = @PropertyTitle,
                            PlotArea            = @PlotArea,
                            AreaUnit            = @AreaUnit,
                            PriceUnit           = @PriceUnit,
                            PriceType           = @PriceType,
                            PriceNegotiable     = @PriceNegotiable,
                            MaintenanceCharges  = @MaintenanceCharges
                        WHERE EnquiryId = @Id
                      END",
                    new
                    {
                        PropertyTitle      = (string?)e.PropertyTitle,
                        PlotArea           = (decimal?)e.PlotArea,
                        AreaUnit           = e.AreaUnit ?? "Sqft",
                        PriceUnit          = e.PriceUnit ?? "Direct",
                        PriceType          = e.PriceType ?? "Total",
                        e.PriceNegotiable,
                        MaintenanceCharges = (decimal?)e.MaintenanceCharges,
                        Id = newId
                    });
            }
            catch { /* new columns not yet migrated – silently skip */ }

            return newId;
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
