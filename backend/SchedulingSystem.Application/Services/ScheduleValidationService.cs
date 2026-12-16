using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Application.Services;

public class ScheduleValidationService(
    IEmployeeRepository employeeRepository,
    IShiftTypeRepository shiftTypeRepository,
    IShiftAssignmentRepository shiftAssignmentRepository) : IScheduleValidationService
{
    public const double MinRestHoursBetweenShifts = 12.0;

    public List<RuleViolation> ValidateCandidateAssignment(
        Employee employee,
        DateOnly date,
        ShiftType targetShift,
        IReadOnlyCollection<ShiftAssignment> knownAssignments,
        int? excludeAssignmentId = null,
        bool checkForwardPatternGap = true,
        (TimeOnly Start, TimeOnly End)? fixedTime = null)
    {
        var violations = new List<RuleViolation>();

        if (!employee.IsActive)
        {
            violations.Add(new RuleViolation(ScheduleRuleCodes.Inactive, "Працівник перебуває в архіві."));
        }

        if (employee.PositionId != targetShift.PositionId)
        {
            violations.Add(new RuleViolation(
                ScheduleRuleCodes.PositionMismatch,
                "Посада працівника не відповідає вимогам зміни."));
        }

        var availabilityConflict = employee.Availabilities.FirstOrDefault(a => a.BlocksWorkOn(date));
        if (availabilityConflict != null)
        {
            violations.Add(new RuleViolation(
                ScheduleRuleCodes.Unavailable,
                $"Працівник недоступний у цю дату ({availabilityConflict.AbsenceType?.Name ?? "відсутність"})."));
        }

        var empAssignments = knownAssignments
            .Where(sa => sa.EmployeeId == employee.Id &&
                         (!excludeAssignmentId.HasValue || sa.Id != excludeAssignmentId.Value))
            .ToList();

        if (empAssignments.Any(sa => sa.Date == date))
        {
            violations.Add(new RuleViolation(
                ScheduleRuleCodes.DoubleBooking,
                "Працівник вже має зміну на цю дату."));
        }

        // Для вже збереженого призначення діє зафіксований у ньому час, а не поточний час типу зміни.
        var (shiftStart, shiftEnd) = fixedTime ?? (targetShift.StartTime, targetShift.EndTime);
        var (currStart, currEnd) = ShiftTimeHelper.GetWindow(date, shiftStart, shiftEnd);

        var yesterdayAssignment = empAssignments.FirstOrDefault(sa => sa.Date == date.AddDays(-1));
        if (yesterdayAssignment != null)
        {
            var (_, prevEnd) = yesterdayAssignment.GetShiftWindow();
            double restHours = Math.Round((currStart - prevEnd).TotalHours, 1);
            if (restHours < MinRestHoursBetweenShifts)
            {
                violations.Add(new RuleViolation(
                    ScheduleRuleCodes.RestViolation,
                    $"Недостатній відпочинок після попередньої зміни: {restHours} год (мін. {MinRestHoursBetweenShifts} год)."));
            }
        }

        var tomorrowAssignment = empAssignments.FirstOrDefault(sa => sa.Date == date.AddDays(1));
        if (tomorrowAssignment != null)
        {
            var (nextStart, _) = tomorrowAssignment.GetShiftWindow();
            double restHours = Math.Round((nextStart - currEnd).TotalHours, 1);
            if (restHours < MinRestHoursBetweenShifts)
            {
                violations.Add(new RuleViolation(
                    ScheduleRuleCodes.RestViolation,
                    $"Недостатній відпочинок перед наступною зміною: {restHours} год (мін. {MinRestHoursBetweenShifts} год)."));
            }
        }

        int maxWorkDays = employee.GetEffectiveWorkDaysPattern();
        int minOffDays = employee.GetEffectiveOffDaysPattern();
        var workedDates = empAssignments.Select(sa => sa.Date).ToHashSet();

        int streakBefore = 0;
        var cursor = date.AddDays(-1);
        while (workedDates.Contains(cursor))
        {
            streakBefore++;
            cursor = cursor.AddDays(-1);
        }

        int streakAfter = 0;
        cursor = date.AddDays(1);
        while (workedDates.Contains(cursor))
        {
            streakAfter++;
            cursor = cursor.AddDays(1);
        }

        int mergedBlockLength = streakBefore + 1 + streakAfter;

        if (mergedBlockLength > maxWorkDays)
        {
            violations.Add(new RuleViolation(
                ScheduleRuleCodes.PatternWorkLimit,
                $"Перевищено серію робочих днів ({mergedBlockLength} з {maxWorkDays} за графіком {maxWorkDays}/{minOffDays})."));
        }
        else
        {
            if (streakBefore == 0)
            {
                int gapDays = 0;
                var gapCursor = date.AddDays(-1);
                while (!workedDates.Contains(gapCursor) && gapDays <= 14)
                {
                    gapDays++;
                    gapCursor = gapCursor.AddDays(-1);
                }

                if (gapDays > 0 && gapDays < minOffDays)
                {
                    int prevBlock = 0;
                    while (workedDates.Contains(gapCursor))
                    {
                        prevBlock++;
                        gapCursor = gapCursor.AddDays(-1);
                    }

                    if (prevBlock >= maxWorkDays)
                    {
                        violations.Add(new RuleViolation(
                            ScheduleRuleCodes.PatternOffLimit,
                            $"Не завершено обов'язкові вихідні дні ({gapDays} з {minOffDays} за графіком {maxWorkDays}/{minOffDays})."));
                    }
                }
            }

            if (checkForwardPatternGap && mergedBlockLength >= maxWorkDays)
            {
                var blockEnd = date.AddDays(streakAfter);
                int gapAfter = 0;
                var forwardCursor = blockEnd.AddDays(1);
                while (!workedDates.Contains(forwardCursor) && gapAfter <= 14)
                {
                    gapAfter++;
                    forwardCursor = forwardCursor.AddDays(1);
                }

                if (workedDates.Contains(forwardCursor) && gapAfter > 0 && gapAfter < minOffDays)
                {
                    violations.Add(new RuleViolation(
                        ScheduleRuleCodes.PatternOffLimit,
                        $"Недостатньо вихідних днів перед наступною зміною ({gapAfter} з {minOffDays} за графіком {maxWorkDays}/{minOffDays})."));
                }
            }
        }

        var (weekStart, weekEnd) = DateWeekHelper.GetWeekBounds(date);

        double existingWeekHours = empAssignments
            .Where(sa => sa.Date >= weekStart && sa.Date <= weekEnd)
            .Sum(sa => sa.GetDurationHours());

        double totalWeekHours = Math.Round(existingWeekHours + ShiftTimeHelper.GetDurationHours(shiftStart, shiftEnd), 1);
        double maxWeeklyHours = employee.GetEffectiveMaxWeeklyHours();

        if (totalWeekHours > maxWeeklyHours)
        {
            violations.Add(new RuleViolation(
                ScheduleRuleCodes.WeeklyOvertime,
                $"Перевищено норму годин за тиждень ({totalWeekHours} / {maxWeeklyHours} год)."));
        }

        return violations;
    }

    public async Task<List<RuleViolation>> ValidateSingleAssignmentAsync(
        int employeeId,
        DateOnly date,
        ShiftType targetShift,
        int? excludeAssignmentId = null,
        (TimeOnly Start, TimeOnly End)? fixedTime = null,
        CancellationToken cancellationToken = default)
    {
        var employee = await employeeRepository.GetByIdWithAvailabilitiesAsync(employeeId, cancellationToken);
        if (employee == null)
            return [];

        var nearbyAssignments = await shiftAssignmentRepository.GetInDateRangeAsync(
            date.AddDays(-14),
            date.AddDays(14),
            employeeId,
            cancellationToken);

        return ValidateCandidateAssignment(
            employee,
            date,
            targetShift,
            nearbyAssignments,
            excludeAssignmentId,
            fixedTime: fixedTime);
    }

    public async Task<ScheduleAuditReportDto> AuditScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        var allShiftTypes = await shiftTypeRepository.GetAllAsync(cancellationToken);
        var shiftTypesMap = allShiftTypes.ToDictionary(st => st.Id);

        var targetShiftTypes = positionId.HasValue
            ? allShiftTypes.Where(st => st.PositionId == positionId.Value).ToList()
            : allShiftTypes.ToList();

        var employees = await employeeRepository.GetAllWithAvailabilitiesAsync(cancellationToken);
        var employeesMap = employees.ToDictionary(e => e.Id);

        var targetActiveEmployees = employees
            .Where(e => e.IsActive && (!positionId.HasValue || e.PositionId == positionId.Value))
            .ToList();

        var allAssignments = await shiftAssignmentRepository.GetInDateRangeAsync(
            startDate.AddDays(-14),
            endDate.AddDays(14),
            employeeId: null,
            cancellationToken);

        var periodAssignments = allAssignments
            .Where(sa => sa.Date >= startDate && sa.Date <= endDate)
            .ToList();

        var conflicts = new List<ScheduleConflictDto>();

        // Правила перевіряються окремо для кожного працівника, тому його зміни відбираються один раз.
        var assignmentsByEmployee = allAssignments
            .Where(sa => sa.EmployeeId.HasValue)
            .ToLookup(sa => sa.EmployeeId!.Value);

        string ExplainVacancy(DateOnly date, ShiftType shift) => StaffingAnalyzer.ExplainVacancy(
            targetActiveEmployees
                .Where(e => e.PositionId == shift.PositionId)
                .Select(e => (e, (IReadOnlyCollection<RuleViolation>)ValidateCandidateAssignment(
                    e, date, shift, assignmentsByEmployee[e.Id].ToList())))
                .ToList());

        int daysCount = endDate.DayNumber - startDate.DayNumber + 1;
        int totalRequiredSlots = 0;
        int filledSlots = 0;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            foreach (var shift in targetShiftTypes)
            {
                int required = shift.GetRequiredStaffCount(date);
                totalRequiredSlots += required;

                int assigned = periodAssignments.Count(
                    sa => sa.Date == date && sa.ShiftTypeId == shift.Id && sa.EmployeeId.HasValue);

                filledSlots += Math.Min(assigned, required);

                if (assigned < required)
                {
                    conflicts.Add(new ScheduleConflictDto(
                        date,
                        "Непризначено",
                        shift.Name,
                        ScheduleRuleCodes.Understaffed,
                        $"Призначено {assigned} з {required} працівників. {ExplainVacancy(date, shift)}"));
                }
            }
        }

        foreach (var assignment in periodAssignments.Where(sa => sa.EmployeeId.HasValue))
        {
            if (!employeesMap.TryGetValue(assignment.EmployeeId!.Value, out var emp) ||
                !shiftTypesMap.TryGetValue(assignment.ShiftTypeId, out var shift))
            {
                continue;
            }

            if (positionId.HasValue && shift.PositionId != positionId.Value && emp.PositionId != positionId.Value)
                continue;

            var itemViolations = ValidateCandidateAssignment(
                emp,
                assignment.Date,
                shift,
                allAssignments,
                excludeAssignmentId: assignment.Id,
                checkForwardPatternGap: false,
                fixedTime: (assignment.StartTime, assignment.EndTime));

            string shortName = emp.GetShortName();
            foreach (var v in itemViolations.Where(v => v.Code != ScheduleRuleCodes.WeeklyOvertime))
            {
                conflicts.Add(new ScheduleConflictDto(
                    assignment.Date,
                    shortName,
                    shift.Name,
                    v.Code,
                    v.Message));
            }
        }

        var (firstWeekMonday, _) = DateWeekHelper.GetWeekBounds(startDate);

        for (var weekStart = firstWeekMonday; weekStart <= endDate; weekStart = weekStart.AddDays(7))
        {
            var weekEnd = weekStart.AddDays(6);
            foreach (var emp in targetActiveEmployees)
            {
                double weekHours = allAssignments
                    .Where(sa => sa.EmployeeId == emp.Id &&
                                 sa.Date >= weekStart &&
                                 sa.Date <= weekEnd)
                    .Sum(sa => sa.GetDurationHours());

                double maxHours = emp.GetEffectiveMaxWeeklyHours();
                if (weekHours > maxHours)
                {
                    conflicts.Add(new ScheduleConflictDto(
                        weekStart < startDate ? startDate : weekStart,
                        emp.GetShortName(),
                        "Тижневий ліміт",
                        ScheduleRuleCodes.WeeklyOvertime,
                        $"Відпрацьовано {Math.Round(weekHours, 1)} год при нормі {maxHours} год/тиждень."));
                }
            }
        }

        double weeksFactor = Math.Max(1.0, daysCount / 7.0);
        double avgWorkload = 0;

        if (targetActiveEmployees.Count > 0)
        {
            avgWorkload = targetActiveEmployees.Average(emp =>
            {
                double worked = periodAssignments
                    .Where(sa => sa.EmployeeId == emp.Id)
                    .Sum(sa => sa.GetDurationHours());

                double expected = emp.GetEffectiveMaxWeeklyHours() * weeksFactor;
                return Math.Min(100.0, (worked / expected) * 100.0);
            });
        }

        double coveragePercent = totalRequiredSlots > 0
            ? Math.Round((double)filledSlots / totalRequiredSlots * 100.0, 1)
            : 100.0;

        var staffShortages = filledSlots < totalRequiredSlots
            ? targetShiftTypes
                .GroupBy(st => st.PositionId)
                .Select(shifts => StaffingAnalyzer.FindShortage(
                    shifts.ToList(),
                    targetActiveEmployees.Where(e => e.PositionId == shifts.Key).ToList(),
                    periodAssignments.Count(sa => sa.EmployeeId.HasValue && shifts.Any(st => st.Id == sa.ShiftTypeId)),
                    startDate,
                    endDate))
                .OfType<StaffShortageDto>()
                .OrderBy(s => s.PositionName)
                .ToList()
            : [];

        return new ScheduleAuditReportDto(
            startDate,
            endDate,
            totalRequiredSlots,
            filledSlots,
            coveragePercent,
            Math.Round(avgWorkload, 1),
            conflicts.Count,
            conflicts,
            staffShortages);
    }
}
