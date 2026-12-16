using Microsoft.EntityFrameworkCore;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.Infrastructure.Persistence.Repositories;

public class PublishedShiftRepository(ApplicationDbContext context) : IPublishedShiftRepository
{
    public async Task<IReadOnlyList<PublishedShift>> GetWithDetailsAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.PublishedShifts
            .AsNoTracking()
            .Include(s => s.Employee)
            .Include(s => s.ShiftType)
                .ThenInclude(st => st!.Position)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(s => s.Date >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(s => s.Date <= endDate.Value);

        if (positionId.HasValue)
            query = query.Where(s => s.ShiftType!.PositionId == positionId.Value);

        return await query
            .OrderBy(s => s.Date)
            .ThenBy(s => s.ShiftTypeId)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PublishedShift>> GetForEmployeeAsync(
        int employeeId,
        DateOnly fromDate,
        CancellationToken cancellationToken = default) =>
        await context.PublishedShifts
            .AsNoTracking()
            .Include(s => s.ShiftType)
            .Where(s => s.EmployeeId == employeeId && s.Date >= fromDate)
            .OrderBy(s => s.Date)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PublishedShift>> GetVacanciesAsync(
        int positionId,
        DateOnly fromDate,
        CancellationToken cancellationToken = default) =>
        await context.PublishedShifts
            .AsNoTracking()
            .Include(s => s.ShiftType)
            .Where(s => s.EmployeeId == null && s.ShiftType!.PositionId == positionId && s.Date >= fromDate)
            .OrderBy(s => s.Date)
            .ThenBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

    public Task<DateOnly?> GetLastDateAsync(int positionId, CancellationToken cancellationToken = default) =>
        context.PublishedShifts
            .Where(s => s.ShiftType!.PositionId == positionId)
            .MaxAsync(s => (DateOnly?)s.Date, cancellationToken);

    public Task<List<PublishedShift>> GetTrackedInDateRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default) =>
        context.PublishedShifts
            .Where(s => s.Date >= startDate && s.Date <= endDate)
            .Where(s => positionId == null || s.ShiftType!.PositionId == positionId)
            .ToListAsync(cancellationToken);

    // EXCEPT ALL порівнює версії з урахуванням кількості однакових вакансій у слоті.
    public async Task<IReadOnlyList<DateOnly>> GetChangedDatesAsync(
        int? positionId = null,
        CancellationToken cancellationToken = default) =>
        await context.Database
            .SqlQuery<DateOnly>($"""
                WITH draft AS (
                    SELECT sa.date, sa.shift_type_id, sa.employee_id, sa.start_time, sa.end_time
                    FROM shift_assignments sa
                    JOIN shift_types st ON st.id = sa.shift_type_id
                    WHERE {positionId}::int IS NULL OR st.position_id = {positionId}
                ),
                published AS (
                    SELECT ps.date, ps.shift_type_id, ps.employee_id, ps.start_time, ps.end_time
                    FROM published_shifts ps
                    JOIN shift_types st ON st.id = ps.shift_type_id
                    WHERE {positionId}::int IS NULL OR st.position_id = {positionId}
                )
                SELECT DISTINCT date AS "Value"
                FROM (
                    (SELECT * FROM draft EXCEPT ALL SELECT * FROM published)
                    UNION ALL
                    (SELECT * FROM published EXCEPT ALL SELECT * FROM draft)
                ) changes
                """)
            .ToListAsync(cancellationToken);

    public void AddRange(IEnumerable<PublishedShift> shifts) => context.PublishedShifts.AddRange(shifts);

    public void RemoveRange(IEnumerable<PublishedShift> shifts) => context.PublishedShifts.RemoveRange(shifts);
}
