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

        public async Task SaveBrokeragesAsync(int dealId, IReadOnlyList<DealBrokerage> brokerages)
        {
            using var conn = _db.CreateConnection();
            var parameters = new DynamicParameters();
            parameters.Add("DealId", dealId);
            parameters.Add("TotalBrokerCut", brokerages.Sum(item => item.CommissionAmount));
            var rows = string.Join(", ", brokerages.Select((item, index) =>
            {
                parameters.Add($"BrokerId{index}", item.BrokerId);
                parameters.Add($"ChainSide{index}", item.ChainSide);
                parameters.Add($"CommissionType{index}", item.CommissionType);
                parameters.Add($"CommissionValue{index}", item.CommissionValue);
                parameters.Add($"CommissionAmount{index}", item.CommissionAmount);
                return $"(@DealId, @BrokerId{index}, @ChainSide{index}, @CommissionType{index}, @CommissionValue{index}, @CommissionAmount{index})";
            }));

            var sql = @"SET NOCOUNT ON;
                        DECLARE @DealTotalBrokerage DECIMAL(15,2);
                        BEGIN TRY
                            BEGIN TRANSACTION;
                            SELECT @DealTotalBrokerage = TotalBrokerage
                            FROM dbo.Deals WITH (UPDLOCK, HOLDLOCK) WHERE DealId = @DealId;
                            DELETE FROM dbo.DealBrokerage WHERE DealId = @DealId;";
            if (rows.Length > 0)
            {
                sql += @"
                            INSERT INTO dbo.DealBrokerage
                                (DealId, BrokerId, ChainSide, CommissionType, CommissionValue, CommissionAmount)
                            VALUES " + rows + ";";
            }
            sql += @"
                            IF @DealTotalBrokerage IS NOT NULL
                                UPDATE dbo.Deals
                                SET CompanyCommission = CASE
                                    WHEN @DealTotalBrokerage - @TotalBrokerCut > 0
                                    THEN @DealTotalBrokerage - @TotalBrokerCut ELSE 0 END
                                WHERE DealId = @DealId;
                            COMMIT TRANSACTION;
                        END TRY
                        BEGIN CATCH
                            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                            THROW;
                        END CATCH;";

            await conn.ExecuteAsync(sql, parameters);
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
