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
    public class RequirementController : Controller
    {
        private readonly DbContext _db;
        private readonly CustomerRepository _customerRepo;

        public RequirementController(DbContext db, CustomerRepository customerRepo)
        {
            _db = db;
            _customerRepo = customerRepo;
        }

        // ----------------------------------------------------------------
        // GET /Requirement  — all requirements across all customers
        // This fixes the 404 when clicking "Requirements" in the sidebar.
        // ----------------------------------------------------------------
        public async Task<IActionResult> Index(string? search, string? status, string? propertyType)
        {
            using var conn = _db.CreateConnection();
            var reqs = await conn.QueryAsync<CustomerRequirement>(
                @"SELECT cr.*, c.FullName AS CustomerName
                  FROM CustomerRequirements cr
                  INNER JOIN Customers c ON cr.CustomerId = c.CustomerId
                  WHERE (@Search IS NULL OR c.FullName LIKE '%' + @Search + '%'
                         OR cr.Location LIKE '%' + @Search + '%')
                    AND (@Status IS NULL OR cr.Status = @Status)
                    AND (@PropertyType IS NULL OR cr.PropertyType = @PropertyType)
                  ORDER BY cr.CreatedAt DESC",
                new { Search = search, Status = status, PropertyType = propertyType });

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.PropertyType = propertyType;
            return View(reqs.ToList());
        }

        // GET /Requirement/ByCustomer/{id}
        public async Task<IActionResult> ByCustomer(int id)
        {
            int customerId = id;
            var customer = await _customerRepo.GetByIdAsync(customerId);
            if (customer == null) return NotFound();

            using var conn = _db.CreateConnection();
            var reqs = await conn.QueryAsync<CustomerRequirement>(
                "sp_GetRequirementsByCustomer",
                new { CustomerId = customerId },
                commandType: System.Data.CommandType.StoredProcedure);

            ViewBag.Customer = customer;
            return View("ByCustomer", reqs.ToList());
        }

        // ----------------------------------------------------------------
        // Create
        // ----------------------------------------------------------------
        public async Task<IActionResult> Create(int customerId)
        {
            var customer = await _customerRepo.GetByIdAsync(customerId);
            if (customer == null) return NotFound();
            ViewBag.Customer = customer;
            return View(new CustomerRequirement { CustomerId = customerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustomerRequirement model)
        {
            var warnings = ParseBudgetFields(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            if (!ModelState.IsValid)
            {
                ViewBag.Customer = await _customerRepo.GetByIdAsync(model.CustomerId);
                return View(model);
            }
            using var conn = _db.CreateConnection();
            var requirementId = await conn.QuerySingleAsync<int>(
                @"SET NOCOUNT ON;
                  DECLARE @NewRequirement TABLE (NewRequirementId INT);
                  BEGIN TRY
                      BEGIN TRANSACTION;
                      INSERT INTO @NewRequirement (NewRequirementId)
                      EXEC dbo.sp_InsertRequirement
                          @CustomerId, @Location, @PropertyType, @BudgetMin, @BudgetMax,
                          @AreaMin, @AreaMax, @BHK, @Facing, @FloorPreference, @Furnishing, @OtherRequirements;
                      DECLARE @RequirementId INT = (SELECT NewRequirementId FROM @NewRequirement);
                      UPDATE dbo.CustomerRequirements
                      SET BudgetMinText = @BudgetMinText, BudgetMaxText = @BudgetMaxText
                      WHERE RequirementId = @RequirementId;
                      COMMIT TRANSACTION;
                      SELECT @RequirementId;
                  END TRY
                  BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                  END CATCH;",
                new
                {
                    model.CustomerId, model.Location, model.PropertyType,
                    model.BudgetMin, model.BudgetMax, model.AreaMin, model.AreaMax,
                    model.BHK, model.Facing, model.FloorPreference, model.Furnishing,
                    model.OtherRequirements, model.BudgetMinText, model.BudgetMaxText
                });
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            TempData["Success"] = "Requirement added!";
            return RedirectToAction("ByCustomer", new { customerId = model.CustomerId });
        }

        // ----------------------------------------------------------------
        // Edit
        // ----------------------------------------------------------------
        public async Task<IActionResult> Edit(int id)
        {
            using var conn = _db.CreateConnection();
            var req = await conn.QueryFirstOrDefaultAsync<CustomerRequirement>(
                "SELECT * FROM CustomerRequirements WHERE RequirementId = @RequirementId",
                new { RequirementId = id });
            if (req == null) return NotFound();
            ViewBag.Customer = await _customerRepo.GetByIdAsync(req.CustomerId);
            return View(req);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CustomerRequirement model)
        {
            var warnings = ParseBudgetFields(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            if (!ModelState.IsValid)
            {
                ViewBag.Customer = await _customerRepo.GetByIdAsync(model.CustomerId);
                return View(model);
            }
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                @"SET NOCOUNT ON;
                  BEGIN TRY
                      BEGIN TRANSACTION;
                      EXEC dbo.sp_UpdateRequirement
                          @RequirementId, @Location, @PropertyType, @BudgetMin, @BudgetMax,
                          @AreaMin, @AreaMax, @BHK, @Facing, @FloorPreference, @Furnishing,
                          @OtherRequirements, @Status;
                      UPDATE dbo.CustomerRequirements
                      SET BudgetMinText = @BudgetMinText, BudgetMaxText = @BudgetMaxText
                      WHERE RequirementId = @RequirementId;
                      COMMIT TRANSACTION;
                  END TRY
                  BEGIN CATCH
                      IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                      THROW;
                  END CATCH;",
                new
                {
                    model.RequirementId, model.Location, model.PropertyType,
                    model.BudgetMin, model.BudgetMax, model.AreaMin, model.AreaMax,
                    model.BHK, model.Facing, model.FloorPreference, model.Furnishing,
                    model.OtherRequirements, model.Status, model.BudgetMinText, model.BudgetMaxText
                });
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            TempData["Success"] = "Requirement updated!";
            return RedirectToAction("ByCustomer", new { customerId = model.CustomerId });
        }

        private static List<string> ParseBudgetFields(CustomerRequirement model)
        {
            var warnings = new List<string>();
            model.BudgetMin = PriceParser.Parse(model.BudgetMinText, "Budget Min", warnings, 9_999_999_999_999.99m);
            model.BudgetMax = PriceParser.Parse(model.BudgetMaxText, "Budget Max", warnings, 9_999_999_999_999.99m);
            return warnings;
        }

        // ----------------------------------------------------------------
        // Delete
        // ----------------------------------------------------------------
        [HttpPost]
        public async Task<IActionResult> Delete(int id, int customerId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("sp_DeleteRequirement", new { RequirementId = id },
                commandType: System.Data.CommandType.StoredProcedure);
            TempData["Success"] = "Requirement deleted.";
            return RedirectToAction("ByCustomer", new { customerId });
        }
    }
}
