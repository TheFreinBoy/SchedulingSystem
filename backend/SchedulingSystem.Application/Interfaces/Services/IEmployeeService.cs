using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Employees;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IEmployeeService
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<ActionMessageResponse?> DeleteOrArchiveAsync(int id, CancellationToken cancellationToken = default);
}
