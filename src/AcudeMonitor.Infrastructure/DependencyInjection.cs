using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AcudeMonitor.Infrastructure;
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if(string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("The 'DefaultConnection' connection string has not been configured.");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseMySQL(connectionString));

        services.AddScoped<IReservoirRepository, ReservoirRepository>();
        services.AddScoped<ISurveyRepository, SurveyRepository>();
        services.AddScoped<ISurveyReadService, SurveyReadService>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
