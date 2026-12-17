namespace Kappahl.Domain.Entities;

public class Store
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string StoreNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class PriceRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CategoryId { get; set; }
    public decimal BasePrice { get; set; }
    public decimal FactorA { get; set; } = 1.0m;
    public decimal FactorB { get; set; } = 0.7m;
    public decimal FactorC { get; set; } = 0.4m;
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
}

public class Intake
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Guid CreatedBy { get; set; }
    public string IntakeNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum GarmentStatus
{
    Available,
    Sold,
    Recycled,
    Invalid
}

public class Garment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IntakeId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid PriceRuleId { get; set; }
    public string GarmentNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string Condition { get; set; } = string.Empty;
    public decimal OriginalSuggestedPrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public GarmentStatus Status { get; set; } = GarmentStatus.Available;
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
    public DateTime? SoldAt { get; set; }
    public DateTime? RecycledAt { get; set; }
}

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? GarmentId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
