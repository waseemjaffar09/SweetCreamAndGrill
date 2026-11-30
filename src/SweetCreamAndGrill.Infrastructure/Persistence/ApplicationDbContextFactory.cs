using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SweetCreamAndGrill.Infrastructure.Persistence;

/// <summary>
/// Creates <see cref="ApplicationDbContext"/> for EF Core tooling without starting the API.
/// Configuration is resolved like the API: appsettings.json, appsettings.{Environment}.json,
/// API user secrets (Development) and environment variables.
/// </summary>
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    /// <summary>UserSecretsId of the SweetCreamAndGrill.API project.</summary>
    private const string ApiUserSecretsId = "e43a36bc-b8b4-455d-88e9-2f8eedc22f95";

    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? "Development";

        var builder = new ConfigurationBuilder()
            .SetBasePath(ResolveApiDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true);

        if (string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
        {
            builder.AddUserSecrets(ApiUserSecretsId);
        }

        var configuration = builder.AddEnvironmentVariables().Build();
        var connectionString = DependencyInjection.GetRequiredConnectionString(configuration);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>();
        DependencyInjection.ConfigureDbContext(options, connectionString);
        return new ApplicationDbContext(options.Options);
    }

    /// <summary>
    /// EF tooling runs with the startup project as the working directory; fall back to the solution
    /// layout so the factory also works when invoked from the solution root.
    /// </summary>
    private static string ResolveApiDirectory()
    {
        var current = Directory.GetCurrentDirectory();
        var candidates = new[]
        {
            current,
            Path.Combine(current, "src", "SweetCreamAndGrill.API"),
            Path.Combine(current, "..", "SweetCreamAndGrill.API")
        };

        return candidates.FirstOrDefault(c => File.Exists(Path.Combine(c, "appsettings.json"))) ?? current;
    }
}
