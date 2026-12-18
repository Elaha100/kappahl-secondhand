using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "StoreStaff,Coordinator")]
[Route("api/garments")]
public class GarmentsController(AppDbContext db) : ControllerBase
{
    private async Task<IQueryable<GarmentRow>> VisibleGarments(Guid? garmentId = null)
    {
        var userId = Guid.Parse(User.FindFirst("sub")!.Value);

        var user = await db.Users
            .AsNoTracking()
            .SingleAsync(u => u.Id == userId);

        var coordinator = User.IsInRole("Coordinator");

        return
            from garment in db.Garments.AsNoTracking()
            join intake in db.Intakes on garment.IntakeId equals intake.Id
            join category in db.Categories on garment.CategoryId equals category.Id
            join store in db.Stores on intake.StoreId equals store.Id
            where (coordinator || intake.StoreId == user.StoreId)
                && (garmentId == null || garment.Id == garmentId)
            orderby garment.RegisteredAt descending
            select new GarmentRow(
                garment.Id,
                garment.GarmentNumber,
                intake.IntakeNumber,
                store.Id,
                store.Name,
                garment.Brand,
                category.Id,
                category.Name,
                garment.Size,
                garment.Condition,
                garment.OriginalSuggestedPrice,
                garment.CurrentPrice,
                garment.RegisteredAt,
                garment.SoldAt,
                garment.RecycledAt,
                garment.Status);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var query = await VisibleGarments();

        var garments = await query.ToListAsync();

        return Ok(garments);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOne(Guid id)
    {
        var query = await VisibleGarments(id);

        var garment = await query.SingleOrDefaultAsync();

        if (garment == null)
            return Forbid();

        return Ok(garment);
    }
}

public record GarmentRow(
    Guid Id,
    string GarmentNumber,
    string IntakeNumber,
    Guid StoreId,
    string StoreName,
    string Brand,
    Guid CategoryId,
    string Category,
    string Size,
    string Condition,
    decimal OriginalSuggestedPrice,
    decimal CurrentPrice,
    DateTime RegisteredAt,
    DateTime? SoldAt,
    DateTime? RecycledAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    GarmentStatus Status);

