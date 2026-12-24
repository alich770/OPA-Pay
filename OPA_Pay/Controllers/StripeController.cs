using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OPA_Pay.Data;
using OPA_Pay.Models;
using OPA_Pay.Repositories.Interfaces;
using System.Security.Claims;
using Stripe.Checkout;

namespace OPA_Pay.Controllers
{
    [Authorize]
    public class StripeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAccountRepository _accounts;
        private readonly IConfiguration _config;

        public StripeController(
            ApplicationDbContext context,
            IAccountRepository accounts,
            IConfiguration config)
        {
            _context = context;
            _accounts = accounts;
            _config = config;
        }

        private bool CheckoutEnabled => !_context.Database.IsSqlite() &&
            _config["Stripe:SecretKey"]?.StartsWith("sk_test_", StringComparison.Ordinal) == true;

        [HttpGet]
        public async Task<IActionResult> Deposit()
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

            ViewBag.CheckoutEnabled = CheckoutEnabled;
            ViewBag.StripePublicKey = _config["Stripe:PublicKey"];
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCheckout(int accountId, decimal amount)
        {
            if (!CheckoutEnabled) return RedirectToAction(nameof(Deposit));
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var account = await _context.Accounts
                .Include(a => a.Currency)
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);

            if (account == null)
                return NotFound("Account not found");

            if (amount <= 0)
            {
                TempData["Error"] = "Amount must be greater than zero.";
                return RedirectToAction(nameof(Deposit));
            }

            var currencyCode = account.Currency?.Code?.ToLower() ?? "usd";

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>
                {
                    new()
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = currencyCode,
                            UnitAmount = (long)(amount * 100),
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"Top up account {account.AccountNumber}"
                            }
                        },
                        Quantity = 1
                    }
                },
                Mode = "payment",
                Metadata = new Dictionary<string, string>
                {
                    { "accountId", accountId.ToString() },
                    { "userId", userId },
                    { "amount", amount.ToString(System.Globalization.CultureInfo.InvariantCulture) }
                },
                SuccessUrl = Url.Action("Success", "Stripe", null, Request.Scheme) + "?session_id={CHECKOUT_SESSION_ID}",
                CancelUrl = Url.Action("Cancel", "Stripe", null, Request.Scheme)
            };

            var service = new SessionService();
            var session = service.Create(options);

            return Redirect(session.Url);
        }

        [HttpGet]
        public async Task<IActionResult> Success(string session_id)
        {
            if (!CheckoutEnabled || string.IsNullOrEmpty(session_id))
                return RedirectToAction(nameof(Deposit));

            var sessionKey = $"stripe_done_{session_id}";
            if (HttpContext.Session.GetString(sessionKey) != null)
            {
                ViewBag.Amount = HttpContext.Session.GetString("stripe_amount");
                return View();
            }

            var service = new SessionService();
            var session = service.Get(session_id);

            if (session.PaymentStatus != "paid")
                return RedirectToAction(nameof(Cancel));

            if (!session.Metadata.TryGetValue("accountId", out var accountIdStr) ||
                !session.Metadata.TryGetValue("userId", out var userId) ||
                !session.Metadata.TryGetValue("amount", out var amountStr))
            {
                return RedirectToAction(nameof(Deposit));
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (userId != userIdClaim)
                return Forbid();

            var accountId = int.Parse(accountIdStr);
            var amount = decimal.Parse(amountStr, System.Globalization.CultureInfo.InvariantCulture);

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.UserId == userId);

            if (account != null)
            {
                account.Balance += amount;

                await _context.Transactions.AddAsync(new Transaction
                {
                    AccountId = accountId,
                    Amount = amount,
                    Type = "Deposit",
                    CreatedAt = DateTime.Now
                });

                await _context.Notifications.AddAsync(new Notification
                {
                    UserId = userId,
                    Title = "Funds Added",
                    Message = $"Your account was topped up with {amount:N2}.",
                    IsRead = false,
                    CreatedAt = DateTime.Now
                });

                await _context.SaveChangesAsync();

                HttpContext.Session.SetString(sessionKey, "1");
                HttpContext.Session.SetString("stripe_amount", amount.ToString("N2"));
            }

            ViewBag.Amount = amount;
            return View();
        }

        [HttpGet]
        public IActionResult Cancel() => View();
    }
}
