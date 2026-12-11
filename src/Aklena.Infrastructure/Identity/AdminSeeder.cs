using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Aklena.Infrastructure.Identity;

/// <summary>Creates the first admin account when the API starts, if it does not exist yet.</summary>
public class AdminSeeder(
    UserManager<AppUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    IOptions<AdminOptions> options,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync()
    {
        var (email, password) = (options.Value.Email, options.Value.Password);
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No admin account was created: Admin:Email and Admin:Password are not set.");
            return;
        }

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Never promote: someone else may have registered with this email first.
            if (!await users.IsInRoleAsync(existing, Roles.Admin))
                logger.LogWarning("The Admin:Email account already exists as a normal user and was not promoted.");
            return;
        }

        // Checked first: a user saved without the role would never become admin later.
        if (!await roles.RoleExistsAsync(Roles.Admin))
            throw new InvalidOperationException(
                "The Admin role is missing from the database. Apply the migrations: dotnet ef database update.");

        var admin = new AppUser { UserName = email, Email = email, DisplayName = "Admin" };
        ThrowIfFailed(await users.CreateAsync(admin, password));
        ThrowIfFailed(await users.AddToRoleAsync(admin, Roles.Admin));
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Could not create the admin account: " + string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
