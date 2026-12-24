using System.Data;
using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;

namespace JayMatajiGroups.Repositories
{
    public class PropertyRepository
    {
        private readonly DbContext _db;
        public PropertyRepository(DbContext db) => _db = db;

        public async Task<IEnumerable<Property>> GetAllAsync(
            string? search = null, string? type = null, string? location = null,
            string? availability = null, string? bhk = null,
            decimal? priceMin = null, decimal? priceMax = null,
            string? propertyPurpose = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Property>(
                @"SELECT p.*,
                    (SELECT TOP 1 COALESCE(IkFileUrl, FilePath)
                     FROM PropertyPhotos
                     WHERE PropertyId = p.PropertyId AND IsPrimary = 1) AS PrimaryPhoto,
                    b.Name AS BrokerName
                  FROM Properties p
                  LEFT JOIN Brokers b ON p.AssignedBrokerId = b.BrokerId
                  WHERE p.IsApproved = 1
                    AND (@SearchTerm IS NULL
                         OR p.PropertyCode LIKE '%' + @SearchTerm + '%'
                         OR p.OwnerName   LIKE '%' + @SearchTerm + '%'
                         OR p.Location    LIKE '%' + @SearchTerm + '%'
                         OR p.Address     LIKE '%' + @SearchTerm + '%')
                    AND (@PropertyType IS NULL OR p.PropertyType = @PropertyType)
                    AND (@Location     IS NULL OR p.Location LIKE '%' + @Location + '%')
                    AND (@Availability IS NULL OR p.Availability = @Availability)
                    AND (@BHK          IS NULL OR p.BHK = @BHK)
                    AND (@PriceMin IS NULL OR CASE WHEN @PropertyPurpose = 'For Rent' THEN p.ExpectedRent ELSE p.ExpectedPrice END >= @PriceMin)
                    AND (@PriceMax IS NULL OR CASE WHEN @PropertyPurpose = 'For Rent' THEN p.ExpectedRent ELSE p.ExpectedPrice END <= @PriceMax)
                    AND (@PropertyPurpose IS NULL OR p.PropertyPurpose = @PropertyPurpose
                         OR (@PropertyPurpose = 'For Sale' AND p.PropertyPurpose = 'For Sale & Rent')
                         OR (@PropertyPurpose = 'For Rent' AND p.PropertyPurpose = 'For Sale & Rent'))
                  ORDER BY p.DateAdded DESC",
                new
                {
                    SearchTerm = search, PropertyType = type, Location = location,
                    Availability = availability, BHK = bhk,
                    PriceMin = priceMin, PriceMax = priceMax,
                    PropertyPurpose = propertyPurpose
                });
        }

        public async Task<Property?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                @"SELECT p.*, b.Name AS BrokerName
                  FROM Properties p
                  LEFT JOIN Brokers b ON p.AssignedBrokerId = b.BrokerId
                  WHERE p.PropertyId = @PropertyId;

                  SELECT * FROM PropertyPhotos
                  WHERE PropertyId = @PropertyId
                  ORDER BY IsPrimary DESC, SortOrder;",
                new { PropertyId = id });

            var property = await multi.ReadFirstOrDefaultAsync<Property>();
            if (property != null)
                property.Photos = (await multi.ReadAsync<PropertyPhoto>()).ToList();
            return property;
        }

        public async Task<int> InsertAsync(Property p)
        {
            using var conn = _db.CreateConnection();
            conn.Open();
            using var transaction = conn.BeginTransaction();
            try
            {
                var propertyId = await InsertAsync(p, conn, transaction);
                transaction.Commit();
                return propertyId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<int> ConvertEnquiryToPropertyAsync(
            int enquiryId,
            Property property,
            IReadOnlyList<PropertyEnquiryPhoto> enquiryPhotos)
        {
            using var conn = _db.CreateConnection();
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                var enquiryExists = await conn.QuerySingleAsync<int>(
                    "SELECT COUNT(1) FROM PropertyEnquiries WITH (UPDLOCK, HOLDLOCK) WHERE EnquiryId = @EnquiryId",
                    new { EnquiryId = enquiryId }, transaction);
                if (enquiryExists == 0)
                    throw new KeyNotFoundException("Property enquiry was not found.");

                var alreadyConverted = await conn.QuerySingleAsync<bool>(
                    @"SELECT CASE WHEN ConvertedPropertyId IS NOT NULL OR Status = 'Converted'
                                  THEN 1 ELSE 0 END
                      FROM PropertyEnquiries WHERE EnquiryId = @EnquiryId",
                    new { EnquiryId = enquiryId }, transaction);
                if (alreadyConverted)
                    throw new InvalidOperationException("This enquiry has already been converted.");

                var propertyId = await InsertAsync(property, conn, transaction);
                var firstImage = true;
                for (var index = 0; index < enquiryPhotos.Count; index++)
                {
                    var enquiryPhoto = enquiryPhotos[index];
                    var isPrimary = firstImage && enquiryPhoto.FileType == "image";
                    await AddPhotoAsync(new PropertyPhoto
                    {
                        PropertyId = propertyId,
                        FileName = enquiryPhoto.FileName,
                        FilePath = enquiryPhoto.FilePath,
                        IkFileId = enquiryPhoto.IkFileId,
                        IkFileUrl = enquiryPhoto.IkFileUrl,
                        FileType = enquiryPhoto.FileType,
                        IsPrimary = isPrimary,
                        SortOrder = index
                    }, conn, transaction);
                    if (isPrimary) firstImage = false;
                }

                var updated = await conn.ExecuteAsync(
                    @"UPDATE PropertyEnquiries
                      SET Status = 'Converted', ConvertedPropertyId = @PropertyId, ReviewedAt = GETDATE()
                      WHERE EnquiryId = @EnquiryId AND ConvertedPropertyId IS NULL AND Status <> 'Converted'",
                    new { PropertyId = propertyId, EnquiryId = enquiryId }, transaction);
                if (updated != 1)
                    throw new InvalidOperationException("This enquiry could not be marked as converted.");

                transaction.Commit();
                return propertyId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private async Task<int> InsertAsync(Property p, IDbConnection conn, IDbTransaction? transaction)
        {
            p.IsRental = p.PropertyPurpose == "For Rent" || p.PropertyPurpose == "For Sale & Rent";

            return await conn.QuerySingleAsync<int>(
                @"SET NOCOUNT ON;
                  DECLARE @InsertedProperty TABLE (PropertyId INT);
                  INSERT INTO dbo.Properties
                      (OwnerName, OwnerMobile, OwnerWhatsApp, OwnerEmail,
                       Location, Address, PropertyType, BHK,
                       CarpetArea, BuiltUpArea,
                       PropertyPurpose, ExpectedPrice, ExpectedPriceText, IsRental,
                       ExpectedRent, ExpectedRentText, SecurityDeposit, SecurityDepositText, LeaseDuration,
                       Facing, Floor, TotalFloors, Furnishing,
                       ParkingType, AgeOfProperty, VideoLink, Description,
                       Availability, IsDirectOwner, AssignedBrokerId, IsApproved)
                  OUTPUT INSERTED.PropertyId INTO @InsertedProperty
                  VALUES
                      (@OwnerName, @OwnerMobile, @OwnerWhatsApp, @OwnerEmail,
                       @Location, @Address, @PropertyType, @BHK,
                       @CarpetArea, @BuiltUpArea,
                       @PropertyPurpose, @ExpectedPrice, @ExpectedPriceText, @IsRental,
                       @ExpectedRent, @ExpectedRentText, @SecurityDeposit, @SecurityDepositText, @LeaseDuration,
                       @Facing, @Floor, @TotalFloors, @Furnishing,
                       @ParkingType, @AgeOfProperty, @VideoLink, @Description,
                       @Availability, @IsDirectOwner, @AssignedBrokerId, 1);
                  DECLARE @Id INT = (SELECT PropertyId FROM @InsertedProperty);
                  IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PropertyTitle')
                     AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PlotArea')
                     AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'AreaUnit')
                     AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PriceUnit')
                     AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PriceType')
                     AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PriceNegotiable')
                  BEGIN
                      EXEC sys.sp_executesql
                          N'UPDATE dbo.Properties SET PropertyTitle = @PropertyTitle, PlotArea = @PlotArea,
                              AreaUnit = @AreaUnit, PriceUnit = @PriceUnit, PriceType = @PriceType,
                              PriceNegotiable = @PriceNegotiable WHERE PropertyId = @Id',
                          N'@PropertyTitle NVARCHAR(300), @PlotArea DECIMAL(10,2), @AreaUnit NVARCHAR(20),
                            @PriceUnit NVARCHAR(20), @PriceType NVARCHAR(20), @PriceNegotiable BIT, @Id INT',
                          @PropertyTitle = @PropertyTitle, @PlotArea = @PlotArea, @AreaUnit = @AreaUnit,
                          @PriceUnit = @PriceUnit, @PriceType = @PriceType,
                          @PriceNegotiable = @PriceNegotiable, @Id = @Id;
                  END;
                  UPDATE dbo.Properties
                  SET MaintenanceCharges = @MaintenanceCharges, MaintenanceChargesText = @MaintenanceChargesText
                  WHERE PropertyId = @Id;
                  INSERT INTO dbo.ActivityLogs (ActivityType, Description, EntityType, EntityId)
                  VALUES ('Property Added', 'New property added in ' + @Location, 'Property', @Id);
                  SELECT @Id;",
                new
                {
                    p.OwnerName, p.OwnerMobile,
                    OwnerWhatsApp    = (string?)p.OwnerWhatsApp,
                    OwnerEmail       = (string?)p.OwnerEmail,
                    p.Location,
                    Address          = (string?)p.Address,
                    p.PropertyType,
                    BHK              = (string?)p.BHK,
                    CarpetArea       = (decimal?)p.CarpetArea,
                    BuiltUpArea      = (decimal?)p.BuiltUpArea,
                    PropertyPurpose  = p.PropertyPurpose ?? "For Sale",
                    ExpectedPrice    = (decimal?)p.ExpectedPrice,
                    p.ExpectedPriceText,
                    p.IsRental,
                    ExpectedRent     = (decimal?)p.ExpectedRent,
                    p.ExpectedRentText,
                    SecurityDeposit  = (decimal?)p.SecurityDeposit,
                    p.SecurityDepositText,
                    LeaseDuration    = (string?)p.LeaseDuration,
                    Facing           = (string?)p.Facing,
                    Floor            = (string?)p.Floor,
                    TotalFloors      = (int?)p.TotalFloors,
                    Furnishing       = (string?)p.Furnishing,
                    ParkingType      = (string?)p.ParkingType,
                    AgeOfProperty    = (int?)p.AgeOfProperty,
                    VideoLink        = (string?)p.VideoLink,
                    Description      = (string?)p.Description,
                    Availability     = p.Availability ?? "Available",
                    p.IsDirectOwner,
                    AssignedBrokerId = (int?)p.AssignedBrokerId,
                    PropertyTitle    = (string?)p.PropertyTitle,
                    PlotArea         = (decimal?)p.PlotArea,
                    AreaUnit         = p.AreaUnit ?? "Sqft",
                    PriceUnit        = p.PriceUnit ?? "Direct",
                    PriceType        = p.PriceType ?? "Total",
                    p.PriceNegotiable,
                    MaintenanceCharges = (decimal?)p.MaintenanceCharges,
                    p.MaintenanceChargesText
                }, transaction);
        }

        public async Task UpdateAsync(Property p)
        {
            p.IsRental = p.PropertyPurpose == "For Rent" || p.PropertyPurpose == "For Sale & Rent";

            using var conn = _db.CreateConnection();
            conn.Open();
            using var transaction = conn.BeginTransaction();
            try
            {
                await conn.ExecuteAsync(
                    @"UPDATE dbo.Properties SET
                        OwnerName = @OwnerName, OwnerMobile = @OwnerMobile,
                        OwnerWhatsApp = @OwnerWhatsApp, OwnerEmail = @OwnerEmail,
                        Location = @Location, Address = @Address,
                        PropertyType = @PropertyType, BHK = @BHK,
                        CarpetArea = @CarpetArea, BuiltUpArea = @BuiltUpArea,
                        PropertyPurpose = @PropertyPurpose,
                        ExpectedPrice = @ExpectedPrice, ExpectedPriceText = @ExpectedPriceText, IsRental = @IsRental,
                        ExpectedRent = @ExpectedRent, ExpectedRentText = @ExpectedRentText,
                        SecurityDeposit = @SecurityDeposit, SecurityDepositText = @SecurityDepositText, LeaseDuration = @LeaseDuration,
                        Facing = @Facing, Floor = @Floor, TotalFloors = @TotalFloors,
                        Furnishing = @Furnishing, ParkingType = @ParkingType,
                        AgeOfProperty = @AgeOfProperty, VideoLink = @VideoLink,
                        Description = @Description, Availability = @Availability,
                        IsDirectOwner = @IsDirectOwner, AssignedBrokerId = @AssignedBrokerId,
                        UpdatedAt = GETDATE()
                      WHERE PropertyId = @PropertyId;
                      IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PropertyTitle')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PlotArea')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'AreaUnit')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PriceUnit')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PriceType')
                         AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Properties') AND name = 'PriceNegotiable')
                      BEGIN
                          EXEC sys.sp_executesql
                              N'UPDATE dbo.Properties SET PropertyTitle = @PropertyTitle, PlotArea = @PlotArea,
                                  AreaUnit = @AreaUnit, PriceUnit = @PriceUnit, PriceType = @PriceType,
                                  PriceNegotiable = @PriceNegotiable WHERE PropertyId = @PropertyId',
                              N'@PropertyTitle NVARCHAR(300), @PlotArea DECIMAL(10,2), @AreaUnit NVARCHAR(20),
                                @PriceUnit NVARCHAR(20), @PriceType NVARCHAR(20), @PriceNegotiable BIT, @PropertyId INT',
                              @PropertyTitle = @PropertyTitle, @PlotArea = @PlotArea, @AreaUnit = @AreaUnit,
                              @PriceUnit = @PriceUnit, @PriceType = @PriceType,
                              @PriceNegotiable = @PriceNegotiable, @PropertyId = @PropertyId;
                      END;
                      UPDATE dbo.Properties
                      SET MaintenanceCharges = @MaintenanceCharges, MaintenanceChargesText = @MaintenanceChargesText
                      WHERE PropertyId = @PropertyId;",
                    new
                    {
                        p.PropertyId,
                        p.OwnerName, p.OwnerMobile,
                        OwnerWhatsApp   = (string?)p.OwnerWhatsApp,
                        OwnerEmail      = (string?)p.OwnerEmail,
                        p.Location,
                        Address         = (string?)p.Address,
                        p.PropertyType,
                        BHK             = (string?)p.BHK,
                        CarpetArea      = (decimal?)p.CarpetArea,
                        BuiltUpArea     = (decimal?)p.BuiltUpArea,
                        PropertyPurpose = p.PropertyPurpose ?? "For Sale",
                        ExpectedPrice   = (decimal?)p.ExpectedPrice,
                        p.ExpectedPriceText,
                        p.IsRental,
                        ExpectedRent    = (decimal?)p.ExpectedRent,
                        p.ExpectedRentText,
                        SecurityDeposit = (decimal?)p.SecurityDeposit,
                        p.SecurityDepositText,
                        LeaseDuration   = (string?)p.LeaseDuration,
                        Facing          = (string?)p.Facing,
                        Floor           = (string?)p.Floor,
                        TotalFloors     = (int?)p.TotalFloors,
                        Furnishing      = (string?)p.Furnishing,
                        ParkingType     = (string?)p.ParkingType,
                        AgeOfProperty   = (int?)p.AgeOfProperty,
                        VideoLink       = (string?)p.VideoLink,
                        Description     = (string?)p.Description,
                        Availability    = p.Availability ?? "Available",
                        p.IsDirectOwner,
                        AssignedBrokerId = (int?)p.AssignedBrokerId,
                        PropertyTitle   = (string?)p.PropertyTitle,
                        PlotArea        = (decimal?)p.PlotArea,
                        AreaUnit        = p.AreaUnit ?? "Sqft",
                        PriceUnit       = p.PriceUnit ?? "Direct",
                        PriceType       = p.PriceType ?? "Total",
                        p.PriceNegotiable,
                        MaintenanceCharges = (decimal?)p.MaintenanceCharges,
                        p.MaintenanceChargesText
                    }, transaction);
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task DeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("DELETE FROM Properties WHERE PropertyId = @PropertyId",
                new { PropertyId = id });
        }

        public async Task<int> AddPhotoAsync(PropertyPhoto photo)
        {
            using var conn = _db.CreateConnection();
            return await AddPhotoAsync(photo, conn, null);
        }

        private static async Task<int> AddPhotoAsync(
            PropertyPhoto photo,
            IDbConnection conn,
            IDbTransaction? transaction)
        {
            return await conn.QuerySingleAsync<int>(
                @"INSERT INTO PropertyPhotos
                    (PropertyId, FileName, FilePath, IkFileId, IkFileUrl, FileType, IsPrimary, SortOrder)
                  OUTPUT INSERTED.PhotoId
                  VALUES
                    (@PropertyId, @FileName, @FilePath, @IkFileId, @IkFileUrl, @FileType, @IsPrimary, @SortOrder)",
                photo, transaction);
        }

        public async Task DeletePhotoAsync(int photoId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "DELETE FROM PropertyPhotos WHERE PhotoId = @PhotoId",
                new { PhotoId = photoId });
        }

        public async Task<PropertyPhoto?> GetPhotoByIdAsync(int photoId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<PropertyPhoto>(
                "SELECT * FROM PropertyPhotos WHERE PhotoId = @PhotoId", new { PhotoId = photoId });
        }

        public async Task SetPrimaryPhotoAsync(int photoId, int propertyId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                @"UPDATE dbo.PropertyPhotos
                  SET IsPrimary = CASE WHEN PhotoId = @PhotoId THEN 1 ELSE 0 END
                  WHERE PropertyId = @PropertyId",
                new { PhotoId = photoId, PropertyId = propertyId });
        }

        public async Task<IEnumerable<PropertyBrokerChain>> GetBrokerChainAsync(int propertyId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<PropertyBrokerChain>(
                @"SELECT pbc.*, b.Name AS BrokerName, b.Mobile AS BrokerMobile
                  FROM PropertyBrokerChain pbc
                  INNER JOIN Brokers b ON pbc.BrokerId = b.BrokerId
                  WHERE pbc.PropertyId = @PropertyId
                  ORDER BY pbc.ChainOrder",
                new { PropertyId = propertyId });
        }

        public async Task SaveBrokerChainAsync(int propertyId, List<PropertyBrokerChain> chain)
        {
            using var conn = _db.CreateConnection();
            var parameters = new DynamicParameters();
            parameters.Add("PropertyId", propertyId);
            var rows = string.Join(", ", chain.Select((item, index) =>
            {
                parameters.Add($"BrokerId{index}", item.BrokerId);
                parameters.Add($"ChainOrder{index}", item.ChainOrder);
                parameters.Add($"CommissionType{index}", item.CommissionType);
                parameters.Add($"CommissionValue{index}", item.CommissionValue);
                parameters.Add($"Notes{index}", item.Notes);
                return $"(@PropertyId, @BrokerId{index}, @ChainOrder{index}, @CommissionType{index}, @CommissionValue{index}, @Notes{index})";
            }));

            var sql = @"SET NOCOUNT ON;
                        BEGIN TRY
                            BEGIN TRANSACTION;
                            DELETE FROM dbo.PropertyBrokerChain WHERE PropertyId = @PropertyId;";
            if (rows.Length > 0)
            {
                sql += @"
                            INSERT INTO dbo.PropertyBrokerChain
                                (PropertyId, BrokerId, ChainOrder, CommissionType, CommissionValue, Notes)
                            VALUES " + rows + ";";
            }
            sql += @"
                            COMMIT TRANSACTION;
                        END TRY
                        BEGIN CATCH
                            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                            THROW;
                        END CATCH;";

            await conn.ExecuteAsync(sql, parameters);
        }

        public async Task<IEnumerable<Property>> GetForMatchingAsync(int requirementId)
        {
            using var conn = _db.CreateConnection();
            // Pull the requirement details first, then return matching available properties
            var req = await conn.QueryFirstOrDefaultAsync(
                "SELECT * FROM CustomerRequirements WHERE RequirementId = @Id",
                new { Id = requirementId });
            if (req == null) return Enumerable.Empty<Property>();

            return await conn.QueryAsync<Property>(
                @"SELECT p.*,
                    (SELECT TOP 1 COALESCE(IkFileUrl, FilePath)
                     FROM PropertyPhotos
                     WHERE PropertyId = p.PropertyId AND IsPrimary = 1) AS PrimaryPhoto
                  FROM Properties p
                  WHERE p.Availability = 'Available' AND p.IsApproved = 1
                    AND (@Location IS NULL OR p.Location LIKE '%' + @Location + '%')
                    AND (@PropertyType IS NULL OR p.PropertyType = @PropertyType)
                  ORDER BY p.DateAdded DESC",
                new { Location = (string?)req.Location, PropertyType = (string?)req.PropertyType });
        }
    }
}
