using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OPA_Pay.Repositories.Interfaces;
using OPA_Pay.Services;
using OPA_Pay.ViewModels;
using System.Security.Claims;

namespace OPA_Pay.Controllers
{
    [Authorize]
    public class TransferController : Controller
    {
        private readonly ITransferRepository _repo;
        private readonly IAccountRepository _accounts;
        private readonly IBeneficiaryRepository _beneficiaries;
        private readonly ITransferService _transferService;

        public TransferController(
            ITransferRepository repo,
            IAccountRepository accounts,
            IBeneficiaryRepository beneficiaries,
            ITransferService transferService)
        {
            _repo = repo;
            _accounts = accounts;
            _beneficiaries = beneficiaries;
            _transferService = transferService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            return View(await _repo.GetByUserIdAsync(userId));
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var item = await _repo.GetByIdAsync(id);

            if (item == null || item.Account.UserId != userId)
                return NotFound();

            return View(item);
        }

        public async Task<IActionResult> Create()
        {
            await LoadTransferFormDataAsync();
            return View(new TransferCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TransferCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadTransferFormDataAsync();
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _transferService.ExecuteTransferAsync(
                model.AccountId, model.BeneficiaryId, model.Amount, userId);

            if (!result.Success)
            {
                ModelState.AddModelError("", result.ErrorMessage ?? "Transfer failed.");
                await LoadTransferFormDataAsync();
                return View(model);
            }

            TempData["Success"] = "Transfer completed successfully.";
            return RedirectToAction(nameof(Details), new { id = result.TransferId });
        }

        public async Task<IActionResult> Mobile()
        {
            await LoadAccountSelectListAsync();
            return View(new MobileTransferViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Mobile(MobileTransferViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadAccountSelectListAsync();
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var result = await _transferService.ExecuteMobileTransferAsync(
                model.AccountId, model.RecipientName, model.MobileNumber, model.Amount, userId);

            if (!result.Success)
            {
                ModelState.AddModelError("", result.ErrorMessage ?? "Transfer failed.");
                await LoadAccountSelectListAsync();
                return View(model);
            }

            TempData["Success"] = "Mobile transfer initiated. Recipient can pick up at any agent.";
            return RedirectToAction(nameof(Details), new { id = result.TransferId });
        }

        private async Task LoadTransferFormDataAsync()
        {
            await LoadAccountSelectListAsync();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var beneficiaries = await _beneficiaries.GetByUserIdAsync(userId);

            ViewBag.Beneficiaries = new SelectList(beneficiaries, "Id", "FullName");
        }

        private async Task LoadAccountSelectListAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var accounts = await _accounts.GetByUserIdAsync(userId);

            ViewBag.Accounts = new SelectList(
                accounts.Select(a => new
                {
                    a.Id,
                    Label = $"{a.AccountNumber} — {a.Currency?.Code} {a.Balance:N2}"
                }),
                "Id", "Label");
        }
    }
}
