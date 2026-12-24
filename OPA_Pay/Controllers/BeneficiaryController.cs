using OPA_Pay.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPA_Pay.Repositories.Interfaces;
using System.Security.Claims;

namespace OPA_Pay.Controllers
{
    [Authorize]
    public class BeneficiaryController : Controller
    {
        private readonly IBeneficiaryRepository _repo;

        public BeneficiaryController(IBeneficiaryRepository repo)
        {
            _repo = repo;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            return View(await _repo.GetByUserIdAsync(userId));
        }

        public async Task<IActionResult> Details(int id)
        {
            var item = await GetOwnedBeneficiaryAsync(id);
            return item == null ? NotFound() : View(item);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BeneficiaryForm model)
        {
            if (!ModelState.IsValid) return View(model);

            var beneficiary = new Models.Beneficiary { UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)! };
            model.ApplyTo(beneficiary);
            await _repo.AddAsync(beneficiary);
            await _repo.SaveAsync();

            TempData["Success"] = "Beneficiary saved successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var item = await GetOwnedBeneficiaryAsync(id);
            return item == null ? NotFound() : View(BeneficiaryForm.From(item));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BeneficiaryForm model)
        {
            if (!ModelState.IsValid) return View(model);

            var existing = await GetOwnedBeneficiaryAsync(model.Id);
            if (existing == null) return NotFound();

            model.ApplyTo(existing);
            await _repo.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var item = await GetOwnedBeneficiaryAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await GetOwnedBeneficiaryAsync(id);
            if (item == null) return NotFound();

            await _repo.DeleteAsync(id);
            await _repo.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task<Models.Beneficiary?> GetOwnedBeneficiaryAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var item = await _repo.GetByIdAsync(id);
            return item != null && item.UserId == userId ? item : null;
        }
    }
}
