using SchedulingSystem.Application.DTOs.ShiftTypes;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class ShiftTypeService(
    IShiftTypeRepository shiftTypeRepository,
    IPositionRepository positionRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IUnitOfWork unitOfWork) : IShiftTypeService
{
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

        var shiftType = new ShiftType
        {
            Name = request.Name.Trim(),
            ShortCode = request.ShortCode.Trim().ToUpperInvariant(),
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            RequiredStaffCount = request.RequiredStaffCount,
            PositionId = request.PositionId
        };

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

        shiftType.Name = request.Name.Trim();
        shiftType.ShortCode = request.ShortCode.Trim().ToUpperInvariant();
        shiftType.StartTime = request.StartTime;
        shiftType.EndTime = request.EndTime;
        shiftType.RequiredStaffCount = request.RequiredStaffCount;
        shiftType.PositionId = request.PositionId;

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

    private static void ValidateShiftTypeFields(UpsertShiftTypeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new DomainValidationException("Назва типу зміни не може бути порожньою.");

        if (string.IsNullOrWhiteSpace(request.ShortCode))
            throw new DomainValidationException("Короткий код зміни не може бути порожнім.");

        if (request.RequiredStaffCount <= 0)
            throw new DomainValidationException("Кількість необхідного персоналу має бути не меншою за 1.");
    }

    private static ShiftTypeDto MapToDto(ShiftType shiftType, string positionName) =>
        new(
            shiftType.Id,
            shiftType.Name,
            shiftType.ShortCode,
            shiftType.StartTime,
            shiftType.EndTime,
            shiftType.RequiredStaffCount,
            shiftType.PositionId,
            positionName);
}
