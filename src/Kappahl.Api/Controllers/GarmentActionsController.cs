using System.Data;
using System.Text.Json;
using Kappahl.Application.Services;
using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "StoreStaff,Coordinator")]
[Route("api/garments/{id:guid}")]
public class GarmentActionsController(AppDbContext db) : ControllerBase
{
    private Guid UserId =>
        Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpPost("price")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> AdjustPrice(Guid id, GarmentPriceRequest request)
        => Change(id, "PriceAdjusted", request.Reason, request.Price);

    [HttpPost("sell")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> Sell(Guid id)
        => Change(id, "Sold");

    [HttpPost("recycle")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> Recycle(Guid id)
        => Change(id, "Recycled");

    [HttpPost("undo-sale")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> UndoSale(Guid id)
        => Change(id, "SaleUndone");

    [HttpPost("undo-recycling")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> UndoRecycling(Guid id)
        => Change(id, "RecyclingUndone");

    [HttpPost("invalidate")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> Invalidate(Guid id, GarmentReasonRequest request)
        => Change(id, "Invalidated", request.Reason);

    [HttpPost("correct")]
    [Authorize(Roles = "StoreStaff")]
    public Task<IActionResult> Correct(Guid id, GarmentCorrectionRequest request)
        => Change(id, "Corrected", correction: request);

    private async Task<IActionResult> Change(
        Guid id,
        string action,
        string? reason = null,
        decimal? price = null,
        GarmentCorrectionRequest? correction = null)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var user = await db.Users.SingleAsync(u => u.Id == UserId);

            if (user.StoreId == null)
                return Forbid();

            var garment = await db.Garments.SingleOrDefaultAsync(g =>
                g.Id == id && db.Intakes.Any(i =>
                    i.Id == g.IntakeId && i.StoreId == user.StoreId));

            if (garment == null)
                return Forbid();

            var oldValue = Snapshot(garment);
            var now = DateTime.UtcNow;

            if (action != "SaleUndone" && action != "RecyclingUndone" &&
                garment.Status != GarmentStatus.Available)
                return Conflict(new
                {
                    message = "Endast tillgängliga plagg kan ändras."
                });

            switch (action)
            {
                case "PriceAdjusted":
                    if (string.IsNullOrWhiteSpace(reason))
                        return BadRequest(new
                        {
                            message = "Ange en motivering."
                        });

                    if (price == null ||
                        !PriceCalculator.IsAdjustmentAllowed(
                            garment.OriginalSuggestedPrice, price.Value))
                        return BadRequest(new
                        {
                            message = "Priset måste ligga inom +/-20 procent av prisförslaget."
                        });

                    garment.CurrentPrice = price.Value;
                    break;

                case "Sold":
                    garment.Status = GarmentStatus.Sold;
                    garment.SoldAt = now;
                    break;

                case "SaleUndone":
                    if (garment.Status != GarmentStatus.Sold ||
                        garment.SoldAt == null ||
                        LocalDate(garment.SoldAt.Value) != LocalDate(now))
                        return Conflict(new
                        {
                            message = "Försäljningen kan bara ångras samma kalenderdag."
                        });

                    garment.Status = GarmentStatus.Available;
                    garment.SoldAt = null;
                    break;

                case "Recycled":
                    if (garment.RegisteredAt > now.AddDays(-60))
                        return Conflict(new
                        {
                            message = "Plagget måste ha varit osålt i minst 60 dagar."
                        });

                    garment.Status = GarmentStatus.Recycled;
                    garment.RecycledAt = now;
                    break;

                case "RecyclingUndone":
                    if (garment.Status != GarmentStatus.Recycled ||
                        garment.RecycledAt == null ||
                        LocalDate(garment.RecycledAt.Value) != LocalDate(now))
                        return Conflict(new
                        {
                            message = "Återvinningen kan bara ångras samma kalenderdag."
                        });

                    garment.Status = GarmentStatus.Available;
                    garment.RecycledAt = null;
                    break;

                case "Invalidated":
                    if (string.IsNullOrWhiteSpace(reason))
                        return BadRequest(new
                        {
                            message = "Ange en motivering till felregistreringen."
                        });

                    garment.Status = GarmentStatus.Invalid;
                    break;

                case "Corrected":
                {
                    if (correction == null)
                        return BadRequest();

                    var size = correction.Size?.Trim();
                    var condition = correction.Condition?.Trim();

                    var validSizes = garment.Brand == "Newbie"
                        ? Enumerable.Range(0, 17)
                            .Select(i => (44 + i * 6).ToString()).ToArray()
                        : new[] { "XS", "S", "M", "L", "XL", "XXL" };

                    if (size == null || !validSizes.Contains(size) ||
                        condition is not ("A" or "B" or "C"))
                        return BadRequest(new
                        {
                            message = "Ogiltig storlek eller skick."
                        });

                    var category = await db.Categories.FindAsync(
                        correction.CategoryId);

                    if (category == null ||
                        (!category.IsActive && category.Id != garment.CategoryId))
                        return BadRequest(new
                        {
                            message = "Ogiltig kategori."
                        });

                    if (category.Id != garment.CategoryId ||
                        condition != garment.Condition)
                    {
                        var rule = category.Id == garment.CategoryId
                            ? await db.PriceRules.FindAsync(garment.PriceRuleId)
                            : await db.PriceRules
                                .Where(r => r.CategoryId == category.Id &&
                                    r.EffectiveFrom <= garment.RegisteredAt)
                                .OrderByDescending(r => r.EffectiveFrom)
                                .FirstOrDefaultAsync();

                        if (rule == null)
                            return BadRequest(new
                            {
                                message = "Historisk prisregel saknas."
                            });

                        var factor = condition switch
                        {
                            "A" => rule.FactorA,
                            "B" => rule.FactorB,
                            _ => rule.FactorC
                        };

                        var suggestion = PriceCalculator.Calculate(
                            rule.BasePrice, factor);

                        garment.PriceRuleId = rule.Id;
                        garment.OriginalSuggestedPrice = suggestion;
                        garment.CurrentPrice = suggestion;
                    }

                    garment.CategoryId = category.Id;
                    garment.Size = size;
                    garment.Condition = condition;
                    break;
                }

                default:
                    return BadRequest();
            }

            db.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                GarmentId = garment.Id,
                EntityType = "Garment",
                EntityId = garment.Id,
                Action = action,
                OldValue = oldValue,
                NewValue = Snapshot(garment),
                Reason = reason?.Trim(),
                CreatedAt = now
            });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { success = true });
        }
        catch (PostgresException ex)
            when (ex.SqlState is "40001" or "40P01")
        {
            return Conflict(new { message = "Försök igen." });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg &&
                (pg.SqlState is "40001" or "40P01"))
        {
            return Conflict(new { message = "Försök igen." });
        }
    }

    [HttpGet("history")]
    public async Task<IActionResult> History(Guid id)
    {
        var user = await db.Users.SingleAsync(u => u.Id == UserId);
        var coordinator = User.IsInRole("Coordinator");

        var visible = await db.Garments.AnyAsync(g =>
            g.Id == id && (coordinator || db.Intakes.Any(i =>
                i.Id == g.IntakeId && i.StoreId == user.StoreId)));

        if (!visible)
            return Forbid();

        var history = await (
            from log in db.AuditLogs
            join actor in db.Users on log.UserId equals actor.Id
            where log.GarmentId == id
            orderby log.CreatedAt descending
            select new
            {
                log.Id,
                log.Action,
                log.OldValue,
                log.NewValue,
                log.Reason,
                log.CreatedAt,
                email = actor.Email
            }).ToListAsync();

        return Ok(history);
    }

    private static DateTime LocalDate(DateTime value) =>
        TimeZoneInfo.ConvertTimeFromUtc(value,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm")).Date;

    private static string Snapshot(Garment garment) =>
        JsonSerializer.Serialize(new
        {
            garment.CategoryId,
            garment.Size,
            garment.Condition,
            garment.OriginalSuggestedPrice,
            garment.CurrentPrice,
            Status = garment.Status.ToString(),
            garment.SoldAt,
            garment.RecycledAt
        });
}

public record GarmentPriceRequest(decimal Price, string? Reason);

public record GarmentReasonRequest(string? Reason);

public record GarmentCorrectionRequest(
    Guid CategoryId,
    string? Size,
    string? Condition);
