using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;

namespace JayMatajiGroups.Repositories
{
    public class FollowUpRepository
    {
        private readonly DbContext _db;
        public FollowUpRepository(DbContext db) => _db = db;

        public async Task<IEnumerable<FollowUp>> GetAsync(string filter = "Today")
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<FollowUp>("sp_GetFollowUps",
                new { Filter = filter }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<FollowUp>> GetByCustomerAsync(int customerId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<FollowUp>(
                "SELECT * FROM FollowUps WHERE CustomerId = @CustomerId ORDER BY FollowUpDate DESC",
                new { CustomerId = customerId });
        }

        public async Task<int> InsertAsync(FollowUp f)
        {
            using var conn = _db.CreateConnection();
            var result = await conn.QueryFirstOrDefaultAsync<dynamic>("sp_InsertFollowUp",
                new
                {
                    f.CustomerId, FollowUpDate = f.FollowUpDate.Date,
                    f.FollowUpTime, f.CallNotes, f.Status, f.NextFollowUpDate
                }, commandType: System.Data.CommandType.StoredProcedure);
            return result?.NewFollowUpId ?? 0;
        }

        public async Task UpdateStatusAsync(int followUpId, string status, string? callNotes, DateTime? nextFollowUpDate)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_UpdateFollowUpStatus",
                new { FollowUpId = followUpId, Status = status, CallNotes = callNotes, NextFollowUpDate = nextFollowUpDate },
                commandType: System.Data.CommandType.StoredProcedure);
        }
    }
}
