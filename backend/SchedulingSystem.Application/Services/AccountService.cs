using SchedulingSystem.Application.DTOs.Auth;
using SchedulingSystem.Application.DTOs.Common;
using SchedulingSystem.Application.Interfaces.Persistence;
using SchedulingSystem.Application.Interfaces.Security;
using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Domain.Constants;
using SchedulingSystem.Domain.Entities;
using SchedulingSystem.Domain.Exceptions;

namespace SchedulingSystem.Application.Services;

public class AccountService(
    IUserRepository userRepository,
    IEmployeeRepository employeeRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork) : IAccountService
{
    public async Task<AccountCredentialsDto> GrantAccessAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
    {
        var employee = await employeeRepository.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException("Працівника не знайдено.");

        if (!employee.IsActive)
            throw new DomainValidationException("Працівник перебуває в архіві. Спершу зробіть його активним.");

        var user = await userRepository.GetByEmployeeIdAsync(employeeId, cancellationToken);
        EnsureNotAdmin(user);

        if (await userRepository.ExistsByEmailAsync(employee.Email, user?.Id, cancellationToken))
            throw new ConflictException("Обліковий запис із таким Email вже існує.");

        var password = passwordHasher.GenerateTemporaryPassword();
        var passwordHash = passwordHasher.Hash(password);

        if (user == null)
        {
            userRepository.Add(new User
            {
                Email = employee.Email,
                PasswordHash = passwordHash,
                Role = UserRoles.Employee,
                MustChangePassword = true,
                EmployeeId = employee.Id
            });
        }
        else
        {
            user.Email = employee.Email;
            user.IsActive = true;
            user.SetPassword(passwordHash, mustChange: true);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AccountCredentialsDto(employee.Email, password);
    }

    public async Task<ActionMessageResponse> RevokeAccessAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmployeeIdAsync(employeeId, cancellationToken)
            ?? throw new NotFoundException("Працівник не має облікового запису.");
        EnsureNotAdmin(user);

        user.IsActive = false;
        user.TokenVersion++;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ActionMessageResponse("Доступ до системи закрито.");
    }

    public async Task<bool> EnsureInitialAdminAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (await userRepository.AnyAdminAsync(cancellationToken))
            return false;

        PasswordPolicy.EnsureValid(password);

        userRepository.Add(new User
        {
            Email = email.Trim(),
            PasswordHash = passwordHasher.Hash(password),
            Role = UserRoles.Admin,
            MustChangePassword = true
        });

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static void EnsureNotAdmin(User? user)
    {
        if (user?.Role == UserRoles.Admin)
            throw new ConflictException("Це обліковий запис адміністратора: змініть його пароль у меню профілю.");
    }
}
