using Microsoft.AspNetCore.Identity;
using OPA_Pay.Models;

namespace OPA_Pay.Data.Seeders;

public static class DbSeeder
{
    public static async Task SeedRolesAndAdminAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        string? adminEmail,
        string? adminPassword)
    {
        foreach (var role in new[] { "Admin", "Agent", "Client" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                Check(await roleManager.CreateAsync(new IdentityRole(role)));
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            return;

        // Never promote a client account merely because its email matches a setting.
        var existing = await userManager.FindByEmailAsync(adminEmail);
        if (existing != null)
        {
            if (!await userManager.IsInRoleAsync(existing, "Admin"))
                throw new InvalidOperationException("Choose an unused email for SeedAdmin:Email.");
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "System Admin",
            RoleType = "Admin"
        };
        Check(await userManager.CreateAsync(admin, adminPassword));
        Check(await userManager.AddToRoleAsync(admin, "Admin"));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}
