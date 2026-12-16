using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Services;

/// <summary>Пояснює вакансії: скільки людей бракує на посаді й чому ніхто з наявних не може вийти.</summary>
internal static class StaffingAnalyzer
{
    private const int MaxSuggestedNames = 3;
    private const double Epsilon = 1e-6;

    /// <summary>
    /// Порівнює потребу з тим, скільки змін працівники можуть відпрацювати за своїми графіками, нормами годин
    /// і відсутностями. Повертає null, якщо людей вистачає.
    /// </summary>
    public static StaffShortageDto? FindShortage(
        IReadOnlyCollection<ShiftType> shiftTypes,
        IReadOnlyCollection<Employee> employees,
        int filledShifts,
        DateOnly startDate,
        DateOnly endDate)
    {
        int required = 0;
        double requiredHours = 0;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            foreach (var shiftType in shiftTypes)
            {
                int count = shiftType.GetRequiredStaffCount(date);
                required += count;
                requiredHours += count * ShiftTimeHelper.GetDurationHours(shiftType.StartTime, shiftType.EndTime);
            }
        }

        if (required == 0)
            return null;

        double shiftHours = requiredHours / required;
        double capacity = employees.Sum(e => GetCapacity(
            WorkTerms.Of(e),
            date => !e.Availabilities.Any(a => a.BlocksWorkOn(date)),
            shiftHours,
            startDate,
            endDate));
        double deficit = required - Math.Max(filledShifts, capacity);

        // Потреба рахується в людях, які працюють на тих самих умовах, що й більшість на цій посаді.
        var typicalTerms = employees
            .GroupBy(WorkTerms.Of)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Min(e => e.Id))
            .Select(g => g.Key)
            .FirstOrDefault() ?? WorkTerms.Default;
        double typicalCapacity = GetCapacity(typicalTerms, _ => true, shiftHours, startDate, endDate);

        if (deficit <= Epsilon || typicalCapacity <= Epsilon)
            return null;

        return new StaffShortageDto(
            shiftTypes.First().Position?.Name ?? string.Empty,
            employees.Count,
            required,
            (int)Math.Floor(capacity + Epsilon),
            (int)Math.Ceiling(deficit / typicalCapacity - Epsilon));
    }

    private sealed record WorkTerms(int WorkDays, int OffDays, int WeeklyHours)
    {
        public static readonly WorkTerms Default = new(
            Employee.DefaultWorkDaysPattern,
            Employee.DefaultOffDaysPattern,
            Employee.DefaultMaxWeeklyHours);

        public static WorkTerms Of(Employee employee) => new(
            employee.GetEffectiveWorkDaysPattern(),
            employee.GetEffectiveOffDaysPattern(),
            employee.GetEffectiveMaxWeeklyHours());
    }

    /// <summary>Скільки змін можна відпрацювати за період: обмежують і графік, і тижнева норма годин.</summary>
    private static double GetCapacity(
        WorkTerms terms,
        Func<DateOnly, bool> isAvailable,
        double shiftHours,
        DateOnly startDate,
        DateOnly endDate)
    {
        double workShare = (double)terms.WorkDays / (terms.WorkDays + terms.OffDays);
        double weeklyLimit = Math.Floor(terms.WeeklyHours / shiftHours + Epsilon);
        double capacity = 0;

        for (var date = startDate; date <= endDate;)
        {
            var (_, weekEnd) = DateWeekHelper.GetWeekBounds(date);
            int availableDays = 0;
            for (; date <= weekEnd && date <= endDate; date = date.AddDays(1))
            {
                if (isAvailable(date))
                    availableDays++;
            }

            capacity += Math.Min(availableDays * workShare, weeklyLimit);
        }

        return capacity;
    }

    /// <param name="candidates">Працівники посади та порушення, які виникли б, якби вони вийшли на цю зміну.</param>
    public static string ExplainVacancy(IReadOnlyCollection<(Employee Employee, IReadOnlyCollection<RuleViolation> Violations)> candidates)
    {
        if (candidates.Count == 0)
            return "На цій посаді немає активних працівників.";

        var free = candidates.Where(c => c.Violations.Count == 0).Select(c => c.Employee.GetShortName()).ToList();
        if (free.Count > 0)
        {
            string rest = free.Count > MaxSuggestedNames ? $" та ще {free.Count - MaxSuggestedNames}" : string.Empty;
            return $"Можна призначити: {string.Join(", ", free.Take(MaxSuggestedNames))}{rest}.";
        }

        var reasons = candidates
            .Select(c => GetMainReason(c.Violations))
            .GroupBy(reason => reason)
            .OrderBy(g => g.Key.Order)
            .Select(g => $"{g.Key.Text}: {g.Count()}");

        return $"Вільних працівників немає ({string.Join(", ", reasons)}).";
    }

    /// <summary>Працівник може порушувати кілька правил одразу, тому називається найзрозуміліша причина.</summary>
    private static (int Order, string Text) GetMainReason(IReadOnlyCollection<RuleViolation> violations)
    {
        bool Has(string code) => violations.Any(v => v.Code == code);

        if (Has(ScheduleRuleCodes.DoubleBooking))
            return (1, "уже працюють цього дня");
        if (Has(ScheduleRuleCodes.Unavailable))
            return (2, "відсутні");
        if (Has(ScheduleRuleCodes.WeeklyOvertime))
            return (3, "вичерпали тижневу норму годин");
        if (Has(ScheduleRuleCodes.PatternWorkLimit) || Has(ScheduleRuleCodes.PatternOffLimit))
            return (4, "мають вихідні за своїм графіком");
        if (Has(ScheduleRuleCodes.RestViolation))
            return (5, "не встигнуть відпочити між змінами");

        return (6, "не можуть вийти");
    }
}
