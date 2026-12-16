using SchedulingSystem.Application.DTOs.Schedule;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Services;
using SchedulingSystem.Domain.Entities;

namespace SchedulingSystem.UnitTests.Support;

/// <summary>Сховище в пам'яті, на якому працюють справжні генератор і валідатор.</summary>
internal sealed class InMemorySchedule :
    IEmployeeRepository,
    IShiftTypeRepository,
    IShiftAssignmentRepository,
    IUnitOfWork
{
    private int _nextId = 1_000_000;

    public List<Employee> Employees { get; } = [];
    public List<ShiftType> ShiftTypes { get; } = [];
    public List<ShiftAssignment> Assignments { get; } = [];
    public int SaveCount { get; private set; }

    private ScheduleValidationService Validator => new(this, this, this);

    public Task<ScheduleGenerationResult> GenerateAsync(DateOnly start, DateOnly end, bool rebuild = false, int? positionId = null) =>
        new ScheduleGeneratorService(this, this, this, Validator, this)
            .GenerateScheduleAsync(start, end, positionId, rebuild);

    public Task<ScheduleAuditReportDto> AuditAsync(DateOnly start, DateOnly end, int? positionId = null) =>
        Validator.AuditScheduleAsync(start, end, positionId);

    public IEnumerable<ShiftAssignment> Assigned => Assignments.Where(a => a.EmployeeId.HasValue);

    public HashSet<(DateOnly, int, int?)> Snapshot() =>
        Assignments.Select(a => (a.Date, a.ShiftTypeId, a.EmployeeId)).ToHashSet();

    // --- Читання
    Task<IReadOnlyList<Employee>> IEmployeeRepository.GetAllWithAvailabilitiesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Employee>>(Employees);

    Task<Employee?> IEmployeeRepository.GetByIdAsync(int id, CancellationToken ct) =>
        Task.FromResult(Employees.FirstOrDefault(e => e.Id == id));

    Task<Employee?> IEmployeeRepository.GetByIdWithAvailabilitiesAsync(int id, CancellationToken ct) =>
        Task.FromResult(Employees.FirstOrDefault(e => e.Id == id));

    Task<bool> IEmployeeRepository.ExistsAsync(int id, CancellationToken ct) =>
        Task.FromResult(Employees.Any(e => e.Id == id));

    Task<IReadOnlyList<ShiftType>> IShiftTypeRepository.GetAllAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ShiftType>>(ShiftTypes);

    Task<ShiftType?> IShiftTypeRepository.GetByIdAsync(int id, CancellationToken ct) =>
        Task.FromResult(ShiftTypes.FirstOrDefault(s => s.Id == id));

    Task<IReadOnlyList<ShiftAssignment>> IShiftAssignmentRepository.GetInDateRangeAsync(
        DateOnly startDate, DateOnly endDate, int? employeeId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ShiftAssignment>>(Assignments
            .Where(a => a.Date >= startDate && a.Date <= endDate && (employeeId is null || a.EmployeeId == employeeId))
            .ToList());

    Task<List<ShiftAssignment>> IShiftAssignmentRepository.GetTrackedInDateRangeAsync(
        DateOnly startDate, DateOnly endDate, int? positionId, CancellationToken ct) =>
        Task.FromResult(Assignments.Where(a => a.Date >= startDate && a.Date <= endDate).ToList());

    // --- Запис
    void IShiftAssignmentRepository.AddRange(IEnumerable<ShiftAssignment> assignments)
    {
        foreach (var assignment in assignments)
        {
            assignment.Id = _nextId++;
            Assignments.Add(assignment);
        }
    }

    void IShiftAssignmentRepository.RemoveRange(IEnumerable<ShiftAssignment> assignments)
    {
        foreach (var assignment in assignments.ToList())
        {
            if (!Assignments.Remove(assignment))
                throw new InvalidOperationException("Спроба видалити призначення, якого немає у сховищі.");
        }
    }

    Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken ct)
    {
        SaveCount++;
        return Task.FromResult(0);
    }

    // --- Не використовується генератором і валідатором
    Task<IReadOnlyList<Employee>> IEmployeeRepository.GetAllWithWeekAssignmentsAsync(DateOnly s, DateOnly e, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> IEmployeeRepository.ExistsByEmailAsync(string email, int? excludeId, CancellationToken ct) => throw new NotSupportedException();
    Task<IReadOnlyDictionary<int, int>> IEmployeeRepository.GetActiveByPositionsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) => throw new NotSupportedException();
    void IEmployeeRepository.Add(Employee employee) => throw new NotSupportedException();
    void IEmployeeRepository.Remove(Employee employee) => throw new NotSupportedException();
    Task<IReadOnlyList<ShiftType>> IShiftTypeRepository.GetAllWithPositionAsync(CancellationToken ct) => throw new NotSupportedException();
    Task<bool> IShiftTypeRepository.ExistsByShortCodeAsync(int positionId, string code, int? excludeId, CancellationToken ct) => throw new NotSupportedException();
    void IShiftTypeRepository.Add(ShiftType shiftType) => throw new NotSupportedException();
    void IShiftTypeRepository.Remove(ShiftType shiftType) => throw new NotSupportedException();
    Task<IReadOnlyList<ShiftAssignment>> IShiftAssignmentRepository.GetScheduleWithDetailsAsync(DateOnly? s, DateOnly? e, int? p, CancellationToken ct) => throw new NotSupportedException();
    Task<ShiftAssignment?> IShiftAssignmentRepository.GetByIdAsync(int id, CancellationToken ct) => throw new NotSupportedException();
    Task<ShiftAssignment?> IShiftAssignmentRepository.GetVacancyAsync(DateOnly date, int shiftTypeId, CancellationToken ct) => throw new NotSupportedException();
    Task<int> IShiftAssignmentRepository.CountInSlotAsync(DateOnly date, int shiftTypeId, int excludeId, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> IShiftAssignmentRepository.AnyForEmployeeAsync(int employeeId, CancellationToken ct) => throw new NotSupportedException();
    Task<bool> IShiftAssignmentRepository.AnyForShiftTypeAsync(int shiftTypeId, CancellationToken ct) => throw new NotSupportedException();
    Task<int> IShiftAssignmentRepository.CountForEmployeeInRangeAsync(int employeeId, DateOnly s, DateOnly e, CancellationToken ct) => throw new NotSupportedException();
    void IShiftAssignmentRepository.Add(ShiftAssignment assignment) => throw new NotSupportedException();
    void IShiftAssignmentRepository.Remove(ShiftAssignment assignment) => throw new NotSupportedException();
}
