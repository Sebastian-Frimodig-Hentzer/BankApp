using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Bankapp.Services;

public sealed class StaffContext(DbContextOptions<StaffContext> options)
    : IdentityDbContext<IdentityUser>(options);

public static class StaffSetup
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, bool isDevelopment)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StaffContext>();

        // Identity har en egen migreringshistorik. Bankens tabeller hanteras separat.
        await db.Database.MigrateAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        await SeedAsync("Admin", "robert.johansson@admin.se");
        await SeedAsync("Cashier", "robert.johansson@cashier.se");

        async Task SeedAsync(string role, string email)
        {
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));

            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                var password = configuration[$"StaffSeed:{role}Password"];
                if (string.IsNullOrWhiteSpace(password))
                    password = isDevelopment ? "Abc123#" : throw new InvalidOperationException(
                        $"Ange StaffSeed:{role}Password för första start i den här miljön.");

                Check(await users.CreateAsync(user, password));
            }

            if (!await users.IsInRoleAsync(user, role))
                Check(await users.AddToRoleAsync(user, role));
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
