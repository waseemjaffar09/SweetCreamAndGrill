using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog.Core;
using Serilog.Events;

namespace SweetCreamAndGrill.IntegrationTests.Api;

public sealed class ApiInfrastructureTests
{
    private const string Header = "X-Correlation-ID";
    private sealed class Sink : ILogEventSink
    {
        public ConcurrentQueue<LogEvent> Events { get; } = new();
        public void Emit(LogEvent value) => Events.Enqueue(value);
    }

    private static WebApplicationFactory<Program> Factory(bool ready = true, bool development = false, Sink? sink = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment(development ? "Development" : "Production");
            b.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused;Database=unused;Integrated Security=true");
            b.UseSetting("Jwt:SigningKey", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            b.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");
            b.ConfigureServices(s =>
            {
                s.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly);
                if (sink != null) s.AddSingleton<ILogEventSink>(sink);
                s.PostConfigure<HealthCheckServiceOptions>(o =>
                {
                    o.Registrations.Clear();
                    o.Registrations.Add(new HealthCheckRegistration("controlled", new ControlledCheck(ready), null, ["ready"]));
                });
            });
        });

    private sealed class ControlledCheck(bool ready) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken) =>
            Task.FromResult(ready ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy());
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory) => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    [Theory]
    [InlineData("domain", 400), InlineData("validation", 400), InlineData("missing", 404), InlineData("conflict", 409), InlineData("unexpected", 500)]
    public async Task ExceptionsReturnCorrelatedProblems(string failure, int status)
    {
        var sink = new Sink();
        using var factory = Factory(sink: sink);
        using var client = Client(factory);
        client.DefaultRequestHeaders.Add(Header, "probe-123");
        using var response = await client.GetAsync($"/api/v1/probe/{failure}");
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("probe-123", response.Headers.GetValues(Header).Single());
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("internal-test-marker", body);
        using var json = JsonDocument.Parse(body);
        var problem = json.RootElement;
        Assert.Equal("probe-123", problem.GetProperty("correlationId").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        if (failure == "validation") Assert.Equal("Required", problem.GetProperty("errors").GetProperty("name")[0].GetString());
        if (status == 500)
        {
            var error = Assert.Single(sink.Events.Where(e => e.Exception?.Message == "internal-test-marker"));
            Assert.Equal("probe-123", Assert.IsType<ScalarValue>(error.Properties["CorrelationId"]).Value);
            Assert.Contains(sink.Events, e => e.Exception == null && e.Properties.TryGetValue("StatusCode", out var code) && code.ToString() == "500");
        }
    }

    [Fact]
    public async Task ConcurrentRequestsGenerateIndependentIdsAndReplaceInvalidHeaders()
    {
        using var factory = Factory();
        using var client = Client(factory);
        var ids = await Task.WhenAll(Enumerable.Range(0, 8).Select(async i =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
            if (i % 2 == 0) request.Headers.Add(Header, "unsafe value");
            using var response = await client.SendAsync(request);
            return Assert.Single(response.Headers.GetValues(Header));
        }));
        Assert.All(ids, id => Assert.True(Guid.TryParseExact(id, "N", out _)));
        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Theory, InlineData("{}"), InlineData("{internal-test-marker")]
    public async Task InvalidBodiesProduceSafeFieldErrors(string payload)
    {
        using var factory = Factory();
        using var client = Client(factory);
        using var response = await client.PostAsync("/api/v1/probe", new StringContent(payload, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("internal-test-marker", body);
        using var json = JsonDocument.Parse(body);
        Assert.NotEmpty(json.RootElement.GetProperty("errors").EnumerateObject());
        Assert.Equal(response.Headers.GetValues(Header).Single(), json.RootElement.GetProperty("correlationId").GetString());
    }

    [Theory, InlineData(true), InlineData(false)]
    public async Task OnlyReadinessDependsOnControlledCheck(bool ready)
    {
        using var factory = Factory(ready);
        using var client = Client(factory);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(ready ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Theory, InlineData("http://localhost:4200", true), InlineData("https://not-allowed.invalid", false)]
    public async Task PreflightRequiresApprovedOrigin(string origin, bool allowed)
    {
        using var factory = Factory();
        using var client = Client(factory);
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/probe");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", Header);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed) Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task DevelopmentDocumentationDiscoversVersionedController()
    {
        using var factory = Factory(development: true);
        using var client = Client(factory);
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        Assert.True(document.RootElement.GetProperty("paths").TryGetProperty("/api/v1/probe", out _));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);
    }
}