using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Schedule;

namespace SchedulingSystem.Application.Interfaces.Services;

public interface IOpenShiftService
{
    /// <summary>Майбутні вакансії опублікованого графіка за посадою поточного працівника.</summary>
    Task<IReadOnlyList<OpenShiftDto>> GetForCurrentEmployeeAsync(CancellationToken cancellationToken = default);

    /// <summary>Призначає зміну одразу або, якщо перевищено норму працівника, надсилає запит адміністратору.</summary>
    Task<ActionMessageResponse> TakeAsync(ShiftSlot slot, CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> CancelRequestAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpenShiftRequestDto>> GetPendingRequestsAsync(CancellationToken cancellationToken = default);

    Task<ActionMessageResponse> ReviewAsync(
        int id,
        ReviewOpenShiftRequest request,
        CancellationToken cancellationToken = default);
}
