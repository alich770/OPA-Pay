using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OPA_Pay.Repositories.Interfaces;

namespace OPA_Pay.Controllers
{
    public class MapController : Controller
    {
        private readonly IAgentProfileRepository _repo;
        private readonly IConfiguration _config;

        public MapController(IAgentProfileRepository repo, IConfiguration config)
        {
            _repo = repo;
            _config = config;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var agents = (await _repo.GetAllAsync())
                .Where(a => a.IsApproved && a.Latitude != 0 && a.Longitude != 0)
                .ToList();

            ViewBag.GoogleMapsApiKey = _config["GoogleMaps:ApiKey"];
            return View(agents);
        }
    }
}
