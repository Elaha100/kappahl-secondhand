using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "Coordinator")]
[Route("api/statistics")]
public class StatisticsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetStatistics()
    {
        var now = DateTime.UtcNow;

        var stores = await db.Stores.AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        var garments = await (
            from garment in db.Garments.AsNoTracking()
            join intake in db.Intakes on garment.IntakeId equals intake.Id
            where garment.Status != GarmentStatus.Invalid
            select new
            {
                intake.StoreId,
                garment.Status,
                garment.RegisteredAt,
                garment.SoldAt,
                garment.RecycledAt
            }).ToListAsync();

        var groups = garments.ToLookup(g => g.StoreId);

        var statistics = stores.Select(store =>
        {
            var items = groups[store.Id].ToList();

            var registered = items.Count;

            var sold = items.Count(g =>
                g.Status == GarmentStatus.Sold);

            var recycled = items.Count(g =>
                g.Status == GarmentStatus.Recycled);

            var available = items.Count(g =>
                g.Status == GarmentStatus.Available);

            var eligible = items.Where(g =>
                g.RegisteredAt <= now.AddDays(-30)).ToList();

            var soldWithin30 = eligible.Count(g =>
                g.Status == GarmentStatus.Sold &&
                g.SoldAt.HasValue &&
                g.SoldAt.Value >= g.RegisteredAt &&
                g.SoldAt.Value <= g.RegisteredAt.AddDays(30));

            double? averageDays = registered == 0
                ? null
                : Math.Round(items.Average(g =>
                {
                    var end = g.Status switch
                    {
                        GarmentStatus.Sold => g.SoldAt ?? now,
                        GarmentStatus.Recycled => g.RecycledAt ?? now,
                        _ => now
                    };

                    return Math.Max(0,
                        (end - g.RegisteredAt).TotalDays);
                }), 1);

            return new
            {
                storeId = store.Id,
                storeName = store.Name,
                isActive = store.IsActive,
                registeredCount = registered,
                soldCount = sold,
                recycledCount = recycled,
                availableCount = available,
                unsoldCount = registered - sold,
                soldPercentage = Percentage(sold, registered),
                averageDaysOnHanger = averageDays,
                eligibleFor30DayTarget = eligible.Count,
                soldWithin30Days = soldWithin30,
                targetPercentage = Percentage(
                    soldWithin30, eligible.Count),
                targetReached = eligible.Count == 0
                    ? (bool?)null
                    : soldWithin30 * 2L >= eligible.Count
            };
        }).ToList();

        return Ok(statistics);
    }

    private static decimal? Percentage(int count, int total)
    {
        if (total == 0)
            return null;

        return Math.Round(
            count * 100m / total, 1,
            MidpointRounding.AwayFromZero);
    }
}
