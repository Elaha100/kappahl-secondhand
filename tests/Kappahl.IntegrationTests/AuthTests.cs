using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Kappahl.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Kappahl.IntegrationTests;

public sealed class AuthFixture : IDisposable
{
    private readonly DbContextOptions<AppDbContext> options;

    public WebApplicationFactory<Program> Factory { get; }

    public AuthFixture()
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("KAPPAHL_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Test connection is missing."));

        connection.Database = "kappahl_test_" + Guid.NewGuid().ToString("N");

        options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection.ConnectionString)
            .Options;

        using var db = new AppDbContext(options);
        db.Database.Migrate();

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection", connection.ConnectionString);

        Environment.SetEnvironmentVariable(
            "Jwt__Key", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

        Environment.SetEnvironmentVariable("Demo__SeedUsers", "true");
        Environment.SetEnvironmentVariable("Demo__Password", "SecondHandDemo!2026");

        Factory = new WebApplicationFactory<Program>();
    }

    public HttpClient CreateClient() => Factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    public void Dispose()
    {
        Factory.Dispose();

        using var db = new AppDbContext(options);
        db.Database.EnsureDeleted();
    }
}

public class AuthTests(AuthFixture fixture) : IClassFixture<AuthFixture>
{
    [Theory]
    [InlineData("staff.nord@kappahl.example", "StoreStaff")]
    [InlineData("staff.syd@kappahl.example", "StoreStaff")]
    [InlineData("coordinator@kappahl.example", "Coordinator")]
    [InlineData("admin@kappahl.example", "Admin")]
    public async Task ValidLoginReturnsCorrectRole(string email, string role)
    {
        using var client = fixture.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "SecondHandDemo!2026"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("token").GetString();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var user = await me.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(role, user.GetProperty("role").GetString());
        Assert.Equal(email, user.GetProperty("email").GetString());
    }

    [Fact]
    public async Task MB4_AnonymousRequestIsDenied()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MB5_FiveFailedAttemptsLockAccount()
    {
        using var client = fixture.CreateClient();

        for (int attempt = 1; attempt <= 5; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new
            {
                email = "lockout@kappahl.example",
                password = "WrongPassword"
            });

            Assert.Equal(
                attempt == 5
                    ? HttpStatusCode.TooManyRequests
                    : HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        var locked = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "lockout@kappahl.example",
            password = "SecondHandDemo!2026"
        });

        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    private async Task<HttpClient> LoginAs(string email)
    {
        var client = fixture.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "SecondHandDemo!2026"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = await response.Content.ReadFromJsonAsync<JsonElement>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", data.GetProperty("token").GetString());

        return client;
    }

    [Fact]
    public async Task RegistrationFlowSavesTwoGarments()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");

        var catalog = await client.GetFromJsonAsync<JsonElement>(
            "/api/intakes/catalog");

        var category = catalog.GetProperty("categories")
            .EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == "Byxor");

        var categoryId = category.GetProperty("id").GetGuid();

        var intakeResponse = await client.PostAsync("/api/intakes", null);
        Assert.Equal(HttpStatusCode.OK, intakeResponse.StatusCode);

        var intake = await intakeResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var intakeId = intake.GetProperty("id").GetGuid();

        var request = new
        {
            brand = "Kappahl",
            categoryId,
            size = "M",
            condition = "B"
        };

        var first = await client.PostAsJsonAsync(
            $"/api/intakes/{intakeId}/garments", request);

        var second = await client.PostAsJsonAsync(
            $"/api/intakes/{intakeId}/garments", request);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var firstGarment = await first.Content.ReadFromJsonAsync<JsonElement>();
        var secondGarment = await second.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(84m, firstGarment.GetProperty("currentPrice").GetDecimal());

        Assert.NotEqual(
            firstGarment.GetProperty("garmentNumber").GetString(),
            secondGarment.GetProperty("garmentNumber").GetString());

        var intakes = await client.GetFromJsonAsync<JsonElement>(
            "/api/intakes/today");

        var saved = intakes.EnumerateArray()
            .Single(i => i.GetProperty("id").GetGuid() == intakeId);

        Assert.Equal(2, saved.GetProperty("count").GetInt32());
    }

    [Theory]
    [InlineData("coordinator@kappahl.example")]
    [InlineData("admin@kappahl.example")]
    public async Task OtherRolesCannotCreateIntake(string email)
    {
        using var client = await LoginAs(email);

        var response = await client.PostAsync("/api/intakes", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task MB1_StoreIsolation()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var syd = await LoginAs("staff.syd@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");

        var catalog = await nord.GetFromJsonAsync<JsonElement>(
            "/api/intakes/catalog");

        var category = catalog.GetProperty("categories")
            .EnumerateArray().First();

        var intakeResponse = await nord.PostAsync("/api/intakes", null);
        Assert.Equal(HttpStatusCode.OK, intakeResponse.StatusCode);

        var intake = await intakeResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var intakeId = intake.GetProperty("id").GetGuid();

        var request = new
        {
            brand = "Kappahl",
            categoryId = category.GetProperty("id").GetGuid(),
            size = "M",
            condition = "A"
        };

        var registered = await nord.PostAsJsonAsync(
            $"/api/intakes/{intakeId}/garments", request);

        Assert.Equal(HttpStatusCode.OK, registered.StatusCode);

        var garment = await registered.Content
            .ReadFromJsonAsync<JsonElement>();

        var garmentId = garment.GetProperty("id").GetGuid();

        var nordList = await nord.GetFromJsonAsync<JsonElement>("/api/garments");
        var sydList = await syd.GetFromJsonAsync<JsonElement>("/api/garments");

        Assert.Contains(nordList.EnumerateArray(),
            g => g.GetProperty("id").GetGuid() == garmentId);

        Assert.DoesNotContain(sydList.EnumerateArray(),
            g => g.GetProperty("id").GetGuid() == garmentId);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await syd.GetAsync($"/api/garments/{garmentId}")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await syd.PostAsJsonAsync(
                $"/api/intakes/{intakeId}/garments", request)).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await coordinator.GetAsync($"/api/garments/{garmentId}")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/garments")).StatusCode);
    }
}
