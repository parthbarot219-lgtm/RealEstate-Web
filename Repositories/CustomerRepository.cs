using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;

namespace JayMatajiGroups.Repositories
{
    public class CustomerRepository
    {
        private readonly DbContext _db;
        public CustomerRepository(DbContext db) => _db = db;

        public async Task<IEnumerable<Customer>> GetAllAsync(string? search = null, string? type = null, string? status = null, string? leadSource = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Customer>("sp_GetAllCustomers",
                new { SearchTerm = search, CustomerType = type, Status = status, LeadSource = leadSource },
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<Customer?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<Customer>("sp_GetCustomerById",
                new { CustomerId = id }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<int> InsertAsync(Customer c)
        {
            using var conn = _db.CreateConnection();
            return await conn.QuerySingleAsync<int>(
                @"SET NOCOUNT ON;
                  DECLARE @NewCustomer TABLE (NewCustomerId INT);
                  BEGIN TRY
                      BEGIN TRANSACTION;
                      INSERT INTO @NewCustomer (NewCustomerId)
                      EXEC dbo.sp_InsertCustomer
                          @FullName, @Mobile, @WhatsApp, @Email, @CustomerType, @PreferredLocation,
                          @BudgetMin, @BudgetMax, @PropertyType, @BHK, @AreaRequirement, @Furnishing,
                          @Purpose, @SpecialRequirements, @LeadSource, @FollowUpDate, @Status,
                          @AssignedBrokerId, @IsDirectCustomer, @Notes;
                      DECLARE @CustomerId INT = (SELECT NewCustomerId FROM @NewCustomer);
                      UPDATE dbo.Customers
                      SET BudgetMinText = @BudgetMinText, BudgetMaxText = @BudgetMaxText
                      WHERE CustomerId = @CustomerId;
                      COMMIT TRANSACTION;
                      SELECT @CustomerId;
                  END TRY
                  BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                  END CATCH;",
                new
                {
                    c.FullName, c.Mobile, c.WhatsApp, c.Email, c.CustomerType, c.PreferredLocation,
                    c.BudgetMin, c.BudgetMax, c.PropertyType, c.BHK, c.AreaRequirement, c.Furnishing,
                    c.Purpose, c.SpecialRequirements, c.LeadSource, c.FollowUpDate, c.Status,
                    c.AssignedBrokerId, c.IsDirectCustomer, c.Notes, c.BudgetMinText, c.BudgetMaxText
                });
        }

        public async Task UpdateAsync(Customer c)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                @"SET NOCOUNT ON;
                  BEGIN TRY
                      BEGIN TRANSACTION;
                      EXEC dbo.sp_UpdateCustomer
                          @CustomerId, @FullName, @Mobile, @WhatsApp, @Email, @CustomerType,
                          @PreferredLocation, @BudgetMin, @BudgetMax, @PropertyType, @BHK,
                          @AreaRequirement, @Furnishing, @Purpose, @SpecialRequirements,
                          @LeadSource, @FollowUpDate, @Status, @AssignedBrokerId, @IsDirectCustomer, @Notes;
                      UPDATE dbo.Customers
                      SET BudgetMinText = @BudgetMinText, BudgetMaxText = @BudgetMaxText
                      WHERE CustomerId = @CustomerId;
                      COMMIT TRANSACTION;
                  END TRY
                  BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                  END CATCH;",
                new
                {
                    c.CustomerId, c.FullName, c.Mobile, c.WhatsApp, c.Email, c.CustomerType,
                    c.PreferredLocation, c.BudgetMin, c.BudgetMax, c.PropertyType, c.BHK,
                    c.AreaRequirement, c.Furnishing, c.Purpose, c.SpecialRequirements,
                    c.LeadSource, c.FollowUpDate, c.Status, c.AssignedBrokerId, c.IsDirectCustomer,
                    c.Notes, c.BudgetMinText, c.BudgetMaxText
                });
        }

        public async Task DeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_DeleteCustomer", new { CustomerId = id },
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<CustomerBrokerChain>> GetBrokerChainAsync(int customerId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<CustomerBrokerChain>(
                @"SELECT cbc.*, b.Name AS BrokerName, b.Mobile AS BrokerMobile
                  FROM CustomerBrokerChain cbc
                  INNER JOIN Brokers b ON cbc.BrokerId = b.BrokerId
                  WHERE cbc.CustomerId = @CustomerId ORDER BY cbc.ChainOrder",
                new { CustomerId = customerId });
        }

        public async Task SaveBrokerChainAsync(int customerId, List<CustomerBrokerChain> chain)
        {
            using var conn = _db.CreateConnection();
            var parameters = new DynamicParameters();
            parameters.Add("CustomerId", customerId);
            var rows = string.Join(", ", chain.Select((item, index) =>
            {
                parameters.Add($"BrokerId{index}", item.BrokerId);
                parameters.Add($"ChainOrder{index}", item.ChainOrder);
                parameters.Add($"CommissionType{index}", item.CommissionType);
                parameters.Add($"CommissionValue{index}", item.CommissionValue);
                parameters.Add($"Notes{index}", item.Notes);
                return $"(@CustomerId, @BrokerId{index}, @ChainOrder{index}, @CommissionType{index}, @CommissionValue{index}, @Notes{index})";
            }));

            var sql = @"SET NOCOUNT ON;
                        BEGIN TRY
                            BEGIN TRANSACTION;
                            DELETE FROM dbo.CustomerBrokerChain WHERE CustomerId = @CustomerId;";
            if (rows.Length > 0)
            {
                sql += @"
                            INSERT INTO dbo.CustomerBrokerChain
                                (CustomerId, BrokerId, ChainOrder, CommissionType, CommissionValue, Notes)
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
    }
}
