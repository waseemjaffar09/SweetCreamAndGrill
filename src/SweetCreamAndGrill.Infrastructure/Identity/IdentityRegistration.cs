using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Infrastructure.Persistence;

namespace SweetCreamAndGrill.Infrastructure.Identity;

internal sealed record AuthenticationEnvironment(bool IsDevelopment);

public static class IdentityRegistration
{
    public static void AddAccountServices(this IServiceCollection services, IConfiguration config, bool development)
    {
        services.AddIdentityCore<ApplicationUser>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 9;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(Math.Clamp(config.GetValue("Identity:LockoutMinutes", 15), 1, 120));
        }).AddRoles<ApplicationRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddSingleton(new AuthenticationEnvironment(development));
        services.AddSingleton<AccessTokens>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagement>();
        services.AddScoped<IdentityProvisioner>();
    }
}