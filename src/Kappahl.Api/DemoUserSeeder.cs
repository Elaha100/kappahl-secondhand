using Kappahl.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Kappahl.Api;

public static class DemoUserSeeder
{
    public static async Task SeedAsync(IServiceProvider services, string password)
    {
        using var scope = services.CreateScope();

        var roles = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var users = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        foreach (var role in new[] { "StoreStaff", "Coordinator", "Admin" })
        {
            if (!await roles.RoleExistsAsync(role))
                EnsureSuccess(await roles.CreateAsync(
                    new IdentityRole<Guid>(role)));
        }

        Guid nord = Guid.Parse("10000000-0000-0000-0000-000000000001");
        Guid syd = Guid.Parse("10000000-0000-0000-0000-000000000002");

        await AddUser("staff.nord@kappahl.example", "StoreStaff", nord);
        await AddUser("staff.syd@kappahl.example", "StoreStaff", syd);
        await AddUser("coordinator@kappahl.example", "Coordinator", null);
        await AddUser("admin@kappahl.example", "Admin", null);
        await AddUser("lockout@kappahl.example", "StoreStaff", nord);

        async Task AddUser(string email, string role, Guid? storeId)
        {
            if (await users.FindByEmailAsync(email) != null)
                return;

            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true,
                StoreId = storeId
            };

            EnsureSuccess(await users.CreateAsync(user, password));
            EnsureSuccess(await users.AddToRoleAsync(user, role));
        }
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ",
                result.Errors.Select(e => e.Description)));
    }
}
