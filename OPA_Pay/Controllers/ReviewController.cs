using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;
using System.Security.Claims;

namespace OPA_Pay.Controllers
{
    [Authorize]
    public class ReviewController : Controller
    {
        private readonly IReviewRepository _reviews;
        private readonly IAgentProfileRepository _agents;

        public ReviewController(IReviewRepository reviews, IAgentProfileRepository agents)
        {
            _reviews = reviews;
            _agents = agents;
        }

        public async Task<IActionResult> Index()
        {
            var approvedAgents = (await _agents.GetAllAsync())
                .Where(a => a.IsApproved)
                .ToList();

            return View(approvedAgents);
        }

        public async Task<IActionResult> Create(int agentId)
        {
            var agent = await _agents.GetByIdAsync(agentId);
            if (agent == null || !agent.IsApproved) return NotFound();

            ViewBag.AgentName = agent.OfficeName;
            return View(new Review { AgentProfileId = agentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Review model)
        {
            if (!ModelState.IsValid)
            {
                var agent = await _agents.GetByIdAsync(model.AgentProfileId);
                ViewBag.AgentName = agent?.OfficeName;
                return View(model);
            }

            model.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            await _reviews.AddAsync(model);
            await _reviews.SaveAsync();

            TempData["Success"] = "Thank you for your review!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> AgentReviews(int id)
        {
            var agent = await _agents.GetByIdAsync(id);
            if (agent == null) return NotFound();

            ViewBag.Agent = agent;
            return View(await _reviews.GetByAgentIdAsync(id));
        }
    }
}
