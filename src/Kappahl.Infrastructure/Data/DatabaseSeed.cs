using Kappahl.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kappahl.Infrastructure.Data;

public static class DatabaseSeed
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<Store>().HasData(
            new Store
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                StoreNumber = "001",
                Name = "Demo Nord",
                IsActive = true
            },
            new Store
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000002"),
                StoreNumber = "002",
                Name = "Demo Syd",
                IsActive = true
            }
        );

        var categories = new (string Name, decimal Price)[]
        {
            ("Överdelar", 80m),
            ("Byxor", 120m),
            ("Klänningar och kjolar", 150m),
            ("Ytterplagg", 300m),
            ("Barnplagg", 60m)
        };

        for (int i = 0; i < categories.Length; i++)
        {
            var categoryId = Guid.Parse(
                $"20000000-0000-0000-0000-{i + 1:D12}");

            var priceRuleId = Guid.Parse(
                $"30000000-0000-0000-0000-{i + 1:D12}");

            builder.Entity<Category>().HasData(
                new Category
                {
                    Id = categoryId,
                    Name = categories[i].Name,
                    IsActive = true
                }
            );

            builder.Entity<PriceRule>().HasData(
                new PriceRule
                {
                    Id = priceRuleId,
                    CategoryId = categoryId,
                    BasePrice = categories[i].Price,
                    FactorA = 1.0m,
                    FactorB = 0.7m,
                    FactorC = 0.4m,
                    EffectiveFrom = new DateTime(
                        2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        }
    }
}
