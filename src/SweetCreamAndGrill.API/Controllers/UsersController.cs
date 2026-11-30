using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Authentication;

namespace SweetCreamAndGrill.API.Controllers;

[Authorize(Policy = Permissions.ManageUsers), ApiController, ApiVersion("1.0"), Route("api/v{version:apiVersion}/admin/users"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UsersController(IUserManagementService management, IAuthService auth, ICurrentUserService current) : ControllerBase
{
    public sealed record StatusRequest([Required] bool? IsActive);
    public sealed record RolesRequest([Required, MinLength(1), MaxLength(3)] string[] Roles);
    [HttpGet]
    public Task<IReadOnlyList<UserProfileResponse>> List(CancellationToken ct, [MaxLength(254)] string? search = null, [Range(1, 1000000)] int page = 1, [Range(1, 100)] int size = 20) => management.ListAsync(search, page, size, ct);
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => await auth.GetCurrentUserAsync(id, ct) is { } user ? Ok(user) : NotFound();
    [HttpPost("staff")]
    public async Task<IActionResult> Staff(RegisterRequest request, CancellationToken ct)
    {
        var user = await management.CreateStaffAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { version = "1", id = user.Id }, user);
    }
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> Status(Guid id, StatusRequest request, CancellationToken ct)
    {
        await management.UpdateAsync(current.UserId!.Value, id, request.IsActive, null, ct);
        return NoContent();
    }
    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> Roles(Guid id, RolesRequest request, CancellationToken ct)
    {
        await management.UpdateAsync(current.UserId!.Value, id, null, request.Roles, ct);
        return NoContent();
    }
}