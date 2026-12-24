using ClosedXML.Excel;
using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class ReportController : Controller
    {
        private readonly DbContext _db;
        public ReportController(DbContext db) => _db = db;

        public IActionResult Index() => View();

        public async Task<IActionResult> CustomerRequirements(string? location, string? budgetMin, string? budgetMax)
        {
            var warnings = new List<string>();
            var budgetMinValue = PriceParser.Parse(budgetMin, "Budget Min", warnings, 9_999_999_999_999.99m);
            var budgetMaxValue = PriceParser.Parse(budgetMax, "Budget Max", warnings, 9_999_999_999_999.99m);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            using var conn = _db.CreateConnection();
            var data = await conn.QueryAsync(
                @"SELECT c.FullName AS CustomerName, c.Mobile, c.CustomerType,
                         cr.Location, cr.PropertyType, cr.BHK, cr.BudgetMin, cr.BudgetMax,
                         cr.BudgetMinText, cr.BudgetMaxText, cr.AreaMin, cr.AreaMax, cr.Furnishing, cr.Status, cr.CreatedAt
                  FROM CustomerRequirements cr
                  INNER JOIN Customers c ON cr.CustomerId = c.CustomerId
                  WHERE (@Location IS NULL OR cr.Location LIKE '%' + @Location + '%')
                  AND (@BudgetMin IS NULL OR cr.BudgetMax >= @BudgetMin)
                  AND (@BudgetMax IS NULL OR cr.BudgetMin <= @BudgetMax)
                  ORDER BY cr.CreatedAt DESC",
                new { Location = location, BudgetMin = budgetMinValue, BudgetMax = budgetMaxValue });
            ViewBag.Location = location; ViewBag.BudgetMin = budgetMin; ViewBag.BudgetMax = budgetMax;
            return View(data.ToList());
        }

        public async Task<IActionResult> BrokerDeals(int? brokerId, DateTime? dateFrom, DateTime? dateTo)
        {
            using var conn = _db.CreateConnection();
            var data = await conn.QueryAsync("sp_ReportBrokerDeals",
                new { BrokerId = brokerId, DateFrom = dateFrom, DateTo = dateTo },
                commandType: System.Data.CommandType.StoredProcedure);
            var brokers = await conn.QueryAsync("SELECT BrokerId, Name FROM Brokers WHERE Status='Active' ORDER BY Name");
            ViewBag.Brokers = brokers.ToList();
            ViewBag.BrokerId = brokerId; ViewBag.DateFrom = dateFrom; ViewBag.DateTo = dateTo;
            return View(data.ToList());
        }

        public async Task<IActionResult> PendingBrokerage()
        {
            using var conn = _db.CreateConnection();
            var data = await conn.QueryAsync("sp_ReportPendingBrokerage",
                commandType: System.Data.CommandType.StoredProcedure);
            return View(data.ToList());
        }

        public async Task<IActionResult> CompanyEarnings(DateTime? dateFrom, DateTime? dateTo)
        {
            using var conn = _db.CreateConnection();
            var data = await conn.QueryAsync("sp_ReportCompanyEarnings",
                new { DateFrom = dateFrom, DateTo = dateTo },
                commandType: System.Data.CommandType.StoredProcedure);
            ViewBag.DateFrom = dateFrom; ViewBag.DateTo = dateTo;

            decimal totalEarnings = 0;
            var list = data.ToList();
            foreach (var row in list) totalEarnings += (decimal)(row.CompanyCommission ?? 0);
            ViewBag.TotalEarnings = totalEarnings;
            return View(list);
        }

        public async Task<IActionResult> AvailableProperties()
        {
            using var conn = _db.CreateConnection();
            var data = await conn.QueryAsync(
                @"SELECT p.PropertyCode, p.Location, p.PropertyType, p.BHK, p.CarpetArea,
                         p.ExpectedPrice, p.ExpectedPriceText, p.Facing, p.Floor, p.Furnishing, p.Availability, p.DateAdded
                  FROM Properties p WHERE p.IsApproved = 1
                  ORDER BY p.Availability, p.DateAdded DESC");
            return View(data.ToList());
        }

        public async Task<IActionResult> LeadConversion()
        {
            using var conn = _db.CreateConnection();
            var data = await conn.QueryAsync(
                @"SELECT
                    LeadSource,
                    COUNT(*) AS TotalLeads,
                    SUM(CASE WHEN Status = 'Closed' THEN 1 ELSE 0 END) AS ClosedDeals,
                    SUM(CASE WHEN Status = 'Hot' THEN 1 ELSE 0 END) AS HotLeads,
                    CAST(SUM(CASE WHEN Status='Closed' THEN 1.0 ELSE 0 END) / COUNT(*) * 100 AS DECIMAL(5,1)) AS ConversionRate
                  FROM Customers
                  GROUP BY LeadSource
                  ORDER BY TotalLeads DESC");
            return View(data.ToList());
        }

        // Export to Excel
        public async Task<IActionResult> ExportExcel(string reportType)
        {
            using var conn = _db.CreateConnection();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Report");
            int row = 1;

            switch (reportType)
            {
                case "earnings":
                    var earnings = await conn.QueryAsync("sp_ReportCompanyEarnings", new { DateFrom = (DateTime?)null, DateTo = (DateTime?)null }, commandType: System.Data.CommandType.StoredProcedure);
                    ws.Cell(row, 1).Value = "Deal Code"; ws.Cell(row, 2).Value = "Date"; ws.Cell(row, 3).Value = "Amount";
                    ws.Cell(row, 4).Value = "Brokerage"; ws.Cell(row, 5).Value = "Company Commission"; row++;
                    foreach (var e in earnings)
                    {
                        ws.Cell(row, 1).Value = (string)e.DealCode;
                        ws.Cell(row, 2).Value = e.DealDate.ToString("dd/MM/yyyy");
                        ws.Cell(row, 3).Value = (decimal)e.DealAmount;
                        ws.Cell(row, 4).Value = (decimal)e.TotalBrokerage;
                        ws.Cell(row, 5).Value = (decimal)e.CompanyCommission;
                        row++;
                    }
                    break;

                case "pending":
                    var pending = await conn.QueryAsync("sp_ReportPendingBrokerage", commandType: System.Data.CommandType.StoredProcedure);
                    ws.Cell(row, 1).Value = "Broker"; ws.Cell(row, 2).Value = "Mobile"; ws.Cell(row, 3).Value = "Total Commission";
                    ws.Cell(row, 4).Value = "Paid"; ws.Cell(row, 5).Value = "Pending"; row++;
                    foreach (var p in pending)
                    {
                        ws.Cell(row, 1).Value = (string)p.BrokerName;
                        ws.Cell(row, 2).Value = (string)p.Mobile;
                        ws.Cell(row, 3).Value = (decimal)p.TotalCommission;
                        ws.Cell(row, 4).Value = (decimal)p.TotalPaid;
                        ws.Cell(row, 5).Value = (decimal)p.TotalPending;
                        row++;
                    }
                    break;
            }

            ws.Columns().AdjustToContents();
            using var stream = new MemoryStream();
            wb.SaveAs(stream);
            return File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"JayMataji_{reportType}_{DateTime.Today:yyyyMMdd}.xlsx");
        }
    }
}
