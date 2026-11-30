using System.ComponentModel.DataAnnotations;

namespace SweetCreamAndGrill.Application.Features.Authentication;

public static class Roles
{
    public const string Admin = "Admin", Staff = "Staff", Customer = "Customer";
}

public static class Permissions
{
    public const string ManageUsers = nameof(ManageUsers), ManageRestaurant = nameof(ManageRestaurant), ManageMenu = nameof(ManageMenu), ManageOffers = nameof(ManageOffers), ManageOrders = nameof(ManageOrders), ManageProductAvailability = nameof(ManageProductAvailability), ViewReports = nameof(ViewReports);
}

public sealed class RegisterRequest
{
    [Required, MaxLength(200)] public required string FirstName { get; init; }
    [Required, MaxLength(200)] public required string LastName { get; init; }
    [Required, EmailAddress, MaxLength(254)] public required string Email { get; init; }
    [MaxLength(30)] public string? PhoneNumber { get; init; }
    [Required, StringLength(128, MinimumLength = 12)] public required string Password { get; init; }
    [Required, Compare(nameof(Password))] public required string ConfirmPassword { get; init; }
}
public sealed record LoginRequest([Required, EmailAddress, MaxLength(254)] string Email, [Required, MaxLength(128)] string Password);
public sealed class ChangePasswordRequest
{
    [Required, MaxLength(128)] public required string CurrentPassword { get; init; }
    [Required, StringLength(128, MinimumLength = 12)] public required string NewPassword { get; init; }
    [Required, Compare(nameof(NewPassword))] public required string ConfirmPassword { get; init; }
}
public sealed record UserProfileResponse(Guid Id, string FirstName, string LastName, string Email, string? PhoneNumber, string[] Roles, bool IsActive);
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, UserProfileResponse User);
public sealed class BrowserSession(AuthResponse response, string secret, DateTimeOffset expiry)
{
    public AuthResponse Response { get; } = response;
    [System.Text.Json.Serialization.JsonIgnore] public string RefreshSecret { get; } = secret;
    public DateTimeOffset RefreshExpiresAtUtc { get; } = expiry;
}
public interface ICurrentUserService
{
    Guid? UserId { get; }
    Guid? SessionId { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> AssignedRoles { get; }
}
public interface IAuthService
{
    Task RegisterCustomerAsync(RegisterRequest input, CancellationToken ct);
    Task<BrowserSession?> LoginAsync(LoginRequest input, CancellationToken ct);
    Task<BrowserSession?> RefreshTokenAsync(string secret, CancellationToken ct);
    Task LogoutAsync(string secret, CancellationToken ct);
    Task<UserProfileResponse?> GetCurrentUserAsync(Guid id, CancellationToken ct);
    Task<bool> ChangePasswordAsync(Guid id, ChangePasswordRequest input, CancellationToken ct);
    Task<bool> SessionActiveAsync(Guid id, Guid session, CancellationToken ct);
}
public interface IUserManagementService
{
    Task<IReadOnlyList<UserProfileResponse>> ListAsync(string? search, int page, int size, CancellationToken ct);
    Task<UserProfileResponse> CreateStaffAsync(RegisterRequest input, CancellationToken ct);
    Task UpdateAsync(Guid actor, Guid id, bool? active, string[]? roles, CancellationToken ct);
}