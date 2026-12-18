using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Data;
using Kappahl.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kappahl.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminManagementController(
    AppDbContext db,
    UserManager<AppUser> users) : ControllerBase
{
    private static readonly string[] AllowedRoles =
        ["StoreStaff", "Coordinator", "Admin"];

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var accounts = await db.Users.AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.StoreId,
                u.IsActive
            })
            .ToListAsync();

        var roles = await (
            from ur in db.UserRoles
            join r in db.Roles on ur.RoleId equals r.Id
            select new { ur.UserId, r.Name }
        ).ToListAsync();

        var stores = await db.Stores.AsNoTracking().ToListAsync();

        return Ok(accounts.Select(u => new
        {
            u.Id,
            u.Email,
            u.StoreId,
            u.IsActive,
            Role = roles.FirstOrDefault(r => r.UserId == u.Id)?.Name,
            StoreName = stores.FirstOrDefault(s => s.Id == u.StoreId)?.Name
        }));
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(AdminCreateUserRequest request)
    {
        return await Write(async actor =>
        {
            var email = request.Email?.Trim() ?? "";

            var error = await ValidateAccount(
                email, request.Role, request.StoreId, null);

            if (error is not null)
                return BadRequest(new { message = error });

            if (string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Lösenord krävs." });

            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                Email = email,
                UserName = email,
                StoreId = request.StoreId,
                IsActive = true
            };

            var result = await users.CreateAsync(user, request.Password);

            if (!result.Succeeded)
                return IdentityError(result);

            result = await users.AddToRoleAsync(user, request.Role!);

            if (!result.Succeeded)
                return IdentityError(result);

            AddAudit(actor, "User", user.Id, "UserCreated",
                null, AccountSnapshot(user, request.Role));

            await db.SaveChangesAsync();

            return Ok(new { user.Id, user.Email });
        });
    }

    [HttpPut("users/{id:guid}")]
    public async Task<IActionResult> UpdateUser(
        Guid id, AdminUpdateUserRequest request)
    {
        return await Write(async actor =>
        {
            var user = await users.FindByIdAsync(id.ToString());

            if (user is null)
                return NotFound(new { message = "Kontot finns inte." });

            var email = request.Email?.Trim() ?? "";

            var error = await ValidateAccount(
                email, request.Role, request.StoreId, id);

            if (error is not null)
                return BadRequest(new { message = error });

            if (id == actor && request.Role != "Admin")
                return BadRequest(new
                {
                    message = "Du kan inte ta bort din egen administratörsroll."
                });

            var oldRoles = await users.GetRolesAsync(user);
            var oldValue = AccountSnapshot(user, oldRoles.FirstOrDefault());

            if (!string.Equals(user.Email, email,
                    StringComparison.OrdinalIgnoreCase))
                user.EmailConfirmed = false;

            user.Email = email;
            user.UserName = email;
            user.StoreId = request.StoreId;

            var result = await users.UpdateAsync(user);

            if (!result.Succeeded)
                return IdentityError(result);

            if (oldRoles.Count != 1 || !oldRoles.Contains(request.Role!))
            {
                if (oldRoles.Count > 0)
                {
                    result = await users.RemoveFromRolesAsync(user, oldRoles);

                    if (!result.Succeeded)
                        return IdentityError(result);
                }

                result = await users.AddToRoleAsync(user, request.Role!);

                if (!result.Succeeded)
                    return IdentityError(result);
            }

            result = await users.UpdateSecurityStampAsync(user);

            if (!result.Succeeded)
                return IdentityError(result);

            AddAudit(actor, "User", user.Id, "UserUpdated",
                oldValue, AccountSnapshot(user, request.Role));

            await db.SaveChangesAsync();

            return Ok(new { user.Id, user.Email });
        });
    }

    [HttpPost("users/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateUser(Guid id)
    {
        return await Write(async actor =>
        {
            if (id == actor)
                return BadRequest(new
                {
                    message = "Du kan inte inaktivera ditt eget konto."
                });

            var user = await users.FindByIdAsync(id.ToString());

            if (user is null)
                return NotFound(new { message = "Kontot finns inte." });

            if (!user.IsActive)
                return Ok(new { user.Id, user.IsActive });

            var role = (await users.GetRolesAsync(user)).FirstOrDefault();
            var oldValue = AccountSnapshot(user, role);

            user.IsActive = false;

            var result = await users.UpdateAsync(user);

            if (!result.Succeeded)
                return IdentityError(result);

            result = await users.UpdateSecurityStampAsync(user);

            if (!result.Succeeded)
                return IdentityError(result);

            AddAudit(actor, "User", user.Id, "UserDeactivated",
                oldValue, AccountSnapshot(user, role));

            await db.SaveChangesAsync();

            return Ok(new { user.Id, user.IsActive });
        });
    }

    [HttpGet("stores")]
    public async Task<IActionResult> GetStores()
    {
        return Ok(await db.Stores.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                s.StoreNumber,
                s.Name,
                s.IsActive
            })
            .ToListAsync());
    }

    [HttpPost("stores")]
    public async Task<IActionResult> CreateStore(AdminStoreRequest request)
    {
        return await Write(async actor =>
        {
            var number = request.StoreNumber?.Trim().ToUpperInvariant() ?? "";
            var name = request.Name?.Trim() ?? "";

            var error = await ValidateStore(number, name, null);

            if (error is not null)
                return BadRequest(new { message = error });

            var store = new Store
            {
                Id = Guid.NewGuid(),
                StoreNumber = number,
                Name = name,
                IsActive = true
            };

            db.Stores.Add(store);

            AddAudit(actor, "Store", store.Id, "StoreCreated",
                null, StoreSnapshot(store));

            await db.SaveChangesAsync();

            return Ok(StoreSnapshot(store));
        });
    }

    [HttpPut("stores/{id:guid}")]
    public async Task<IActionResult> UpdateStore(
        Guid id, AdminStoreRequest request)
    {
        return await Write(async actor =>
        {
            var store = await db.Stores.FindAsync(id);

            if (store is null)
                return NotFound(new { message = "Butiken finns inte." });

            var number = request.StoreNumber?.Trim().ToUpperInvariant() ?? "";
            var name = request.Name?.Trim() ?? "";

            var error = await ValidateStore(number, name, id);

            if (error is not null)
                return BadRequest(new { message = error });

            var oldValue = StoreSnapshot(store);

            store.StoreNumber = number;
            store.Name = name;

            AddAudit(actor, "Store", store.Id, "StoreUpdated",
                oldValue, StoreSnapshot(store));

            await db.SaveChangesAsync();

            return Ok(StoreSnapshot(store));
        });
    }

    [HttpPost("stores/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateStore(Guid id)
    {
        return await Write(async actor =>
        {
            var store = await db.Stores.FindAsync(id);

            if (store is null)
                return NotFound(new { message = "Butiken finns inte." });

            if (!store.IsActive)
                return Ok(new
                {
                    store.Id,
                    store.IsActive,
                    recyclingRequired = 0
                });

            var oldValue = StoreSnapshot(store);

            store.IsActive = false;

            var garmentIds = await db.Garments
                .Where(g => g.Status == GarmentStatus.Available &&
                    db.Intakes.Any(i =>
                        i.Id == g.IntakeId && i.StoreId == id))
                .Select(g => g.Id)
                .ToListAsync();

            foreach (var garmentId in garmentIds)
            {
                db.AuditLogs.Add(new AuditLog
                {
                    Id = Guid.NewGuid(),
                    UserId = actor,
                    GarmentId = garmentId,
                    EntityType = "Garment",
                    EntityId = garmentId,
                    Action = "StoreClosedRecyclingRequired",
                    OldValue = JsonSerializer.Serialize(new
                    {
                        Status = "Available"
                    }),
                    NewValue = JsonSerializer.Serialize(new
                    {
                        RecyclingRequired = true
                    }),
                    Reason = "Butiken har inaktiverats.",
                    CreatedAt = DateTime.UtcNow
                });
            }

            AddAudit(actor, "Store", store.Id, "StoreDeactivated",
                oldValue, new
                {
                    store.Id,
                    store.StoreNumber,
                    store.Name,
                    store.IsActive,
                    RecyclingRequired = garmentIds.Count
                });

            await db.SaveChangesAsync();

            return Ok(new
            {
                store.Id,
                store.IsActive,
                recyclingRequired = garmentIds.Count
            });
        });
    }

    private async Task<string?> ValidateAccount(
        string email, string? role, Guid? storeId, Guid? currentId)
    {
        if (email.Length > 256 ||
            !new EmailAddressAttribute().IsValid(email))
            return "Ange en giltig e-postadress.";

        if (role is null || !AllowedRoles.Contains(role))
            return "Välj en giltig användarroll.";

        if (role == "StoreStaff")
        {
            if (storeId is null ||
                !await db.Stores.AnyAsync(s => s.Id == storeId && s.IsActive))
                return "Butikspersonal måste kopplas till exakt en aktiv butik.";
        }
        else if (storeId is not null)
        {
            return "Endast butikspersonal ska kopplas till en butik.";
        }

        var existing = await users.FindByEmailAsync(email);

        if (existing is not null && existing.Id != currentId)
            return "E-postadressen används redan.";

        return null;
    }

    private async Task<string?> ValidateStore(
        string number, string name, Guid? currentId)
    {
        if (string.IsNullOrWhiteSpace(number) || number.Length > 20)
            return "Ange ett butiksnummer på högst 20 tecken.";

        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return "Ange ett butiksnamn på högst 100 tecken.";

        if (await db.Stores.AnyAsync(s =>
            s.StoreNumber.ToUpper() == number && s.Id != currentId))
            return "Butiksnumret används redan.";

        return null;
    }

    private static object AccountSnapshot(AppUser user, string? role)
    {
        return new
        {
            user.Id,
            user.Email,
            Role = role,
            user.StoreId,
            user.IsActive
        };
    }

    private static object StoreSnapshot(Store store)
    {
        return new
        {
            store.Id,
            store.StoreNumber,
            store.Name,
            store.IsActive
        };
    }

    private void AddAudit(
        Guid actor, string type, Guid entityId, string action,
        object? oldValue, object newValue)
    {
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actor,
            EntityType = type,
            EntityId = entityId,
            Action = action,
            OldValue = oldValue is null
                ? null
                : JsonSerializer.Serialize(oldValue),
            NewValue = JsonSerializer.Serialize(newValue),
            CreatedAt = DateTime.UtcNow
        });
    }

    private IActionResult IdentityError(IdentityResult result)
    {
        return BadRequest(new
        {
            message = string.Join(" ",
                result.Errors.Select(e => e.Description))
        });
    }

    private async Task<IActionResult> Write(
        Func<Guid, Task<IActionResult>> change)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var actor))
            return Unauthorized();

        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var response = await change(actor);

            if (response is OkObjectResult)
                await transaction.CommitAsync();

            return response;
        }
        catch (PostgresException e)
            when (e.SqlState is "40001" or "40P01" or "23505")
        {
            return Conflict(new
            {
                message = "Ändringen kunde inte sparas. Försök igen."
            });
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                message = "Ändringen kunde inte sparas. Kontrollera uppgifterna."
            });
        }
    }
}

public record AdminCreateUserRequest(
    string? Email, string? Password, string? Role, Guid? StoreId);

public record AdminUpdateUserRequest(
    string? Email, string? Role, Guid? StoreId);

public record AdminStoreRequest(
    string? StoreNumber, string? Name);
