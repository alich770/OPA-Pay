using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPA_Pay.Data;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;
using System.Security.Claims;

namespace OPA_Pay.Controllers
{
    [Authorize(Roles = "Agent")]
    public class AgentController : Controller
    {
        private readonly ITransactionRepository _transactions;
        private readonly IAgentProfileRepository _agents;
        private readonly ApplicationDbContext _context;

        public AgentController(
            ITransactionRepository transactions,
            IAgentProfileRepository agents,
            ApplicationDbContext context)
        {
            _transactions = transactions;
            _agents = agents;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var profile = await _agents.GetByUserIdAsync(userId);

            ViewBag.Profile = profile;
            ViewBag.IsApproved = profile?.IsApproved ?? false;

            var mobileTransfers = await _context.Transfers
                .Include(t => t.Beneficiary)
                .Where(t => t.TransferMethod == "Mobile" && t.Status == "Pending Pickup")
                .OrderByDescending(t => t.CreatedAt)
                .Take(10)
                .ToListAsync();

            ViewBag.PendingPickups = mobileTransfers.Count;
            ViewBag.RecentPickups = mobileTransfers;

            var commissionRate = 0.02m;
            ViewBag.TotalCommissions = mobileTransfers.Sum(t => t.Amount * commissionRate);

            return View(profile);
        }

        public async Task<IActionResult> Profile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var profile = await _agents.GetByUserIdAsync(userId);

            if (profile == null)
                return View(new Agent());

            return View(profile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Agent model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var existing = await _agents.GetByUserIdAsync(userId);

            if (existing == null)
            {
                model.UserId = userId;
                model.IsApproved = false;
                await _agents.AddAsync(model);
            }
            else
            {
                existing.OfficeName = model.OfficeName;
                existing.City = model.City;
                existing.Latitude = model.Latitude;
                existing.Longitude = model.Longitude;
                existing.OpeningTime = model.OpeningTime;
                existing.ClosingTime = model.ClosingTime;
            }

            await _agents.SaveAsync();
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleOpen()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var profile = await _agents.GetByUserIdAsync(userId);

            if (profile == null) return NotFound();

            profile.IsOpen = !profile.IsOpen;
            await _agents.UpdateAsync(profile);
            await _agents.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> CashIn()
        {
            var pending = await _context.Transfers
                .Include(t => t.Beneficiary)
                .Include(t => t.Account)
                .Where(t => t.TransferMethod == "Mobile" && t.Status == "Pending Pickup")
                .ToListAsync();

            return View(pending);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompletePickup(int transferId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var profile = await _agents.GetByUserIdAsync(userId);

            if (profile == null || !profile.IsApproved)
            {
                TempData["Error"] = "Your agent profile must be approved first.";
                return RedirectToAction(nameof(CashIn));
            }

            var transfer = await _context.Transfers
                .Include(t => t.Beneficiary)
                .Include(t => t.Account)
                .FirstOrDefaultAsync(t => t.Id == transferId);

            if (transfer == null || transfer.Status != "Pending Pickup")
                return NotFound();

            transfer.Status = "Completed";

            var commission = Math.Round(transfer.Amount * 0.02m, 2);

            await _context.Transactions.AddAsync(new Transaction
            {
                AccountId = transfer.AccountId,
                // The original debit already owns the one-to-one transfer link.
                Amount = commission,
                Type = $"Agent Commission ({transfer.Reference})",
                CreatedAt = DateTime.Now
            });

            await _context.Notifications.AddAsync(new Notification
            {
                UserId = transfer.Account.UserId,
                Title = "Pickup Completed",
                Message = $"Transfer {transfer.Reference} was collected at {profile.OfficeName}.",
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cash-out completed.";
            return RedirectToAction(nameof(CashIn));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CashOut(int accountId, decimal amount)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var profile = await _agents.GetByUserIdAsync(userId);

            if (profile == null || !profile.IsApproved)
            {
                TempData["Error"] = "Your agent profile must be approved first.";
                return RedirectToAction(nameof(Index));
            }

            var account = await _context.Accounts.FindAsync(accountId);
            if (account == null || account.Balance < amount)
            {
                TempData["Error"] = "Invalid account or insufficient balance.";
                return RedirectToAction(nameof(Index));
            }

            account.Balance -= amount;

            await _context.Transactions.AddAsync(new Transaction
            {
                AccountId = accountId,
                Amount = amount,
                Type = "Agent Cash-Out",
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Cash-out of {amount:N2} processed.";
            return RedirectToAction(nameof(Index));
        }
    }
}
