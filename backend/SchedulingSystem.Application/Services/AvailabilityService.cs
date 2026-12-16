using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class AvailabilityService(
    IEmployeeAvailabilityRepository availabilityRepository,
    IAbsenceTypeRepository absenceTypeRepository,
    IEmployeeRepository employeeRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork) : IAvailabilityService
{
    public async Task<IReadOnlyList<EmployeeAvailabilityDto>> GetAllAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default)
    {
        // Причини відсутності особисті, тому працівник бачить лише власні записи.
        if (!currentUser.IsAdmin)
            employeeId = GetOwnEmployeeId();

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
                a.Comment))
            .ToList();
    }

    public async Task<IReadOnlyList<AbsenceTypeDto>> GetAbsenceTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = await absenceTypeRepository.GetAllAsync(cancellationToken);
        return types.Select(t => new AbsenceTypeDto(t.Id, t.Name)).ToList();
    }

    public async Task<ActionMessageResponse> CreateAsync(
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage(request.EmployeeId);
        var comment = await ValidateAvailabilityRequestAsync(request, cancellationToken);

        if (!await employeeRepository.ExistsAsync(request.EmployeeId, cancellationToken))
            throw new NotFoundException("Працівника не знайдено.");

        if (await availabilityRepository.HasOverlapAsync(
                request.EmployeeId,
                request.StartDate,
                request.EndDate,
                excludeId: null,
                cancellationToken))
        {
            throw new ConflictException("Для цього працівника вже існує запис відсутності, що перетинається з обраними датами.");
        }

        var availability = new EmployeeAvailability
        {
            EmployeeId = request.EmployeeId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            AbsenceTypeId = request.AbsenceTypeId,
            Comment = comment
        };

        availabilityRepository.Add(availability);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var warning = await BuildConflictWarningAsync(
            request.EmployeeId,
            request.StartDate,
            request.EndDate,
            "Запис збережено",
            cancellationToken);

        return new ActionMessageResponse(
            Message: "Період відсутності збережено.",
            Warning: warning);
    }

    public async Task<ActionMessageResponse> UpdateAsync(
        int id,
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManage(request.EmployeeId);
        var comment = await ValidateAvailabilityRequestAsync(request, cancellationToken);

        var availability = await availabilityRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Запис не знайдено.");
        EnsureCanManage(availability.EmployeeId);

        if (!await employeeRepository.ExistsAsync(request.EmployeeId, cancellationToken))
            throw new NotFoundException("Працівника не знайдено.");

        if (await availabilityRepository.HasOverlapAsync(
                request.EmployeeId,
                request.StartDate,
                request.EndDate,
                excludeId: id,
                cancellationToken))
        {
            throw new ConflictException("Для цього працівника вже існує інший запис, що перетинається з цими датами.");
        }

        availability.EmployeeId = request.EmployeeId;
        availability.StartDate = request.StartDate;
        availability.EndDate = request.EndDate;
        availability.AbsenceTypeId = request.AbsenceTypeId;
        availability.Comment = comment;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var warning = await BuildConflictWarningAsync(
            request.EmployeeId,
            request.StartDate,
            request.EndDate,
            "Запис оновлено",
            cancellationToken);

        return new ActionMessageResponse(
            Message: "Запис відсутності оновлено.",
            Warning: warning);
    }

    public async Task<ActionMessageResponse> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var availability = await availabilityRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Запис не знайдено.");
        EnsureCanManage(availability.EmployeeId);

        availabilityRepository.Remove(availability);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(Message: "Запис видалено.");
    }

    private int GetOwnEmployeeId() =>
        currentUser.EmployeeId
        ?? throw new ForbiddenAccessException("Обліковий запис не пов'язаний із працівником.");

    private void EnsureCanManage(int employeeId)
    {
        if (!currentUser.IsAdmin && GetOwnEmployeeId() != employeeId)
            throw new ForbiddenAccessException("Можна змінювати лише власні записи відсутності.");
    }

    private async Task<string?> ValidateAvailabilityRequestAsync(
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        if (request.EndDate < request.StartDate)
            throw new DomainValidationException("Кінцева дата не може бути ранішою за початкову.");

        if (!await absenceTypeRepository.ExistsAsync(request.AbsenceTypeId, cancellationToken))
            throw new DomainValidationException("Оберіть причину відсутності з довідника.");

        var comment = request.Comment?.Trim();
        if (comment?.Length > FieldLengths.AbsenceComment)
            throw new DomainValidationException($"Коментар не може бути довшим за {FieldLengths.AbsenceComment} символів.");

        return string.IsNullOrEmpty(comment) ? null : comment;
    }

    private async Task<string?> BuildConflictWarningAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        string prefix,
        CancellationToken cancellationToken)
    {
        var conflictingShiftsCount = await shiftAssignmentRepository.CountForEmployeeInRangeAsync(
            employeeId,
            startDate,
            endDate,
            cancellationToken);

        if (conflictingShiftsCount == 0)
            return null;

        return currentUser.IsAdmin
            ? $"{prefix}, але у працівника вже є призначені зміни ({conflictingShiftsCount} шт.) у цей період. Щоб знайти заміну, перебудуйте графік."
            : $"{prefix}, але на цей період у вас уже є зміни ({conflictingShiftsCount} шт.). Повідомте адміністратора, щоб він знайшов заміну.";
    }
}
