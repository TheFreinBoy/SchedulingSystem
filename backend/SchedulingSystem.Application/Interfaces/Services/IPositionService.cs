using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Positions;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IPositionService
{
    Task<IReadOnlyList<PositionDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PositionDto> CreateAsync(UpsertPositionRequest request, CancellationToken cancellationToken = default);
    Task<PositionDto> UpdateAsync(int id, UpsertPositionRequest request, CancellationToken cancellationToken = default);
    Task<ActionMessageResponse> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
