using Kappahl.Infrastructure.Data;
using Kappahl.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString =
        builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Database connection is missing.");

    options.UseNpgsql(connectionString);
});

builder.Services.AddIdentityCore<AppUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddRoles<IdentityRole<Guid>>()
.AddEntityFrameworkStores<AppDbContext>()
.AddSignInManager();

var jwtKey = Convert.FromBase64String(
    builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT key is missing."));

if (jwtKey.Length < 32)
    throw new InvalidOperationException("JWT key is too short.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "Kappahl.SecondHand",
            ValidAudience = "Kappahl.SecondHand.Client",
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
            NameClaimType = "sub",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var users = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<AppUser>>();

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<AppDbContext>();

                var userId = context.Principal?.FindFirst("sub")?.Value;
                var role = context.Principal?.FindFirst("role")?.Value;

                var user = Guid.TryParse(userId, out _)
                    ? await users.FindByIdAsync(userId!)
                    : null;

                if (user == null || !user.IsActive ||
                    await users.IsLockedOutAsync(user))
                {
                    context.Fail("Kontot är inte tillgängligt.");
                    return;
                }

                var roles = await users.GetRolesAsync(user);

                if (roles.Count != 1 || roles[0] != role ||
                    role is not ("StoreStaff" or "Coordinator" or "Admin"))
                {
                    context.Fail("Ogiltig behörighet.");
                    return;
                }

                var stamp = context.Principal?.FindFirst("stamp")?.Value;

                if (stamp != await users.GetSecurityStampAsync(user))
                {
                    context.Fail("Sessionen är inte längre giltig.");
                    return;
                }

                if (role == "StoreStaff")
                {
                    if (user.StoreId == null ||
                        !await db.Stores.AnyAsync(s =>
                            s.Id == user.StoreId && s.IsActive))
                    {
                        context.Fail("Butiken är inte aktiv.");
                    }
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();

    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();
}

if (app.Configuration.GetValue<bool>("Demo:SeedUsers"))
{
    var demoPassword = app.Configuration["Demo:Password"]
        ?? throw new InvalidOperationException("Demo password is missing.");

    await Kappahl.Api.DemoUserSeeder.SeedAsync(app.Services, demoPassword);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

if (app.Configuration.GetValue("Security:UseHttpsRedirection", true))
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok"
})).AllowAnonymous();

app.Run();

public partial class Program { }
