using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Services;

/// <summary>
/// Рівномірно ділить нестачу людей між днями та змінами. Кількість призначень не змінюється: зміни переносяться
/// з місць, де людей вистачає, туди, де бракує найбільше, доки виграш більший за незручність для працівника.
/// </summary>
internal sealed class ShortageLeveler
{
    private const int MoveRadiusDays = 6;
    private const double Epsilon = 1e-9;

    /// <summary>Ціна одного розірваного вихідного. Рівномірність важливіша, але дрібний виграш його не вартий.</summary>
    private const double FragmentationWeight = 0.5;

    private readonly IScheduleValidationService _validationService;
    private readonly Dictionary<int, Employee> _employees;
    private readonly List<ShiftType> _shiftTypes;
    private readonly Dictionary<int, List<ShiftAssignment>> _byEmployee;
    private readonly Dictionary<(DateOnly Date, int ShiftTypeId), Coverage> _slots = [];
    private readonly Dictionary<DateOnly, Coverage> _days = [];

    /// <param name="shiftTypes">Зміни однієї посади.</param>
    /// <param name="assignments">Усі призначення навколо періоду.</param>
    public ShortageLeveler(
        IScheduleValidationService validationService,
        IEnumerable<Employee> employees,
        IEnumerable<ShiftType> shiftTypes,
        IReadOnlyCollection<ShiftAssignment> assignments,
        DateOnly startDate,
        DateOnly endDate)
    {
        _validationService = validationService;
        _employees = employees.ToDictionary(e => e.Id);
        _shiftTypes = shiftTypes.OrderBy(st => st.Id).ToList();
        _byEmployee = assignments
            .Where(sa => sa.EmployeeId.HasValue && _employees.ContainsKey(sa.EmployeeId.Value))
            .GroupBy(sa => sa.EmployeeId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var assigned = assignments
            .Where(sa => sa.EmployeeId.HasValue)
            .GroupBy(sa => (sa.Date, sa.ShiftTypeId))
            .ToDictionary(g => g.Key, g => g.Count());

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            foreach (var shiftType in _shiftTypes)
            {
                int required = shiftType.GetRequiredStaffCount(date);
                _slots[(date, shiftType.Id)] = new Coverage(
                    required,
                    Math.Max(0, required - assigned.GetValueOrDefault((date, shiftType.Id))));
            }

            _days[date] = new Coverage(
                _shiftTypes.Sum(st => _slots[(date, st.Id)].Required),
                _shiftTypes.Sum(st => _slots[(date, st.Id)].Missing));
        }
    }

    public int MissingCount => _days.Values.Sum(d => d.Missing);

    /// <summary>
    /// Що рівномірніше розділена нестача і що менше роздроблено графіки людей, то сума менша.
    /// </summary>
    public double Penalty =>
        _slots.Values.Sum(s => s.Penalty) +
        _days.Values.Sum(d => d.Penalty) +
        FragmentationWeight * _byEmployee.Sum(p => GetFragmentation(_employees[p.Key], p.Value));

    /// <param name="movable">Призначення, які дозволено переносити: вони змінюються на місці.</param>
    public void Level(IReadOnlyCollection<ShiftAssignment> movable)
    {
        // Кожне перенесення зменшує загальний штраф, тому цикл завершується.
        while (TryMove(movable))
        {
        }
    }

    private bool TryMove(IReadOnlyCollection<ShiftAssignment> movable)
    {
        var openSlots = _slots
            .Where(s => s.Value.Missing > 0)
            .OrderByDescending(s => (double)s.Value.Missing / s.Value.Required)
            .ThenBy(s => s.Key.Date)
            .ThenBy(s => s.Key.ShiftTypeId);

        foreach (var ((date, shiftTypeId), _) in openSlots)
        {
            var shiftType = _shiftTypes.First(st => st.Id == shiftTypeId);

            var candidates = movable
                .Where(sa => Math.Abs(sa.Date.DayNumber - date.DayNumber) <= MoveRadiusDays &&
                             _slots.ContainsKey((sa.Date, sa.ShiftTypeId)))
                .Select(sa => (Assignment: sa, Gain: GetGain(sa, date, shiftTypeId)))
                .Where(c => c.Gain > Epsilon)
                .GroupBy(c => Math.Round(c.Gain, 6))
                .OrderByDescending(g => g.Key);

            // Серед однаково корисних перенесень обирається те, що найменше дробить графік працівника.
            foreach (var group in candidates)
            {
                var best = group
                    .Select(c => (c.Assignment, Cost: GetMoveCost(c.Assignment, date, shiftType)))
                    .Where(c => c.Cost.HasValue && group.Key - c.Cost.Value > Epsilon)
                    .OrderBy(c => c.Cost)
                    .ThenBy(c => c.Assignment.Date)
                    .ThenBy(c => c.Assignment.EmployeeId)
                    .FirstOrDefault();

                if (best.Assignment == null)
                    continue;

                Move(best.Assignment, date, shiftType);
                return true;
            }
        }

        return false;
    }

    private double GetGain(ShiftAssignment from, DateOnly date, int shiftTypeId)
    {
        if (from.Date == date && from.ShiftTypeId == shiftTypeId)
            return 0;

        double gain = _slots[(from.Date, from.ShiftTypeId)].GetGain(+1) + _slots[(date, shiftTypeId)].GetGain(-1);
        return from.Date == date
            ? gain
            : gain + _days[from.Date].GetGain(+1) + _days[date].GetGain(-1);
    }

    /// <summary>Наскільки перенесення роздробить графік працівника; null, якщо воно порушує правила.</summary>
    private double? GetMoveCost(ShiftAssignment assignment, DateOnly date, ShiftType shiftType)
    {
        var employee = _employees[assignment.EmployeeId!.Value];
        var current = _byEmployee[employee.Id];
        var others = current.Where(sa => sa != assignment).ToList();

        if (_validationService.ValidateCandidateAssignment(employee, date, shiftType, others).Count > 0)
            return null;

        var moved = new ShiftAssignment(date, shiftType, employee.Id, assignment.Status);
        return FragmentationWeight *
               (GetFragmentation(employee, [.. others, moved]) - GetFragmentation(employee, current));
    }

    private void Move(ShiftAssignment assignment, DateOnly date, ShiftType shiftType)
    {
        AddMissing(assignment.Date, assignment.ShiftTypeId, +1);
        AddMissing(date, shiftType.Id, -1);
        assignment.Date = date;
        assignment.ApplyShiftType(shiftType);
    }

    private void AddMissing(DateOnly date, int shiftTypeId, int change)
    {
        _slots[(date, shiftTypeId)] = _slots[(date, shiftTypeId)].Change(change);
        _days[date] = _days[date].Change(change);
    }

    /// <summary>Поодинокі вихідні, поодинокі робочі дні та переходи на ранішу зміну наступного дня.</summary>
    private static double GetFragmentation(Employee employee, IEnumerable<ShiftAssignment> assignments)
    {
        var shifts = assignments.OrderBy(sa => sa.Date).ToList();
        double result = 0;

        for (int i = 1; i < shifts.Count; i++)
        {
            int daysBetween = shifts[i].Date.DayNumber - shifts[i - 1].Date.DayNumber;

            if (daysBetween == 2 && employee.GetEffectiveOffDaysPattern() >= 2)
                result += 1;

            if (daysBetween == 1 && shifts[i].StartTime < shifts[i - 1].StartTime)
                result += 0.5;

            bool isSingleDay = daysBetween > 1 &&
                               i + 1 < shifts.Count &&
                               shifts[i + 1].Date.DayNumber - shifts[i].Date.DayNumber > 1;
            if (isSingleDay && employee.GetEffectiveWorkDaysPattern() >= 2)
                result += 0.5;
        }

        return result;
    }

    /// <summary>Квадрат нестачі: дві порожні зміни в один день гірші, ніж по одній у різні дні.</summary>
    private readonly record struct Coverage(int Required, int Missing)
    {
        public double Penalty => Required > 0 ? (double)Missing * Missing / Required : 0;

        public Coverage Change(int change) => this with { Missing = Missing + change };

        public double GetGain(int change) => Penalty - Change(change).Penalty;
    }
}
