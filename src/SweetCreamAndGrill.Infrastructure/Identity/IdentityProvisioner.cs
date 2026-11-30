using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Infrastructure.Persistence;

namespace SweetCreamAndGrill.Infrastructure.Identity;

public sealed class IdentityProvisioner(ApplicationDbContext db, RoleManager<ApplicationRole> roles, UserManager<ApplicationUser> users, IConfiguration config, ILogger<IdentityProvisioner> log)
{
    private void ConfirmTarget(string server, string database)
    {
        var connection = db.Database.GetDbConnection();
        if (!string.Equals(server, connection.DataSource, StringComparison.OrdinalIgnoreCase) || !string.Equals(database, connection.Database, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Provisioning target does not match configuration.");
    }

    public async Task InspectAsync(string server, string database, CancellationToken ct)
    {
        ConfirmTarget(server, database);
        var count = await (from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id where role.NormalizedName == "ADMIN" select membership.UserId).Distinct().CountAsync(ct);
        Console.WriteLine("Development administrator memberships: {0}", count);
    }

    public async Task ProvisionAsync(string server, string database, CancellationToken ct)
    {
        ConfirmTarget(server, database);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await EnsureRolesAsync(ct);
        if (config.GetValue("BootstrapAdmin:Enabled", false))
        {
            string Required(string key) => !string.IsNullOrWhiteSpace(config[$"BootstrapAdmin:{key}"]) ? config[$"BootstrapAdmin:{key}"]! : throw new InvalidOperationException($"Missing BootstrapAdmin:{key}.");
            var email = Required("Email");
            var existing = await users.FindByEmailAsync(email);
            if (existing != null && !await users.IsInRoleAsync(existing, Roles.Admin)) throw new InvalidOperationException("Will not elevate an existing account.");
            if (existing == null)
            {
                if ((await users.GetUsersInRoleAsync(Roles.Admin)).Count != 0) { log.LogInformation("An administrator already exists; no account changes made"); return; }
                var now = DateTimeOffset.UtcNow;
                var u = new ApplicationUser { Id = Guid.NewGuid(), Email = email, UserName = email, EmailConfirmed = true, IsActive = true, FirstName = Required("FirstName"), LastName = Required("LastName"), CreatedAtUtc = now, UpdatedAtUtc = now, LockoutEnabled = true };
                var creation = await users.CreateAsync(u, Required("Password"));
                if (creation.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.PasswordTooShort)))
                    throw new InvalidOperationException($"BootstrapAdmin:Password must contain at least {users.Options.Password.RequiredLength} characters. Update the development User Secret before retrying.");
                AuthService.Ensure(creation);
                AuthService.Ensure(await users.AddToRoleAsync(u, Roles.Admin));
            }
        }
        await tx.CommitAsync(ct);
        log.LogInformation("Explicit Identity provisioning completed");
    }

    internal async Task EnsureRolesAsync(CancellationToken ct)
    {
        foreach (var role in new[] { Roles.Admin, Roles.Staff, Roles.Customer })
        {
            ct.ThrowIfCancellationRequested();
            if (!await roles.RoleExistsAsync(role)) AuthService.Ensure(await roles.CreateAsync(new ApplicationRole { Id = Guid.NewGuid(), Name = role }));
        }
    }
}