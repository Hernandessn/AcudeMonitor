using AcudeMonitor.Application.Abstractions;
using AcudeMonitor.Infrastructure;
using AcudeMonitor.Infrastructure.Persistence;
using AcudeMonitor.Infrastructure.Persistence.Repositories;
using AcudeMonitor.Infrastructure.Persistence.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AcudeMonitor.Infrastructure.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_SharesDbContextWithinScope_AndNotAcrossScopes()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=127.0.0.1;Port=3306;Database=x;User=x;Password=x"
            })
            .Build();

        using var provider = new ServiceCollection()
            .AddInfrastructure(config)
            .BuildServiceProvider();

        using var scopeA = provider.CreateScope();
        using var scopeB = provider.CreateScope();

        var a1 = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
        var a2 = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
        var b = scopeB.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Same(a1, a2);
        Assert.NotSame(a1, b);

        Assert.IsType<ReservoirRepository>(
            scopeA.ServiceProvider.GetRequiredService<IReservoirRepository>());
        Assert.IsType<SurveyRepository>(
            scopeA.ServiceProvider.GetRequiredService<ISurveyRepository>());
        Assert.IsType<SurveyReadService>(
            scopeA.ServiceProvider.GetRequiredService<ISurveyReadService>());
        Assert.IsType<UnitOfWork>(
            scopeA.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    [Fact]
    public void AddInfrastructure_WithoutConnectionString_Throws()
    {
        var config = new ConfigurationBuilder().Build();

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructure(config));
    }
}