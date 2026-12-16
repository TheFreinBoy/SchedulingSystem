using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class SchedulePublicationService(
    IPublishedShiftRepository publishedShiftRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IEmployeeRepository employeeRepository,
    IScheduleValidationService validationService,
    INotificationService notificationService,
    IUnitOfWork unitOfWork) : ISchedulePublicationService
{
    public async Task<IReadOnlyList<PublishedShiftDto>> GetPublishedAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        if (startDate > endDate)
            throw new DomainValidationException("Початкова дата не може бути пізнішою за кінцеву.");

        var shifts = await publishedShiftRepository.GetWithDetailsAsync(
            startDate,
            endDate,
            positionId,
            cancellationToken);

        return shifts
            .Select(s => new PublishedShiftDto(
                s.Id,
                s.Date,
                s.EmployeeId,
                s.Employee?.GetShortName() ?? "Непризначено",
                s.ShiftTypeId,
                s.ShiftType!.Name,
                s.ShiftType.ShortCode,
                s.ShiftType.PositionId,
                s.ShiftType.Position!.Name,
                s.StartTime,
                s.EndTime))
            .ToList();
    }

    public async Task<PublicationStatusDto> GetStatusAsync(
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        var dates = await publishedShiftRepository.GetChangedDatesAsync(positionId, cancellationToken);

        return dates.Count == 0
            ? new PublicationStatusDto(0, null, null)
            : new PublicationStatusDto(dates.Count, dates.Min(), dates.Max());
    }

    public async Task<ActionMessageResponse> PublishAsync(
        PublishScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.StartDate > request.EndDate)
            throw new DomainValidationException("Початкова дата не може бути пізнішою за кінцеву.");

        var draft = await shiftAssignmentRepository.GetScheduleWithDetailsAsync(
            request.StartDate,
            request.EndDate,
            request.PositionId,
            cancellationToken);

        var published = await publishedShiftRepository.GetTrackedInDateRangeAsync(
            request.StartDate,
            request.EndDate,
            request.PositionId,
            cancellationToken);

        // Незмінені зміни лишаються тими самими записами. Однакових вакансій у слоті може бути кілька,
        // тому кожна опублікована зміна зіставляється лише з однією зміною чернетки.
        var outdated = published
            .GroupBy(s => (s.Date, s.ShiftTypeId, s.EmployeeId, s.StartTime, s.EndTime))
            .ToDictionary(g => g.Key, g => new Stack<PublishedShift>(g));

        var added = new List<PublishedShift>();
        foreach (var sa in draft)
        {
            if (outdated.TryGetValue((sa.Date, sa.ShiftTypeId, sa.EmployeeId, sa.StartTime, sa.EndTime), out var same) &&
                same.Count > 0)
            {
                same.Pop();
                continue;
            }

            added.Add(new PublishedShift
            {
                Date = sa.Date,
                EmployeeId = sa.EmployeeId,
                ShiftTypeId = sa.ShiftTypeId,
                StartTime = sa.StartTime,
                EndTime = sa.EndTime
            });
        }

        var removed = outdated.Values.SelectMany(s => s).ToList();

        if (added.Count == 0 && removed.Count == 0)
            return new ActionMessageResponse("За цей період немає неопублікованих змін.");

        publishedShiftRepository.RemoveRange(removed);
        publishedShiftRepository.AddRange(added);
        await NotifyAffectedEmployeesAsync(added.Concat(removed), cancellationToken);
        await NotifyAboutVacanciesAsync(added, draft, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        int changedDays = added.Select(s => s.Date).Concat(removed.Select(s => s.Date)).Distinct().Count();

        return new ActionMessageResponse(
            $"Графік опубліковано. Оновлено днів: {changedDays}.",
            await BuildWarningAsync(request, draft, cancellationToken));
    }

    private Task NotifyAffectedEmployeesAsync(
        IEnumerable<PublishedShift> changedShifts,
        CancellationToken cancellationToken)
    {
        var messages = changedShifts
            .Where(s => s.EmployeeId.HasValue)
            .GroupBy(s => s.EmployeeId!.Value, s => s.Date)
            .ToDictionary(
                g => g.Key,
                g => $"Ваш графік оновлено. Змінено днів: {g.Distinct().Count()} ({DateFormat.Period(g.Min(), g.Max())}).");

        return notificationService.NotifyEmployeesAsync(
            NotificationTypes.SchedulePublished,
            messages,
            cancellationToken);
    }

    /// <summary>Повідомляє лише про нові вакансії: незмінені працівники вже бачили.</summary>
    private async Task NotifyAboutVacanciesAsync(
        IEnumerable<PublishedShift> added,
        IReadOnlyList<ShiftAssignment> draft,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var positionByShiftType = draft
            .DistinctBy(sa => sa.ShiftTypeId)
            .ToDictionary(sa => sa.ShiftTypeId, sa => sa.ShiftType!.PositionId);

        var messages = added
            .Where(s => !s.EmployeeId.HasValue && s.Date >= today)
            .GroupBy(s => positionByShiftType[s.ShiftTypeId], s => s.Date)
            .ToDictionary(
                g => g.Key,
                g => $"З'явилися відкриті зміни: {g.Count()} ({DateFormat.Period(g.Min(), g.Max())}). Їх можна взяти самостійно.");

        if (messages.Count == 0)
            return;

        var employees = await employeeRepository.GetActiveByPositionsAsync(messages.Keys.ToList(), cancellationToken);

        await notificationService.NotifyEmployeesAsync(
            NotificationTypes.OpenShiftsPublished,
            employees.ToDictionary(e => e.Key, e => messages[e.Value]),
            cancellationToken);
    }

    private async Task<string?> BuildWarningAsync(
        PublishScheduleRequest request,
        IReadOnlyList<ShiftAssignment> draft,
        CancellationToken cancellationToken)
    {
        var report = await validationService.AuditScheduleAsync(
            request.StartDate,
            request.EndDate,
            request.PositionId,
            cancellationToken);

        int violations = report.Violations.Count(v => v.RuleType != ScheduleRuleCodes.Understaffed);
        int vacancies = draft.Count(sa => !sa.EmployeeId.HasValue);

        var warnings = new List<string>();
        if (violations > 0)
            warnings.Add($"Порушень правил: {violations}.");
        if (vacancies > 0)
            warnings.Add($"Вакантних місць: {vacancies}.");

        return warnings.Count > 0 ? string.Join(" ", warnings) : null;
    }
}
