using Dapper;
using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;
using JayMatajiGroups.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class CustomerController : Controller
    {
        private readonly CustomerRepository _customerRepo;
        private readonly BrokerRepository _brokerRepo;
        private readonly FollowUpRepository _followUpRepo;

        public CustomerController(CustomerRepository customerRepo, BrokerRepository brokerRepo, FollowUpRepository followUpRepo)
        {
            _customerRepo = customerRepo;
            _brokerRepo = brokerRepo;
            _followUpRepo = followUpRepo;
        }

        public async Task<IActionResult> Index(string? search, string? type, string? status, string? leadSource)
        {
            var customers = await _customerRepo.GetAllAsync(search, type, status, leadSource);
            ViewBag.Search = search;
            ViewBag.Type = type;
            ViewBag.Status = status;
            ViewBag.LeadSource = leadSource;
            return View(customers);
        }

        public async Task<IActionResult> Details(int id)
        {
            var customer = await _customerRepo.GetByIdAsync(id);
            if (customer == null) return NotFound();
            var followUps = await _followUpRepo.GetByCustomerAsync(id);
            var chain = await _customerRepo.GetBrokerChainAsync(id);
            ViewBag.FollowUps = followUps.ToList();
            ViewBag.BrokerChain = chain.ToList();
            return View(customer);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
            return View(new Customer());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer model)
        {
            var warnings = ParseBudgetFields(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            if (!ModelState.IsValid)
            {
                ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
                return View(model);
            }
            var id = await _customerRepo.InsertAsync(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            TempData["Success"] = "Customer added successfully!";
            return RedirectToAction("Details", new { id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var customer = await _customerRepo.GetByIdAsync(id);
            if (customer == null) return NotFound();
            ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer model)
        {
            var warnings = ParseBudgetFields(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            if (!ModelState.IsValid)
            {
                ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
                return View(model);
            }
            await _customerRepo.UpdateAsync(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            TempData["Success"] = "Customer updated successfully!";
            return RedirectToAction("Details", new { id = model.CustomerId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _customerRepo.DeleteAsync(id);
            TempData["Success"] = "Customer deleted.";
            return RedirectToAction("Index");
        }

        // Broker Chain Management
        [HttpGet]
        public async Task<IActionResult> BrokerChain(int customerId)
        {
            var customer = await _customerRepo.GetByIdAsync(customerId);
            if (customer == null) return NotFound();
            var chain = await _customerRepo.GetBrokerChainAsync(customerId);
            var brokers = await _brokerRepo.GetActiveAsync();
            ViewBag.Customer = customer;
            ViewBag.Brokers = brokers;
            return View(chain.ToList());
        }

        [HttpPost]
        public async Task<IActionResult> SaveBrokerChain(int customerId, [FromBody] List<CustomerBrokerChain> chain)
        {
            await _customerRepo.SaveBrokerChainAsync(customerId, chain);
            return Json(new { success = true });
        }

        // AJAX: Get customer requirements for dropdown
        [HttpGet]
        public async Task<IActionResult> GetRequirements(int customerId)
        {
            using var conn = _db.CreateConnection();
            var reqs = await conn.QueryAsync(
                "SELECT RequirementId, Location, BHK, PropertyType, BudgetMin, BudgetMax, BudgetMinText, BudgetMaxText FROM CustomerRequirements WHERE CustomerId = @CustomerId AND Status = 'Active'",
                new { CustomerId = customerId });
            return Json(reqs);
        }

        private static List<string> ParseBudgetFields(Customer model)
        {
            var warnings = new List<string>();
            model.BudgetMin = PriceParser.Parse(model.BudgetMinText, "Budget Min", warnings, 9_999_999_999_999.99m);
            model.BudgetMax = PriceParser.Parse(model.BudgetMaxText, "Budget Max", warnings, 9_999_999_999_999.99m);
            return warnings;
        }

        private Data.DbContext _db => HttpContext.RequestServices.GetRequiredService<Data.DbContext>();
    }
}
