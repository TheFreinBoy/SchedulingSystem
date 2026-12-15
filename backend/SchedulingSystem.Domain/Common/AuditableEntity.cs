namespace SchedulingSystem.Domain.Common;

/// <summary>Базовий клас сутностей, для яких фіксується час створення та останньої зміни (UTC).</summary>
public abstract class AuditableEntity
{
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
