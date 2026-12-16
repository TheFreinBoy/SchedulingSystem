using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

/// <summary>
/// Працівник бачить опубліковану версію графіка, а адміністратор править чернетку. Взята зміна записується в обидві,
/// інакше наступна публікація її зітре, тому й правила перевіряються за обома.
/// </summary>
public class OpenShiftService(
    IPublishedShiftRepository publishedShiftRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IEmployeeRepository employeeRepository,
    IOpenShiftRequestRepository requestRepository,
    IScheduleValidationService validationService,
    INotificationService notificationService,
    ICurrentUserService currentUser,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork) : IOpenShiftService
{
    /// <summary>Скільки сусідніх днів потрібно правилам про відпочинок, серії змін і тижневі години.</summary>
    private const int RuleWindowDays = 14;

    private const string SlotTakenMessage = "Цю зміну вже зайнято або прибрано з графіка.";

    public async Task<IReadOnlyList<OpenShiftDto>> GetForCurrentEmployeeAsync(CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(currentUser.RequireEmployeeId(), cancellationToken);
        var now = GetNow();

        var vacancies = (await publishedShiftRepository.GetVacanciesAsync(
                employee.PositionId,
                DateOnly.FromDateTime(now),
                cancellationToken))
            .Where(s => !HasStarted(GetSlot(s), now))
            .GroupBy(GetSlot)
            .ToList();

        if (vacancies.Count == 0)
            return [];

        var context = await LoadContextAsync(
            employee,
            vacancies.Min(g => g.Key.Date),
            vacancies.Max(g => g.Key.Date),
            cancellationToken);

        var requests = (await requestRepository.GetForEmployeeAsync(
                employee.Id,
                DateOnly.FromDateTime(now),
                cancellationToken))
            .ToLookup(GetSlot);

        return vacancies
            .Select(g => MapToDto(
                g.Key,
                g.First().ShiftType!,
                g.Count(),
                Evaluate(context, g.Key, g.First().ShiftType!),
                requests[g.Key].LastOrDefault()))
            .ToList();
    }

    public async Task<ActionMessageResponse> TakeAsync(ShiftSlot slot, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeAsync(currentUser.RequireEmployeeId(), cancellationToken);

        if (HasStarted(slot, GetNow()))
            throw new ConflictException("Ця зміна вже почалася.");

        var shiftType = await FindVacantShiftTypeAsync(employee, slot, cancellationToken)
            ?? throw new ConflictException(SlotTakenMessage);

        var evaluation = Evaluate(
            await LoadContextAsync(employee, slot.Date, slot.Date, cancellationToken),
            slot,
            shiftType);

        if (evaluation.IsBlocked)
            throw new ConflictException(string.Join(" ", DescribeForEmployee(evaluation)));

        var description = Describe(slot, shiftType);

        if (evaluation.Violations.Count == 0)
        {
            await AssignAsync(employee.Id, slot, cancellationToken);
            await notificationService.NotifyAdminsAsync(
                NotificationTypes.OpenShiftTaken,
                $"{employee.GetShortName()}: взято відкриту зміну {description}.",
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new ActionMessageResponse($"Зміна ваша: {description}.");
        }

        var latest = (await requestRepository.GetForEmployeeAsync(employee.Id, slot.Date, cancellationToken))
            .LastOrDefault(r => GetSlot(r) == slot);
        if (latest?.Status == RequestStatuses.Pending)
            throw new ConflictException("Запит на цю зміну вже надіслано.");
        if (latest?.Status == RequestStatuses.Rejected)
            throw new ConflictException("Адміністратор уже відхилив ваш запит на цю зміну.");

        requestRepository.Add(new OpenShiftRequest
        {
            EmployeeId = employee.Id,
            Date = slot.Date,
            ShiftTypeId = slot.ShiftTypeId,
            StartTime = slot.StartTime,
            EndTime = slot.EndTime
        });
        await notificationService.NotifyAdminsAsync(
            NotificationTypes.OpenShiftRequest,
            $"{employee.GetShortName()} просить відкриту зміну понад норму: {description}.",
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse("Запит надіслано. Зміна стане вашою після схвалення адміністратором.");
    }

    public async Task<ActionMessageResponse> CancelRequestAsync(int id, CancellationToken cancellationToken = default)
    {
        var request = await GetRequestAsync(id, cancellationToken);

        if (request.EmployeeId != currentUser.RequireEmployeeId())
            throw new ForbiddenAccessException("Можна відкликати лише власний запит.");
        EnsurePending(request);

        requestRepository.Remove(request);
        await notificationService.NotifyAdminsAsync(
            NotificationTypes.OpenShiftRequest,
            $"{request.Employee!.GetShortName()} відкликає запит на відкриту зміну: {Describe(GetSlot(request), request.ShiftType!)}.",
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse("Запит відкликано.");
    }

    public async Task<IReadOnlyList<OpenShiftRequestDto>> GetPendingRequestsAsync(CancellationToken cancellationToken = default)
    {
        var now = GetNow();
        var requests = (await requestRepository.GetPendingAsync(DateOnly.FromDateTime(now), cancellationToken))
            .Where(r => !HasStarted(GetSlot(r), now))
            .ToList();

        var result = new List<OpenShiftRequestDto>();
        foreach (var request in requests)
        {
            var slot = GetSlot(request);
            var evaluation = await EvaluateRequestAsync(request, cancellationToken);

            result.Add(new OpenShiftRequestDto(
                request.Id,
                request.Employee!.GetFullName(),
                request.ShiftType!.Position!.Name,
                slot.Date,
                request.ShiftType.Name,
                slot.StartTime,
                slot.EndTime,
                GetHours(slot),
                CanApprove: !evaluation.IsBlocked,
                DescribeForAdmin(evaluation)));
        }

        return result;
    }

    public async Task<ActionMessageResponse> ReviewAsync(
        int id,
        ReviewOpenShiftRequest review,
        CancellationToken cancellationToken = default)
    {
        var comment = RequestComment.Normalize(review.Comment);
        var request = await GetRequestAsync(id, cancellationToken);
        EnsurePending(request);

        var slot = GetSlot(request);
        if (review.Approve)
        {
            if (HasStarted(slot, GetNow()))
                throw new ConflictException("Ця зміна вже почалася.");

            // Від надсилання запиту графік міг змінитися.
            var evaluation = await EvaluateRequestAsync(request, cancellationToken);
            if (evaluation.IsBlocked)
                throw new ConflictException(string.Join(" ", DescribeForAdmin(evaluation)));

            await AssignAsync(request.EmployeeId, slot, cancellationToken);
        }

        request.Status = review.Approve ? RequestStatuses.Approved : RequestStatuses.Rejected;
        request.ReviewComment = comment;

        var decision = review.Approve ? "схвалено" : "відхилено";
        var message = $"Запит на відкриту зміну {decision}: {Describe(slot, request.ShiftType!)}.";
        if (comment != null)
            message += $" Коментар: {comment}";

        await NotifyEmployeesAsync([request.EmployeeId], message, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(review.Approve ? "Запит схвалено, зміну призначено." : "Запит відхилено.");
    }

    // --- Перевірка правил

    /// <summary>Графік працівника в обох версіях і вакансії чернетки за потрібні дні.</summary>
    private sealed record EmployeeContext(
        Employee Employee,
        IReadOnlyCollection<ShiftAssignment> Published,
        IReadOnlyCollection<ShiftAssignment> Draft,
        IReadOnlySet<ShiftSlot> DraftVacancies);

    /// <param name="Blocking">Порушення, з якими зміну взяти не можна.</param>
    /// <param name="Violations">Перевищення норми, яке може дозволити адміністратор.</param>
    /// <param name="DraftDiffers">Зміна вільна лише в опублікованій версії: адміністратор саме править графік.</param>
    private sealed record Evaluation(
        IReadOnlyList<RuleViolation> Blocking,
        IReadOnlyList<RuleViolation> Violations,
        bool DraftDiffers = false,
        bool IsTaken = false)
    {
        public bool IsBlocked => Blocking.Count > 0 || DraftDiffers || IsTaken;
    }

    private async Task<EmployeeContext> LoadContextAsync(
        Employee employee,
        DateOnly firstDate,
        DateOnly lastDate,
        CancellationToken cancellationToken)
    {
        var published = await publishedShiftRepository.GetForEmployeeAsync(
            employee.Id,
            firstDate.AddDays(-RuleWindowDays),
            cancellationToken);

        var draft = await shiftAssignmentRepository.GetInDateRangeAsync(
            firstDate.AddDays(-RuleWindowDays),
            lastDate.AddDays(RuleWindowDays),
            employeeId: null,
            cancellationToken);

        return new EmployeeContext(
            employee,
            published.Select(ToAssignment).ToList(),
            draft.Where(sa => sa.EmployeeId == employee.Id).ToList(),
            draft.Where(sa => !sa.EmployeeId.HasValue).Select(GetSlot).ToHashSet());
    }

    private Evaluation Evaluate(EmployeeContext context, ShiftSlot slot, ShiftType shiftType)
    {
        List<RuleViolation> Validate(IReadOnlyCollection<ShiftAssignment> assignments) =>
            validationService.ValidateCandidateAssignment(
                context.Employee,
                slot.Date,
                shiftType,
                assignments,
                fixedTime: (slot.StartTime, slot.EndTime));

        var published = Validate(context.Published);
        var blocking = published.Where(v => !ScheduleRuleCodes.CanBeApproved(v.Code)).ToList();
        if (blocking.Count > 0)
            return new Evaluation(blocking, []);

        var draft = Validate(context.Draft);
        if (!context.DraftVacancies.Contains(slot) || draft.Any(v => !ScheduleRuleCodes.CanBeApproved(v.Code)))
            return new Evaluation([], [], DraftDiffers: true);

        return new Evaluation([], published.Concat(draft).DistinctBy(v => v.Code).ToList());
    }

    private async Task<Evaluation> EvaluateRequestAsync(OpenShiftRequest request, CancellationToken cancellationToken)
    {
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);
        var slot = GetSlot(request);

        var shiftType = await FindVacantShiftTypeAsync(employee, slot, cancellationToken);
        if (shiftType == null && employee.PositionId == request.ShiftType!.PositionId)
            return new Evaluation([], [], IsTaken: true);

        return Evaluate(
            await LoadContextAsync(employee, slot.Date, slot.Date, cancellationToken),
            slot,
            request.ShiftType!);
    }

    private async Task<ShiftType?> FindVacantShiftTypeAsync(
        Employee employee,
        ShiftSlot slot,
        CancellationToken cancellationToken) =>
        (await publishedShiftRepository.GetVacanciesAsync(employee.PositionId, slot.Date, cancellationToken))
            .FirstOrDefault(s => GetSlot(s) == slot)?.ShiftType;

    // --- Призначення

    private async Task AssignAsync(int employeeId, ShiftSlot slot, CancellationToken cancellationToken)
    {
        var published = (await publishedShiftRepository.GetTrackedInDateRangeAsync(
                slot.Date, slot.Date, positionId: null, cancellationToken))
            .Where(s => !s.EmployeeId.HasValue && GetSlot(s) == slot)
            .ToList();
        var draft = (await shiftAssignmentRepository.GetTrackedInDateRangeAsync(
                slot.Date, slot.Date, positionId: null, cancellationToken))
            .FirstOrDefault(sa => !sa.EmployeeId.HasValue && GetSlot(sa) == slot);

        if (published.Count == 0 || draft == null)
            throw new ConflictException(SlotTakenMessage);

        published[0].EmployeeId = employeeId;
        draft.EmployeeId = employeeId;
        // Ручну зміну перебудова графіка не чіпає: працівник узяв її свідомо.
        draft.Status = ShiftAssignmentStatuses.Manual;

        await CloseRequestsAsync(employeeId, slot, hasVacanciesLeft: published.Count > 1, cancellationToken);
    }

    /// <summary>Коли зайнято останнє місце, запити інших працівників на цю зміну втрачають сенс.</summary>
    private async Task CloseRequestsAsync(
        int employeeId,
        ShiftSlot slot,
        bool hasVacanciesLeft,
        CancellationToken cancellationToken)
    {
        var pending = (await requestRepository.GetTrackedPendingAsync(slot.Date, slot.ShiftTypeId, cancellationToken))
            .Where(r => GetSlot(r) == slot)
            .ToList();

        foreach (var own in pending.Where(r => r.EmployeeId == employeeId))
            own.Status = RequestStatuses.Approved;

        if (hasVacanciesLeft)
            return;

        var others = pending.Where(r => r.EmployeeId != employeeId).ToList();
        foreach (var other in others)
        {
            other.Status = RequestStatuses.Rejected;
            other.ReviewComment = "Місце вже зайняв інший працівник.";
        }

        await NotifyEmployeesAsync(
            others.Select(r => r.EmployeeId),
            $"Відкриту зміну {slot.Date:dd.MM.yyyy}, {slot.StartTime:HH\\:mm}–{slot.EndTime:HH\\:mm} уже зайняв інший працівник.",
            cancellationToken);
    }

    // --- Допоміжне

    private DateTime GetNow() => timeProvider.GetLocalNow().DateTime;

    private static bool HasStarted(ShiftSlot slot, DateTime now) => slot.Date.ToDateTime(slot.StartTime) <= now;

    private static ShiftSlot GetSlot(PublishedShift s) => new(s.Date, s.ShiftTypeId, s.StartTime, s.EndTime);
    private static ShiftSlot GetSlot(ShiftAssignment s) => new(s.Date, s.ShiftTypeId, s.StartTime, s.EndTime);
    private static ShiftSlot GetSlot(OpenShiftRequest r) => new(r.Date, r.ShiftTypeId, r.StartTime, r.EndTime);

    private static double GetHours(ShiftSlot slot) =>
        Math.Round(ShiftTimeHelper.GetDurationHours(slot.StartTime, slot.EndTime), 1);

    private static string Describe(ShiftSlot slot, ShiftType shiftType) =>
        $"{shiftType.Name}, {slot.Date:dd.MM.yyyy}, {slot.StartTime:HH\\:mm}–{slot.EndTime:HH\\:mm}";

    private static ShiftAssignment ToAssignment(PublishedShift s) =>
        new()
        {
            Date = s.Date,
            EmployeeId = s.EmployeeId,
            ShiftTypeId = s.ShiftTypeId,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            Status = ShiftAssignmentStatuses.Manual
        };

    private static OpenShiftDto MapToDto(
        ShiftSlot slot,
        ShiftType shiftType,
        int vacantCount,
        Evaluation evaluation,
        OpenShiftRequest? latestRequest)
    {
        var availability = (evaluation, latestRequest?.Status) switch
        {
            (_, RequestStatuses.Pending) => OpenShiftAvailability.Requested,
            ({ IsBlocked: true }, _) => OpenShiftAvailability.Unavailable,
            ({ Violations.Count: 0 }, _) => OpenShiftAvailability.Available,
            (_, RequestStatuses.Rejected) => OpenShiftAvailability.Rejected,
            _ => OpenShiftAvailability.NeedsApproval
        };

        return new OpenShiftDto(
            slot.Date,
            slot.ShiftTypeId,
            shiftType.Name,
            slot.StartTime,
            slot.EndTime,
            GetHours(slot),
            vacantCount,
            availability,
            DescribeForEmployee(evaluation),
            availability == OpenShiftAvailability.Requested ? latestRequest!.Id : null,
            availability == OpenShiftAvailability.Rejected ? latestRequest!.ReviewComment : null);
    }

    private static List<string> DescribeForEmployee(Evaluation evaluation)
    {
        // Неопубліковані зміни працівникові не розкриваються.
        if (evaluation.DraftDiffers)
            return ["Адміністратор саме змінює графік на ці дні. Перевірте після нової публікації."];

        return evaluation.Blocking
            .Concat(evaluation.Violations)
            .Select(v => v.Code switch
            {
                ScheduleRuleCodes.Unavailable => "У вас відсутність цього дня.",
                ScheduleRuleCodes.DoubleBooking => "У вас уже є зміна цього дня.",
                _ => v.Message
            })
            .ToList();
    }

    private static List<string> DescribeForAdmin(Evaluation evaluation)
    {
        if (evaluation.IsTaken)
            return [SlotTakenMessage];
        if (evaluation.DraftDiffers)
            return ["У чернетці це місце зайняте або працівник уже не може його взяти. Опублікуйте графік або звільніть місце."];

        return evaluation.Blocking.Concat(evaluation.Violations).Select(v => v.Message).ToList();
    }

    private async Task<Employee> GetEmployeeAsync(int id, CancellationToken cancellationToken) =>
        await employeeRepository.GetByIdWithAvailabilitiesAsync(id, cancellationToken)
        ?? throw new NotFoundException("Працівника не знайдено.");

    private async Task<OpenShiftRequest> GetRequestAsync(int id, CancellationToken cancellationToken) =>
        await requestRepository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Запит не знайдено.");

    private static void EnsurePending(OpenShiftRequest request)
    {
        if (request.Status != RequestStatuses.Pending)
            throw new ConflictException("Цей запит уже розглянуто.");
    }

    private Task NotifyEmployeesAsync(
        IEnumerable<int> employeeIds,
        string message,
        CancellationToken cancellationToken) =>
        notificationService.NotifyEmployeesAsync(
            NotificationTypes.OpenShiftDecision,
            employeeIds.ToDictionary(id => id, _ => message),
            cancellationToken);
}
