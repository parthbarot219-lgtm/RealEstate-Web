using Dapper;
using JayMatajiGroups.Data;
using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;
using JayMatajiGroups.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class MatchingController : Controller
    {
        private readonly MatchingService _matchingService;
        private readonly CustomerRepository _customerRepo;
        private readonly PropertyRepository _propertyRepo;
        private readonly DbContext _db;

        public MatchingController(MatchingService matchingService, CustomerRepository customerRepo,
            PropertyRepository propertyRepo, DbContext db)
        {
            _matchingService = matchingService;
            _customerRepo = customerRepo;
            _propertyRepo = propertyRepo;
            _db = db;
        }

        // Show all requirements that can be matched
        public async Task<IActionResult> Index()
        {
            using var conn = _db.CreateConnection();
            var reqs = await conn.QueryAsync<CustomerRequirement>(
                @"SELECT cr.*, c.FullName AS CustomerName, c.Mobile, c.WhatsApp
                  FROM CustomerRequirements cr
                  INNER JOIN Customers c ON cr.CustomerId = c.CustomerId
                  WHERE cr.Status = 'Active'
                  ORDER BY cr.CreatedAt DESC");
            return View(reqs.ToList());
        }

        // Run matching for a specific requirement
        public async Task<IActionResult> Match(int id)
        {
            int requirementId = id;
            using var conn = _db.CreateConnection();
            var req = await conn.QueryFirstOrDefaultAsync<CustomerRequirement>(
                @"SELECT cr.*, c.FullName AS CustomerName, c.Mobile, c.WhatsApp, c.CustomerCode
                  FROM CustomerRequirements cr
                  INNER JOIN Customers c ON cr.CustomerId = c.CustomerId
                  WHERE cr.RequirementId = @RequirementId",
                new { RequirementId = requirementId });
            if (req == null) return NotFound();

            var results = await _matchingService.MatchAsync(req);

            // Save matching history
            foreach (var r in results)
            {
                await conn.ExecuteAsync("sp_SaveMatchingHistory",
                    new
                    {
                        RequirementId = requirementId,
                        PropertyId = r.Property.PropertyId,
                        MatchPercent = r.MatchPercent,
                        MatchReasons = string.Join("; ", r.MatchReasons)
                    }, commandType: System.Data.CommandType.StoredProcedure);
            }

            ViewBag.Requirement = req;
            return View(results);
        }

        // Compare selected properties
        [HttpPost]
        public async Task<IActionResult> Compare([FromBody] List<int> propertyIds)
        {
            var properties = new List<Property>();
            foreach (var id in propertyIds)
            {
                var p = await _propertyRepo.GetByIdAsync(id);
                if (p != null) properties.Add(p);
            }
            return Json(properties);
        }

        // Mark WhatsApp shared
        [HttpPost]
        public async Task<IActionResult> MarkShared(int matchId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_MarkWhatsAppShared",
                new { MatchId = matchId }, commandType: System.Data.CommandType.StoredProcedure);
            return Json(new { success = true });
        }

        // Match history for all requirements
        public async Task<IActionResult> History()
        {
            using var conn = _db.CreateConnection();
            var history = await conn.QueryAsync(
                @"SELECT mh.*, cr.Location, cr.BHK AS ReqBHK, cr.PropertyType AS ReqType,
                         c.FullName AS CustomerName,
                         p.PropertyCode, p.Location AS PropLocation, p.BHK AS PropBHK,
                         p.ExpectedPrice
                  FROM MatchingHistory mh
                  INNER JOIN CustomerRequirements cr ON mh.RequirementId = cr.RequirementId
                  INNER JOIN Customers c ON cr.CustomerId = c.CustomerId
                  INNER JOIN Properties p ON mh.PropertyId = p.PropertyId
                  ORDER BY mh.CreatedAt DESC");
            return View(history.ToList());
        }
    }
}
