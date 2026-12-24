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
    public class DealController : Controller
    {
        private readonly DealRepository _dealRepo;
        private readonly CustomerRepository _customerRepo;
        private readonly PropertyRepository _propertyRepo;
        private readonly BrokerRepository _brokerRepo;
        private readonly BrokerageCalculatorService _calcService;
        private readonly DbContext _db;

        public DealController(DealRepository dealRepo, CustomerRepository customerRepo,
            PropertyRepository propertyRepo, BrokerRepository brokerRepo,
            BrokerageCalculatorService calcService, DbContext db)
        {
            _dealRepo = dealRepo;
            _customerRepo = customerRepo;
            _propertyRepo = propertyRepo;
            _brokerRepo = brokerRepo;
            _calcService = calcService;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var deals = await _dealRepo.GetAllAsync();
            return View(deals.ToList());
        }

        public async Task<IActionResult> Details(int id)
        {
            var (deal, brokerages) = await _dealRepo.GetByIdAsync(id);
            if (deal == null) return NotFound();
            var payments = await _dealRepo.GetPaymentsByDealAsync(id);
            ViewBag.Brokerages = brokerages.ToList();
            ViewBag.Payments = payments.ToList();
            return View(deal);
        }

        // Create deal - step 1: pick customer + property
        public async Task<IActionResult> Create(int? customerId, int? propertyId)
        {
            var customers = await _customerRepo.GetAllAsync(status: "Hot");
            var properties = await _propertyRepo.GetAllAsync(availability: "Available");
            ViewBag.Customers = customers;
            ViewBag.Properties = properties;
            ViewBag.SelectedCustomerId = customerId;
            ViewBag.SelectedPropertyId = propertyId;
            return View(new Deal
            {
                CustomerId = customerId ?? 0,
                PropertyId = propertyId ?? 0,
                DealDate = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Deal model)
        {
            if (model.CustomerId == 0 || model.PropertyId == 0)
            {
                TempData["Error"] = "Please select customer and property.";
                return RedirectToAction("Create");
            }

            model.TotalBrokerage = Math.Round(model.DealAmount * model.BrokeragePercent / 100, 2);
            if (model.WhoPaysBrokerage == "Buyer") model.BuyerBrokerageAmt = model.TotalBrokerage;
            else if (model.WhoPaysBrokerage == "Seller") model.SellerBrokerageAmt = model.TotalBrokerage;
            else { model.BuyerBrokerageAmt = Math.Round(model.TotalBrokerage / 2, 2); model.SellerBrokerageAmt = model.TotalBrokerage - model.BuyerBrokerageAmt; }

            var id = await _dealRepo.InsertAsync(model);
            TempData["Success"] = "Deal created! Now set up brokerage distribution.";
            return RedirectToAction("Brokerage", new { dealId = id });
        }

        // Brokerage setup
        public async Task<IActionResult> Brokerage(int dealId)
        {
            var (deal, existing) = await _dealRepo.GetByIdAsync(dealId);
            if (deal == null) return NotFound();

            var customerChain = await _customerRepo.GetBrokerChainAsync(deal.CustomerId);
            var propertyChain = await _propertyRepo.GetBrokerChainAsync(deal.PropertyId);
            var brokers = await _brokerRepo.GetActiveAsync();

            ViewBag.CustomerChain = customerChain.ToList();
            ViewBag.PropertyChain = propertyChain.ToList();
            ViewBag.Brokers = brokers;
            ViewBag.ExistingBrokerages = existing.ToList();
            return View(deal);
        }

        [HttpPost]
        public async Task<IActionResult> SaveBrokerage(int dealId, [FromBody] List<DealBrokerage> brokerages)
        {
            // Delete existing and re-insert
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("DELETE FROM DealBrokerage WHERE DealId = @DealId", new { DealId = dealId });

            decimal totalBrokerCut = 0;
            foreach (var b in brokerages)
            {
                b.DealId = dealId;
                await _dealRepo.AddBrokerageAsync(b);
                totalBrokerCut += b.CommissionAmount;
            }

            var (deal, _) = await _dealRepo.GetByIdAsync(dealId);
            if (deal != null)
            {
                decimal companyComm = Math.Max(0, deal.TotalBrokerage - totalBrokerCut);
                await conn.ExecuteAsync("UPDATE Deals SET CompanyCommission = @CompanyCommission WHERE DealId = @DealId",
                    new { CompanyCommission = companyComm, DealId = dealId });
            }

            return Json(new { success = true });
        }

        // Record payment to broker
        [HttpPost]
        public async Task<IActionResult> RecordPayment([FromBody] BrokerPayment payment)
        {
            await _dealRepo.RecordPaymentAsync(payment);
            return Json(new { success = true });
        }

        // AJAX: Calculate brokerage preview
        [HttpPost]
        public IActionResult Calculate([FromBody] BrokerageCalcRequest req)
        {
            var customerBrokers = req.CustomerBrokers
                .Select(b => (b.BrokerId, b.BrokerName, "Customer", b.CommissionType, b.CommissionValue))
                .ToList();
            var propertyBrokers = req.PropertyBrokers
                .Select(b => (b.BrokerId, b.BrokerName, "Property", b.CommissionType, b.CommissionValue))
                .ToList();

            var calc = _calcService.Calculate(req.DealAmount, req.BrokeragePercent,
                req.WhoPaysBrokerage, customerBrokers, propertyBrokers);
            return Json(calc);
        }
    }

    public class BrokerageCalcRequest
    {
        public decimal DealAmount { get; set; }
        public decimal BrokeragePercent { get; set; }
        public string WhoPaysBrokerage { get; set; } = "Buyer";
        public List<BrokerCommission> CustomerBrokers { get; set; } = new();
        public List<BrokerCommission> PropertyBrokers { get; set; } = new();
    }
}
