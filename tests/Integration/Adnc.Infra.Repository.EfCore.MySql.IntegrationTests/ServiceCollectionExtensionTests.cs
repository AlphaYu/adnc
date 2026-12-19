using System.Reflection;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

public class ServiceCollectionExtensionTests
{
    [Fact]
    public void AddEfCoreMySqlModule_registers_module_specific_services_and_model_configuration_contributor()
    {
        var services = CreateServices();

        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlRegistrationConnectionString,
            typeof(TestModelConfigurationContributor).Assembly,
            _ => { },
            _ => { });

        using var provider = services.BuildServiceProvider();

        var modelConfigurationContributor = provider.GetRequiredService<IModelConfigurationContributor>();

        Assert.IsType<TestModelConfigurationContributor>(modelConfigurationContributor);
        Assert.Single(services, d => d.ServiceType == typeof(IModelConfigurationContributor));
        Assert.Single(services, d => d.ServiceType == typeof(AdncDbContext));
        Assert.Single(services, d => d.ServiceType == typeof(IUnitOfWork));
        Assert.Single(services, d => d.ServiceType == typeof(IEfRepository<>));
        Assert.Single(services, d => d.ServiceType == typeof(IEfBasicRepository<>));
    }

    [Fact]
    public void AddEfCoreMySqlModule_registers_null_model_configuration_contributor_when_none_exists()
    {
        var services = CreateServices();

        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlRegistrationConnectionString,
            typeof(MySqlUnitOfWork).Assembly,
            _ => { },
            _ => { });

        using var provider = services.BuildServiceProvider();

        var modelConfigurationContributor = provider.GetRequiredService<IModelConfigurationContributor>();

        Assert.IsType<NullModelConfigurationContributor>(modelConfigurationContributor);
    }

    [Fact]
    public void AddEfCoreMySqlModule_registers_unit_of_work_and_context_once_for_multiple_modules()
    {
        var services = CreateServices();

        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlRegistrationConnectionString,
            typeof(MySqlUnitOfWork).Assembly,
            _ => { },
            _ => { });

        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlRegistrationConnectionString,
            typeof(MySqlUnitOfWork).Assembly,
            _ => { },
            _ => { });

        Assert.Single(services, d => d.ServiceType == typeof(IModelConfigurationContributor));
        Assert.Single(services, d => d.ServiceType == typeof(IUnitOfWork));
        Assert.Single(services, d => d.ServiceType == typeof(AdncDbContext));
    }

    [Fact]
    public void AddModulithEFCoreMySqlDbContext_registers_services_once()
    {
        var services = CreateServices();

        services.AddModulithEFCoreMySqlDbContext(
            TestDefaults.MySqlRegistrationConnectionString,
            "Test.Migrations");

        services.AddModulithEFCoreMySqlDbContext(
            TestDefaults.MySqlRegistrationConnectionString,
            "Test.Migrations");

        Assert.Single(services, d => d.ServiceType == typeof(IUnitOfWork));
        Assert.Single(services, d => d.ServiceType == typeof(AdncDbContext));
        Assert.Single(services, d => d.ServiceType == typeof(DbContextOptions<AdncDbContext>));
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        return services;
    }
}

public sealed class TestModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(TestEfEntity).Assembly;
}

public sealed class TestEfEntity : Entity;
