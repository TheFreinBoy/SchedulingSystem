using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class ScheduleService(
    IShiftAssignmentRepository shiftAssignmentRepository,
    IShiftTypeRepository shiftTypeRepository,
    IEmployeeRepository employeeRepository,
    IPositionRepository positionRepository,
    IScheduleGeneratorService generatorService,
    IScheduleValidationService validationService,
    IUnitOfWork unitOfWork) : IScheduleService
{
    public async Task<IReadOnlyList<ShiftAssignmentDto>> GetScheduleAsync(
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
            throw new DomainValidationException("Початкова дата не може бути пізнішою за кінцеву.");

        var assignments = await shiftAssignmentRepository.GetScheduleWithDetailsAsync(
            startDate,
            endDate,
            positionId,
            cancellationToken);

        return assignments
            .Select(sa => new ShiftAssignmentDto(
                sa.Id,
                sa.Date,
                sa.EmployeeId,
                sa.Employee != null ? sa.Employee.GetShortName() : "Непризначено",
                sa.ShiftTypeId,
                sa.ShiftType?.Name ?? string.Empty,
                sa.ShiftType?.ShortCode ?? string.Empty,
                sa.Status,
                sa.StartTime,
                sa.EndTime))
            .ToList();
    }

    public Task<ScheduleAuditReportDto> ValidateScheduleAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureValidDateRange(startDate, endDate);
        return validationService.AuditScheduleAsync(startDate, endDate, positionId, cancellationToken);
    }

    public async Task<ActionMessageResponse> AssignShiftAsync(
        UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var shiftType = await shiftTypeRepository.GetByIdAsync(request.ShiftTypeId, cancellationToken)
            ?? throw new DomainValidationException("Тип зміни не знайдено.");

        var warning = await ValidateEmployeeAssignmentAsync(
            request.EmployeeId,
            request.Date,
            shiftType,
            excludeAssignmentId: null,
            fixedTime: null,
            warningPrefix: "Зміну збережено з попередженням",
            doubleBookingError: "Працівник вже має призначену зміну на цю дату.",
            cancellationToken);

        var assignment = new ShiftAssignment(
            request.Date,
            shiftType,
            request.EmployeeId,
            request.EmployeeId.HasValue
                ? ShiftAssignmentStatuses.Manual
                : ShiftAssignmentStatuses.Unassigned);

        shiftAssignmentRepository.Add(assignment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            Message: "Зміну призначено.",
            Warning: warning);
    }

    public async Task<ActionMessageResponse> UpdateAssignmentAsync(
        int id,
        UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var assignment = await shiftAssignmentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Призначення не знайдено.");

        var shiftType = await shiftTypeRepository.GetByIdAsync(request.ShiftTypeId, cancellationToken)
            ?? throw new DomainValidationException("Тип зміни не знайдено.");

        // Зафіксований час зберігається, доки не змінено тип зміни. Вакантний слот отримує актуальний час.
        bool keepsTime = assignment.EmployeeId.HasValue && assignment.ShiftTypeId == shiftType.Id;

        var warning = await ValidateEmployeeAssignmentAsync(
            request.EmployeeId,
            request.Date,
            shiftType,
            excludeAssignmentId: id,
            fixedTime: keepsTime ? (assignment.StartTime, assignment.EndTime) : null,
            warningPrefix: "Зміну оновлено з попередженням",
            doubleBookingError: "Працівник вже має іншу зміну на цю дату.",
            cancellationToken);

        assignment.Date = request.Date;
        assignment.EmployeeId = request.EmployeeId;
        if (!keepsTime)
            assignment.ApplyShiftType(shiftType);

        assignment.Status = request.EmployeeId.HasValue
            ? ShiftAssignmentStatuses.Manual
            : ShiftAssignmentStatuses.Unassigned;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            Message: "Зміну оновлено.",
            Warning: warning);
    }

    public async Task DeleteAssignmentAsync(int id, CancellationToken cancellationToken = default)
    {
        var assignment = await shiftAssignmentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Призначення не знайдено.");

        shiftAssignmentRepository.Remove(assignment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<ActionMessageResponse> DeleteRangeAsync(
        DateOnly startDate,
        DateOnly endDate,
        int? positionId = null,
        CancellationToken cancellationToken = default)
    {
        EnsureValidDateRange(startDate, endDate);

        var shiftsToDelete = await shiftAssignmentRepository.GetTrackedInDateRangeAsync(
            startDate,
            endDate,
            positionId,
            cancellationToken);

        if (shiftsToDelete.Count == 0)
            return new ActionMessageResponse(Message: "Змін за вказаний період не знайдено.");

        shiftAssignmentRepository.RemoveRange(shiftsToDelete);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(Message: $"Видалено {shiftsToDelete.Count} змін.");
    }

    public async Task<ActionMessageResponse> GenerateScheduleAsync(
        GenerateScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidDateRange(request.StartDate, request.EndDate);

        int generatedCount = await generatorService.GenerateScheduleAsync(
            request.StartDate,
            request.EndDate,
            request.PositionId,
            cancellationToken);

        string scopeLabel = string.Empty;
        if (request.PositionId.HasValue)
        {
            var position = await positionRepository.GetByIdAsync(request.PositionId.Value, cancellationToken);
            if (position != null && !string.IsNullOrWhiteSpace(position.Name))
            {
                scopeLabel = $" ({position.Name})";
            }
        }

        return new ActionMessageResponse(
            Message: $"Генерація завершена{scopeLabel}. Призначено {generatedCount} нових змін.");
    }

    private static void EnsureValidDateRange(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate)
            throw new DomainValidationException("Початкова дата не може бути пізнішою за кінцеву.");
    }

    private async Task<string?> ValidateEmployeeAssignmentAsync(
        int? employeeId,
        DateOnly date,
        ShiftType shiftType,
        int? excludeAssignmentId,
        (TimeOnly Start, TimeOnly End)? fixedTime,
        string warningPrefix,
        string doubleBookingError,
        CancellationToken cancellationToken)
    {
        if (!employeeId.HasValue)
            return null;

        if (!await employeeRepository.ExistsAsync(employeeId.Value, cancellationToken))
            throw new DomainValidationException("Працівника не знайдено.");

        var violations = await validationService.ValidateSingleAssignmentAsync(
            employeeId.Value,
            date,
            shiftType,
            excludeAssignmentId,
            fixedTime,
            cancellationToken);

        if (violations.Any(v => v.Code == ScheduleRuleCodes.DoubleBooking))
            throw new ConflictException(doubleBookingError);

        if (violations.Count == 0)
            return null;

        return $"{warningPrefix}: {string.Join(" ", violations.Select(v => v.Message))}";
    }
}
