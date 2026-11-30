using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SweetCreamAndGrill.Infrastructure.Identity;
using SweetCreamAndGrill.IntegrationTests.Persistence;

namespace SweetCreamAndGrill.IntegrationTests.Api;

public sealed class AuthenticationIntegrationTests : IClassFixture<SqlServerDatabaseFixture>
{
    private readonly SqlServerDatabaseFixture database;
    public AuthenticationIntegrationTests(SqlServerDatabaseFixture database) => this.database = database;

    [Fact]
    public async Task CustomerSessionRequiresCsrfAndReplayRevokesRotatedAccess()
    {
        using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:DefaultConnection", database.ConnectionString);
            b.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            b.UseSetting("BootstrapAdmin:Enabled", "false");
            b.UseSetting("Identity:RequestsPerMinute", "100");
        });
        using var client = host.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        using var scope = host.Services.CreateScope();
        var server = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(database.ConnectionString).DataSource;
        await scope.ServiceProvider.GetRequiredService<IdentityProvisioner>().ProvisionAsync(server, database.DatabaseName, default);
        var email = $"{Guid.NewGuid():N}@example.invalid";
        var password = "aA!7" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var registration = new { email, password, confirmPassword = password, firstName = "Test", lastName = "Customer", role = "Admin" };
        const string auth = "/api/v1/auth/";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(auth + "me")).StatusCode);
        for (var i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.Accepted, (await client.PostAsJsonAsync(auth + "register", registration)).StatusCode);
        await using var db = database.CreateContext();
        var customer = await db.Customers.SingleAsync(c => c.Email == email);
        Assert.True(await db.Users.AnyAsync(u => u.Id == customer.IdentityUserId));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(auth + "login", new { email, password = "incorrect" })).StatusCode);
        var login = await client.PostAsJsonAsync(auth + "login", new { email, password });
        login.EnsureSuccessStatusCode();
        var json = await login.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Customer", Assert.Single(json.GetProperty("user").GetProperty("roles").EnumerateArray()).GetString());
        var header = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1/auth", header, StringComparison.OrdinalIgnoreCase);
        var cookie = header.Split(';')[0];
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", json.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(auth + "me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/admin/users")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(auth + "refresh", null)).StatusCode);
        var challenge = await client.GetAsync(auth + "csrf");
        var csrf = await challenge.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", cookie + "; " + Assert.Single(challenge.Headers.GetValues("Set-Cookie")).Split(';')[0]);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf.GetProperty("requestToken").GetString());
        var concurrent = await Task.WhenAll(client.PostAsync(auth + "refresh", null), client.PostAsync(auth + "refresh", null));
        var winner = Assert.Single(concurrent, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(concurrent, r => r.StatusCode == HttpStatusCode.Unauthorized);
        var rotated = await winner.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", rotated.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(auth + "me")).StatusCode);
    }
}