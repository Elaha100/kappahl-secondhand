using Kappahl.Domain.Entities;
using Kappahl.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Kappahl.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Store> Stores => Set<Store>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<PriceRule> PriceRules => Set<PriceRule>();
    public DbSet<Intake> Intakes => Set<Intake>();
    public DbSet<Garment> Garments => Set<Garment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        DatabaseSeed.Configure(builder);

        builder.Entity<Store>()
            .HasIndex(x => x.StoreNumber)
            .IsUnique();

        builder.Entity<Category>()
            .HasIndex(x => x.Name)
            .IsUnique();

        builder.Entity<Intake>()
            .HasIndex(x => x.IntakeNumber)
            .IsUnique();

        builder.Entity<Garment>()
            .HasIndex(x => x.GarmentNumber)
            .IsUnique();

        builder.Entity<AppUser>()
            .HasOne<Store>()
            .WithMany()
            .HasForeignKey(x => x.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Intake>()
            .HasOne<Store>()
            .WithMany()
            .HasForeignKey(x => x.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Intake>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(x => x.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Garment>()
            .HasOne<Intake>()
            .WithMany()
            .HasForeignKey(x => x.IntakeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Garment>()
            .HasOne<Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Garment>()
            .HasOne<PriceRule>()
            .WithMany()
            .HasForeignKey(x => x.PriceRuleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PriceRule>()
            .HasOne<Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PriceRule>()
            .HasIndex(x => new { x.CategoryId, x.EffectiveFrom })
            .IsUnique();

        builder.Entity<AuditLog>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AuditLog>()
            .HasOne<Garment>()
            .WithMany()
            .HasForeignKey(x => x.GarmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Garment>()
            .Property(x => x.OriginalSuggestedPrice)
            .HasPrecision(12, 2);

        builder.Entity<Garment>()
            .Property(x => x.CurrentPrice)
            .HasPrecision(12, 2);

        builder.Entity<PriceRule>()
            .Property(x => x.BasePrice)
            .HasPrecision(12, 2);

        builder.Entity<PriceRule>()
            .Property(x => x.FactorA)
            .HasPrecision(5, 4);

        builder.Entity<PriceRule>()
            .Property(x => x.FactorB)
            .HasPrecision(5, 4);

        builder.Entity<PriceRule>()
            .Property(x => x.FactorC)
            .HasPrecision(5, 4);

        builder.Entity<Garment>()
            .Property(x => x.Status)
            .HasConversion<string>();

        builder.Entity<Garment>()
            .HasIndex(x => x.RegisteredAt);

        builder.Entity<Garment>()
            .HasIndex(x => x.Status);
    }
}

