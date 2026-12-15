using SchedulingSystem.Application.DTOs.ShiftTypes;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class ShiftTypeService(
    IShiftTypeRepository shiftTypeRepository,
    IPositionRepository positionRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IUnitOfWork unitOfWork) : IShiftTypeService
{
    private static readonly DayOfWeek[] Weekdays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public async Task<IReadOnlyList<ShiftTypeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var shiftTypes = await shiftTypeRepository.GetAllWithPositionAsync(cancellationToken);
        return shiftTypes
            .Select(st => MapToDto(st, st.Position?.Name ?? string.Empty))
            .ToList();
    }

    public async Task<ShiftTypeDto> CreateAsync(
        UpsertShiftTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateShiftTypeFields(request);

        var position = await positionRepository.GetByIdAsync(request.PositionId, cancellationToken)
            ?? throw new DomainValidationException("Посада не знайдена.");

        var shortCode = request.ShortCode.Trim().ToUpperInvariant();
        await EnsureShortCodeIsUniqueAsync(request.PositionId, shortCode, excludeId: null, cancellationToken);

        var shiftType = new ShiftType
        {
            Name = request.Name.Trim(),
            ShortCode = shortCode,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            PositionId = request.PositionId
        };
        ApplyStaffing(shiftType, request);

        shiftTypeRepository.Add(shiftType);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(shiftType, position.Name);
    }

    public async Task<ShiftTypeDto> UpdateAsync(
        int id,
        UpsertShiftTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateShiftTypeFields(request);

        var shiftType = await shiftTypeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Тип зміни не знайдено.");

        var position = await positionRepository.GetByIdAsync(request.PositionId, cancellationToken)
            ?? throw new DomainValidationException("Посада не знайдена.");

        var shortCode = request.ShortCode.Trim().ToUpperInvariant();
        await EnsureShortCodeIsUniqueAsync(request.PositionId, shortCode, excludeId: id, cancellationToken);

        shiftType.Name = request.Name.Trim();
        shiftType.ShortCode = shortCode;
        shiftType.StartTime = request.StartTime;
        shiftType.EndTime = request.EndTime;
        shiftType.PositionId = request.PositionId;
        ApplyStaffing(shiftType, request);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(shiftType, position.Name);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var shiftType = await shiftTypeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Тип зміни не знайдено.");

        if (await shiftAssignmentRepository.AnyForShiftTypeAsync(id, cancellationToken))
            throw new ConflictException("Неможливо видалити тип зміни, оскільки він вже використовується в розкладі.");

        shiftTypeRepository.Remove(shiftType);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureShortCodeIsUniqueAsync(
        int positionId,
        string shortCode,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (await shiftTypeRepository.ExistsByShortCodeAsync(positionId, shortCode, excludeId, cancellationToken))
            throw new ConflictException($"Для цієї посади вже існує тип зміни з кодом «{shortCode}».");
    }

    private static void ValidateShiftTypeFields(UpsertShiftTypeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new DomainValidationException("Назва типу зміни не може бути порожньою.");

        if (string.IsNullOrWhiteSpace(request.ShortCode))
            throw new DomainValidationException("Короткий код зміни не може бути порожнім.");

        if (request.Name.Trim().Length > FieldLengths.ShiftTypeName)
            throw new DomainValidationException($"Назва типу зміни не може бути довшою за {FieldLengths.ShiftTypeName} символів.");

        if (request.ShortCode.Trim().Length > FieldLengths.ShiftTypeShortCode)
            throw new DomainValidationException($"Короткий код зміни не може бути довшим за {FieldLengths.ShiftTypeShortCode} символів.");

        if (request.StartTime == request.EndTime)
            throw new DomainValidationException("Час початку та завершення зміни не можуть збігатися.");

        if (request.WeekdayStaffCounts is not { Count: 7 })
            throw new DomainValidationException("Вкажіть потребу в персоналі для кожного з семи днів тижня.");

        var exceptions = request.StaffingExceptions ?? [];

        if (request.WeekdayStaffCounts.Any(c => c < 0) || exceptions.Any(e => e.RequiredStaffCount < 0))
            throw new DomainValidationException("Кількість необхідного персоналу не може бути від'ємною.");

        if (exceptions.GroupBy(e => e.Date).Any(g => g.Count() > 1))
            throw new DomainValidationException("Для однієї дати можна вказати лише один виняток.");

        if (exceptions.Any(e => e.Comment?.Trim().Length > FieldLengths.StaffingExceptionComment))
            throw new DomainValidationException($"Коментар до винятку не може бути довшим за {FieldLengths.StaffingExceptionComment} символів.");
    }

    private static void ApplyStaffing(ShiftType shiftType, UpsertShiftTypeRequest request)
    {
        for (int i = 0; i < Weekdays.Length; i++)
        {
            var norm = shiftType.StaffingNorms.FirstOrDefault(n => n.DayOfWeek == Weekdays[i]);
            if (norm == null)
            {
                norm = new ShiftStaffingNorm { DayOfWeek = Weekdays[i] };
                shiftType.StaffingNorms.Add(norm);
            }

            norm.RequiredStaffCount = request.WeekdayStaffCounts[i];
        }

        var requested = (request.StaffingExceptions ?? []).ToDictionary(e => e.Date);

        foreach (var obsolete in shiftType.StaffingExceptions.Where(e => !requested.ContainsKey(e.Date)).ToList())
            shiftType.StaffingExceptions.Remove(obsolete);

        foreach (var (date, item) in requested)
        {
            var exception = shiftType.StaffingExceptions.FirstOrDefault(e => e.Date == date);
            if (exception == null)
            {
                exception = new ShiftStaffingException { Date = date };
                shiftType.StaffingExceptions.Add(exception);
            }

            exception.RequiredStaffCount = item.RequiredStaffCount;
            exception.Comment = string.IsNullOrWhiteSpace(item.Comment) ? null : item.Comment.Trim();
        }
    }

    private static ShiftTypeDto MapToDto(ShiftType shiftType, string positionName) =>
        new(
            shiftType.Id,
            shiftType.Name,
            shiftType.ShortCode,
            shiftType.StartTime,
            shiftType.EndTime,
            Weekdays
                .Select(day => shiftType.StaffingNorms.FirstOrDefault(n => n.DayOfWeek == day)?.RequiredStaffCount ?? 0)
                .ToList(),
            shiftType.StaffingExceptions
                .OrderBy(e => e.Date)
                .Select(e => new StaffingExceptionDto(e.Date, e.RequiredStaffCount, e.Comment))
                .ToList(),
            shiftType.PositionId,
            positionName);
}
