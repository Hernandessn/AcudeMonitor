
using AcudeMonitor.Application.Behaviors;
using AcudeMonitor.Application.Reservoirs.Commands.CreateReservoir;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AcudeMonitor.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        var assembly = typeof(CreateReservoirCommandHandler).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
        });

        // Registrar automaticamente os validadores do assembly
        services.AddValidatorsFromAssembly(assembly);

        // Registrar o comportamento de validação no pipeline
        services.AddTransient(
            typeof(IPipelineBehavior<,>),
            typeof(ValidationBehavior<,>));

        services.AddSingleton<TimeProvider>(TimeProvider.System);

        return services;
    }
}
