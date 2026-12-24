using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly DbContext _db;
        public DashboardController(DbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            using var conn = _db.CreateConnection();
            var stats = await conn.QueryFirstOrDefaultAsync<DashboardStats>(
                "sp_GetDashboardStats", commandType: System.Data.CommandType.StoredProcedure);
            var activity = await conn.QueryAsync<ActivityLog>(
                "sp_GetRecentActivity", new { TopN = 15 }, commandType: System.Data.CommandType.StoredProcedure);
            ViewBag.Activity = activity.ToList();
            return View(stats ?? new DashboardStats());
        }
    }
}
