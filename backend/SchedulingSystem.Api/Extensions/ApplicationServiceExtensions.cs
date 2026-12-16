using SchedulingSystem.Application.Interfaces.Services;
using SchedulingSystem.Application.Services;

namespace SchedulingSystem.Api.Extensions;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IPositionService, PositionService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IShiftTypeService, ShiftTypeService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IScheduleValidationService, ScheduleValidationService>();
        services.AddScoped<IScheduleGeneratorService, ScheduleGeneratorService>();
        services.AddScoped<IScheduleService, ScheduleService>();
        services.AddScoped<ISchedulePublicationService, SchedulePublicationService>();
        services.AddScoped<IMyScheduleService, MyScheduleService>();
        services.AddScoped<IOpenShiftService, OpenShiftService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();

        return services;
    }
}
