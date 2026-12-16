using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class MyScheduleService(
    IPublishedShiftRepository publishedShiftRepository,
    IEmployeeRepository employeeRepository,
    ICurrentUserService currentUser,
    TimeProvider timeProvider) : IMyScheduleService
{
    public async Task<MyScheduleDto> GetOwnAsync(CancellationToken cancellationToken = default)
    {
        int employeeId = currentUser.RequireEmployeeId();
        var employee = await employeeRepository.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException("Працівника не знайдено.");

        var now = timeProvider.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);
        var (weekStart, _) = DateWeekHelper.GetWeekBounds(today);

        // Нічна зміна неділі може тривати в понеділок, тому потрібен і день перед початком тижня.
        var shifts = await publishedShiftRepository.GetForEmployeeAsync(
            employeeId,
            weekStart.AddDays(-1),
            cancellationToken);

        var publishedUntil = await publishedShiftRepository.GetLastDateAsync(employee.PositionId, cancellationToken);
        var items = shifts.Select(s => MapToDto(s, now)).ToList();

        return new MyScheduleDto(
            today,
            employee.GetEffectiveMaxWeeklyHours(),
            publishedUntil,
            items.FirstOrDefault(s => !s.IsFinished),
            FindNextDaysOff(today, publishedUntil, shifts.Select(s => s.Date).ToHashSet()),
            GroupByWeek(items.Where(s => s.Date >= weekStart)));
    }

    /// <summary>
    /// День без зміни вважається вихідним лише в межах опублікованого графіка:
    /// про пізніші дні ще нічого не відомо.
    /// </summary>
    private static DaysOffDto? FindNextDaysOff(DateOnly today, DateOnly? publishedUntil, HashSet<DateOnly> workDates)
    {
        var start = today;
        while (workDates.Contains(start))
            start = start.AddDays(1);

        if (publishedUntil is null || start > publishedUntil)
            return null;

        var end = start;
        while (end < publishedUntil && !workDates.Contains(end.AddDays(1)))
            end = end.AddDays(1);

        return new DaysOffDto(start, end);
    }

    private static List<MyWeekDto> GroupByWeek(IEnumerable<MyShiftDto> shifts) =>
        shifts
            .GroupBy(s => DateWeekHelper.GetWeekBounds(s.Date))
            .Select(g => new MyWeekDto(
                g.Key.WeekStart,
                g.Key.WeekEnd,
                Math.Round(g.Sum(s => s.Hours), 1),
                g.ToList()))
            .ToList();

    private static MyShiftDto MapToDto(PublishedShift shift, DateTime now)
    {
        var (start, end) = ShiftTimeHelper.GetWindow(shift.Date, shift.StartTime, shift.EndTime);

        return new MyShiftDto(
            shift.Id,
            shift.Date,
            shift.ShiftType!.Name,
            shift.ShiftType.ShortCode,
            shift.StartTime,
            shift.EndTime,
            Math.Round(ShiftTimeHelper.GetDurationHours(shift.StartTime, shift.EndTime), 1),
            IsInProgress: start <= now && now < end,
            IsFinished: end <= now);
    }
}
