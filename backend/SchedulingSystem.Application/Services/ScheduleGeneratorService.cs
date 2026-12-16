using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Services;

/// <summary>
/// Двофазний оптимізаційний генератор графіків роботи:
/// Фаза 0 (лише перебудова) — звільнення згенерованих змін, які стали порушувати правила чи норму.
/// Фаза 1 — Конструктивний розподіл на основі евристики MRV (Minimum Remaining Values),
///          фазового зсуву циклів змінності та багатокритеріальної штрафної функції.
/// Фаза 2 — Локальний пошук:
///          2A) Augmenting Relocation Repair (усунення вакантних слотів через ланцюжки перестановок);
///          2B) 2-Opt Move/Swap (мінімізація дисперсії робочих годин, вихідних змін та фрагментації відпочинку).
/// </summary>
public class ScheduleGeneratorService(
    IShiftTypeRepository shiftTypeRepository,
    IEmployeeRepository employeeRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IScheduleValidationService validationService,
    IUnitOfWork unitOfWork) : IScheduleGeneratorService
{
    /// <summary>Порушення, за яких працівник не може вийти на зміну за жодного розкладу.</summary>
    private static readonly HashSet<string> UnworkableRuleCodes =
    [
        ScheduleRuleCodes.Inactive,
        ScheduleRuleCodes.PositionMismatch,
        ScheduleRuleCodes.Unavailable
    ];

    private const double WeightPeriodLoad = 4.0;
    private const double WeightWeekLoad = 3.5;
    private const double WeightPhaseAlignment = 1.8;
    private const double WeightBlockContinuity = 1.6;
    private const double WeightWeekendFairness = 1.2;
    private const double WeightShiftRotation = 1.0;

    private const int MaxRepairPasses = 3;
    private const int RepairSearchRadiusDays = 6;
    private const int MaxBalancingPasses = 25;
    private const double ObjectiveImprovementEpsilon = 1e-5;

    public async Task<ScheduleGenerationResult> GenerateScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        bool rebuild = false,
        CancellationToken cancellationToken = default)
    {
        if (startDate > endDate)
            return ScheduleGenerationResult.Empty;

        var allShiftTypes = await shiftTypeRepository.GetAllAsync(cancellationToken);
        var shiftTypesMap = allShiftTypes.ToDictionary(st => st.Id);

        var targetShiftTypes = positionId.HasValue
            ? allShiftTypes.Where(st => st.PositionId == positionId.Value).ToList()
            : allShiftTypes.ToList();

        if (targetShiftTypes.Count == 0)
            return ScheduleGenerationResult.Empty;

        var targetPositionIds = targetShiftTypes.Select(st => st.PositionId).ToHashSet();

        var allEmployees = await employeeRepository.GetAllWithAvailabilitiesAsync(cancellationToken);

        var activeEmployees = allEmployees
            .Where(e => e.IsActive && targetPositionIds.Contains(e.PositionId))
            .OrderBy(e => e.Id)
            .ToList();

        var employeesByPosition = targetPositionIds.ToDictionary(
            posId => posId,
            posId => activeEmployees.Where(e => e.PositionId == posId).ToList());

        var employeeMap = activeEmployees.ToDictionary(e => e.Id);

        var trackedWindowAssignments = await shiftAssignmentRepository.GetTrackedInDateRangeAsync(
            startDate.AddDays(-14),
            endDate.AddDays(14),
            positionId: null,
            cancellationToken);

        var activeAssignments = trackedWindowAssignments
            .Where(sa => sa.EmployeeId.HasValue)
            .ToList();

        var existingUnassignedBySlot = trackedWindowAssignments
            .Where(sa => !sa.EmployeeId.HasValue && sa.Date >= startDate && sa.Date <= endDate)
            .GroupBy(sa => (sa.Date, sa.ShiftTypeId))
            .ToDictionary(g => g.Key, g => g.ToList());

        // Фаза 0 (лише перебудова): звільнення згенерованих змін, які порушують правила або перевищують норму.
        // Решта згенерованих змін лишається на місці, але може бути донором у фазі 2A. Ручні зміни не змінюються.
        var released = new List<ShiftAssignment>();
        var relocatable = new Dictionary<ShiftAssignment, ShiftAssignment>();

        if (rebuild)
        {
            released = ReleaseProblemAssignments(startDate, endDate, targetShiftTypes, allEmployees, activeAssignments);
            relocatable = ReplaceGeneratedWithCopies(startDate, endDate, targetShiftTypes, activeAssignments);
        }

        var phaseOffsets = ComputeCohortPhaseOffsets(employeesByPosition, activeAssignments, startDate);

        var mutableAssignments = new List<ShiftAssignment>();
        var unfilledSlots = new List<(DateOnly Date, ShiftType Shift)>();

        // Фаза 1: Конструктивна побудова за евристикою MRV + багатокритеріальний скоринг
        RunConstructiveMrvPhase(
            startDate,
            endDate,
            targetShiftTypes,
            employeesByPosition,
            phaseOffsets,
            activeAssignments,
            mutableAssignments,
            unfilledSlots);

        // Фаза 2A: Усунення вакантних слотів через ланцюжки перестановок (Augmenting Relocation)
        if (unfilledSlots.Count > 0 && mutableAssignments.Count + relocatable.Count > 0)
        {
            RunAugmentingRepairPhase(
                startDate,
                endDate,
                employeesByPosition,
                employeeMap,
                shiftTypesMap,
                phaseOffsets,
                activeAssignments,
                mutableAssignments,
                relocatable.Keys,
                unfilledSlots);
        }

        // Фаза 2B: Локальний пошук 2-Opt для вирівнювання дисперсії навантаження та вихідних
        if (mutableAssignments.Count > 1)
        {
            RunLocalSearchBalancingPhase(
                startDate,
                endDate,
                employeesByPosition,
                shiftTypesMap,
                activeAssignments,
                mutableAssignments);
        }

        // Синхронізація вакантних слотів (Unassigned) та збереження результатів у БД
        var newAssignments = new List<ShiftAssignment>(mutableAssignments);
        var assignmentsToRemove = new List<ShiftAssignment>(released);
        int vacantCount = 0;
        int relocatedCount = 0;

        // Переставлена зміна записується як видалення й додавання: так унікальний індекс
        // (працівник, дата) не порушується посеред збереження.
        foreach (var (copy, original) in relocatable)
        {
            if (copy.EmployeeId == original.EmployeeId)
                continue;

            assignmentsToRemove.Add(original);
            newAssignments.Add(copy);
            relocatedCount++;
        }

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            foreach (var shift in targetShiftTypes)
            {
                int required = shift.GetRequiredStaffCount(date);
                int assignedCount = activeAssignments.Count(
                    sa => sa.Date == date && sa.ShiftTypeId == shift.Id && sa.EmployeeId.HasValue);

                int stillMissing = Math.Max(0, required - assignedCount);
                vacantCount += stillMissing;

                existingUnassignedBySlot.TryGetValue((date, shift.Id), out var existingUnassigned);
                int existingCount = existingUnassigned?.Count ?? 0;

                if (existingCount > stillMissing && existingUnassigned != null)
                {
                    var excess = existingUnassigned.Take(existingCount - stillMissing);
                    foreach (var item in excess)
                    {
                        if (item.Id != 0)
                        {
                            assignmentsToRemove.Add(item);
                        }
                    }
                }
                else if (existingCount < stillMissing)
                {
                    int toCreate = stillMissing - existingCount;
                    for (int i = 0; i < toCreate; i++)
                    {
                        newAssignments.Add(new ShiftAssignment(date, shift, null, ShiftAssignmentStatuses.Unassigned));
                    }
                }
            }
        }

        if (assignmentsToRemove.Count > 0)
        {
            shiftAssignmentRepository.RemoveRange(assignmentsToRemove);
        }

        if (newAssignments.Count > 0)
        {
            shiftAssignmentRepository.AddRange(newAssignments);
        }

        if (assignmentsToRemove.Count > 0 || newAssignments.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        int manualConflicts = rebuild
            ? CountManualConflicts(startDate, endDate, targetShiftTypes, allEmployees, activeAssignments)
            : 0;

        return new ScheduleGenerationResult(
            mutableAssignments.Count,
            released.Count,
            relocatedCount,
            vacantCount,
            manualConflicts);
    }

    private List<ShiftAssignment> ReleaseProblemAssignments(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<ShiftType> targetShiftTypes,
        IReadOnlyList<Employee> allEmployees,
        List<ShiftAssignment> activeAssignments)
    {
        var employees = allEmployees.ToDictionary(e => e.Id);
        var shiftTypes = targetShiftTypes.ToDictionary(st => st.Id);
        var released = new List<ShiftAssignment>();

        var candidates = activeAssignments
            .Where(sa => sa.Status == ShiftAssignmentStatuses.Generated &&
                         sa.Date >= startDate &&
                         sa.Date <= endDate &&
                         shiftTypes.ContainsKey(sa.ShiftTypeId))
            .OrderBy(sa => sa.Date)
            .ThenBy(sa => sa.Id)
            .ToList();

        void Release(ShiftAssignment assignment)
        {
            activeAssignments.Remove(assignment);
            candidates.Remove(assignment);
            released.Add(assignment);
        }

        // 1. Працівник узагалі не може вийти: архів, інша посада, відсутність.
        foreach (var assignment in candidates.ToList())
        {
            if (GetViolations(assignment, employees, shiftTypes, activeAssignments)
                .Any(v => UnworkableRuleCodes.Contains(v.Code)))
            {
                Release(assignment);
            }
        }

        // 2. Решта порушень. Звільнення однієї зміни часто виправляє сусідні, тому перевірка щоразу нова.
        bool anyReleased;
        do
        {
            anyReleased = false;
            foreach (var assignment in candidates.ToList())
            {
                if (GetViolations(assignment, employees, shiftTypes, activeAssignments).Count > 0)
                {
                    Release(assignment);
                    anyReleased = true;
                }
            }
        } while (anyReleased);

        // 3. Надлишок після зменшення норми: спочатку звільняються найбільш завантажені.
        foreach (var slot in candidates.GroupBy(sa => (sa.Date, sa.ShiftTypeId)).ToList())
        {
            int assigned = activeAssignments.Count(
                sa => sa.Date == slot.Key.Date && sa.ShiftTypeId == slot.Key.ShiftTypeId);
            int excess = assigned - shiftTypes[slot.Key.ShiftTypeId].GetRequiredStaffCount(slot.Key.Date);

            if (excess <= 0)
                continue;

            var mostLoaded = slot
                .OrderByDescending(sa => activeAssignments
                    .Where(other => other.EmployeeId == sa.EmployeeId &&
                                    other.Date >= startDate &&
                                    other.Date <= endDate)
                    .Sum(other => other.GetDurationHours()))
                .ThenBy(sa => sa.Id)
                .Take(excess)
                .ToList();

            mostLoaded.ForEach(Release);
        }

        return released;
    }

    private static Dictionary<ShiftAssignment, ShiftAssignment> ReplaceGeneratedWithCopies(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<ShiftType> targetShiftTypes,
        List<ShiftAssignment> activeAssignments)
    {
        var shiftTypes = targetShiftTypes.ToDictionary(st => st.Id);
        var originals = new Dictionary<ShiftAssignment, ShiftAssignment>();

        for (int i = 0; i < activeAssignments.Count; i++)
        {
            var original = activeAssignments[i];
            if (original.Status != ShiftAssignmentStatuses.Generated ||
                original.Date < startDate ||
                original.Date > endDate ||
                !shiftTypes.TryGetValue(original.ShiftTypeId, out var shiftType))
            {
                continue;
            }

            var copy = new ShiftAssignment(original.Date, shiftType, original.EmployeeId, original.Status)
            {
                StartTime = original.StartTime,
                EndTime = original.EndTime
            };

            activeAssignments[i] = copy;
            originals[copy] = original;
        }

        return originals;
    }

    private int CountManualConflicts(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<ShiftType> targetShiftTypes,
        IReadOnlyList<Employee> allEmployees,
        List<ShiftAssignment> activeAssignments)
    {
        var employees = allEmployees.ToDictionary(e => e.Id);
        var shiftTypes = targetShiftTypes.ToDictionary(st => st.Id);

        return activeAssignments.Count(
            sa => sa.Status == ShiftAssignmentStatuses.Manual &&
                  sa.Date >= startDate &&
                  sa.Date <= endDate &&
                  shiftTypes.ContainsKey(sa.ShiftTypeId) &&
                  GetViolations(sa, employees, shiftTypes, activeAssignments).Count > 0);
    }

    private List<RuleViolation> GetViolations(
        ShiftAssignment assignment,
        IReadOnlyDictionary<int, Employee> employees,
        IReadOnlyDictionary<int, ShiftType> shiftTypes,
        IReadOnlyCollection<ShiftAssignment> activeAssignments) =>
        validationService.ValidateCandidateAssignment(
            employees[assignment.EmployeeId!.Value],
            assignment.Date,
            shiftTypes[assignment.ShiftTypeId],
            activeAssignments,
            excludeAssignmentId: assignment.Id,
            checkForwardPatternGap: false,
            fixedTime: (assignment.StartTime, assignment.EndTime));

    private static Dictionary<int, int> ComputeCohortPhaseOffsets(
        IReadOnlyDictionary<int, List<Employee>> employeesByPosition,
        IReadOnlyCollection<ShiftAssignment> activeAssignments,
        DateOnly startDate)
    {
        var offsets = new Dictionary<int, int>();
        var yesterday = startDate.AddDays(-1);

        foreach (var (_, cohort) in employeesByPosition)
        {
            var unanchored = new List<Employee>();

            foreach (var emp in cohort)
            {
                int workDays = emp.GetEffectiveWorkDaysPattern();
                int offDays = emp.GetEffectiveOffDaysPattern();
                int cycleLen = workDays + offDays;

                var priorDates = activeAssignments
                    .Where(sa => sa.EmployeeId == emp.Id &&
                                 sa.Date < startDate &&
                                 sa.Date >= startDate.AddDays(-14))
                    .Select(sa => sa.Date)
                    .ToHashSet();

                if (priorDates.Count == 0)
                {
                    unanchored.Add(emp);
                    continue;
                }

                if (priorDates.Contains(yesterday))
                {
                    int streak = 0;
                    var cursor = yesterday;
                    while (priorDates.Contains(cursor))
                    {
                        streak++;
                        cursor = cursor.AddDays(-1);
                    }

                    offsets[emp.Id] = streak < workDays ? streak : workDays;
                }
                else
                {
                    int offStreak = 0;
                    var cursor = yesterday;
                    while (!priorDates.Contains(cursor) && offStreak <= cycleLen)
                    {
                        offStreak++;
                        cursor = cursor.AddDays(-1);
                    }

                    if (priorDates.Contains(cursor) && offStreak < offDays)
                    {
                        offsets[emp.Id] = workDays + offStreak;
                    }
                    else
                    {
                        unanchored.Add(emp);
                    }
                }
            }

            int m = unanchored.Count;
            for (int k = 0; k < m; k++)
            {
                var emp = unanchored[k];
                int cycleLen = emp.GetEffectiveWorkDaysPattern() + emp.GetEffectiveOffDaysPattern();
                offsets[emp.Id] = (k * cycleLen) / m;
            }
        }

        return offsets;
    }

    private void RunConstructiveMrvPhase(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyList<ShiftType> targetShiftTypes,
        IReadOnlyDictionary<int, List<Employee>> employeesByPosition,
        IReadOnlyDictionary<int, int> phaseOffsets,
        List<ShiftAssignment> activeAssignments,
        List<ShiftAssignment> mutableAssignments,
        List<(DateOnly Date, ShiftType Shift)> unfilledSlots)
    {
        int periodDays = Math.Max(1, endDate.DayNumber - startDate.DayNumber + 1);
        int totalWeekendDays = CountWeekendDays(startDate, endDate);

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            var remainingByShift = new Dictionary<int, (ShiftType Shift, int Needed)>();

            foreach (var shift in targetShiftTypes)
            {
                int required = shift.GetRequiredStaffCount(date);
                int alreadyAssigned = activeAssignments.Count(
                    sa => sa.Date == date && sa.ShiftTypeId == shift.Id && sa.EmployeeId.HasValue);

                int needed = Math.Max(0, required - alreadyAssigned);
                if (needed > 0)
                {
                    remainingByShift[shift.Id] = (shift, needed);
                }
            }

            while (remainingByShift.Count > 0)
            {
                var feasibleMap = new Dictionary<int, List<Employee>>();

                foreach (var (shiftId, entry) in remainingByShift.ToList())
                {
                    var cohort = employeesByPosition.GetValueOrDefault(entry.Shift.PositionId) ?? [];
                    var candidates = cohort
                        .Where(emp => validationService
                            .ValidateCandidateAssignment(emp, date, entry.Shift, activeAssignments)
                            .Count == 0)
                        .ToList();

                    if (candidates.Count == 0)
                    {
                        for (int i = 0; i < entry.Needed; i++)
                        {
                            unfilledSlots.Add((date, entry.Shift));
                        }
                        remainingByShift.Remove(shiftId);
                    }
                    else
                    {
                        feasibleMap[shiftId] = candidates;
                    }
                }

                if (remainingByShift.Count == 0)
                    break;

                // Евристика MRV: спочатку обираємо зміну з найменшим запасом кандидатів (slack)
                var nextShiftEntry = remainingByShift.Values
                    .OrderBy(entry => feasibleMap[entry.Shift.Id].Count - entry.Needed)
                    .ThenBy(entry => feasibleMap[entry.Shift.Id].Count)
                    .ThenByDescending(entry => GetShiftConstraintTightnessScore(entry.Shift, date))
                    .ThenBy(entry => entry.Shift.Id)
                    .First();

                var targetShift = nextShiftEntry.Shift;
                var candidatesForShift = feasibleMap[targetShift.Id];

                var bestEmployee = candidatesForShift
                    .Select(emp => new
                    {
                        Employee = emp,
                        Cost = EvaluateCandidateSoftCost(
                            emp,
                            date,
                            targetShift,
                            startDate,
                            endDate,
                            periodDays,
                            totalWeekendDays,
                            phaseOffsets,
                            activeAssignments)
                    })
                    .OrderBy(x => x.Cost)
                    .ThenBy(x => x.Employee.Id)
                    .First()
                    .Employee;

                var assignment = new ShiftAssignment(date, targetShift, bestEmployee.Id, ShiftAssignmentStatuses.Generated);

                activeAssignments.Add(assignment);
                mutableAssignments.Add(assignment);

                if (nextShiftEntry.Needed <= 1)
                {
                    remainingByShift.Remove(targetShift.Id);
                }
                else
                {
                    remainingByShift[targetShift.Id] = (targetShift, nextShiftEntry.Needed - 1);
                }
            }
        }
    }

    private void RunAugmentingRepairPhase(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyDictionary<int, List<Employee>> employeesByPosition,
        IReadOnlyDictionary<int, Employee> employeeMap,
        IReadOnlyDictionary<int, ShiftType> shiftTypesMap,
        IReadOnlyDictionary<int, int> phaseOffsets,
        List<ShiftAssignment> activeAssignments,
        List<ShiftAssignment> mutableAssignments,
        IReadOnlyCollection<ShiftAssignment> relocatableAssignments,
        List<(DateOnly Date, ShiftType Shift)> unfilledSlots)
    {
        int periodDays = Math.Max(1, endDate.DayNumber - startDate.DayNumber + 1);
        int totalWeekendDays = CountWeekendDays(startDate, endDate);

        for (int pass = 0; pass < MaxRepairPasses && unfilledSlots.Count > 0; pass++)
        {
            bool anyRepaired = false;

            foreach (var slot in unfilledSlots.ToList())
            {
                var (openDate, openShift) = slot;
                var cohort = employeesByPosition.GetValueOrDefault(openShift.PositionId) ?? [];
                if (cohort.Count == 0)
                    continue;

                // 1. Пряма перевірка (якщо попередня перестановка звільнила кандидата)
                var directCandidate = SelectBestValidCandidate(
                    cohort,
                    excludeEmployeeId: null,
                    openDate,
                    openShift,
                    startDate,
                    endDate,
                    periodDays,
                    totalWeekendDays,
                    phaseOffsets,
                    activeAssignments);

                if (directCandidate != null)
                {
                    var directAssignment = new ShiftAssignment(openDate, openShift, directCandidate.Id, ShiftAssignmentStatuses.Generated);

                    activeAssignments.Add(directAssignment);
                    mutableAssignments.Add(directAssignment);
                    unfilledSlots.Remove(slot);
                    anyRepaired = true;
                    continue;
                }

                // 2. Перестановка в межах того самого дня (Same-Day Augmenting Path)
                var sameDayMutable = mutableAssignments
                    .Concat(relocatableAssignments)
                    .Where(sa => sa.Date == openDate &&
                                 sa.ShiftTypeId != openShift.Id &&
                                 sa.EmployeeId.HasValue &&
                                 shiftTypesMap.TryGetValue(sa.ShiftTypeId, out var st) &&
                                 st.PositionId == openShift.PositionId)
                    .ToList();

                bool repairedSameDay = false;
                foreach (var donorAssignment in sameDayMutable)
                {
                    if (!employeeMap.TryGetValue(donorAssignment.EmployeeId!.Value, out var e1))
                        continue;

                    var donorShift = shiftTypesMap[donorAssignment.ShiftTypeId];
                    activeAssignments.Remove(donorAssignment);

                    bool canE1TakeOpen = validationService
                        .ValidateCandidateAssignment(e1, openDate, openShift, activeAssignments)
                        .Count == 0;

                    if (canE1TakeOpen)
                    {
                        var tempOpen = new ShiftAssignment(openDate, openShift, e1.Id, ShiftAssignmentStatuses.Generated);
                        activeAssignments.Add(tempOpen);

                        var replacementE2 = SelectBestValidCandidate(
                            cohort,
                            excludeEmployeeId: e1.Id,
                            openDate,
                            donorShift,
                            startDate,
                            endDate,
                            periodDays,
                            totalWeekendDays,
                            phaseOffsets,
                            activeAssignments);

                        if (replacementE2 != null)
                        {
                            donorAssignment.EmployeeId = replacementE2.Id;
                            donorAssignment.ApplyShiftType(donorShift);
                            activeAssignments.Add(donorAssignment);
                            mutableAssignments.Add(tempOpen);
                            unfilledSlots.Remove(slot);
                            anyRepaired = true;
                            repairedSameDay = true;
                            break;
                        }

                        activeAssignments.Remove(tempOpen);
                    }

                    activeAssignments.Add(donorAssignment);
                }

                if (repairedSameDay)
                    continue;

                // 3. Міжленна перестановка донора в радіусі ±6 днів (Cross-Day Augmenting Relocation)
                var workedOnOpenDate = activeAssignments
                    .Where(sa => sa.Date == openDate && sa.EmployeeId.HasValue)
                    .Select(sa => sa.EmployeeId!.Value)
                    .ToHashSet();

                var potentialRelocators = cohort
                    .Where(e => !workedOnOpenDate.Contains(e.Id) &&
                                !e.Availabilities.Any(a => a.BlocksWorkOn(openDate)))
                    .ToList();

                foreach (var e1 in potentialRelocators)
                {
                    var nearbyMutableOfE1 = mutableAssignments
                        .Concat(relocatableAssignments)
                        .Where(sa => sa.EmployeeId == e1.Id &&
                                     Math.Abs(sa.Date.DayNumber - openDate.DayNumber) <= RepairSearchRadiusDays)
                        .OrderBy(sa => Math.Abs(sa.Date.DayNumber - openDate.DayNumber))
                        .ToList();

                    bool repairedCrossDay = false;
                    foreach (var donorAssignment in nearbyMutableOfE1)
                    {
                        var donorDate = donorAssignment.Date;
                        var donorShift = shiftTypesMap[donorAssignment.ShiftTypeId];

                        activeAssignments.Remove(donorAssignment);

                        bool canE1TakeOpen = validationService
                            .ValidateCandidateAssignment(e1, openDate, openShift, activeAssignments)
                            .Count == 0;

                        if (canE1TakeOpen)
                        {
                            var tempOpen = new ShiftAssignment(openDate, openShift, e1.Id, ShiftAssignmentStatuses.Generated);
                            activeAssignments.Add(tempOpen);

                            var replacementE2 = SelectBestValidCandidate(
                                cohort,
                                excludeEmployeeId: e1.Id,
                                donorDate,
                                donorShift,
                                startDate,
                                endDate,
                                periodDays,
                                totalWeekendDays,
                                phaseOffsets,
                                activeAssignments);

                            if (replacementE2 != null)
                            {
                                donorAssignment.EmployeeId = replacementE2.Id;
                                donorAssignment.ApplyShiftType(donorShift);
                                activeAssignments.Add(donorAssignment);
                                mutableAssignments.Add(tempOpen);
                                unfilledSlots.Remove(slot);
                                anyRepaired = true;
                                repairedCrossDay = true;
                                break;
                            }

                            activeAssignments.Remove(tempOpen);
                        }

                        activeAssignments.Add(donorAssignment);
                    }

                    if (repairedCrossDay)
                        break;
                }
            }

            if (!anyRepaired)
                break;
        }
    }

    private void RunLocalSearchBalancingPhase(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyDictionary<int, List<Employee>> employeesByPosition,
        IReadOnlyDictionary<int, ShiftType> shiftTypesMap,
        List<ShiftAssignment> activeAssignments,
        List<ShiftAssignment> mutableAssignments)
    {
        int periodDays = Math.Max(1, endDate.DayNumber - startDate.DayNumber + 1);
        double weeksFactor = Math.Max(1.0, periodDays / 7.0);

        foreach (var (posId, cohort) in employeesByPosition)
        {
            if (cohort.Count < 2)
                continue;

            var cohortIds = cohort.Select(e => e.Id).ToHashSet();
            var cohortMutable = mutableAssignments
                .Where(sa => sa.EmployeeId.HasValue &&
                             cohortIds.Contains(sa.EmployeeId.Value) &&
                             shiftTypesMap.TryGetValue(sa.ShiftTypeId, out var st) &&
                             st.PositionId == posId)
                .ToList();

            if (cohortMutable.Count == 0)
                continue;

            double currentObj = ComputeCohortObjective(
                cohort,
                activeAssignments,
                startDate,
                endDate,
                weeksFactor);

            for (int pass = 0; pass < MaxBalancingPasses; pass++)
            {
                bool improved = false;

                // Оператор 1: Передача зміни (1-Move) від більш завантаженого до менш завантаженого працівника
                foreach (var assignment in cohortMutable)
                {
                    int originalEmpId = assignment.EmployeeId!.Value;
                    var shift = shiftTypesMap[assignment.ShiftTypeId];

                    foreach (var receiver in cohort)
                    {
                        if (receiver.Id == originalEmpId)
                            continue;

                        if (receiver.Availabilities.Any(a => a.BlocksWorkOn(assignment.Date)))
                            continue;

                        if (activeAssignments.Any(sa => sa.EmployeeId == receiver.Id && sa.Date == assignment.Date))
                            continue;

                        assignment.EmployeeId = receiver.Id;
                        double candidateObj = ComputeCohortObjective(
                            cohort,
                            activeAssignments,
                            startDate,
                            endDate,
                            weeksFactor);

                        if (candidateObj >= currentObj - ObjectiveImprovementEpsilon)
                        {
                            assignment.EmployeeId = originalEmpId;
                            continue;
                        }

                        assignment.EmployeeId = originalEmpId;
                        activeAssignments.Remove(assignment);

                        bool valid = validationService
                            .ValidateCandidateAssignment(receiver, assignment.Date, shift, activeAssignments)
                            .Count == 0;

                        if (valid)
                        {
                            assignment.EmployeeId = receiver.Id;
                            activeAssignments.Add(assignment);
                            currentObj = candidateObj;
                            improved = true;
                            break;
                        }

                        activeAssignments.Add(assignment);
                    }
                }

                // Оператор 2: Парний обмін змінами (2-Swap) між двома працівниками однієї посади
                for (int i = 0; i < cohortMutable.Count; i++)
                {
                    var a1 = cohortMutable[i];
                    var s1 = shiftTypesMap[a1.ShiftTypeId];

                    for (int j = i + 1; j < cohortMutable.Count; j++)
                    {
                        var a2 = cohortMutable[j];
                        int emp1Id = a1.EmployeeId!.Value;
                        int emp2Id = a2.EmployeeId!.Value;

                        if (emp1Id == emp2Id)
                            continue;

                        if (a1.Date == a2.Date && a1.ShiftTypeId == a2.ShiftTypeId)
                            continue;

                        var emp1 = cohort.First(e => e.Id == emp1Id);
                        var emp2 = cohort.First(e => e.Id == emp2Id);
                        var s2 = shiftTypesMap[a2.ShiftTypeId];

                        if (emp1.Availabilities.Any(a => a.BlocksWorkOn(a2.Date)) ||
                            emp2.Availabilities.Any(a => a.BlocksWorkOn(a1.Date)))
                        {
                            continue;
                        }

                        if (a1.Date != a2.Date)
                        {
                            bool emp1BusyOnD2 = activeAssignments.Any(
                                sa => sa != a1 && sa.EmployeeId == emp1Id && sa.Date == a2.Date);
                            bool emp2BusyOnD1 = activeAssignments.Any(
                                sa => sa != a2 && sa.EmployeeId == emp2Id && sa.Date == a1.Date);

                            if (emp1BusyOnD2 || emp2BusyOnD1)
                                continue;
                        }

                        // O(1)/швидка перевірка цільової функції до повної перевірки обмежень
                        a1.EmployeeId = emp2Id;
                        a2.EmployeeId = emp1Id;
                        double candidateObj = ComputeCohortObjective(
                            cohort,
                            activeAssignments,
                            startDate,
                            endDate,
                            weeksFactor);

                        if (candidateObj >= currentObj - ObjectiveImprovementEpsilon)
                        {
                            a1.EmployeeId = emp1Id;
                            a2.EmployeeId = emp2Id;
                            continue;
                        }

                        a1.EmployeeId = emp1Id;
                        a2.EmployeeId = emp2Id;

                        activeAssignments.Remove(a1);
                        activeAssignments.Remove(a2);

                        bool validForEmp1 = validationService
                            .ValidateCandidateAssignment(emp1, a2.Date, s2, activeAssignments)
                            .Count == 0;

                        bool validForEmp2 = validForEmp1 && validationService
                            .ValidateCandidateAssignment(emp2, a1.Date, s1, activeAssignments)
                            .Count == 0;

                        if (validForEmp1 && validForEmp2)
                        {
                            a1.EmployeeId = emp2Id;
                            a2.EmployeeId = emp1Id;
                            activeAssignments.Add(a1);
                            activeAssignments.Add(a2);
                            currentObj = candidateObj;
                            improved = true;
                            s1 = shiftTypesMap[a1.ShiftTypeId];
                        }
                        else
                        {
                            activeAssignments.Add(a1);
                            activeAssignments.Add(a2);
                        }
                    }
                }

                if (!improved)
                    break;
            }
        }
    }

    private Employee? SelectBestValidCandidate(
        IReadOnlyList<Employee> cohort,
        int? excludeEmployeeId,
        DateOnly date,
        ShiftType targetShift,
        DateOnly startDate,
        DateOnly endDate,
        int periodDays,
        int totalWeekendDays,
        IReadOnlyDictionary<int, int> phaseOffsets,
        IReadOnlyCollection<ShiftAssignment> activeAssignments)
    {
        Employee? best = null;
        double bestCost = double.MaxValue;

        foreach (var emp in cohort)
        {
            if (excludeEmployeeId.HasValue && emp.Id == excludeEmployeeId.Value)
                continue;

            if (validationService
                    .ValidateCandidateAssignment(emp, date, targetShift, activeAssignments)
                    .Count != 0)
            {
                continue;
            }

            double cost = EvaluateCandidateSoftCost(
                emp,
                date,
                targetShift,
                startDate,
                endDate,
                periodDays,
                totalWeekendDays,
                phaseOffsets,
                activeAssignments);

            if (cost < bestCost)
            {
                bestCost = cost;
                best = emp;
            }
        }

        return best;
    }

    private static double EvaluateCandidateSoftCost(
        Employee emp,
        DateOnly date,
        ShiftType targetShift,
        DateOnly startDate,
        DateOnly endDate,
        int periodDays,
        int totalWeekendDays,
        IReadOnlyDictionary<int, int> phaseOffsets,
        IReadOnlyCollection<ShiftAssignment> activeAssignments)
    {
        var (weekStart, weekEnd) = DateWeekHelper.GetWeekBounds(date);
        double maxWeeklyHours = emp.GetEffectiveMaxWeeklyHours();
        double expectedPeriodHours = maxWeeklyHours * Math.Max(1.0, periodDays / 7.0);

        double weekHours = 0;
        double periodHours = 0;
        int periodShiftsCount = 0;
        int sameShiftTypeCount = 0;
        int weekendShiftsCount = 0;
        ShiftAssignment? yesterdayAssignment = null;
        var workedDates = new HashSet<DateOnly>();

        foreach (var sa in activeAssignments)
        {
            if (sa.EmployeeId != emp.Id)
                continue;

            workedDates.Add(sa.Date);

            if (sa.Date == date.AddDays(-1))
            {
                yesterdayAssignment = sa;
            }

            double duration = sa.GetDurationHours();

            if (sa.Date >= weekStart && sa.Date <= weekEnd)
            {
                weekHours += duration;
            }

            if (sa.Date >= startDate && sa.Date <= endDate)
            {
                periodHours += duration;
                periodShiftsCount++;

                if (sa.ShiftTypeId == targetShift.Id)
                    sameShiftTypeCount++;

                if (sa.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                    weekendShiftsCount++;
            }
        }

        double periodLoadRatio = periodHours / expectedPeriodHours;
        double weekLoadRatio = weekHours / maxWeeklyHours;

        // Штраф за вихід поза ідеальною фазою циклу (запобігає синхронним вихідним у 2/2, 3/3, 5/2)
        int workDays = emp.GetEffectiveWorkDaysPattern();
        int offDays = emp.GetEffectiveOffDaysPattern();
        int cycleLen = workDays + offDays;
        int offset = phaseOffsets.GetValueOrDefault(emp.Id, 0);
        int dayOffset = date.DayNumber - startDate.DayNumber;
        int cyclePos = ((dayOffset + offset) % cycleLen + cycleLen) % cycleLen;
        double phasePenalty = cyclePos < workDays ? 0.0 : 1.0;

        // Неперервність робочих та вихідних блоків (уникнення «рваного» графіка 1 через 1)
        double continuityPenalty = 0.0;
        if (workedDates.Contains(date.AddDays(-1)))
        {
            int streakBefore = 0;
            var cursor = date.AddDays(-1);
            while (workedDates.Contains(cursor))
            {
                streakBefore++;
                cursor = cursor.AddDays(-1);
            }

            if (streakBefore < workDays)
            {
                continuityPenalty = -0.35;
            }
        }
        else if (offDays >= 2)
        {
            int gapBefore = 0;
            var cursor = date.AddDays(-1);
            while (!workedDates.Contains(cursor) && gapBefore <= offDays)
            {
                gapBefore++;
                cursor = cursor.AddDays(-1);
            }

            if (workedDates.Contains(cursor) && gapBefore > 0 && gapBefore < offDays)
            {
                continuityPenalty = 1.0;
            }
        }

        // Ротація типів змін та штраф за «зворотний» циркадний перехід (вечір -> ранок)
        double shiftShare = periodShiftsCount > 0
            ? (double)sameShiftTypeCount / periodShiftsCount
            : 0.0;

        double backwardTransitionPenalty = 0.0;
        if (yesterdayAssignment != null &&
            targetShift.StartTime < yesterdayAssignment.StartTime)
        {
            backwardTransitionPenalty = 0.6;
        }

        double shiftRotationPenalty = shiftShare + backwardTransitionPenalty;

        // Справедливий розподіл змін у суботу та неділю
        double weekendPenalty = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
            ? (double)weekendShiftsCount / Math.Max(1, totalWeekendDays)
            : 0.0;

        return WeightPeriodLoad * periodLoadRatio
               + WeightWeekLoad * weekLoadRatio
               + WeightPhaseAlignment * phasePenalty
               + WeightBlockContinuity * continuityPenalty
               + WeightShiftRotation * shiftRotationPenalty
               + WeightWeekendFairness * weekendPenalty;
    }

    private static double ComputeCohortObjective(
        IReadOnlyList<Employee> cohort,
        IReadOnlyCollection<ShiftAssignment> activeAssignments,
        DateOnly startDate,
        DateOnly endDate,
        double weeksFactor)
    {
        int n = cohort.Count;
        Span<double> loadRatios = n <= 64 ? stackalloc double[n] : new double[n];
        Span<double> weekendCounts = n <= 64 ? stackalloc double[n] : new double[n];

        double sumLoad = 0;
        double sumWeekend = 0;
        double totalFragmentationPenalty = 0;

        for (int i = 0; i < n; i++)
        {
            var emp = cohort[i];
            double periodHours = 0;
            int weekendCount = 0;

            var empShifts = activeAssignments
                .Where(sa => sa.EmployeeId == emp.Id && sa.Date >= startDate.AddDays(-2) && sa.Date <= endDate.AddDays(2))
                .OrderBy(sa => sa.Date)
                .ToList();

            var workedSet = new HashSet<DateOnly>();

            foreach (var sa in empShifts)
            {
                workedSet.Add(sa.Date);

                if (sa.Date < startDate || sa.Date > endDate)
                    continue;

                periodHours += sa.GetDurationHours();

                if (sa.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                {
                    weekendCount++;
                }
            }

            // Штраф за поодинокі «розірвані» вихідні дні (коли працівник працює d-1 та d+1, маючи норму відпочинку >= 2)
            int minOff = emp.GetEffectiveOffDaysPattern();
            double empFrag = 0;

            if (minOff >= 2)
            {
                for (var d = startDate; d <= endDate; d = d.AddDays(1))
                {
                    if (!workedSet.Contains(d) &&
                        workedSet.Contains(d.AddDays(-1)) &&
                        workedSet.Contains(d.AddDays(1)))
                    {
                        empFrag += 1.0;
                    }
                }
            }

            // Штраф за зворотні циркадні переходи (вечір -> ранок на наступний день)
            for (int k = 1; k < empShifts.Count; k++)
            {
                var prev = empShifts[k - 1];
                var curr = empShifts[k];
                if (curr.Date == prev.Date.AddDays(1) &&
                    curr.StartTime < prev.StartTime)
                {
                    empFrag += 0.5;
                }
            }

            double expectedHours = emp.GetEffectiveMaxWeeklyHours() * weeksFactor;
            double ratio = periodHours / expectedHours;

            loadRatios[i] = ratio;
            weekendCounts[i] = weekendCount;
            sumLoad += ratio;
            sumWeekend += weekendCount;
            totalFragmentationPenalty += empFrag;
        }

        double meanLoad = sumLoad / n;
        double meanWeekend = sumWeekend / n;

        double objective = 4.0 * totalFragmentationPenalty;
        for (int i = 0; i < n; i++)
        {
            double diffLoad = loadRatios[i] - meanLoad;
            double diffWeekend = weekendCounts[i] - meanWeekend;
            objective += 100.0 * diffLoad * diffLoad + 8.0 * diffWeekend * diffWeekend;
        }

        return objective;
    }

    private static double GetShiftConstraintTightnessScore(ShiftType shift, DateOnly date)
    {
        bool crossesMidnight = shift.EndTime < shift.StartTime;
        double endMinutes = shift.EndTime.ToTimeSpan().TotalMinutes + (crossesMidnight ? 24 * 60 : 0);
        return endMinutes + shift.GetRequiredStaffCount(date) * 60.0;
    }

    private static int CountWeekendDays(DateOnly startDate, DateOnly endDate)
    {
        int count = 0;
        for (var d = startDate; d <= endDate; d = d.AddDays(1))
        {
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                count++;
        }
        return count;
    }
}
