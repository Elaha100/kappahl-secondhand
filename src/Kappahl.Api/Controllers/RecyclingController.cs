using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "StoreStaff")]
[Route("api/recycling")]
public class RecyclingController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetEligible()
    {
        var userId = Guid.Parse(User.FindFirst("sub")!.Value);

        var user = await db.Users.AsNoTracking()
            .SingleAsync(u => u.Id == userId);

        if (user.StoreId == null)
            return Forbid();

        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(-60);

        var garments = await (
            from garment in db.Garments.AsNoTracking()
            join intake in db.Intakes on garment.IntakeId equals intake.Id
            join category in db.Categories on garment.CategoryId equals category.Id
            where intake.StoreId == user.StoreId &&
                  garment.Status == GarmentStatus.Available &&
                  garment.RegisteredAt <= cutoff
            orderby garment.RegisteredAt
            select new
            {
                garment.Id,
                garment.GarmentNumber,
                garment.Brand,
                Category = category.Name,
                garment.Size,
                garment.Condition,
                garment.CurrentPrice,
                garment.RegisteredAt
            }).ToListAsync();

        return Ok(garments.Select(g => new
        {
            g.Id,
            g.GarmentNumber,
            g.Brand,
            g.Category,
            g.Size,
            g.Condition,
            g.CurrentPrice,
            g.RegisteredAt,
            daysOnHanger = (int)(now - g.RegisteredAt).TotalDays
        }));
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetRecycledToday()
    {
        var userId = Guid.Parse(User.FindFirst("sub")!.Value);

        var user = await db.Users.AsNoTracking()
            .SingleAsync(u => u.Id == userId);

        if (user.StoreId == null)
            return Forbid();

        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

        var today = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, zone).Date;

        var start = TimeZoneInfo.ConvertTimeToUtc(today, zone);
        var end = TimeZoneInfo.ConvertTimeToUtc(today.AddDays(1), zone);

        var garments = await (
            from garment in db.Garments.AsNoTracking()
            join intake in db.Intakes on garment.IntakeId equals intake.Id
            join category in db.Categories on garment.CategoryId equals category.Id
            where intake.StoreId == user.StoreId &&
                  garment.Status == GarmentStatus.Recycled &&
                  garment.RecycledAt != null &&
                  garment.RecycledAt >= start &&
                  garment.RecycledAt < end
            orderby garment.RecycledAt descending
            select new
            {
                garment.Id,
                garment.GarmentNumber,
                garment.Brand,
                Category = category.Name,
                garment.Size,
                garment.RecycledAt
            }).ToListAsync();

        return Ok(garments);
    }
}
