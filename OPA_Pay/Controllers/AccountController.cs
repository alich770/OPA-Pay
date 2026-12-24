using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPA_Pay.Helpers;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;
using System.Security.Claims;

namespace OPA_Pay.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly IAccountRepository _repo;

        public AccountController(IAccountRepository repo)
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
            var item = await GetOwnedAccountAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromForm] int currencyId)
        {
            if (currencyId is < 1 or > 3)
                return BadRequest("Choose USD, EUR or LBP.");

            await _repo.AddAsync(new Account
            {
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
                CurrencyId = currencyId,
                AccountNumber = SerialNumberGenerator.AccountNumber(),
                Balance = 0m
            });
            await _repo.SaveAsync();

            TempData["Success"] = "Account created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await GetOwnedAccountAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Account model)
        {
            var existing = await GetOwnedAccountAsync(model.Id);
            if (existing == null) return NotFound();

            if (!ModelState.IsValid)
                return View(model);

            model.UserId = existing.UserId;
            model.AccountNumber = existing.AccountNumber;
            model.Balance = existing.Balance;

            await _repo.UpdateAsync(model);
            await _repo.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await GetOwnedAccountAsync(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await GetOwnedAccountAsync(id);
            if (item == null) return NotFound();

            await _repo.DeleteAsync(id);
            await _repo.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task<Account?> GetOwnedAccountAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var item = await _repo.GetByIdAsync(id);
            return item != null && item.UserId == userId ? item : null;
        }
    }
}
