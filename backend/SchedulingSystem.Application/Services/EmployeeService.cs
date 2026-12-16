using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.DTOs.Employees;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Common;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class EmployeeService(
    IEmployeeRepository employeeRepository,
    IPositionRepository positionRepository,
    IShiftAssignmentRepository shiftAssignmentRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var (weekStart, weekEnd) = DateWeekHelper.GetWeekBounds(DateOnly.FromDateTime(DateTime.Today));
        var employees = await employeeRepository.GetAllWithWeekAssignmentsAsync(weekStart, weekEnd, cancellationToken);

        return employees
            .Select(e =>
            {
                var weekHours = Math.Round(e.ShiftAssignments.Sum(sa => sa.GetDurationHours()), 1);

                return MapToDto(e, e.Position?.Name ?? string.Empty, weekHours);
            })
            .ToList();
    }

    public async Task<EmployeeDto> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateEmployeeFields(
            request.FirstName,
            request.LastName,
            request.MiddleName,
            request.Email,
            request.MaxHoursPerWeek,
            request.WorkDaysPattern,
            request.OffDaysPattern);

        var position = await positionRepository.GetByIdAsync(request.PositionId, cancellationToken)
            ?? throw new DomainValidationException("Вказана посада не знайдена.");

        var email = request.Email.Trim();
        if (await employeeRepository.ExistsByEmailAsync(email, excludeId: null, cancellationToken))
            throw new ConflictException("Працівник з таким Email вже існує.");

        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim(),
            Email = email,
            MaxHoursPerWeek = request.MaxHoursPerWeek,
            PositionId = request.PositionId,
            WorkDaysPattern = request.WorkDaysPattern,
            OffDaysPattern = request.OffDaysPattern,
            IsActive = true
        };

        employeeRepository.Add(employee);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(employee, position.Name, currentWeekHours: 0);
    }

    public async Task<EmployeeDto> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateEmployeeFields(
            request.FirstName,
            request.LastName,
            request.MiddleName,
            request.Email,
            request.MaxHoursPerWeek,
            request.WorkDaysPattern,
            request.OffDaysPattern);

        var employee = await employeeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Працівника не знайдено.");

        var position = await positionRepository.GetByIdAsync(request.PositionId, cancellationToken)
            ?? throw new DomainValidationException("Вказана посада не знайдена.");

        var email = request.Email.Trim();
        if (await employeeRepository.ExistsByEmailAsync(email, excludeId: id, cancellationToken))
            throw new ConflictException("Інший працівник з таким Email вже існує.");

        // Працівник входить у систему за тим самим Email, тому він змінюється разом з обліковим записом.
        var user = await userRepository.GetByEmployeeIdAsync(id, cancellationToken);
        if (user != null)
        {
            if (await userRepository.ExistsByEmailAsync(email, user.Id, cancellationToken))
                throw new ConflictException("Обліковий запис із таким Email вже існує.");

            user.Email = email;
        }

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        employee.Email = email;
        employee.MaxHoursPerWeek = request.MaxHoursPerWeek;
        employee.PositionId = request.PositionId;
        employee.WorkDaysPattern = request.WorkDaysPattern;
        employee.OffDaysPattern = request.OffDaysPattern;
        employee.IsActive = request.IsActive;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(employee, position.Name, currentWeekHours: 0);
    }

    public async Task<ActionMessageResponse?> DeleteOrArchiveAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var employee = await employeeRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Працівника не знайдено.");

        var hasAssignments = await shiftAssignmentRepository.AnyForEmployeeAsync(id, cancellationToken);
        if (hasAssignments)
        {
            employee.IsActive = false;
            await unitOfWork.SaveChangesAsync(cancellationToken);

            int futureShifts = await shiftAssignmentRepository.CountForEmployeeInRangeAsync(
                id,
                DateOnly.FromDateTime(DateTime.Today),
                DateOnly.MaxValue,
                cancellationToken);

            return new ActionMessageResponse(
                Message: "Працівника переведено в архів (збережено історію змін).",
                Warning: futureShifts > 0
                    ? $"За працівником лишилися майбутні зміни ({futureShifts} шт.). Щоб знайти заміну, перебудуйте графік."
                    : null);
        }

        var user = await userRepository.GetByEmployeeIdAsync(id, cancellationToken);
        if (user?.Role == UserRoles.Admin)
            throw new ConflictException("Неможливо видалити працівника, який є адміністратором системи.");

        if (user != null)
            userRepository.Remove(user);

        employeeRepository.Remove(employee);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return null;
    }

    private static void ValidateEmployeeFields(
        string? firstName,
        string? lastName,
        string? middleName,
        string? email,
        int maxHoursPerWeek,
        int workDaysPattern,
        int offDaysPattern)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            throw new DomainValidationException("Ім'я та прізвище працівника є обов'язковими.");

        if (firstName.Trim().Length > FieldLengths.PersonName ||
            lastName.Trim().Length > FieldLengths.PersonName ||
            middleName?.Trim().Length > FieldLengths.PersonName)
        {
            throw new DomainValidationException(
                $"Ім'я, прізвище та по батькові не можуть бути довшими за {FieldLengths.PersonName} символів.");
        }

        if (string.IsNullOrWhiteSpace(email) || email.Trim().IndexOf('@') < 1 || email.Trim().Length > FieldLengths.Email)
            throw new DomainValidationException("Вкажіть коректну адресу Email.");

        if (maxHoursPerWeek <= 0 || maxHoursPerWeek > 168)
            throw new DomainValidationException("Максимальна кількість годин на тиждень має бути від 1 до 168.");

        if (workDaysPattern <= 0 || offDaysPattern <= 0)
            throw new DomainValidationException("Шаблон робочих і вихідних днів має містити додатні числа.");
    }

    private static EmployeeDto MapToDto(Employee employee, string positionName, double currentWeekHours) =>
        new(
            employee.Id,
            employee.FirstName,
            employee.LastName,
            employee.MiddleName,
            employee.Email,
            currentWeekHours,
            employee.MaxHoursPerWeek,
            employee.PositionId,
            positionName,
            employee.WorkDaysPattern,
            employee.OffDaysPattern,
            employee.IsActive,
            AccountStatuses.Of(employee.User));
}
