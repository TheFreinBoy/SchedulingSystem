using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class AvailabilityService(
    IEmployeeAvailabilityRepository availabilityRepository,
    IEmployeeRepository employeeRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IUnitOfWork unitOfWork) : IAvailabilityService
{
    public async Task<IReadOnlyList<EmployeeAvailabilityDto>> GetAllAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default)
    {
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
                a.Reason))
            .ToList();
    }

    public async Task<ActionMessageResponse> CreateAsync(
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var reason = ValidateAvailabilityRequest(request);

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
            Reason = reason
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
        var reason = ValidateAvailabilityRequest(request);

        var availability = await availabilityRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Запис не знайдено.");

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
        availability.Reason = reason;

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

        availabilityRepository.Remove(availability);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(Message: "Запис видалено.");
    }

    private static string ValidateAvailabilityRequest(UpsertAvailabilityRequest request)
    {
        if (request.EndDate < request.StartDate)
            throw new DomainValidationException("Кінцева дата не може бути ранішою за початкову.");

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Вкажіть причину відсутності.");

        return reason;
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

        return conflictingShiftsCount > 0
            ? $"{prefix}, але у працівника вже є призначені зміни ({conflictingShiftsCount} шт.) у цей період."
            : null;
    }
}
