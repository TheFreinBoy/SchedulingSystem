using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Positions;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class PositionService(
    IPositionRepository positionRepository,
    IUnitOfWork unitOfWork) : IPositionService
{
    public Task<IReadOnlyList<PositionDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        positionRepository.GetAllWithCountsAsync(cancellationToken);

    public async Task<PositionDto> CreateAsync(
        UpsertPositionRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = ValidateName(request.Name);

        if (await positionRepository.ExistsByNameAsync(name, excludeId: null, cancellationToken))
            throw new ConflictException("Посада з такою назвою вже існує.");

        var position = new Position { Name = name };
        positionRepository.Add(position);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new PositionDto(position.Id, position.Name, 0, 0);
    }

    public async Task<PositionDto> UpdateAsync(
        int id,
        UpsertPositionRequest request,
        CancellationToken cancellationToken = default)
    {
        var position = await positionRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Посаду не знайдено.");

        var name = ValidateName(request.Name);

        if (await positionRepository.ExistsByNameAsync(name, excludeId: id, cancellationToken))
            throw new ConflictException("Інша посада з такою назвою вже існує.");

        position.Name = name;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var (employeesCount, shiftTypesCount) = await positionRepository.GetRelatedCountsAsync(id, cancellationToken);
        return new PositionDto(position.Id, position.Name, employeesCount, shiftTypesCount);
    }

    public async Task<ActionMessageResponse> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var position = await positionRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Посаду не знайдено.");

        if (await positionRepository.HasEmployeesAsync(id, cancellationToken))
            throw new ConflictException("Неможливо видалити посаду, оскільки на ній закріплені працівники.");

        if (await positionRepository.HasShiftTypesAsync(id, cancellationToken))
            throw new ConflictException("Неможливо видалити посаду, оскільки до неї прив'язані типи змін.");

        positionRepository.Remove(position);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse(Message: "Посаду видалено.");
    }

    private static string ValidateName(string? value)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name))
            throw new DomainValidationException("Назва посади не може бути порожньою.");

        if (name.Length > FieldLengths.PositionName)
            throw new DomainValidationException($"Назва посади не може бути довшою за {FieldLengths.PositionName} символів.");

        return name;
    }
}
