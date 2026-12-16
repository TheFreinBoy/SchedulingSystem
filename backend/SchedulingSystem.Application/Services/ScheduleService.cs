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

        // Призначення працівника займає наявне вакантне місце, а не додає ще одне.
        var vacancy = request.EmployeeId.HasValue
            ? await shiftAssignmentRepository.GetVacancyAsync(request.Date, shiftType.Id, cancellationToken)
            : null;

        if (vacancy != null)
        {
            vacancy.EmployeeId = request.EmployeeId;
            vacancy.Status = ShiftAssignmentStatuses.Manual;
            vacancy.ApplyShiftType(shiftType);
        }
        else
        {
            shiftAssignmentRepository.Add(new ShiftAssignment(
                request.Date,
                shiftType,
                request.EmployeeId,
                request.EmployeeId.HasValue
                    ? ShiftAssignmentStatuses.Manual
                    : ShiftAssignmentStatuses.Unassigned));
        }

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

        bool slotChanged = assignment.Date != request.Date || assignment.ShiftTypeId != shiftType.Id;
        bool leavesVacancy = slotChanged && await SyncVacanciesOnMoveAsync(assignment, request, cancellationToken);

        assignment.Date = request.Date;
        assignment.EmployeeId = request.EmployeeId;
        if (!keepsTime)
            assignment.ApplyShiftType(shiftType);

        assignment.Status = request.EmployeeId.HasValue
            ? ShiftAssignmentStatuses.Manual
            : ShiftAssignmentStatuses.Unassigned;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            Message: leavesVacancy
                ? "Зміну перенесено, звільнене місце позначено як вакантне."
                : "Зміну оновлено.",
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
        bool includeManual = false,
        CancellationToken cancellationToken = default)
    {
        EnsureValidDateRange(startDate, endDate);

        var shiftsInRange = await shiftAssignmentRepository.GetTrackedInDateRangeAsync(
            startDate,
            endDate,
            positionId,
            cancellationToken);

        if (shiftsInRange.Count == 0)
            return new ActionMessageResponse(Message: "Змін за вказаний період не знайдено.");

        var shiftsToDelete = shiftsInRange
            .Where(sa => includeManual || sa.Status != ShiftAssignmentStatuses.Manual)
            .ToList();
        int keptManual = shiftsInRange.Count - shiftsToDelete.Count;

        shiftAssignmentRepository.RemoveRange(shiftsToDelete);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(
            Message: $"Видалено змін: {shiftsToDelete.Count}." +
                     (keptManual > 0 ? $" Збережено ручних: {keptManual}." : string.Empty));
    }

    public async Task<ActionMessageResponse> GenerateScheduleAsync(
        GenerateScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureValidDateRange(request.StartDate, request.EndDate);

        var startDate = request.StartDate;
        if (request.Rebuild)
        {
            // Минулі дні вже відпрацьовані, тож перебудова їх не переписує.
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (request.EndDate < today)
                throw new DomainValidationException("Перебудувати можна лише поточні та майбутні дні.");

            if (startDate < today)
                startDate = today;
        }

        var result = await generatorService.GenerateScheduleAsync(
            startDate,
            request.EndDate,
            request.PositionId,
            request.Rebuild,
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

        var staffShortages = result.VacantCount > 0
            ? (await validationService.AuditScheduleAsync(
                startDate, request.EndDate, request.PositionId, cancellationToken)).StaffShortages
            : [];

        return BuildGenerationResponse(result, staffShortages, request.Rebuild, scopeLabel);
    }

    /// <summary>
    /// Переносить призначення між змінами без втрати потреби: займає вакансію на новому місці
    /// та лишає вакансію на старому, якщо там тепер бракує людей. Повертає true, якщо вакансію створено.
    /// </summary>
    private async Task<bool> SyncVacanciesOnMoveAsync(
        ShiftAssignment assignment,
        UpsertShiftAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.EmployeeId.HasValue)
        {
            var targetVacancy = await shiftAssignmentRepository.GetVacancyAsync(
                request.Date,
                request.ShiftTypeId,
                cancellationToken);

            if (targetVacancy != null)
                shiftAssignmentRepository.Remove(targetVacancy);
        }
        else if (!assignment.EmployeeId.HasValue)
        {
            // Переноситься сама вакансія.
            return false;
        }

        var sourceShiftType = await shiftTypeRepository.GetByIdAsync(assignment.ShiftTypeId, cancellationToken);
        if (sourceShiftType == null)
            return false;

        int remaining = await shiftAssignmentRepository.CountInSlotAsync(
            assignment.Date,
            assignment.ShiftTypeId,
            excludeId: assignment.Id,
            cancellationToken);

        if (remaining >= sourceShiftType.GetRequiredStaffCount(assignment.Date))
            return false;

        shiftAssignmentRepository.Add(new ShiftAssignment(
            assignment.Date,
            sourceShiftType,
            employeeId: null,
            ShiftAssignmentStatuses.Unassigned));
        return true;
    }

    private static ActionMessageResponse BuildGenerationResponse(
        ScheduleGenerationResult result,
        IReadOnlyList<StaffShortageDto> staffShortages,
        bool rebuild,
        string scopeLabel)
    {
        string message = rebuild
            ? $"Графік перебудовано{scopeLabel}. Звільнено змін: {result.ReleasedCount}, " +
              $"призначено: {result.AssignedCount}, переставлено: {result.RelocatedCount}."
            : $"Генерація завершена{scopeLabel}. Призначено нових змін: {result.AssignedCount}.";

        var warnings = new List<string>();

        if (result.VacantCount > 0)
            warnings.Add($"Вакантних місць: {result.VacantCount}.");

        if (staffShortages.Count > 0)
        {
            var needs = staffShortages.Select(s => $"{s.PositionName} — приблизно {s.AdditionalEmployees}");
            warnings.Add($"Бракує працівників: {string.Join(", ", needs)}.");
        }

        if (result.ManualConflictsCount > 0)
            warnings.Add($"Ручних змін із порушеннями: {result.ManualConflictsCount}, їх потрібно виправити самостійно.");

        return new ActionMessageResponse(message, warnings.Count > 0 ? string.Join(" ", warnings) : null);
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
