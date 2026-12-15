using SchedulingSystem.Application.DTOs.Availabilities;
using SchedulingSystem.Application.DTOs.Common;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IAvailabilityService
{
    Task<IReadOnlyList<EmployeeAvailabilityDto>> GetAllAsync(
        int? employeeId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AbsenceTypeDto>> GetAbsenceTypesAsync(CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> CreateAsync(
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> UpdateAsync(
        int id,
        UpsertAvailabilityRequest request,
        CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
