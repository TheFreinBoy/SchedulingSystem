using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.DTOs.Employees;

/// <summary>Стан доступу працівника до системи.</summary>
public static class AccountStatuses
{
    public const string None = "None";

    /// <summary>Доступ надано, але працівник ще не змінив тимчасовий пароль.</summary>
    public const string Pending = "Pending";

    public const string Active = "Active";
    public const string Blocked = "Blocked";

    public static string Of(User? user) => user switch
    {
        null => None,
        { IsActive: false } => Blocked,
        { MustChangePassword: true } => Pending,
        _ => Active
    };
}
