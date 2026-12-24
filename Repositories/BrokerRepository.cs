using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;

namespace JayMatajiGroups.Repositories
{
    public class BrokerRepository
    {
        private readonly DbContext _db;
        public BrokerRepository(DbContext db) => _db = db;

        public async Task<IEnumerable<Broker>> GetAllAsync(string? search = null, string? status = null, string? brokerType = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Broker>("sp_GetAllBrokers",
                new { SearchTerm = search, Status = status, BrokerType = brokerType },
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<Broker?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<Broker>("sp_GetBrokerById",
                new { BrokerId = id }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<int> InsertAsync(Broker b)
        {
            using var conn = _db.CreateConnection();
            var result = await conn.QueryFirstOrDefaultAsync<dynamic>("sp_InsertBroker",
                new
                {
                    b.Name, b.AgencyName, b.Mobile, b.WhatsApp, b.Email, b.Address, b.AreaCovered,
                    b.BrokerType, b.CommissionType, b.CommissionValue, b.BankName,
                    b.AccountNumber, b.IFSC, b.UPIId, b.Status, b.Notes
                }, commandType: System.Data.CommandType.StoredProcedure);
            return result?.NewBrokerId ?? 0;
        }

        public async Task UpdateAsync(Broker b)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_UpdateBroker",
                new
                {
                    b.BrokerId, b.Name, b.AgencyName, b.Mobile, b.WhatsApp, b.Email, b.Address,
                    b.AreaCovered, b.BrokerType, b.CommissionType, b.CommissionValue,
                    b.BankName, b.AccountNumber, b.IFSC, b.UPIId, b.Status, b.Notes
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task DeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_DeleteBroker", new { BrokerId = id },
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<Broker>> GetActiveAsync()
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Broker>(
                "SELECT * FROM Brokers WHERE Status = 'Active' ORDER BY Name");
        }
    }
}
