using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

/// <summary>
/// Адміністратор вносить відсутності одразу схваленими. Працівник надсилає запит, який не впливає на графік,
/// доки адміністратор його не схвалить.
/// </summary>
public class AvailabilityService(
    IEmployeeAvailabilityRepository availabilityRepository,
    IAbsenceTypeRepository absenceTypeRepository,
    IEmployeeRepository employeeRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    INotificationService notificationService,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork) : IAvailabilityService
{
    public async Task<IReadOnlyList<EmployeeAvailabilityDto>> GetAllAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        // Причини відсутності особисті, тому працівник бачить лише власні записи.
        if (!currentUser.IsAdmin)
            employeeId = currentUser.RequireEmployeeId();

        var items = await availabilityRepository.GetAllWithDetailsAsync(employeeId, cancellationToken);

        return items
            .Select(a => new EmployeeAvailabilityDto(
                a.Id,
                a.EmployeeId,
                a.Employee != null ? a.Employee.GetFullName() : "Невідомий працівник",
                a.Employee?.Position?.Name ?? string.Empty,
                a.StartDate,
                a.EndDate,
                a.GetDaysCount(),
                a.AbsenceTypeId,
                a.AbsenceType?.Name ?? string.Empty,
                a.Comment,
                a.Status,
                a.ReviewComment,
                a.UpdatedAt))
            .ToList();
    }

    public async Task<IReadOnlyList<AbsenceTypeDto>> GetAbsenceTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await absenceTypeRepository.GetAllAsync(cancellationToken);
        return types.Select(t => new AbsenceTypeDto(t.Id, t.Name)).ToList();
    }

    public async Task<AbsenceImpactDto> GetImpactAsync(int id, CancellationToken cancellationToken = default)
    {
        var availability = await GetAvailabilityAsync(id, cancellationToken);

        var shifts = await shiftAssignmentRepository.GetInDateRangeAsync(
            availability.StartDate,
            availability.EndDate,
            availability.EmployeeId,
            cancellationToken);

        var colleagues = await availabilityRepository.GetApprovedForColleaguesAsync(
            availability.Employee!,
            availability.StartDate,
            availability.EndDate,
            cancellationToken);

        return new AbsenceImpactDto(
            shifts
                .OrderBy(s => s.Date)
                .Select(s => new AffectedShiftDto(s.Date, s.StartTime, s.EndTime))
                .ToList(),
            colleagues
                .Select(a => new AbsentColleagueDto(a.Employee!.GetShortName(), a.StartDate, a.EndDate))
                .ToList());
    }

    public async Task<ActionMessageResponse> CreateAsync(
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage(request.EmployeeId);
        var (absenceType, comment) = await ValidateRequestAsync(request, excludeId: null, cancellationToken);
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);

        var availability = new EmployeeAvailability
        {
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            AbsenceTypeId = request.AbsenceTypeId,
            Comment = comment,
            Status = currentUser.IsAdmin ? AbsenceStatuses.Approved : AbsenceStatuses.Pending
        };
        availabilityRepository.Add(availability);

        var description = Describe(absenceType, availability);

        if (!currentUser.IsAdmin)
        {
            await NotifyAdminsAsync($"{employee.GetShortName()} просить відсутність: {description}.", cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new ActionMessageResponse("Запит надіслано. Він набуде чинності після схвалення адміністратором.");
        }

        await NotifyEmployeeAsync(employee.Id, $"Адміністратор додав вам відсутність: {description}.", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            "Період відсутності збережено.",
            await BuildConflictWarningAsync(availability, "Запис збережено", cancellationToken));
    }

    public async Task<ActionMessageResponse> UpdateAsync(
        int id,
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage(request.EmployeeId);
        var availability = await GetAvailabilityAsync(id, cancellationToken);
        EnsureCanManage(availability.EmployeeId);

        bool isApproved = availability.Status == AbsenceStatuses.Approved;
        if (currentUser.IsAdmin && !isApproved)
            throw new ConflictException("Змінювати можна лише схвалені записи. Запит працівника треба схвалити або відхилити.");
        if (!currentUser.IsAdmin && isApproved)
            throw new ConflictException("Схвалену відсутність змінити не можна. Скасуйте її та надішліть новий запит.");

        var (absenceType, comment) = await ValidateRequestAsync(request, excludeId: id, cancellationToken);
        var employee = await GetEmployeeAsync(request.EmployeeId, cancellationToken);

        int previousEmployeeId = availability.EmployeeId;
        var previousDescription = Describe(availability.AbsenceType!, availability);

        availability.EmployeeId = request.EmployeeId;
        availability.StartDate = request.StartDate;
        availability.EndDate = request.EndDate;
        availability.AbsenceTypeId = request.AbsenceTypeId;
        availability.Comment = comment;

        var description = Describe(absenceType, availability);

        if (!currentUser.IsAdmin)
        {
            availability.Status = AbsenceStatuses.Pending;
            availability.ReviewComment = null;
            await NotifyAdminsAsync($"{employee.GetShortName()} змінює запит на відсутність: {description}.", cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new ActionMessageResponse("Запит оновлено й надіслано на розгляд.");
        }

        if (previousEmployeeId != employee.Id)
        {
            await NotifyEmployeeAsync(
                previousEmployeeId,
                $"Адміністратор видалив вашу відсутність: {previousDescription}.",
                cancellationToken);
            await NotifyEmployeeAsync(employee.Id, $"Адміністратор додав вам відсутність: {description}.", cancellationToken);
        }
        else if (description != previousDescription)
        {
            await NotifyEmployeeAsync(
                employee.Id,
                $"Адміністратор змінив вашу відсутність. Тепер: {description}.",
                cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            "Запис відсутності оновлено.",
            await BuildConflictWarningAsync(availability, "Запис оновлено", cancellationToken));
    }

    public async Task<ActionMessageResponse> ReviewAsync(
        int id,
        ReviewAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var comment = NormalizeComment(request.Comment);
        var availability = await GetAvailabilityAsync(id, cancellationToken);

        if (availability.Status != AbsenceStatuses.Pending)
            throw new ConflictException("Цей запит уже розглянуто.");

        // Працівник міг змінити дати, поки сторінка була відкрита: схвалюється лише те, що бачив адміністратор.
        if (availability.UpdatedAt != request.UpdatedAt)
            throw new ConflictException("Працівник щойно змінив цей запит. Перегляньте його ще раз.");

        availability.Status = request.Approve ? AbsenceStatuses.Approved : AbsenceStatuses.Rejected;
        availability.ReviewComment = comment;

        var decision = request.Approve ? "схвалено" : "відхилено";
        var message = $"Ваш запит {decision}: {Describe(availability.AbsenceType!, availability)}.";
        if (comment != null)
            message += $" Коментар: {comment}";

        await NotifyEmployeeAsync(availability.EmployeeId, message, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            $"Запит {decision}.",
            request.Approve
                ? await BuildConflictWarningAsync(availability, "Запит схвалено", cancellationToken)
                : null);
    }

    public async Task<ActionMessageResponse> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var availability = await GetAvailabilityAsync(id, cancellationToken);
        EnsureCanManage(availability.EmployeeId);

        var description = Describe(availability.AbsenceType!, availability);
        var name = availability.Employee!.GetShortName();
        var message = "Запис видалено.";

        if (currentUser.IsAdmin)
        {
            await NotifyEmployeeAsync(
                availability.EmployeeId,
                $"Адміністратор видалив вашу відсутність: {description}.",
                cancellationToken);
        }
        else if (availability.Status == AbsenceStatuses.Approved)
        {
            if (availability.StartDate <= DateOnly.FromDateTime(DateTime.Today))
                throw new ConflictException("Ця відсутність уже почалася. Щоб змінити її, зверніться до адміністратора.");

            await NotifyAdminsAsync($"{name} скасовує схвалену відсутність: {description}.", cancellationToken);
            message = "Відсутність скасовано.";
        }
        else if (availability.Status == AbsenceStatuses.Pending)
        {
            await NotifyAdminsAsync($"{name} відкликає запит на відсутність: {description}.", cancellationToken);
            message = "Запит відкликано.";
        }

        availabilityRepository.Remove(availability);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(message);
    }

    private void EnsureCanManage(int employeeId)
    {
        if (!currentUser.IsAdmin && currentUser.RequireEmployeeId() != employeeId)
            throw new ForbiddenAccessException("Можна змінювати лише власні записи відсутності.");
    }

    private async Task<EmployeeAvailability> GetAvailabilityAsync(int id, CancellationToken cancellationToken) =>
        await availabilityRepository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Запис не знайдено.");

    private async Task<Employee> GetEmployeeAsync(int id, CancellationToken cancellationToken) =>
        await employeeRepository.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Працівника не знайдено.");

    private async Task<(AbsenceType AbsenceType, string? Comment)> ValidateRequestAsync(
        UpsertAvailabilityRequest request,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (request.EndDate < request.StartDate)
            throw new DomainValidationException("Кінцева дата не може бути ранішою за початкову.");

        var absenceType = await absenceTypeRepository.GetByIdAsync(request.AbsenceTypeId, cancellationToken)
            ?? throw new DomainValidationException("Оберіть причину відсутності з довідника.");

        var comment = NormalizeComment(request.Comment);

        if (await availabilityRepository.HasOverlapAsync(
                request.EmployeeId,
                request.StartDate,
                request.EndDate,
                excludeId,
                cancellationToken))
        {
            throw new ConflictException("На ці дати вже є запис або запит відсутності, що перетинається з обраним періодом.");
        }

        return (absenceType, comment);
    }

    private static string? NormalizeComment(string? comment)
    {
        comment = comment?.Trim();
        if (comment?.Length > FieldLengths.AbsenceComment)
            throw new DomainValidationException($"Коментар не може бути довшим за {FieldLengths.AbsenceComment} символів.");

        return string.IsNullOrEmpty(comment) ? null : comment;
    }

    private static string Describe(AbsenceType absenceType, EmployeeAvailability availability) =>
        $"{absenceType.Name}, {DateFormat.Period(availability.StartDate, availability.EndDate)}";

    private Task NotifyAdminsAsync(string message, CancellationToken cancellationToken) =>
        notificationService.NotifyAdminsAsync(NotificationTypes.AbsenceRequest, message, cancellationToken);

    private Task NotifyEmployeeAsync(int employeeId, string message, CancellationToken cancellationToken) =>
        notificationService.NotifyEmployeesAsync(
            NotificationTypes.AbsenceDecision,
            new Dictionary<int, string> { [employeeId] = message },
            cancellationToken);

    private async Task<string?> BuildConflictWarningAsync(
        EmployeeAvailability availability,
        string prefix,
        CancellationToken cancellationToken)
    {
        int count = await shiftAssignmentRepository.CountForEmployeeInRangeAsync(
            availability.EmployeeId,
            availability.StartDate,
            availability.EndDate,
            cancellationToken);

        return count > 0
            ? $"{prefix}, але у працівника вже є призначені зміни ({count} шт.) у цей період. Щоб знайти заміну, перебудуйте графік."
            : null;
    }
}
