using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class FollowUpController : Controller
    {
        private readonly FollowUpRepository _followUpRepo;
        private readonly CustomerRepository _customerRepo;

        public FollowUpController(FollowUpRepository followUpRepo, CustomerRepository customerRepo)
        {
            _followUpRepo = followUpRepo;
            _customerRepo = customerRepo;
        }

        public async Task<IActionResult> Index(string filter = "Today")
        {
            var followUps = await _followUpRepo.GetAsync(filter);
            ViewBag.Filter = filter;
            return View(followUps.ToList());
        }

        public async Task<IActionResult> Create(int customerId)
        {
            var customer = await _customerRepo.GetByIdAsync(customerId);
            if (customer == null) return NotFound();
            ViewBag.Customer = customer;
            return View(new FollowUp
            {
                CustomerId = customerId,
                FollowUpDate = DateTime.Today
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FollowUp model)
        {
            await _followUpRepo.InsertAsync(model);
            TempData["Success"] = "Follow-up scheduled!";
            return RedirectToAction("Details", "Customer", new { id = model.CustomerId });
        }

        [HttpPost]
        public async Task<IActionResult> Complete(int followUpId, string callNotes, DateTime? nextFollowUpDate)
        {
            await _followUpRepo.UpdateStatusAsync(followUpId, "Completed", callNotes, nextFollowUpDate);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> Reschedule(int followUpId, DateTime newDate)
        {
            await _followUpRepo.UpdateStatusAsync(followUpId, "Rescheduled", null, newDate);
            return Json(new { success = true });
        }
    }
}
