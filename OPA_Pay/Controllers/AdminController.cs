using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPA_Pay.Repositories.Interfaces;

namespace OPA_Pay.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAccountRepository _accounts;
        private readonly ITransferRepository _transfers;
        private readonly ITransactionRepository _transactions;
        private readonly IAgentProfileRepository _agents;
        private readonly IReviewRepository _reviews;

        public AdminController(
            IAccountRepository accounts,
            ITransferRepository transfers,
            ITransactionRepository transactions,
            IAgentProfileRepository agents,
            IReviewRepository reviews)
        {
            _accounts = accounts;
            _transfers = transfers;
            _transactions = transactions;
            _agents = agents;
            _reviews = reviews;
        }

        public async Task<IActionResult> Index()
        {
            var accounts = await _accounts.GetAllAsync();
            var transfers = await _transfers.GetAllAsync();
            var transactions = await _transactions.GetAllAsync();
            var agents = await _agents.GetAllAsync();
            var reviews = await _reviews.GetAllAsync();

            ViewBag.TotalAccounts = accounts.Count();
            ViewBag.TotalTransfers = transfers.Count();
            ViewBag.TotalTransactions = transactions.Count();
            ViewBag.PendingAgents = agents.Count(a => !a.IsApproved);
            ViewBag.AverageRating = reviews.Any() ? reviews.Average(r => r.Rating).ToString("N1") : "N/A";
            ViewBag.TotalTransferVolume = transfers.Sum(t => t.Amount);
            ViewBag.LatestTransactions = transactions.OrderByDescending(x => x.CreatedAt).Take(10).ToList();

            return View();
        }

        public async Task<IActionResult> Agents()
        {
            return View(await _agents.GetAllAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAgent(int id)
        {
            var agent = await _agents.GetByIdAsync(id);
            if (agent == null) return NotFound();

            agent.IsApproved = true;
            await _agents.UpdateAsync(agent);
            await _agents.SaveAsync();

            TempData["Success"] = $"Agent {agent.OfficeName} approved.";
            return RedirectToAction(nameof(Agents));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectAgent(int id)
        {
            var agent = await _agents.GetByIdAsync(id);
            if (agent == null) return NotFound();

            agent.IsApproved = false;
            await _agents.UpdateAsync(agent);
            await _agents.SaveAsync();

            TempData["Success"] = $"Agent {agent.OfficeName} rejected.";
            return RedirectToAction(nameof(Agents));
        }
    }
}
