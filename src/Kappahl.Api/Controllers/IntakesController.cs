using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Kappahl.Application.Services;
using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Kappahl.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "StoreStaff")]
[Route("api/intakes")]
public class IntakesController(AppDbContext db) : ControllerBase
{
    private static readonly string[] AdultSizes =
        ["XS", "S", "M", "L", "XL", "XXL"];

    private static readonly string[] ChildSizes =
        Enumerable.Range(0, 17)
            .Select(i => (44 + i * 6).ToString())
            .ToArray();

    private static readonly TimeZoneInfo SwedishZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    private async Task<AppUser> CurrentUser()
    {
        var id = Guid.Parse(User.FindFirst("sub")!.Value);
        return await db.Users.SingleAsync(u => u.Id == id);
    }

    private static (DateTime Start, DateTime End) Today()
    {
        var day = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, SwedishZone).Date;

        return (
            TimeZoneInfo.ConvertTimeToUtc(day, SwedishZone),
            TimeZoneInfo.ConvertTimeToUtc(day.AddDays(1), SwedishZone)
        );
    }

    private static string NewNumber(string prefix)
        => prefix + "-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();

    [HttpGet("catalog")]
    public async Task<IActionResult> Catalog()
    {
        var now = DateTime.UtcNow;

        var categories = await db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var rules = await db.PriceRules
            .Where(p => p.EffectiveFrom <= now)
            .ToListAsync();

        var latest = rules
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key,
                g => g.OrderByDescending(p => p.EffectiveFrom).First());

        return Ok(new
        {
            brands = new[] { "Kappahl", "Newbie" },
            adultSizes = AdultSizes,
            childSizes = ChildSizes,
            categories = categories
                .Where(c => latest.ContainsKey(c.Id))
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    latest[c.Id].BasePrice,
                    latest[c.Id].FactorA,
                    latest[c.Id].FactorB,
                    latest[c.Id].FactorC
                })
        });
    }

    [HttpGet("today")]
    public async Task<IActionResult> TodayIntakes()
    {
        var user = await CurrentUser();
        var (start, end) = Today();

        var intakes = await db.Intakes
            .Where(i => i.StoreId == user.StoreId
                && i.CreatedAt >= start && i.CreatedAt < end)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new
            {
                i.Id,
                i.IntakeNumber,
                i.CreatedAt,
                count = db.Garments.Count(g => g.IntakeId == i.Id)
            })
            .ToListAsync();

        return Ok(intakes);
    }

    [HttpPost]
    public async Task<IActionResult> CreateIntake()
    {
        var user = await CurrentUser();

        var intake = new Intake
        {
            Id = Guid.NewGuid(),
            StoreId = user.StoreId!.Value,
            CreatedBy = user.Id,
            IntakeNumber = NewNumber("IN"),
            CreatedAt = DateTime.UtcNow
        };

        db.Intakes.Add(intake);

        db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            EntityType = "Intake",
            EntityId = intake.Id,
            Action = "Created",
            NewValue = intake.IntakeNumber
        });

        await db.SaveChangesAsync();

        return Ok(new
        {
            intake.Id,
            intake.IntakeNumber,
            intake.CreatedAt,
            count = 0
        });
    }

    [HttpPost("{intakeId:guid}/garments")]
    public async Task<IActionResult> Register(
        Guid intakeId, RegisterGarmentRequest request)
    {
        var user = await CurrentUser();

        var intake = await db.Intakes.SingleOrDefaultAsync(i =>
            i.Id == intakeId && i.StoreId == user.StoreId);

        if (intake == null)
            return Forbid();

        var (start, end) = Today();

        if (intake.CreatedAt < start || intake.CreatedAt >= end)
            return BadRequest(new
            {
                message = "Inlämningen kan bara kompletteras samma dag."
            });

        if (request.Brand is not ("Kappahl" or "Newbie"))
            return BadRequest(new { message = "Ogiltigt varumärke." });

        var validSizes = request.Brand == "Kappahl"
            ? AdultSizes : ChildSizes;

        if (!validSizes.Contains(request.Size))
            return BadRequest(new { message = "Ogiltig storlek." });

        if (request.Condition is not ("A" or "B" or "C"))
            return BadRequest(new { message = "Plaggets skick godtas inte." });

        var category = await db.Categories.SingleOrDefaultAsync(
            c => c.Id == request.CategoryId && c.IsActive);

        if (category == null)
            return BadRequest(new { message = "Ogiltig kategori." });

        var now = DateTime.UtcNow;

        var rule = await db.PriceRules
            .Where(p => p.CategoryId == category.Id
                && p.EffectiveFrom <= now)
            .OrderByDescending(p => p.EffectiveFrom)
            .FirstOrDefaultAsync();

        if (rule == null)
            return BadRequest(new { message = "Prisregel saknas." });

        var factor = request.Condition switch
        {
            "A" => rule.FactorA,
            "B" => rule.FactorB,
            _ => rule.FactorC
        };

        var price = PriceCalculator.Calculate(rule.BasePrice, factor);

        var garment = new Garment
        {
            Id = Guid.NewGuid(),
            IntakeId = intake.Id,
            CategoryId = category.Id,
            PriceRuleId = rule.Id,
            GarmentNumber = NewNumber("SH"),
            Brand = request.Brand,
            Size = request.Size,
            Condition = request.Condition,
            OriginalSuggestedPrice = price,
            CurrentPrice = price,
            Status = GarmentStatus.Available,
            RegisteredAt = now
        };

        db.Garments.Add(garment);

        db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            GarmentId = garment.Id,
            EntityType = "Garment",
            EntityId = garment.Id,
            Action = "Registered",
            NewValue = JsonSerializer.Serialize(garment)
        });

        await db.SaveChangesAsync();

        return Ok(new
        {
            garment.Id,
            garment.GarmentNumber,
            garment.Brand,
            garment.Size,
            garment.Condition,
            category = category.Name,
            garment.OriginalSuggestedPrice,
            garment.CurrentPrice,
            garment.RegisteredAt
        });
    }
}

public record RegisterGarmentRequest(
    [Required] string Brand,
    Guid CategoryId,
    [Required] string Size,
    [Required] string Condition);
