using System.Data;
using System.Text.Json;
using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "Coordinator")]
[Route("api/categories")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    private Guid UserId =>
        Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        var now = DateTime.UtcNow;

        var categories = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        var rules = await db.PriceRules.AsNoTracking()
            .Where(r => r.EffectiveFrom <= now)
            .OrderByDescending(r => r.EffectiveFrom)
            .ToListAsync();

        return Ok(categories.Select(category =>
        {
            var rule = rules.FirstOrDefault(r =>
                r.CategoryId == category.Id);

            return new
            {
                category.Id,
                category.Name,
                category.IsActive,
                basePrice = rule?.BasePrice,
                factorA = rule?.FactorA,
                factorB = rule?.FactorB,
                factorC = rule?.FactorC,
                effectiveFrom = rule?.EffectiveFrom
            };
        }));
    }

    [HttpPost]
    public Task<IActionResult> Create(CategoryCreateRequest request)
        => Write(async () =>
        {
            var name = request.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                name.Length > 100)
                return BadRequest(new
                {
                    message = "Ange ett giltigt kategorinamn."
                });

            if (!ValidPrice(request.BasePrice))
                return BadRequest(new
                {
                    message = "Grundpriset måste vara ett positivt heltal."
                });

            var normalizedName = name.ToLowerInvariant();

            if (await db.Categories.AnyAsync(c =>
                c.Name.ToLower() == normalizedName))
                return Conflict(new
                {
                    message = "Kategorin finns redan."
                });

            var now = DateTime.UtcNow;

            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = name,
                IsActive = true
            };

            var rule = NewRule(
                category.Id, request.BasePrice, now);

            db.Categories.Add(category);
            db.PriceRules.Add(rule);

            Log(category.Id, "CategoryCreated", null, new
            {
                category.Name,
                category.IsActive,
                rule.BasePrice,
                rule.EffectiveFrom
            });

            return Ok(new { category.Id, category.Name });
        });

    [HttpPost("{id:guid}/price")]
    public Task<IActionResult> ChangePrice(
        Guid id, CategoryPriceRequest request)
        => Write(async () =>
        {
            if (!ValidPrice(request.BasePrice))
                return BadRequest(new
                {
                    message = "Ange ett giltigt positivt grundpris i hela kronor."
                });

            var category = await db.Categories.FindAsync(id);

            if (category == null)
                return NotFound();

            if (!category.IsActive)
                return Conflict(new
                {
                    message = "Kategorin är inaktiv."
                });

            var now = DateTime.UtcNow;

            var previous = await db.PriceRules
                .Where(r => r.CategoryId == id &&
                            r.EffectiveFrom <= now)
                .OrderByDescending(r => r.EffectiveFrom)
                .FirstOrDefaultAsync();

            if (previous != null &&
                previous.BasePrice == request.BasePrice)
                return Ok(new { success = true });

            var rule = NewRule(id, request.BasePrice, now);

            db.PriceRules.Add(rule);

            Log(id, "BasePriceChanged",
                previous == null ? null : new
                {
                    previous.BasePrice,
                    previous.EffectiveFrom
                },
                new
                {
                    rule.BasePrice,
                    rule.EffectiveFrom
                });

            return Ok(new { success = true });
        });

    [HttpPost("{id:guid}/deactivate")]
    public Task<IActionResult> Deactivate(Guid id)
        => Write(async () =>
        {
            var category = await db.Categories.FindAsync(id);

            if (category == null)
                return NotFound();

            if (!category.IsActive)
                return Conflict(new
                {
                    message = "Kategorin är redan inaktiv."
                });

            category.IsActive = false;

            Log(id, "CategoryDeactivated",
                new { IsActive = true },
                new { IsActive = false });

            return Ok(new { success = true });
        });

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> History(Guid id)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == id))
            return NotFound();

        var rules = await db.PriceRules.AsNoTracking()
            .Where(r => r.CategoryId == id)
            .OrderByDescending(r => r.EffectiveFrom)
            .Select(r => new
            {
                r.Id,
                r.BasePrice,
                r.FactorA,
                r.FactorB,
                r.FactorC,
                r.EffectiveFrom
            })
            .ToListAsync();

        var changes = await (
            from log in db.AuditLogs
            join user in db.Users on log.UserId equals user.Id
            where log.EntityType == "Category" &&
                  log.EntityId == id
            orderby log.CreatedAt descending
            select new
            {
                log.Id,
                log.Action,
                log.OldValue,
                log.NewValue,
                log.CreatedAt,
                email = user.Email
            }).ToListAsync();

        return Ok(new { rules, changes });
    }

    private async Task<IActionResult> Write(
        Func<Task<IActionResult>> action)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            var result = await action();

            if (result is OkObjectResult)
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            return result;
        }
        catch (PostgresException ex)
            when (ex.SqlState is "23505" or "40001" or "40P01")
        {
            return Conflict(new
            {
                message = "Ändringen kunde inte sparas. Försök igen."
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pg &&
                (pg.SqlState is "23505" or "40001" or "40P01"))
        {
            return Conflict(new
            {
                message = "Ändringen kunde inte sparas. Försök igen."
            });
        }
    }

    private static bool ValidPrice(decimal price) =>
        price > 0 &&
        price <= 9999999999m &&
        decimal.Truncate(price) == price;

    private static PriceRule NewRule(
        Guid categoryId, decimal price, DateTime now)
        => new()
        {
            Id = Guid.NewGuid(),
            CategoryId = categoryId,
            BasePrice = price,
            FactorA = 1.0m,
            FactorB = 0.7m,
            FactorC = 0.4m,
            EffectiveFrom = now
        };

    private void Log(
        Guid categoryId, string action,
        object? oldValue, object newValue)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = UserId,
            EntityType = "Category",
            EntityId = categoryId,
            Action = action,
            OldValue = oldValue == null
                ? null
                : JsonSerializer.Serialize(oldValue),
            NewValue = JsonSerializer.Serialize(newValue),
            CreatedAt = DateTime.UtcNow
        });
    }
}

public record CategoryCreateRequest(
    string? Name, decimal BasePrice);

public record CategoryPriceRequest(decimal BasePrice);
