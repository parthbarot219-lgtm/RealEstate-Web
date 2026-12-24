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
            var result = await conn.QueryFirstOrDefaultAsync<dynamic>("sp_InsertCustomer",
                new
                {
                    c.FullName, c.Mobile, c.WhatsApp, c.Email, c.CustomerType, c.PreferredLocation,
                    c.BudgetMin, c.BudgetMax, c.PropertyType, c.BHK, c.AreaRequirement, c.Furnishing,
                    c.Purpose, c.SpecialRequirements, c.LeadSource, c.FollowUpDate, c.Status,
                    c.AssignedBrokerId, c.IsDirectCustomer, c.Notes
                }, commandType: System.Data.CommandType.StoredProcedure);
            return result?.NewCustomerId ?? 0;
        }

        public async Task UpdateAsync(Customer c)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_UpdateCustomer",
                new
                {
                    c.CustomerId, c.FullName, c.Mobile, c.WhatsApp, c.Email, c.CustomerType,
                    c.PreferredLocation, c.BudgetMin, c.BudgetMax, c.PropertyType, c.BHK,
                    c.AreaRequirement, c.Furnishing, c.Purpose, c.SpecialRequirements,
                    c.LeadSource, c.FollowUpDate, c.Status, c.AssignedBrokerId, c.IsDirectCustomer, c.Notes
                }, commandType: System.Data.CommandType.StoredProcedure);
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
            await conn.ExecuteAsync("DELETE FROM CustomerBrokerChain WHERE CustomerId = @CustomerId",
                new { CustomerId = customerId });
            foreach (var item in chain)
            {
                await conn.ExecuteAsync(
                    @"INSERT INTO CustomerBrokerChain (CustomerId, BrokerId, ChainOrder, CommissionType, CommissionValue, Notes)
                      VALUES (@CustomerId, @BrokerId, @ChainOrder, @CommissionType, @CommissionValue, @Notes)",
                    new { CustomerId = customerId, item.BrokerId, item.ChainOrder, item.CommissionType, item.CommissionValue, item.Notes });
            }
        }
    }
}
