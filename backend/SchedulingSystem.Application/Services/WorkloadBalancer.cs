using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Services;

/// <summary>
/// Локальний пошук, який вирівнює між працівниками однієї посади години та зміни у вихідні й прибирає поодинокі
/// вихідні дні. Місця в графіку не змінюються, змінюються лише люди на них. Після кожного кроку перераховуються
/// показники тільки тих працівників, яких він стосується.
/// </summary>
internal sealed class WorkloadBalancer
{
    private const double LoadWeight = 100.0;
    private const double WeekendWeight = 8.0;

    /// <summary>
    /// За графіком 5/2 чесно чергувати вихідні й ніколи їх не розривати одночасно неможливо. Менша вага дає
    /// багато поодиноких вихідних, більша — віддає всі суботи й неділі тим самим людям.
    /// </summary>
    private const double FragmentationWeight = 15.0;

    private const int MaxPasses = 25;
    private const int MaxSegmentDays = 14;
    private const double Epsilon = 1e-5;

    private readonly IScheduleValidationService _validationService;
    private readonly DateOnly _startDate;
    private readonly DateOnly _endDate;
    private readonly IReadOnlyDictionary<int, ShiftType> _shiftTypes;
    private readonly HashSet<ShiftAssignment> _movable;
    private readonly List<ShiftAssignment> _movableOrder;
    private readonly Member[] _members;
    private readonly Dictionary<int, Member> _membersById;
    private double _objective;

    /// <param name="movable">Призначення, яким дозволено змінити працівника: вони змінюються на місці.</param>
    public WorkloadBalancer(
        IScheduleValidationService validationService,
        IReadOnlyCollection<Employee> employees,
        IReadOnlyDictionary<int, ShiftType> shiftTypes,
        IReadOnlyCollection<ShiftAssignment> assignments,
        IReadOnlyCollection<ShiftAssignment> movable,
        DateOnly startDate,
        DateOnly endDate)
    {
        _validationService = validationService;
        _startDate = startDate;
        _endDate = endDate;
        _shiftTypes = shiftTypes;
        _movableOrder = movable.ToList();
        _movable = movable.ToHashSet();

        var byEmployee = assignments.Where(sa => sa.EmployeeId.HasValue).ToLookup(sa => sa.EmployeeId!.Value);
        _members = employees.Select(e => new Member(e)).ToArray();
        foreach (var member in _members)
            member.Set(Evaluate(member.Employee, byEmployee[member.Employee.Id].OrderBy(sa => sa.Date).ToList()));

        _membersById = _members.ToDictionary(m => m.Employee.Id);
        _objective = GetObjective();
    }

    public void Balance()
    {
        if (_members.Length < 2 || _movable.Count == 0)
            return;

        for (int pass = 0; pass < MaxPasses; pass++)
        {
            bool improved = TryMoves();
            improved |= TrySwaps();
            improved |= TrySegmentSwaps();

            if (!improved)
                break;
        }
    }

    // --- Оператори пошуку

    /// <summary>Передати зміну іншому працівникові.</summary>
    private bool TryMoves()
    {
        bool improved = false;
        foreach (var assignment in _movableOrder)
        {
            foreach (var receiver in _members)
            {
                var owner = _membersById[assignment.EmployeeId!.Value];
                if (receiver != owner && TryExchange(owner, [assignment], receiver, []))
                {
                    improved = true;
                    break;
                }
            }
        }

        return improved;
    }

    /// <summary>Поміняти місцями дві зміни різних працівників.</summary>
    private bool TrySwaps()
    {
        bool improved = false;
        for (int i = 0; i < _movableOrder.Count; i++)
        {
            for (int j = i + 1; j < _movableOrder.Count; j++)
            {
                var first = _movableOrder[i];
                var second = _movableOrder[j];

                if (first.EmployeeId == second.EmployeeId ||
                    (first.Date == second.Date && first.ShiftTypeId == second.ShiftTypeId))
                {
                    continue;
                }

                improved |= TryExchange(
                    _membersById[first.EmployeeId!.Value], [first],
                    _membersById[second.EmployeeId!.Value], [second]);
            }
        }

        return improved;
    }

    /// <summary>
    /// Поміняти місцями відрізки графіків двох працівників: так вихідні чергуються між людьми цілими парами,
    /// чого не досягти обміном поодиноких змін.
    /// </summary>
    private bool TrySegmentSwaps()
    {
        bool improved = false;
        for (int i = 0; i < _members.Length; i++)
        {
            for (int j = i + 1; j < _members.Length; j++)
            {
                for (var from = _startDate; from <= _endDate; from = from.AddDays(1))
                {
                    for (int days = 2; days <= MaxSegmentDays; days++)
                    {
                        var to = from.AddDays(days - 1);
                        if (to > _endDate)
                            break;

                        var first = _members[i].Between(from, to);
                        var second = _members[j].Between(from, to);
                        if (first.Concat(second).All(_movable.Contains))
                            improved |= TryExchange(_members[i], first, _members[j], second);
                    }
                }
            }
        }

        return improved;
    }

    /// <summary>Обмінює зміни, якщо це покращує графік і не порушує правил.</summary>
    private bool TryExchange(
        Member first,
        IReadOnlyCollection<ShiftAssignment> fromFirst,
        Member second,
        IReadOnlyCollection<ShiftAssignment> fromSecond)
    {
        var newFirst = Replace(first.Assignments, fromFirst, fromSecond);
        var newSecond = Replace(second.Assignments, fromSecond, fromFirst);
        if (newFirst == null || newSecond == null)
            return false;

        var (oldFirst, oldSecond) = (first.State, second.State);
        first.Set(Evaluate(first.Employee, newFirst));
        second.Set(Evaluate(second.Employee, newSecond));
        double objective = GetObjective();

        if (objective >= _objective - Epsilon ||
            !AreValid(first, fromSecond) ||
            !AreValid(second, fromFirst))
        {
            first.Set(oldFirst);
            second.Set(oldSecond);
            return false;
        }

        foreach (var assignment in fromFirst)
            assignment.EmployeeId = second.Employee.Id;
        foreach (var assignment in fromSecond)
            assignment.EmployeeId = first.Employee.Id;

        _objective = objective;
        return true;
    }

    /// <summary>Новий список змін за датою або null, якщо дві зміни припали б на один день.</summary>
    private static List<ShiftAssignment>? Replace(
        List<ShiftAssignment> current,
        IReadOnlyCollection<ShiftAssignment> removed,
        IReadOnlyCollection<ShiftAssignment> added)
    {
        var result = new List<ShiftAssignment>(current.Count + added.Count);
        foreach (var assignment in current)
        {
            if (!removed.Contains(assignment))
                result.Add(assignment);
        }

        foreach (var assignment in added)
        {
            int index = result.Count;
            while (index > 0 && result[index - 1].Date >= assignment.Date)
                index--;

            if (index < result.Count && result[index].Date == assignment.Date)
                return null;

            result.Insert(index, assignment);
        }

        return result;
    }

    private bool AreValid(Member member, IReadOnlyCollection<ShiftAssignment> received)
    {
        foreach (var assignment in received)
        {
            // Зміни в списку ще записані на попереднього власника, тому правилам передаються копії.
            var others = member.Assignments
                .Where(sa => sa != assignment)
                .Select(sa => sa.EmployeeId == member.Employee.Id ? sa : CopyFor(member.Employee.Id, sa))
                .ToList();

            if (_validationService.ValidateCandidateAssignment(
                    member.Employee,
                    assignment.Date,
                    _shiftTypes[assignment.ShiftTypeId],
                    others,
                    fixedTime: (assignment.StartTime, assignment.EndTime)).Count > 0)
            {
                return false;
            }
        }

        return true;
    }

    private static ShiftAssignment CopyFor(int employeeId, ShiftAssignment source) =>
        new()
        {
            Date = source.Date,
            EmployeeId = employeeId,
            ShiftTypeId = source.ShiftTypeId,
            StartTime = source.StartTime,
            EndTime = source.EndTime,
            Status = source.Status
        };

    // --- Цільова функція

    private sealed record MemberState(
        List<ShiftAssignment> Assignments,
        double LoadRatio,
        int WeekendShifts,
        double Fragmentation);

    private sealed class Member(Employee employee)
    {
        public Employee Employee { get; } = employee;
        public MemberState State { get; private set; } = new([], 0, 0, 0);
        public List<ShiftAssignment> Assignments => State.Assignments;

        public void Set(MemberState state) => State = state;

        public List<ShiftAssignment> Between(DateOnly from, DateOnly to) =>
            Assignments.Where(sa => sa.Date >= from && sa.Date <= to).ToList();
    }

    private MemberState Evaluate(Employee employee, List<ShiftAssignment> assignments)
    {
        double hours = 0;
        int weekendShifts = 0;
        double fragmentation = 0;
        bool needsLongRest = employee.GetEffectiveOffDaysPattern() >= 2;

        for (int i = 0; i < assignments.Count; i++)
        {
            var current = assignments[i];

            if (current.Date >= _startDate && current.Date <= _endDate)
            {
                hours += current.GetDurationHours();
                if (current.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    weekendShifts++;
            }

            if (i == 0)
                continue;

            var previous = assignments[i - 1];
            int daysBetween = current.Date.DayNumber - previous.Date.DayNumber;

            // Один вихідний між змінами, хоча графік передбачає щонайменше два.
            if (needsLongRest && daysBetween == 2)
                fragmentation += 1;

            // Наступного дня зміна починається раніше, ніж попередня: вечір → ранок.
            if (daysBetween == 1 && current.StartTime < previous.StartTime)
                fragmentation += 0.5;
        }

        double weeks = Math.Max(1.0, (_endDate.DayNumber - _startDate.DayNumber + 1) / 7.0);
        return new MemberState(
            assignments,
            hours / (employee.GetEffectiveMaxWeeklyHours() * weeks),
            weekendShifts,
            fragmentation);
    }

    private double GetObjective()
    {
        double meanLoad = 0, meanWeekend = 0;
        foreach (var member in _members)
        {
            meanLoad += member.State.LoadRatio / _members.Length;
            meanWeekend += (double)member.State.WeekendShifts / _members.Length;
        }

        double objective = 0;
        foreach (var member in _members)
        {
            double load = member.State.LoadRatio - meanLoad;
            double weekend = member.State.WeekendShifts - meanWeekend;
            objective += LoadWeight * load * load +
                         WeekendWeight * weekend * weekend +
                         FragmentationWeight * member.State.Fragmentation;
        }

        return objective;
    }
}
