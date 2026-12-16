using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Services;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Scheduling;

public class MyScheduleTests
{
    private static readonly DateOnly Monday = Build.Monday;
    private static readonly ShiftType Day = Build.ShiftType(1);
    private static readonly ShiftType Night = Build.ShiftType(2, "22:00", "06:00");

    private static async Task<MyScheduleDto> GetAsync(
        DateTime now,
        DateOnly? publishedUntil,
        params (DateOnly Date, ShiftType Type)[] shifts)
    {
        var store = new InMemorySchedule();
        store.Employees.Add(Build.Employee(1));
        return await new MyScheduleService(new PublishedShifts(publishedUntil, shifts), store, new CurrentEmployee(), new FixedTime(now))
            .GetOwnAsync();
    }

    [Theory]
    [InlineData(7, 0, false)]
    [InlineData(8, 0, true)]
    [InlineData(15, 59, true)]
    [InlineData(16, 0, null)]
    public async Task Next_shift_stays_current_until_it_ends(int hour, int minute, bool? inProgress)
    {
        var result = await GetAsync(Monday.ToDateTime(new TimeOnly(hour, minute)), Monday.AddDays(1), (Monday, Day), (Monday.AddDays(1), Day));

        Assert.Equal(inProgress is null ? Monday.AddDays(1) : Monday, result.NextShift!.Date);
        Assert.Equal(inProgress ?? false, result.NextShift.IsInProgress);
    }

    [Fact]
    public async Task Night_shift_from_the_previous_week_is_still_in_progress()
    {
        var sunday = Monday.AddDays(-1);
        var result = await GetAsync(Monday.ToDateTime(new TimeOnly(3, 0)), Monday, (sunday, Night));

        Assert.Equal((sunday, true), (result.NextShift!.Date, result.NextShift.IsInProgress));
        Assert.Empty(result.Weeks);
    }

    [Fact]
    public async Task Hours_are_summed_by_calendar_week()
    {
        var result = await GetAsync(
            Monday.AddDays(2).ToDateTime(new TimeOnly(12, 0)),
            Monday.AddDays(7),
            (Monday, Day), (Monday.AddDays(6), Night), (Monday.AddDays(7), Day));

        Assert.Equal([(Monday, 16.0), (Monday.AddDays(7), 8.0)], result.Weeks.Select(w => (w.StartDate, w.Hours)));
        Assert.Equal([true, false], result.Weeks[0].Shifts.Select(s => s.IsFinished));
    }

    [Fact]
    public async Task Days_off_end_before_the_next_shift_or_with_the_published_period()
    {
        var now = Monday.ToDateTime(new TimeOnly(12, 0));

        var between = await GetAsync(now, Monday.AddDays(9), (Monday, Day), (Monday.AddDays(3), Day));
        Assert.Equal(new DaysOffDto(Monday.AddDays(1), Monday.AddDays(2)), between.NextDaysOff);

        var untilEnd = await GetAsync(now, Monday.AddDays(4), (Monday, Day));
        Assert.Equal(new DaysOffDto(Monday.AddDays(1), Monday.AddDays(4)), untilEnd.NextDaysOff);
    }

    [Fact]
    public async Task Unpublished_days_are_not_called_days_off()
    {
        var now = Monday.ToDateTime(new TimeOnly(12, 0));

        Assert.Null((await GetAsync(now, Monday, (Monday, Day))).NextDaysOff);
        Assert.Null((await GetAsync(now, Monday.AddDays(-1))).NextDaysOff);

        var empty = await GetAsync(now, publishedUntil: null);
        Assert.Null(empty.NextDaysOff);
        Assert.Null(empty.NextShift);
    }

    private sealed class CurrentEmployee : ICurrentUserService
    {
        public int UserId => 1;
        public int? EmployeeId => 1;
        public bool IsAdmin => false;
    }

    private sealed class FixedTime(DateTime now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => new(now, TimeSpan.Zero);
    }

    private sealed class PublishedShifts(DateOnly? lastDate, (DateOnly Date, ShiftType Type)[] shifts) : IPublishedShiftRepository
    {
        public Task<IReadOnlyList<PublishedShift>> GetForEmployeeAsync(int employeeId, DateOnly fromDate, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PublishedShift>>(shifts
                .Where(s => s.Date >= fromDate)
                .Select((s, i) => new PublishedShift
                {
                    Id = i + 1,
                    Date = s.Date,
                    EmployeeId = employeeId,
                    ShiftTypeId = s.Type.Id,
                    ShiftType = s.Type,
                    StartTime = s.Type.StartTime,
                    EndTime = s.Type.EndTime
                })
                .ToList());

        public Task<DateOnly?> GetLastDateAsync(int positionId, CancellationToken ct) => Task.FromResult(lastDate);

        public Task<IReadOnlyList<PublishedShift>> GetWithDetailsAsync(DateOnly? startDate, DateOnly? endDate, int? positionId, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<List<PublishedShift>> GetTrackedInDateRangeAsync(DateOnly startDate, DateOnly endDate, int? positionId, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<PublishedShift>> GetVacanciesAsync(int positionId, DateOnly fromDate, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<DateOnly>> GetChangedDatesAsync(int? positionId, CancellationToken ct) => throw new NotSupportedException();
        public void AddRange(IEnumerable<PublishedShift> items) => throw new NotSupportedException();
        public void RemoveRange(IEnumerable<PublishedShift> items) => throw new NotSupportedException();
    }
}
