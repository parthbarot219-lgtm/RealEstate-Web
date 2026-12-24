using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;

namespace JayMatajiGroups.Repositories
{
    public class DealRepository
    {
        private readonly DbContext _db;
        public DealRepository(DbContext db) => _db = db;

        public async Task<IEnumerable<Deal>> GetAllAsync()
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Deal>("sp_GetAllDeals",
                commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<(Deal? deal, IEnumerable<DealBrokerage> brokerages)> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync("sp_GetDealById",
                new { DealId = id }, commandType: System.Data.CommandType.StoredProcedure);
            var deal = await multi.ReadFirstOrDefaultAsync<Deal>();
            var brokerages = await multi.ReadAsync<DealBrokerage>();
            return (deal, brokerages);
        }

        public async Task<int> InsertAsync(Deal d)
        {
            using var conn = _db.CreateConnection();
            var result = await conn.QueryFirstOrDefaultAsync<dynamic>("sp_InsertDeal",
                new
                {
                    d.CustomerId, d.PropertyId, d.RequirementId, d.DealAmount, d.BrokeragePercent,
                    d.TotalBrokerage, d.WhoPaysBrokerage, d.BuyerBrokerageAmt, d.SellerBrokerageAmt,
                    d.CompanyCommission, d.DealDate, d.DealStatus, d.Notes
                }, commandType: System.Data.CommandType.StoredProcedure);
            return result?.NewDealId ?? 0;
        }

        public async Task AddBrokerageAsync(DealBrokerage db)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_InsertDealBrokerage",
                new
                {
                    db.DealId, db.BrokerId, db.ChainSide, db.CommissionType,
                    db.CommissionValue, db.CommissionAmount
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task RecordPaymentAsync(BrokerPayment p)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_RecordBrokerPayment",
                new
                {
                    p.BrokerageId, p.DealId, p.BrokerId, p.PaymentAmount, p.PaymentDate,
                    p.PaymentMode, p.TransactionRef, p.Notes
                }, commandType: System.Data.CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<BrokerPayment>> GetPaymentsByDealAsync(int dealId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<BrokerPayment>(
                "SELECT * FROM BrokerPayments WHERE DealId = @DealId ORDER BY PaymentDate DESC",
                new { DealId = dealId });
        }
    }
}
