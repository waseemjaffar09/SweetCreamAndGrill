using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Infrastructure.Persistence;
using InvalidFields = SweetCreamAndGrill.Application.Common.Exceptions.ValidationException;

namespace SweetCreamAndGrill.Infrastructure.Identity;

internal sealed class AuthService(ApplicationDbContext db, UserManager<ApplicationUser> users, AccessTokens jwt,
    AuthenticationEnvironment environment, ILogger<AuthService> log) : IAuthService
{
    internal static InvalidFields Invalid() => new(new Dictionary<string, string[]> { ["request"] = ["Check the supplied information and password requirements."] });
    internal static ApplicationUser NewUser(RegisterRequest r) => new() { Id = Guid.NewGuid(), UserName = r.Email.Trim(), Email = r.Email.Trim(), FirstName = r.FirstName.Trim(), LastName = r.LastName.Trim(), PhoneNumber = r.PhoneNumber, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow, LockoutEnabled = true };
    internal static Task LockUser(ApplicationDbContext db, Guid id, CancellationToken ct) => db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [identity].[Users] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={id}", ct);
    internal static Task Revoke(ApplicationDbContext db, Guid id, string reason, CancellationToken ct) => db.RefreshTokens.Where(t => t.UserId == id && t.RevokedAtUtc == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, DateTimeOffset.UtcNow).SetProperty(t => t.RevocationReason, reason), ct);
    private static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    private async Task<UserProfileResponse> Profile(ApplicationUser u) => new(u.Id, u.FirstName, u.LastName, u.Email!, u.PhoneNumber, (await users.GetRolesAsync(u)).ToArray(), u.IsActive);
    public async Task<UserProfileResponse?> GetCurrentUserAsync(Guid id, CancellationToken ct) => await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct) is { } user ? await Profile(user) : null;

    public async Task RegisterCustomerAsync(RegisterRequest input, CancellationToken ct)
    {
        var user = NewUser(input);
        if (input.Password != input.ConfirmPassword) throw Invalid();
        foreach (var validator in users.PasswordValidators)
            if (!(await validator.ValidateAsync(users, user, input.Password)).Succeeded) throw Invalid();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await users.CreateAsync(user, input.Password);
            if (!result.Succeeded)
            {
                if (result.Errors.All(e => e.Code is "DuplicateEmail" or "DuplicateUserName")) return;
                throw Invalid();
            }
            if (!(await users.AddToRoleAsync(user, Roles.Customer)).Succeeded) throw new InvalidOperationException("Customer role assignment failed.");
            db.Customers.Add(new Customer(user.FirstName, user.LastName, user.Email!, user.CreatedAtUtc, user.PhoneNumber, user.Id));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 } && e.Entries.Any(x => x.Entity is ApplicationUser)) { /* Concurrent duplicate registration has the same public outcome. */ }
    }

    public async Task<BrowserSession?> LoginAsync(LoginRequest input, CancellationToken ct)
    {
        var name = users.NormalizeEmail(input.Email.Trim());
        var id = await db.Users.Where(u => u.NormalizedEmail == name).Select(u => (Guid?)u.Id).SingleOrDefaultAsync(ct);
        if (id == null)
        {
            _ = users.PasswordHasher.HashPassword(new ApplicationUser(), input.Password);
            log.LogWarning("Authentication failed");
            return null;
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockUser(db, id.Value, ct);
        var u = await db.Users.SingleAsync(x => x.Id == id, ct);
        if (!u.IsActive || await users.IsLockedOutAsync(u) || !await users.CheckPasswordAsync(u, input.Password))
        {
            if (u.IsActive && !await users.IsLockedOutAsync(u))
            {
                Ensure(await users.AccessFailedAsync(u));
                if (await users.IsLockedOutAsync(u)) log.LogWarning("Account locked {UserId}", u.Id);
            }
            await tx.CommitAsync(ct);
            log.LogWarning("Authentication failed");
            return null;
        }
        var profile = await Profile(u);
        if (!environment.IsDevelopment && profile.Roles.Contains(Roles.Admin)) return null;
        Ensure(await users.ResetAccessFailedCountAsync(u));
        var now = DateTimeOffset.UtcNow;
        u.LastLoginAtUtc = now;
        u.UpdatedAtUtc = now;
        var result = Issue(profile, Guid.NewGuid(), Guid.NewGuid(), now.AddDays(jwt.RefreshDays), null);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        log.LogInformation("Login succeeded for {UserId}", u.Id);
        return result;
    }

    private BrowserSession Issue(UserProfileResponse profile, Guid session, Guid family, DateTimeOffset expiry, RefreshToken? old)
    {
        var now = DateTimeOffset.UtcNow;
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var token = new RefreshToken { Id = Guid.NewGuid(), UserId = profile.Id, SessionId = session, TokenFamilyId = family, TokenHash = Hash(secret), CreatedAtUtc = now, ExpiresAtUtc = expiry };
        db.RefreshTokens.Add(token);
        if (old != null) { old.RevokedAtUtc = now; old.RevocationReason = "rotated"; old.ReplacedByTokenId = token.Id; }
        return new(jwt.Issue(profile, session, now), secret, expiry);
    }

    private async Task<RefreshToken?> FindLocked(string secret, CancellationToken ct)
    {
        if (secret.Length != 64) return null;
        var hash = Hash(secret);
        var id = await db.RefreshTokens.Where(t => t.TokenHash == hash).Select(t => (Guid?)t.UserId).SingleOrDefaultAsync(ct);
        if (id == null) return null;
        await LockUser(db, id.Value, ct);
        return await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
    }

    public async Task<BrowserSession?> RefreshTokenAsync(string secret, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var old = await FindLocked(secret, ct);
        if (old == null || old.ExpiresAtUtc <= DateTimeOffset.UtcNow) return null;
        if (old.RevokedAtUtc != null)
        {
            if (old.ReplacedByTokenId != null)
            {
                await db.RefreshTokens.Where(t => t.TokenFamilyId == old.TokenFamilyId && t.RevokedAtUtc == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, DateTimeOffset.UtcNow).SetProperty(t => t.RevocationReason, "reuse"), ct);
                await tx.CommitAsync(ct);
                log.LogWarning("Refresh reuse detected for session {SessionId}", old.SessionId);
            }
            return null;
        }
        var user = await db.Users.SingleAsync(u => u.Id == old.UserId, ct);
        if (!user.IsActive || await users.IsLockedOutAsync(user)) return null;
        var profile = await Profile(user);
        if (!environment.IsDevelopment && profile.Roles.Contains(Roles.Admin)) return null;
        var result = Issue(profile, old.SessionId, old.TokenFamilyId, old.ExpiresAtUtc, old);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task LogoutAsync(string secret, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await FindLocked(secret, ct) is { } token)
            await db.RefreshTokens.Where(t => t.SessionId == token.SessionId && t.RevokedAtUtc == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, DateTimeOffset.UtcNow).SetProperty(t => t.RevocationReason, "logout"), ct);
        await tx.CommitAsync(ct);
    }
    public async Task<bool> ChangePasswordAsync(Guid id, ChangePasswordRequest input, CancellationToken ct)
    {
        if (input.NewPassword != input.ConfirmPassword || input.NewPassword == input.CurrentPassword) throw Invalid();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockUser(db, id, ct);
        var u = await db.Users.SingleAsync(x => x.Id == id, ct);
        if (!u.IsActive || !(await users.ChangePasswordAsync(u, input.CurrentPassword, input.NewPassword)).Succeeded)
        {
            log.LogWarning("Password change rejected for {UserId}", id);
            return false;
        }
        await Revoke(db, id, "password changed", ct);
        await tx.CommitAsync(ct);
        log.LogInformation("Password changed and refresh sessions revoked for {UserId}", id);
        return true;
    }
    public Task<bool> SessionActiveAsync(Guid id, Guid session, CancellationToken ct) =>
        (from t in db.RefreshTokens join u in db.Users on t.UserId equals u.Id where u.Id == id && u.IsActive && (u.LockoutEnd == null || u.LockoutEnd <= DateTimeOffset.UtcNow) && t.SessionId == session && t.RevokedAtUtc == null && t.ExpiresAtUtc > DateTimeOffset.UtcNow select t.Id).AnyAsync(ct);
    internal static void Ensure(IdentityResult result) { if (!result.Succeeded) throw Invalid(); }
}