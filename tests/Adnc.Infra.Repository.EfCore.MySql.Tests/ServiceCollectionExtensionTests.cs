using System.Reflection;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Adnc.Infra.Repository.Interceptor.Castle;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.MySql.Tests;

public class ServiceCollectionExtensionTests
{
    [Fact]
    public void AddEfCoreMySqlModule_registers_module_specific_services_and_entity_info()
    {
        var services = CreateServices();

        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlRegistrationConnectionString,
            typeof(TestEntityInfo).Assembly,
            _ => { },
            _ => { });

        using var provider = services.BuildServiceProvider();

        var entityInfo = provider.GetRequiredService<IModelConfigurationContributor>();

        Assert.IsType<TestEntityInfo>(entityInfo);
        Assert.Single(services, d => d.ServiceType == typeof(IModelConfigurationContributor));
        Assert.Single(services, d => d.ServiceType == typeof(AdncDbContext));
        Assert.Single(services, d => d.ServiceType == typeof(IUnitOfWork));
        Assert.Single(services, d => d.ServiceType == typeof(IEfRepository<>));
        Assert.Single(services, d => d.ServiceType == typeof(IEfBasicRepository<>));
    }

    [Fact]
    public void AddEfCoreMySqlModule_registers_null_entity_info_when_no_entity_info_exists()
    {
        var services = CreateServices();

        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlRegistrationConnectionString,
            typeof(MySqlUnitOfWork).Assembly,
            _ => { },
            _ => { });

        using var provider = services.BuildServiceProvider();

        var entityInfo = provider.GetRequiredService<IModelConfigurationContributor>();

        Assert.IsType<NullEntityInfo>(entityInfo);
    }

    [Fact]
    public void AddEfCoreMySqlModule_adds_uow_infrastructure_once_for_multiple_modules()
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
        Assert.Single(services, d => d.ServiceType == typeof(UowInterceptor));
        Assert.Single(services, d => d.ServiceType == typeof(UowAsyncInterceptor));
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
        Assert.Single(services, d => d.ServiceType == typeof(UowInterceptor));
        Assert.Single(services, d => d.ServiceType == typeof(UowAsyncInterceptor));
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

public sealed class TestEntityInfo : AbstractEntityInfo
{
    protected override Assembly GetEntityAssembly() => typeof(TestEfEntity).Assembly;
}

public sealed class TestEfEntity : EfEntity;
