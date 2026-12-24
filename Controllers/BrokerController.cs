using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class BrokerController : Controller
    {
        private readonly BrokerRepository _brokerRepo;
        public BrokerController(BrokerRepository brokerRepo) => _brokerRepo = brokerRepo;

        public async Task<IActionResult> Index(string? search, string? status, string? brokerType)
        {
            var brokers = await _brokerRepo.GetAllAsync(search, status, brokerType);
            ViewBag.Search = search;
            return View(brokers);
        }

        public async Task<IActionResult> Details(int id)
        {
            var broker = await _brokerRepo.GetByIdAsync(id);
            if (broker == null) return NotFound();
            return View(broker);
        }

        public IActionResult Create() => View(new Broker());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Broker model)
        {
            if (!ModelState.IsValid) return View(model);
            var id = await _brokerRepo.InsertAsync(model);
            TempData["Success"] = "Broker added!";
            return RedirectToAction("Details", new { id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var broker = await _brokerRepo.GetByIdAsync(id);
            if (broker == null) return NotFound();
            return View(broker);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Broker model)
        {
            if (!ModelState.IsValid) return View(model);
            await _brokerRepo.UpdateAsync(model);
            TempData["Success"] = "Broker updated!";
            return RedirectToAction("Details", new { id = model.BrokerId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _brokerRepo.DeleteAsync(id);
            TempData["Success"] = "Broker deleted.";
            return RedirectToAction("Index");
        }

        // AJAX: Return active brokers as JSON (for chain selectors)
        [HttpGet]
        public async Task<IActionResult> GetActive()
        {
            var brokers = await _brokerRepo.GetActiveAsync();
            return Json(brokers.Select(b => new { b.BrokerId, b.Name, b.Mobile, b.BrokerCode, b.CommissionType, b.CommissionValue }));
        }
    }
}
