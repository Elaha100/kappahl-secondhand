using Microsoft.Extensions.DependencyInjection;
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

    private static async Task<Guid> CreateActionGarment(HttpClient client)
    {
        var intakeResponse = await client.PostAsJsonAsync(
            "/api/intakes", new object());

        intakeResponse.EnsureSuccessStatusCode();

        var intake = await intakeResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var intakeId = intake.GetProperty("id").GetGuid();

        var response = await client.PostAsJsonAsync(
            $"/api/intakes/{intakeId}/garments",
            new
            {
                brand = "Kappahl",
                categoryId = Guid.Parse(
                    "20000000-0000-0000-0000-000000000002"),
                size = "M",
                condition = "A"
            });

        response.EnsureSuccessStatusCode();

        var garment = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return garment.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task MB3_PriceAdjustmentUsesOriginalPrice()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");
        var id = await CreateActionGarment(client);

        var garment = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        var original = garment.GetProperty("originalSuggestedPrice")
            .GetDecimal();

        var upper = decimal.Floor(original * 1.2m);
        var lower = decimal.Ceiling(original * 0.8m);

        var valid = await client.PostAsJsonAsync(
            $"/api/garments/{id}/price",
            new { price = upper, reason = "Test adjustment" });

        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);

        var repeated = await client.PostAsJsonAsync(
            $"/api/garments/{id}/price",
            new { price = upper + 1, reason = "Repeated adjustment" });

        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);

        var missingReason = await client.PostAsJsonAsync(
            $"/api/garments/{id}/price",
            new { price = lower, reason = "" });

        Assert.Equal(HttpStatusCode.BadRequest, missingReason.StatusCode);

        var secondValid = await client.PostAsJsonAsync(
            $"/api/garments/{id}/price",
            new { price = lower, reason = "Second adjustment" });

        Assert.Equal(HttpStatusCode.OK, secondValid.StatusCode);

        var updated = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal(original, updated.GetProperty(
            "originalSuggestedPrice").GetDecimal());

        Assert.Equal(lower, updated.GetProperty(
            "currentPrice").GetDecimal());
    }

    [Fact]
    public async Task MB2_SoldGarmentCannotBeChanged()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");
        var id = await CreateActionGarment(client);

        var sold = await client.PostAsJsonAsync(
            $"/api/garments/{id}/sell", new object());

        Assert.Equal(HttpStatusCode.OK, sold.StatusCode);

        var garment = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal("Sold", garment.GetProperty("status").GetString());

        var price = await client.PostAsJsonAsync(
            $"/api/garments/{id}/price",
            new { price = 120, reason = "Not allowed" });

        Assert.Equal(HttpStatusCode.Conflict, price.StatusCode);

        var correction = await client.PostAsJsonAsync(
            $"/api/garments/{id}/correct",
            new
            {
                categoryId = garment.GetProperty("categoryId").GetGuid(),
                size = "L",
                condition = "B"
            });

        Assert.Equal(HttpStatusCode.Conflict, correction.StatusCode);

        var undo = await client.PostAsJsonAsync(
            $"/api/garments/{id}/undo-sale", new object());

        Assert.Equal(HttpStatusCode.OK, undo.StatusCode);

        var updated = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal("Available", updated.GetProperty("status").GetString());
    }

    [Fact]
    public async Task InvalidationRequiresReasonAndPreservesHistory()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");
        var id = await CreateActionGarment(client);

        var missingReason = await client.PostAsJsonAsync(
            $"/api/garments/{id}/invalidate",
            new { reason = "" });

        Assert.Equal(HttpStatusCode.BadRequest, missingReason.StatusCode);

        var valid = await client.PostAsJsonAsync(
            $"/api/garments/{id}/invalidate",
            new { reason = "Duplicate registration" });

        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);

        var garment = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal("Invalid", garment.GetProperty("status").GetString());

        var history = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}/history");

        Assert.Contains(history.EnumerateArray(), item =>
            item.GetProperty("action").GetString() == "Invalidated" &&
            item.GetProperty("reason").GetString() == "Duplicate registration");
    }

    [Fact]
    public async Task OtherStoreCannotModifyGarment()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var syd = await LoginAs("staff.syd@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");

        var id = await CreateActionGarment(nord);

        var sold = await syd.PostAsJsonAsync(
            $"/api/garments/{id}/sell", new object());

        Assert.Equal(HttpStatusCode.Forbidden, sold.StatusCode);

        var price = await syd.PostAsJsonAsync(
            $"/api/garments/{id}/price",
            new { price = 120, reason = "Forbidden" });

        Assert.Equal(HttpStatusCode.Forbidden, price.StatusCode);

        var invalid = await syd.PostAsJsonAsync(
            $"/api/garments/{id}/invalidate",
            new { reason = "Forbidden" });

        Assert.Equal(HttpStatusCode.Forbidden, invalid.StatusCode);

        var history = await syd.GetAsync(
            $"/api/garments/{id}/history");

        Assert.Equal(HttpStatusCode.Forbidden, history.StatusCode);

        var coordinatorSale = await coordinator.PostAsJsonAsync(
            $"/api/garments/{id}/sell", new object());

        Assert.Equal(HttpStatusCode.Forbidden, coordinatorSale.StatusCode);
    }

    [Fact]
    public async Task CorrectionRecalculatesPrice()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");
        var id = await CreateActionGarment(client);

        var garment = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        var categoryId = garment.GetProperty("categoryId").GetGuid();

        var invalid = await client.PostAsJsonAsync(
            $"/api/garments/{id}/correct",
            new { categoryId, size = "INVALID", condition = "B" });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var valid = await client.PostAsJsonAsync(
            $"/api/garments/{id}/correct",
            new { categoryId, size = "L", condition = "B" });

        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);

        var updated = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal("L", updated.GetProperty("size").GetString());
        Assert.Equal("B", updated.GetProperty("condition").GetString());
        Assert.Equal(84m, updated.GetProperty("currentPrice").GetDecimal());
    }


    private async Task SetGarmentAge(Guid id, int days)
    {
        using var scope = fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var garment = await db.Garments.SingleAsync(g => g.Id == id);

        garment.RegisteredAt = DateTime.UtcNow
            .AddDays(-days).AddMinutes(-1);

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task RecyclingListFiltersAgeStoreAndStatus()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var syd = await LoginAs("staff.syd@kappahl.example");

        var eligible = await CreateActionGarment(nord);
        var recent = await CreateActionGarment(nord);
        var otherStore = await CreateActionGarment(syd);
        var sold = await CreateActionGarment(nord);

        await SetGarmentAge(eligible, 60);
        await SetGarmentAge(recent, 59);
        await SetGarmentAge(otherStore, 65);
        await SetGarmentAge(sold, 70);

        var saleResponse = await nord.PostAsJsonAsync(
            $"/api/garments/{sold}/sell", new object());

        Assert.Equal(HttpStatusCode.OK, saleResponse.StatusCode);

        var list = await nord.GetFromJsonAsync<JsonElement>(
            "/api/recycling");

        Assert.Contains(list.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == eligible);

        Assert.DoesNotContain(list.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == recent);

        Assert.DoesNotContain(list.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == otherStore);

        Assert.DoesNotContain(list.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == sold);
    }

    [Fact]
    public async Task RecyclingRequiresAgeAndManualConfirmation()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");

        var id = await CreateActionGarment(client);

        var tooEarly = await client.PostAsJsonAsync(
            $"/api/garments/{id}/recycle", new object());

        Assert.Equal(HttpStatusCode.Conflict, tooEarly.StatusCode);

        await SetGarmentAge(id, 65);

        var before = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal("Available",
            before.GetProperty("status").GetString());

        var recycled = await client.PostAsJsonAsync(
            $"/api/garments/{id}/recycle", new object());

        Assert.Equal(HttpStatusCode.OK, recycled.StatusCode);

        var after = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}");

        Assert.Equal("Recycled",
            after.GetProperty("status").GetString());

        Assert.NotEqual(JsonValueKind.Null,
            after.GetProperty("recycledAt").ValueKind);

        var list = await client.GetFromJsonAsync<JsonElement>(
            "/api/recycling");

        Assert.DoesNotContain(list.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == id);

        var history = await client.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{id}/history");

        Assert.Contains(history.EnumerateArray(), item =>
            item.GetProperty("action").GetString() == "Recycled" &&
            item.GetProperty("email").GetString() ==
                "staff.nord@kappahl.example");
    }

    [Fact]
    public async Task RecyclingDeniesOtherStoreAndRoles()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var syd = await LoginAs("staff.syd@kappahl.example");
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");

        var id = await CreateActionGarment(nord);
        await SetGarmentAge(id, 65);

        var otherStore = await syd.PostAsJsonAsync(
            $"/api/garments/{id}/recycle", new object());

        Assert.Equal(HttpStatusCode.Forbidden, otherStore.StatusCode);

        var coordinatorAction = await coordinator.PostAsJsonAsync(
            $"/api/garments/{id}/recycle", new object());

        Assert.Equal(HttpStatusCode.Forbidden, coordinatorAction.StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await coordinator.GetAsync("/api/recycling")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/recycling")).StatusCode);
    }

    [Fact]
    public async Task OldSaleCannotBeUndone()
    {
        using var client = await LoginAs("staff.nord@kappahl.example");

        var id = await CreateActionGarment(client);

        var sold = await client.PostAsJsonAsync(
            $"/api/garments/{id}/sell", new object());

        Assert.Equal(HttpStatusCode.OK, sold.StatusCode);

        using (var scope = fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var garment = await db.Garments.SingleAsync(g => g.Id == id);

            garment.SoldAt = DateTime.UtcNow.AddDays(-1);

            await db.SaveChangesAsync();
        }

        var undo = await client.PostAsJsonAsync(
            $"/api/garments/{id}/undo-sale", new object());

        Assert.Equal(HttpStatusCode.Conflict, undo.StatusCode);
    }


    private static async Task<JsonElement> GetNordStatistics(
        HttpClient client)
    {
        var statistics = await client.GetFromJsonAsync<JsonElement>(
            "/api/statistics");

        return statistics.EnumerateArray().Single(item =>
            item.GetProperty("storeName").GetString() == "Demo Nord");
    }

    [Fact]
    public async Task StatisticsCountsValidGarmentsAndMatureCohort()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");

        var before = await GetNordStatistics(coordinator);

        var early = await CreateActionGarment(nord);
        var late = await CreateActionGarment(nord);
        var recycled = await CreateActionGarment(nord);
        var invalid = await CreateActionGarment(nord);
        var recent = await CreateActionGarment(nord);

        await SetGarmentAge(early, 40);
        await SetGarmentAge(late, 45);
        await SetGarmentAge(recycled, 65);
        await SetGarmentAge(invalid, 70);
        await SetGarmentAge(recent, 1);

        foreach (var id in new[] { early, late, recent })
        {
            var sale = await nord.PostAsJsonAsync(
                $"/api/garments/{id}/sell", new object());

            Assert.Equal(HttpStatusCode.OK, sale.StatusCode);
        }

        using (var scope = fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var garment = await db.Garments.SingleAsync(g => g.Id == early);

            garment.SoldAt = garment.RegisteredAt.AddDays(10);

            await db.SaveChangesAsync();
        }

        var recycling = await nord.PostAsJsonAsync(
            $"/api/garments/{recycled}/recycle", new object());

        Assert.Equal(HttpStatusCode.OK, recycling.StatusCode);

        var invalidation = await nord.PostAsJsonAsync(
            $"/api/garments/{invalid}/invalidate",
            new { reason = "Duplicate registration" });

        Assert.Equal(HttpStatusCode.OK, invalidation.StatusCode);

        var after = await GetNordStatistics(coordinator);

        int Count(JsonElement data, string key) =>
            data.GetProperty(key).GetInt32();

        Assert.Equal(
            Count(before, "registeredCount") + 4,
            Count(after, "registeredCount"));

        Assert.Equal(
            Count(before, "soldCount") + 3,
            Count(after, "soldCount"));

        Assert.Equal(
            Count(before, "recycledCount") + 1,
            Count(after, "recycledCount"));

        Assert.Equal(
            Count(before, "unsoldCount") + 1,
            Count(after, "unsoldCount"));

        Assert.Equal(
            Count(before, "eligibleFor30DayTarget") + 3,
            Count(after, "eligibleFor30DayTarget"));

        Assert.Equal(
            Count(before, "soldWithin30Days") + 1,
            Count(after, "soldWithin30Days"));

        var expectedSoldPercentage = Math.Round(
            Count(after, "soldCount") * 100m /
            Count(after, "registeredCount"), 1,
            MidpointRounding.AwayFromZero);

        Assert.Equal(expectedSoldPercentage,
            after.GetProperty("soldPercentage").GetDecimal());

        var expectedTargetPercentage = Math.Round(
            Count(after, "soldWithin30Days") * 100m /
            Count(after, "eligibleFor30DayTarget"), 1,
            MidpointRounding.AwayFromZero);

        Assert.Equal(expectedTargetPercentage,
            after.GetProperty("targetPercentage").GetDecimal());

        Assert.Equal(
            Count(after, "soldWithin30Days") * 2L >=
            Count(after, "eligibleFor30DayTarget"),
            after.GetProperty("targetReached").GetBoolean());

        var previousCount = Count(before, "registeredCount");

        var previousAverage = previousCount == 0
            ? 0
            : before.GetProperty("averageDaysOnHanger").GetDouble();

        var expectedAverage =
            (previousAverage * previousCount + 10 + 45 + 65 + 1) /
            (previousCount + 4);

        Assert.InRange(
            after.GetProperty("averageDaysOnHanger").GetDouble(),
            expectedAverage - 0.15,
            expectedAverage + 0.15);
    }

    [Fact]
    public async Task StatisticsUpdatesAfterSaleAndUndo()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");

        var id = await CreateActionGarment(nord);

        var before = await GetNordStatistics(coordinator);
        var originalSold = before.GetProperty("soldCount").GetInt32();

        var sale = await nord.PostAsJsonAsync(
            $"/api/garments/{id}/sell", new object());

        Assert.Equal(HttpStatusCode.OK, sale.StatusCode);

        var afterSale = await GetNordStatistics(coordinator);

        Assert.Equal(originalSold + 1,
            afterSale.GetProperty("soldCount").GetInt32());

        var undo = await nord.PostAsJsonAsync(
            $"/api/garments/{id}/undo-sale", new object());

        Assert.Equal(HttpStatusCode.OK, undo.StatusCode);

        var afterUndo = await GetNordStatistics(coordinator);

        Assert.Equal(originalSold,
            afterUndo.GetProperty("soldCount").GetInt32());
    }

    [Fact]
    public async Task StatisticsHandlesEmptyStoresAndRejectsOtherRoles()
    {
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");

        Assert.Equal(HttpStatusCode.Forbidden,
            (await nord.GetAsync("/api/statistics")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/statistics")).StatusCode);

        using var scope = fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var store = new Kappahl.Domain.Entities.Store
        {
            StoreNumber = "STAT-" + Guid.NewGuid().ToString("N")[..8],
            Name = "Empty Statistics Test Store",
            IsActive = true
        };

        db.Stores.Add(store);
        await db.SaveChangesAsync();

        try
        {
            var response = await coordinator.GetFromJsonAsync<JsonElement>(
                "/api/statistics");

            var empty = response.EnumerateArray().Single(item =>
                item.GetProperty("storeId").GetGuid() == store.Id);

            Assert.Equal(0,
                empty.GetProperty("registeredCount").GetInt32());

            Assert.Equal(JsonValueKind.Null,
                empty.GetProperty("soldPercentage").ValueKind);

            Assert.Equal(JsonValueKind.Null,
                empty.GetProperty("averageDaysOnHanger").ValueKind);

            Assert.Equal(JsonValueKind.Null,
                empty.GetProperty("targetPercentage").ValueKind);
        }
        finally
        {
            db.Stores.Remove(store);
            await db.SaveChangesAsync();
        }
    }


    private static async Task<Guid> CreateTestCategory(
        HttpClient coordinator, decimal basePrice)
    {
        var response = await coordinator.PostAsJsonAsync(
            "/api/categories",
            new
            {
                name = "ZZ Test " + Guid.NewGuid().ToString("N"),
                basePrice
            });

        response.EnsureSuccessStatusCode();

        var category = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return category.GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> RegisterWithCategory(
        HttpClient client, Guid categoryId, string condition)
    {
        var intakeResponse = await client.PostAsJsonAsync(
            "/api/intakes", new object());

        intakeResponse.EnsureSuccessStatusCode();

        var intake = await intakeResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var intakeId = intake.GetProperty("id").GetGuid();

        return await client.PostAsJsonAsync(
            $"/api/intakes/{intakeId}/garments",
            new
            {
                brand = "Kappahl",
                categoryId,
                size = "M",
                condition
            });
    }

    private static async Task<Guid> RegisterCategoryGarment(
        HttpClient client, Guid categoryId, string condition)
    {
        var response = await RegisterWithCategory(
            client, categoryId, condition);

        response.EnsureSuccessStatusCode();

        var garment = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return garment.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task CentralPriceRulesPreserveHistoricalPrices()
    {
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var syd = await LoginAs("staff.syd@kappahl.example");

        var categoryId = await CreateTestCategory(coordinator, 100m);

        var oldId = await RegisterCategoryGarment(
            nord, categoryId, "A");

        var invalidPrice = await coordinator.PostAsJsonAsync(
            $"/api/categories/{categoryId}/price",
            new { basePrice = -50 });

        Assert.Equal(HttpStatusCode.BadRequest, invalidPrice.StatusCode);

        var update = await coordinator.PostAsJsonAsync(
            $"/api/categories/{categoryId}/price",
            new { basePrice = 200 });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var oldGarment = await nord.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{oldId}");

        Assert.Equal(100m,
            oldGarment.GetProperty("currentPrice").GetDecimal());

        var corrected = await nord.PostAsJsonAsync(
            $"/api/garments/{oldId}/correct",
            new { categoryId, size = "M", condition = "B" });

        Assert.Equal(HttpStatusCode.OK, corrected.StatusCode);

        var oldCorrected = await nord.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{oldId}");

        Assert.Equal(70m,
            oldCorrected.GetProperty("currentPrice").GetDecimal());

        var nordId = await RegisterCategoryGarment(
            nord, categoryId, "B");

        var sydId = await RegisterCategoryGarment(
            syd, categoryId, "B");

        var newNord = await nord.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{nordId}");

        var newSyd = await syd.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{sydId}");

        Assert.Equal(140m,
            newNord.GetProperty("currentPrice").GetDecimal());

        Assert.Equal(140m,
            newSyd.GetProperty("currentPrice").GetDecimal());

        var history = await coordinator.GetFromJsonAsync<JsonElement>(
            $"/api/categories/{categoryId}/history");

        Assert.Equal(2, history.GetProperty("rules").GetArrayLength());

        Assert.Contains(
            history.GetProperty("changes").EnumerateArray(),
            item => item.GetProperty("action").GetString() ==
                "BasePriceChanged" &&
                item.GetProperty("email").GetString() ==
                "coordinator@kappahl.example");
    }

    [Fact]
    public async Task CategoryDeactivationPreservesExistingGarments()
    {
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");
        using var nord = await LoginAs("staff.nord@kappahl.example");

        var invalid = await coordinator.PostAsJsonAsync(
            "/api/categories",
            new { name = "", basePrice = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var categoryId = await CreateTestCategory(coordinator, 90m);

        var garmentId = await RegisterCategoryGarment(
            nord, categoryId, "A");

        var before = await GetNordStatistics(coordinator);

        var deactivate = await coordinator.PostAsJsonAsync(
            $"/api/categories/{categoryId}/deactivate", new object());

        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var catalogue = await coordinator.GetFromJsonAsync<JsonElement>(
            "/api/categories");

        var category = catalogue.EnumerateArray().Single(item =>
            item.GetProperty("id").GetGuid() == categoryId);

        Assert.False(category.GetProperty("isActive").GetBoolean());

        var rejected = await RegisterWithCategory(
            nord, categoryId, "A");

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        var garment = await nord.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{garmentId}");

        Assert.Equal(categoryId,
            garment.GetProperty("categoryId").GetGuid());

        Assert.Equal(90m,
            garment.GetProperty("currentPrice").GetDecimal());

        var after = await GetNordStatistics(coordinator);

        Assert.Equal(
            before.GetProperty("registeredCount").GetInt32(),
            after.GetProperty("registeredCount").GetInt32());

        var history = await coordinator.GetFromJsonAsync<JsonElement>(
            $"/api/categories/{categoryId}/history");

        Assert.Contains(
            history.GetProperty("changes").EnumerateArray(),
            item => item.GetProperty("action").GetString() ==
                "CategoryDeactivated");
    }

    [Fact]
    public async Task MB4_CategoryManagementRequiresCoordinator()
    {
        using var coordinator = await LoginAs(
            "coordinator@kappahl.example");
        using var nord = await LoginAs("staff.nord@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");

        var categoryId = await CreateTestCategory(coordinator, 100m);

        foreach (var client in new[] { nord, admin })
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/categories")).StatusCode);

            var create = await client.PostAsJsonAsync(
                "/api/categories",
                new { name = "Forbidden", basePrice = 100 });

            Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);

            var update = await client.PostAsJsonAsync(
                $"/api/categories/{categoryId}/price",
                new { basePrice = 200 });

            Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);

            var deactivate = await client.PostAsJsonAsync(
                $"/api/categories/{categoryId}/deactivate", new object());

            Assert.Equal(HttpStatusCode.Forbidden, deactivate.StatusCode);
        }
    }


    [Fact]
    public async Task Admin_UserLifecycle_AndTokenRevocation()
    {
        using var admin = await LoginAs("admin@kappahl.example");

        var email = $"test-{Guid.NewGuid():N}@kappahl.example";
        var newEmail = $"updated-{Guid.NewGuid():N}@kappahl.example";

        var storeId = Guid.Parse(
            "10000000-0000-0000-0000-000000000001");

        var create = await admin.PostAsJsonAsync("/api/admin/users", new
        {
            email,
            password = "SecondHandDemo!2026",
            role = "StoreStaff",
            storeId
        });

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var created = await create.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();

        using var staff = await LoginAs(email);

        Assert.Equal(HttpStatusCode.OK,
            (await staff.GetAsync("/api/auth/me")).StatusCode);

        var update = await admin.PutAsJsonAsync(
            $"/api/admin/users/{id}", new
            {
                email = newEmail,
                role = "Coordinator",
                storeId = (Guid?)null
            });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var oldToken = await staff.GetAsync("/api/auth/me");

        Assert.Contains(oldToken.StatusCode, new[]
        {
            HttpStatusCode.Unauthorized,
            HttpStatusCode.Forbidden
        });

        using var coordinator = await LoginAs(newEmail);

        Assert.Equal(HttpStatusCode.OK,
            (await coordinator.GetAsync("/api/statistics")).StatusCode);

        var deactivate = await admin.PostAsync(
            $"/api/admin/users/{id}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var revoked = await coordinator.GetAsync("/api/auth/me");

        Assert.Contains(revoked.StatusCode, new[]
        {
            HttpStatusCode.Unauthorized,
            HttpStatusCode.Forbidden
        });

        using var anonymous = fixture.CreateClient();

        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new
        {
            email = newEmail,
            password = "SecondHandDemo!2026"
        });

        Assert.False(login.IsSuccessStatusCode);

        var accounts = await admin.GetFromJsonAsync<JsonElement>(
            "/api/admin/users");

        var account = accounts.EnumerateArray()
            .Single(u => u.GetProperty("id").GetGuid() == id);

        Assert.False(account.GetProperty("isActive").GetBoolean());
        Assert.Equal("Coordinator", account.GetProperty("role").GetString());
        Assert.False(account.TryGetProperty("passwordHash", out _));

        using var scope = fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (var action in new[]
        {
            "UserCreated",
            "UserUpdated",
            "UserDeactivated"
        })
        {
            Assert.True(await db.AuditLogs.AnyAsync(a =>
                a.EntityId == id && a.Action == action));
        }
    }

    [Fact]
    public async Task Admin_RejectsInvalidAndDuplicateAccounts()
    {
        using var admin = await LoginAs("admin@kappahl.example");

        var missingStore = await admin.PostAsJsonAsync("/api/admin/users", new
        {
            email = $"invalid-{Guid.NewGuid():N}@kappahl.example",
            password = "SecondHandDemo!2026",
            role = "StoreStaff"
        });

        Assert.Equal(HttpStatusCode.BadRequest, missingStore.StatusCode);

        var duplicate = await admin.PostAsJsonAsync("/api/admin/users", new
        {
            email = "ADMIN@KAPPAHL.EXAMPLE",
            password = "SecondHandDemo!2026",
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

        var invalidRole = await admin.PostAsJsonAsync("/api/admin/users", new
        {
            email = $"invalid-{Guid.NewGuid():N}@kappahl.example",
            password = "SecondHandDemo!2026",
            role = "Unknown"
        });

        Assert.Equal(HttpStatusCode.BadRequest, invalidRole.StatusCode);

        var invalidEmail = await admin.PostAsJsonAsync("/api/admin/users", new
        {
            email = "not-an-email",
            password = "SecondHandDemo!2026",
            role = "Coordinator"
        });

        Assert.Equal(HttpStatusCode.BadRequest, invalidEmail.StatusCode);
    }

    [Fact]
    public async Task Admin_StoreClosure_PreservesGarmentsAndIdentifiesRecycling()
    {
        using var admin = await LoginAs("admin@kappahl.example");

        var number = "T" + Guid.NewGuid().ToString("N")[..12];

        var create = await admin.PostAsJsonAsync("/api/admin/stores", new
        {
            storeNumber = number,
            name = "Testbutik"
        });

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var data = await create.Content.ReadFromJsonAsync<JsonElement>();
        var storeId = data.GetProperty("id").GetGuid();

        var duplicate = await admin.PostAsJsonAsync("/api/admin/stores", new
        {
            storeNumber = number.ToLowerInvariant(),
            name = "Duplicerad butik"
        });

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

        var update = await admin.PutAsJsonAsync(
            $"/api/admin/stores/{storeId}", new
            {
                storeNumber = number,
                name = "Uppdaterad testbutik"
            });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var email = $"store-{Guid.NewGuid():N}@kappahl.example";

        var account = await admin.PostAsJsonAsync("/api/admin/users", new
        {
            email,
            password = "SecondHandDemo!2026",
            role = "StoreStaff",
            storeId
        });

        Assert.Equal(HttpStatusCode.OK, account.StatusCode);

        using var staff = await LoginAs(email);

        var garmentId = await CreateActionGarment(staff);

        var close = await admin.PostAsync(
            $"/api/admin/stores/{storeId}/deactivate", null);

        Assert.Equal(HttpStatusCode.OK, close.StatusCode);

        var closure = await close.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(closure.GetProperty("isActive").GetBoolean());

        Assert.Equal(1,
            closure.GetProperty("recyclingRequired").GetInt32());

        var denied = await staff.PostAsJsonAsync(
            "/api/intakes", new { });

        Assert.Contains(denied.StatusCode, new[]
        {
            HttpStatusCode.Unauthorized,
            HttpStatusCode.Forbidden
        });

        using var coordinator = await LoginAs("coordinator@kappahl.example");

        Assert.Equal(HttpStatusCode.OK,
            (await coordinator.GetAsync(
                $"/api/garments/{garmentId}")).StatusCode);

        using var scope = fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var store = await db.Stores.SingleAsync(s => s.Id == storeId);
        Assert.False(store.IsActive);

        var garment = await db.Garments.SingleAsync(g => g.Id == garmentId);
        Assert.Equal("Available", garment.Status.ToString());

        Assert.True(await db.AuditLogs.AnyAsync(a =>
            a.EntityId == storeId && a.Action == "StoreDeactivated"));

        Assert.True(await db.AuditLogs.AnyAsync(a =>
            a.GarmentId == garmentId &&
            a.Action == "StoreClosedRecyclingRequired"));
    }

    [Fact]
    public async Task MB4_AdminFunctions_EnforceRoleBoundaries()
    {
        using var staff = await LoginAs("staff.nord@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");

        foreach (var client in new[] { staff, coordinator })
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/admin/users")).StatusCode);

            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/admin/stores")).StatusCode);

            var response = await client.PostAsJsonAsync(
                "/api/admin/users", new
                {
                    email = "forbidden@kappahl.example",
                    password = "SecondHandDemo!2026",
                    role = "Admin"
                });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/garments")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/statistics")).StatusCode);
    }


    [Fact]
    public async Task Recycling_CanBeUndoneSameDay()
    {
        using var staff = await LoginAs("staff.nord@kappahl.example");
        using var otherStore = await LoginAs("staff.syd@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");

        var id = await CreateActionGarment(staff);
        await SetGarmentAge(id, 61);

        var recycle = await staff.PostAsync(
            $"/api/garments/{id}/recycle", null);

        Assert.Equal(HttpStatusCode.OK, recycle.StatusCode);

        var today = await staff.GetFromJsonAsync<JsonElement>(
            "/api/recycling/today");

        Assert.Contains(today.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == id);

        var otherToday = await otherStore.GetFromJsonAsync<JsonElement>(
            "/api/recycling/today");

        Assert.DoesNotContain(otherToday.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == id);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await otherStore.PostAsync(
                $"/api/garments/{id}/undo-recycling", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await coordinator.PostAsync(
                $"/api/garments/{id}/undo-recycling", null)).StatusCode);

        var undo = await staff.PostAsync(
            $"/api/garments/{id}/undo-recycling", null);

        Assert.Equal(HttpStatusCode.OK, undo.StatusCode);

        var eligible = await staff.GetFromJsonAsync<JsonElement>(
            "/api/recycling");

        Assert.Contains(eligible.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == id);

        var updatedToday = await staff.GetFromJsonAsync<JsonElement>(
            "/api/recycling/today");

        Assert.DoesNotContain(updatedToday.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == id);

        using var scope = fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var garment = await db.Garments.SingleAsync(g => g.Id == id);

        Assert.Equal("Available", garment.Status.ToString());
        Assert.Null(garment.RecycledAt);

        Assert.True(await db.AuditLogs.AnyAsync(a =>
            a.GarmentId == id && a.Action == "RecyclingUndone"));

        Assert.Equal(HttpStatusCode.Conflict,
            (await staff.PostAsync(
                $"/api/garments/{id}/undo-recycling", null)).StatusCode);
    }

    [Fact]
    public async Task Recycling_CannotBeUndoneFromEarlierDay()
    {
        using var staff = await LoginAs("staff.nord@kappahl.example");

        var id = await CreateActionGarment(staff);
        await SetGarmentAge(id, 65);

        Assert.Equal(HttpStatusCode.OK,
            (await staff.PostAsync(
                $"/api/garments/{id}/recycle", null)).StatusCode);

        using (var scope = fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var garment = await db.Garments.SingleAsync(g => g.Id == id);
            garment.RecycledAt = DateTime.UtcNow.AddDays(-2);

            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Conflict,
            (await staff.PostAsync(
                $"/api/garments/{id}/undo-recycling", null)).StatusCode);

        var today = await staff.GetFromJsonAsync<JsonElement>(
            "/api/recycling/today");

        Assert.DoesNotContain(today.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == id);

        using var verification = fixture.Factory.Services.CreateScope();

        var verificationDb =
            verification.ServiceProvider.GetRequiredService<AppDbContext>();

        var unchanged = await verificationDb.Garments
            .SingleAsync(g => g.Id == id);

        Assert.Equal("Recycled", unchanged.Status.ToString());
    }

    [Fact]
    public async Task Coordinator_CanReviewGarmentsAndPriceHistory()
    {
        using var north = await LoginAs("staff.nord@kappahl.example");
        using var south = await LoginAs("staff.syd@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");

        var northId = await CreateActionGarment(north);
        var southId = await CreateActionGarment(south);

        var original = await coordinator.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{northId}");

        var originalPrice = original.GetProperty(
            "originalSuggestedPrice").GetDecimal();

        var adjustedPrice = originalPrice + 1m;

        var adjustment = await north.PostAsJsonAsync(
            $"/api/garments/{northId}/price", new
            {
                price = adjustedPrice,
                reason = "Test av manuell prisjustering"
            });

        Assert.Equal(HttpStatusCode.OK, adjustment.StatusCode);

        var garments = await coordinator.GetFromJsonAsync<JsonElement>(
            "/api/garments");

        Assert.Contains(garments.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == northId);

        Assert.Contains(garments.EnumerateArray(), g =>
            g.GetProperty("id").GetGuid() == southId);

        var detail = await coordinator.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{northId}");

        Assert.Equal(originalPrice,
            detail.GetProperty("originalSuggestedPrice").GetDecimal());

        Assert.Equal(adjustedPrice,
            detail.GetProperty("currentPrice").GetDecimal());

        Assert.Equal("Available",
            detail.GetProperty("status").GetString());

        var history = await coordinator.GetFromJsonAsync<JsonElement>(
            $"/api/garments/{northId}/history");

        var log = history.EnumerateArray().First(a =>
            a.GetProperty("action").GetString() == "PriceAdjusted");

        Assert.Equal("Test av manuell prisjustering",
            log.GetProperty("reason").GetString());

        Assert.Equal("staff.nord@kappahl.example",
            log.GetProperty("email").GetString());

        Assert.True(log.TryGetProperty("createdAt", out _));

        Assert.Equal(HttpStatusCode.Forbidden,
            (await coordinator.PostAsync(
                $"/api/garments/{northId}/sell", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/garments")).StatusCode);
    }


    [Fact]
    public async Task Security_DeniedRequestsLeaveDatabaseUnchanged()
    {
        using var north = await LoginAs("staff.nord@kappahl.example");
        using var south = await LoginAs("staff.syd@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");
        using var admin = await LoginAs("admin@kappahl.example");
        using var anonymous = fixture.CreateClient();

        var id = await CreateActionGarment(north);

        using var initialScope = fixture.Factory.Services.CreateScope();

        var initialDb =
            initialScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var before = await initialDb.Garments.AsNoTracking()
            .SingleAsync(g => g.Id == id);

        var auditCount = await initialDb.AuditLogs.CountAsync(
            a => a.GarmentId == id);

        var ruleCount = await initialDb.PriceRules.CountAsync(
            r => r.CategoryId == before.CategoryId);

        var read = await south.GetAsync($"/api/garments/{id}");

        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);

        var body = await read.Content.ReadAsStringAsync();

        Assert.False(body.Contains(before.GarmentNumber,
            StringComparison.OrdinalIgnoreCase));

        Assert.False(body.Contains(id.ToString(),
            StringComparison.OrdinalIgnoreCase));

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync($"/api/garments/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await south.GetAsync(
                $"/api/garments/{id}/history")).StatusCode);

        foreach (var client in new[] { south, coordinator })
        {
            var price = await client.PostAsJsonAsync(
                $"/api/garments/{id}/price", new
                {
                    price = before.CurrentPrice,
                    reason = "Obehörigt försök"
                });

            Assert.Equal(HttpStatusCode.Forbidden, price.StatusCode);

            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.PostAsync(
                    $"/api/garments/{id}/sell", null)).StatusCode);

            var correction = await client.PostAsJsonAsync(
                $"/api/garments/{id}/correct", new
                {
                    categoryId = before.CategoryId,
                    size = before.Size,
                    condition = before.Condition
                });

            Assert.Equal(HttpStatusCode.Forbidden, correction.StatusCode);
        }

        var ruleChange = await north.PostAsJsonAsync(
            $"/api/categories/{before.CategoryId}/price", new
            {
                basePrice = 999m
            });

        Assert.Equal(HttpStatusCode.Forbidden, ruleChange.StatusCode);

        var blockedEmail =
            $"blocked-{Guid.NewGuid():N}@kappahl.example";

        foreach (var client in new[] { north, coordinator })
        {
            var createUser = await client.PostAsJsonAsync(
                "/api/admin/users", new
                {
                    email = blockedEmail,
                    password = "SecondHandDemo!2026",
                    role = "Admin"
                });

            Assert.Equal(HttpStatusCode.Forbidden, createUser.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/garments")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await admin.GetAsync("/api/statistics")).StatusCode);

        using var finalScope = fixture.Factory.Services.CreateScope();

        var db = finalScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var after = await db.Garments.AsNoTracking()
            .SingleAsync(g => g.Id == id);

        Assert.Equal(before.CurrentPrice, after.CurrentPrice);
        Assert.Equal(before.OriginalSuggestedPrice, after.OriginalSuggestedPrice);
        Assert.Equal(before.Status, after.Status);
        Assert.Equal(before.CategoryId, after.CategoryId);
        Assert.Equal(before.Size, after.Size);
        Assert.Equal(before.Condition, after.Condition);
        Assert.Equal(before.SoldAt, after.SoldAt);
        Assert.Equal(before.RecycledAt, after.RecycledAt);

        Assert.Equal(auditCount, await db.AuditLogs.CountAsync(
            a => a.GarmentId == id));

        Assert.Equal(ruleCount, await db.PriceRules.CountAsync(
            r => r.CategoryId == before.CategoryId));

        Assert.False(await db.Users.AnyAsync(
            u => u.Email == blockedEmail));
    }

    [Fact]
    public async Task Security_PriceBoundariesAndSoldPriceProtection()
    {
        using var staff = await LoginAs("staff.nord@kappahl.example");
        using var coordinator = await LoginAs("coordinator@kappahl.example");

        var categoryId = await CreateTestCategory(coordinator, 100m);

        var id = await RegisterCategoryGarment(
            staff, categoryId, "A");

        async Task VerifyPrice(decimal expected, string status)
        {
            var detail = await staff.GetFromJsonAsync<JsonElement>(
                $"/api/garments/{id}");

            Assert.Equal(100m,
                detail.GetProperty("originalSuggestedPrice").GetDecimal());

            Assert.Equal(expected,
                detail.GetProperty("currentPrice").GetDecimal());

            Assert.Equal(status,
                detail.GetProperty("status").GetString());
        }

        await VerifyPrice(100m, "Available");

        foreach (var price in new[] { 80m, 120m })
        {
            var accepted = await staff.PostAsJsonAsync(
                $"/api/garments/{id}/price", new
                {
                    price,
                    reason = "Test av tillåten prisgräns"
                });

            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
            await VerifyPrice(price, "Available");
        }

        foreach (var price in new[] { 79m, 121m, 144m })
        {
            var denied = await staff.PostAsJsonAsync(
                $"/api/garments/{id}/price", new
                {
                    price,
                    reason = "Test av otillåten prisgräns"
                });

            Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);

            await VerifyPrice(120m, "Available");
        }

        var missingReason = await staff.PostAsJsonAsync(
            $"/api/garments/{id}/price", new
            {
                price = 100m,
                reason = ""
            });

        Assert.Equal(HttpStatusCode.BadRequest, missingReason.StatusCode);

        await VerifyPrice(120m, "Available");

        var sold = await staff.PostAsync(
            $"/api/garments/{id}/sell", null);

        Assert.Equal(HttpStatusCode.OK, sold.StatusCode);

        var changeSold = await staff.PostAsJsonAsync(
            $"/api/garments/{id}/price", new
            {
                price = 100m,
                reason = "Försök ändra sålt plagg"
            });

        Assert.Equal(HttpStatusCode.Conflict, changeSold.StatusCode);

        await VerifyPrice(120m, "Sold");

        using var scope = fixture.Factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var garment = await db.Garments.AsNoTracking()
            .SingleAsync(g => g.Id == id);

        Assert.Equal(120m, garment.CurrentPrice);
        Assert.Equal("Sold", garment.Status.ToString());

        Assert.Equal(2, await db.AuditLogs.CountAsync(a =>
            a.GarmentId == id && a.Action == "PriceAdjusted"));
    }

}
