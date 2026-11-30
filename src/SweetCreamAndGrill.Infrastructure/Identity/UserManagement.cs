using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Infrastructure.Persistence;

namespace SweetCreamAndGrill.Infrastructure.Identity;

internal sealed class UserManagement(ApplicationDbContext db, UserManager<ApplicationUser> users, IAuthService auth, ILogger<UserManagement> log) : IUserManagementService
{
    public async Task<IReadOnlyList<UserProfileResponse>> ListAsync(string? search, int page, int size, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(u => u.FirstName.Contains(search) || u.LastName.Contains(search) || u.Email!.Contains(search));
        var rows = await query.OrderBy(u => u.Email).ThenBy(u => u.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var ids = rows.Select(u => u.Id).ToArray();
        var roles = await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ids.Contains(ur.UserId) select new { ur.UserId, r.Name }).ToListAsync(ct);
        var byUser = roles.ToLookup(x => x.UserId, x => x.Name!);
        return rows.Select(u => new UserProfileResponse(u.Id, u.FirstName, u.LastName, u.Email!, u.PhoneNumber, byUser[u.Id].ToArray(), u.IsActive)).ToArray();
    }
    public async Task<UserProfileResponse> CreateStaffAsync(RegisterRequest input, CancellationToken ct)
    {
        if (input.Password != input.ConfirmPassword) throw AuthService.Invalid();
        var u = AuthService.NewUser(input);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        AuthService.Ensure(await users.CreateAsync(u, input.Password));
        AuthService.Ensure(await users.AddToRoleAsync(u, Roles.Staff));
        await tx.CommitAsync(ct);
        log.LogInformation("Staff account created {UserId}", u.Id);
        return (await auth.GetCurrentUserAsync(u.Id, ct))!;
    }
    public async Task UpdateAsync(Guid actor, Guid id, bool? active, string[]? roles, CancellationToken ct)
    {
        if (roles != null && (roles.Length == 0 || roles.Any(r => r is not (Roles.Admin or Roles.Customer or Roles.Staff)))) throw AuthService.Invalid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var adminId = await db.Roles.Where(r => r.Name == Roles.Admin).Select(r => r.Id).SingleAsync(ct);
        // Serialize admin membership decisions, including the last-active-admin count.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [identity].[Roles] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={adminId}", ct);
        var admins = from ur in db.UserRoles join u in db.Users on ur.UserId equals u.Id where ur.RoleId == adminId && u.IsActive select u.Id;
        if (!await admins.ContainsAsync(actor, ct)) throw new ConflictException("Administrator access has changed.");
        await AuthService.LockUser(db, id, ct);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException("User", id);
        var old = await users.GetRolesAsync(user);
        var losesAdmin = active == false || (roles != null && !roles.Contains(Roles.Admin));
        if (losesAdmin && old.Contains(Roles.Admin) && (actor == id || (user.IsActive && await admins.CountAsync(ct) <= 1))) throw new ConflictException("Cannot remove this administrator.");
        if (roles != null)
        {
            if (roles.Contains(Roles.Customer) != old.Contains(Roles.Customer)) throw new ConflictException("Customer membership is established by registration.");
            AuthService.Ensure(await users.RemoveFromRolesAsync(user, old.Except(roles)));
            AuthService.Ensure(await users.AddToRolesAsync(user, roles.Except(old)));
        }
        user.IsActive = active ?? user.IsActive;
        user.UpdatedAtUtc = DateTimeOffset.UtcNow;
        AuthService.Ensure(await users.UpdateSecurityStampAsync(user));
        await AuthService.Revoke(db, id, "account updated", ct);
        await tx.CommitAsync(ct);
        log.LogInformation("Administrator {ActorId} changed account {UserId}; Active={Active}, RolesChanged={RolesChanged}", actor, id, user.IsActive, roles != null);
    }
}