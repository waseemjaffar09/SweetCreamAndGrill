using Microsoft.AspNetCore.Identity;
using SweetCreamAndGrill.API.Extensions;
using SweetCreamAndGrill.Infrastructure;
using SweetCreamAndGrill.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.ConfigureHosting();
builder.Services.AddInfrastructure(builder.Configuration);
builder.AddApiServices();
builder.AddApiAuthentication();
#if DEBUG
if (builder.Environment.IsDevelopment() && args.Length == 1 && args[0] == "--recover-local-admin=true")
    new IdentityBuilder(typeof(ApplicationUser), builder.Services).AddDefaultTokenProviders();
#endif

var app = builder.Build();

if (args.Contains("--recover-local-admin=true", StringComparer.OrdinalIgnoreCase))
{
    var succeeded = false;
#if DEBUG
    if (args.Length == 1 && app.Environment.IsDevelopment())
    {
        using var scope = app.Services.CreateScope();
        try { succeeded = await LocalAdminRecovery.RunAsync(scope.ServiceProvider); }
        catch (Exception) { Console.Error.WriteLine("Local recovery could not be completed."); }
    }
#endif
    Console.WriteLine(succeeded ? "Password reset; previous refresh sessions revoked." : "Recovery not confirmed. Verify the local database owner, active Admin and password policy.");
    Environment.ExitCode = succeeded ? 0 : 1;
    return;
}

if (args.Any(a => a.StartsWith("--development-images=", StringComparison.OrdinalIgnoreCase)))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<SweetCreamAndGrill.Infrastructure.Persistence.Seed.DevelopmentImageImporter>()
        .Run(builder.Configuration["development-images"] ?? "", CancellationToken.None);
    return;
}

if (args.Any(a => a.StartsWith("--development-seed=", StringComparison.OrdinalIgnoreCase)))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<SweetCreamAndGrill.Infrastructure.Persistence.Seed.DevelopmentDataSeeder>().RunAsync(
        builder.Configuration["development-seed"] ?? "", builder.Configuration["confirm-server"] ?? "",
        builder.Configuration["confirm-database"] ?? "", CancellationToken.None);
    return;
}

var inspectIdentity = args.Contains("--provision-identity=inspect", StringComparer.OrdinalIgnoreCase);
if (inspectIdentity || args.Contains("--provision-identity=true", StringComparer.OrdinalIgnoreCase))
{
    if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Development Identity provisioning is disabled outside Development.");
    using var scope = app.Services.CreateScope();
    var provisioner = scope.ServiceProvider.GetRequiredService<IdentityProvisioner>();
    var server = builder.Configuration["confirm-server"] ?? "";
    var database = builder.Configuration["confirm-database"] ?? "";
    if (inspectIdentity) await provisioner.InspectAsync(server, database, CancellationToken.None);
    else await provisioner.ProvisionAsync(server, database, CancellationToken.None);
    return;
}

app.UseApiMiddleware();
app.MapAngularClient();
app.Run();

public partial class Program { }
