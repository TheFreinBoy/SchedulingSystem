using SchedulingSystem.Application.DTOs.ShiftTypes;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IShiftTypeService
{
    Task<IReadOnlyList<ShiftTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShiftTypeDto> CreateAsync(UpsertShiftTypeRequest request, CancellationToken cancellationToken = default);
    Task<ShiftTypeDto> UpdateAsync(int id, UpsertShiftTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
