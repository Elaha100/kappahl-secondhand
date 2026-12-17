using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Kappahl.Infrastructure.Data;
using Kappahl.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Kappahl.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<AppUser> users,
    SignInManager<AppUser> signInManager,
    AppDbContext db,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());

        if (user == null || !user.IsActive)
            return Unauthorized(new { message = "Fel e-post eller lösenord." });

        var result = await signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
            return StatusCode(429, new
            {
                message = "Kontot är tillfälligt låst. Försök igen senare.",
                code = "MB-5"
            });

        if (!result.Succeeded)
            return Unauthorized(new { message = "Fel e-post eller lösenord." });

        var roles = await users.GetRolesAsync(user);

        if (roles.Count != 1)
            return Forbid();

        var role = roles[0];

        if (role is not ("StoreStaff" or "Coordinator" or "Admin"))
            return Forbid();

        if (role == "StoreStaff" &&
            (user.StoreId == null ||
             !await db.Stores.AnyAsync(s => s.Id == user.StoreId && s.IsActive)))
            return Forbid();

        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(60);

        var claims = new[]
        {
            new Claim("sub", user.Id.ToString()),
            new Claim("role", role),
            new Claim("stamp", await users.GetSecurityStampAsync(user)),
            new Claim("jti", Guid.NewGuid().ToString()),
            new Claim("iat",
                new DateTimeOffset(now).ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64)
        };

        var key = new SymmetricSecurityKey(
            Convert.FromBase64String(configuration["Jwt:Key"]!));

        var token = new JwtSecurityToken(
            issuer: "Kappahl.SecondHand",
            audience: "Kappahl.SecondHand.Client",
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(
                key, SecurityAlgorithms.HmacSha256));

        return Ok(new
        {
            token = new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt = expires,
            user = new
            {
                user.Id,
                user.Email,
                role,
                user.StoreId
            }
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await users.FindByIdAsync(
            User.FindFirst("sub")!.Value);

        if (user == null)
            return Unauthorized();

        return Ok(new
        {
            user.Id,
            user.Email,
            role = User.FindFirst("role")?.Value,
            user.StoreId
        });
    }
}

public record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(256)] string Password);
