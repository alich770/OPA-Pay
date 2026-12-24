using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OPA_Pay.Data;
using OPA_Pay.Helpers;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;
using OPA_Pay.ViewModels;
using System.Security.Claims;

namespace OPA_Pay.Controllers
{
    public class AuthController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly IAgentProfileRepository _agentRepo;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context,
            IAgentProfileRepository agentRepo)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _agentRepo = agentRepo;
        }

        // =========================================
        // LOGIN GET
        // =========================================
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // =========================================
        // LOGIN POST
        // =========================================
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                false);

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Invalid login attempt");
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid login attempt");
                return View(model);
            }

            var existingClaims = await _userManager.GetClaimsAsync(user);
            if (existingClaims.Count > 0)
            {
                await _userManager.RemoveClaimsAsync(user, existingClaims);
            }

            // 🔥 ADD FULLNAME CLAIM
            await _userManager.AddClaimAsync(user,
                new Claim("FullName", user.FullName ?? ""));

            return RedirectToAction("Index", "Dashboard");
        }

        // =========================================
        // REGISTER GET
        // =========================================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // =========================================
        // REGISTER POST
        // =========================================
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // 🔥 CHECK EMAIL EXISTS
            var existingUser = await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError("", "This email is already registered.");
                return View(model);
            }

            // 🔥 ROLE VALIDATION
            var allowedRoles = new[] { "Client", "Agent" };

            if (!allowedRoles.Contains(model.RoleType))
            {
                ModelState.AddModelError("", "Invalid role selected.");
                return View(model);
            }

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                Email = model.Email,
                UserName = model.Email,
                RoleType = model.RoleType
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                return View(model);
            }

            // 🔥 ADD ROLE
            await _userManager.AddToRoleAsync(user, model.RoleType);

            if (model.RoleType == "Client")
            {
                var currencyId = model.PreferredCurrencyId > 0 ? model.PreferredCurrencyId : 1;

                await _context.Accounts.AddAsync(new Account
                {
                    UserId = user.Id,
                    CurrencyId = currencyId,
                    Balance = _context.Database.IsSqlite() ? 100m : 0m,
                    AccountNumber = SerialNumberGenerator.AccountNumber()
                });

                await _context.SaveChangesAsync();
            }
            else if (model.RoleType == "Agent")
            {
                await _agentRepo.AddAsync(new Agent
                {
                    UserId = user.Id,
                    OfficeName = $"{model.FullName}'s Office",
                    City = "Beirut",
                    Latitude = 33.8938,
                    Longitude = 35.5018,
                    OpeningTime = new TimeSpan(8, 0, 0),
                    ClosingTime = new TimeSpan(18, 0, 0),
                    IsOpen = false,
                    IsApproved = false
                });

                await _agentRepo.SaveAsync();
            }

            // 🔥 ADD FULLNAME CLAIM (IMPORTANT FIX)
            await _userManager.AddClaimAsync(user,
                new Claim("FullName", user.FullName ?? ""));

            // 🔥 LOGIN USER
            await _signInManager.SignInAsync(user, false);

            return RedirectToAction("Index", "Dashboard");
        }

        // =========================================
        // LOGOUT
        // =========================================
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Auth");
        }
    }
}