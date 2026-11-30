using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Infrastructure.Persistence;

namespace SweetCreamAndGrill.IntegrationTests.Persistence;

/// <summary>
/// Creates an isolated, uniquely named SQL Server test database, applies all migrations once and drops the
/// database afterwards. The server is taken from the <c>SCG_TEST_SQLSERVER</c> environment variable
/// (a connection string without a database name), defaulting to the local LocalDB instance.
/// The development and production databases are never touched.
/// </summary>
public sealed class SqlServerDatabaseFixture : IAsyncLifetime
{
    public const string ServerVariable = "SCG_TEST_SQLSERVER";
    private const string DefaultServer = "Server=(localdb)\\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True;";

    public SqlServerDatabaseFixture()
    {
        var builder = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ServerVariable) ?? DefaultServer)
        {
            InitialCatalog = $"SweetCreamAndGrillDb_Tests_{Guid.NewGuid():N}"
        };

        ConnectionString = builder.ConnectionString;
        DatabaseName = builder.InitialCatalog;
    }

    public string ConnectionString { get; }

    public string DatabaseName { get; }

    public ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        // Safety: only ever drop the uniquely named test database created by this fixture.
        if (!DatabaseName.StartsWith("SweetCreamAndGrillDb_Tests_", StringComparison.Ordinal))
        {
            return;
        }

        SqlConnection.ClearAllPools();
        var master = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"IF DB_ID(N'{DatabaseName}') IS NOT NULL BEGIN " +
            $"ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DatabaseName}]; END";
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerDatabaseFixture>
{
    public const string Name = "SqlServer";
}
