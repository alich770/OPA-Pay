using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using OPA_Pay.Data;
using OPA_Pay.Data.Seeders;
using OPA_Pay.Models;
using OPA_Pay.Repositories;
using OPA_Pay.Repositories.Implementations;
using OPA_Pay.Repositories.Interfaces;
using OPA_Pay.Services;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

// =========================
// STRIPE
// =========================
var demo = builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("LocalDemo");
if (demo)
{
    // HTML number inputs submit a decimal point, including on PCs with a comma decimal separator.
    System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
}
var stripeKey = builder.Configuration["Stripe:SecretKey"];
if (!demo && !string.IsNullOrWhiteSpace(stripeKey))
{
    if (!stripeKey.StartsWith("sk_test_", StringComparison.Ordinal))
        throw new InvalidOperationException("OPA Pay accepts a Stripe sandbox key only.");
    StripeConfiguration.ApiKey = stripeKey;
}

// =========================
// DATABASE
// =========================
if (demo)
{
    // Local, disposable data. Never run SQL Server migrations against this file.
    var folder = Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
    var sqlite = new SqliteConnectionStringBuilder { DataSource = Path.Combine(folder.FullName, "opa-demo.db") };
    builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlite(sqlite.ConnectionString));
}
else
{
    var connection = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connection))
        throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection or use the demo profile.");
    builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
}

// =========================
// IDENTITY
// =========================
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// =========================
// COOKIE CONFIG
// =========================
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Auth/Login";
    options.AccessDeniedPath = "/Auth/Login";
    options.LogoutPath = "/Auth/Logout";

    options.Cookie.Name = "OPA_Pay_Cookie";
    options.ExpireTimeSpan = TimeSpan.FromHours(5);

    options.SlidingExpiration = true;
});

// =========================
// MVC + RAZOR
// =========================
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// =========================
// SESSION
// =========================
builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// =========================
// REPOSITORIES
// =========================
builder.Services.AddScoped<IAccountRepository, AccountRepository>();
builder.Services.AddScoped<IBeneficiaryRepository, BeneficiaryRepository>();
builder.Services.AddScoped<ITransferRepository, TransferRepository>();
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IAgentProfileRepository, AgentProfileRepository>();
builder.Services.AddScoped<ICommissionRepository, CommissionRepository>();
builder.Services.AddScoped<ICurrencyRepository, CurrencyRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IReceiptRepository, ReceiptRepository>();
builder.Services.AddScoped<ITransferService, AppTransferService>();
builder.Services.AddScoped<ICurrencyConversionService, CurrencyConversionService>();

var app = builder.Build();

// =========================
// ERROR HANDLING
// =========================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// =========================
// MIDDLEWARE
// =========================
if (!demo) app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// =========================
// ROUTES
// =========================
app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{action=Index}/{id?}",
    defaults: new { controller = "Admin" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// =========================
// SEEDING
// =========================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var db = services.GetRequiredService<ApplicationDbContext>();
    if (demo)
        await db.Database.EnsureCreatedAsync();
    else if (app.Environment.IsDevelopment() &&
             db.Database.GetDbConnection().DataSource.StartsWith(@"(localdb)\", StringComparison.OrdinalIgnoreCase) &&
             db.Database.GetDbConnection().Database == "OPA_Pay_Local")
    {
        // Initialize a new local database only. Never auto-upgrade an existing one.
        if (!await db.GetService<IRelationalDatabaseCreator>().ExistsAsync())
            await db.Database.MigrateAsync();
        else if ((await db.Database.GetPendingMigrationsAsync()).Any())
            throw new InvalidOperationException("LocalDB has pending migrations. Review the database before using dotnet ef database update.");
    }

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    await DbSeeder.SeedRolesAndAdminAsync(roleManager, userManager,
        app.Configuration["SeedAdmin:Email"], app.Configuration["SeedAdmin:Password"]);
}

app.Run();
