using Contacts.Api.Data;
using Microsoft.AspNetCore.Identity;

namespace Contacts.Api.Security;

public static class ChatRoles
{
    public const string User = "User";
    public const string Administrator = "Administrator";

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { User, Administrator })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                RequireSuccess(await roles.CreateAsync(new IdentityRole(role)));
            }
        }

        var email = configuration["Administration:Email"];
        var password = configuration["Administration:Password"];
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password)) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException("Set both Administration:Email and Administration:Password.");
        }

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var account = await users.FindByEmailAsync(email);
        if (account is not null)
        {
            if (!await users.IsInRoleAsync(account, Administrator))
            {
                throw new InvalidOperationException("The configured administrator email belongs to an existing account.");
            }
            return;
        }

        var db = services.GetRequiredService<DirectoryDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        account = new IdentityUser { Email = email, UserName = "Администратор" };
        RequireSuccess(await users.CreateAsync(account, password));
        RequireSuccess(await users.AddToRolesAsync(account, [User, Administrator]));
        await transaction.CommitAsync();
    }

    private static void RequireSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
