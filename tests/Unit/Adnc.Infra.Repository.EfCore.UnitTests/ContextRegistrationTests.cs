using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Adnc.Infra.Repository.EfCore.SqlServer.Transaction;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class ContextRegistrationTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Provider_registration_resolves_context_and_unit_of_work(bool sqlServer, bool modulith)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        if (sqlServer && modulith)
        {
            services.AddModulithEFCoreSqlServerDbContext("Server=localhost;Database=test", "Test.Migrations");
        }
        else if (sqlServer)
        {
            services.AddEfCoreSqlServerModule("Server=localhost;Database=test", typeof(SqlServerUnitOfWork).Assembly, _ => { }, _ => { });
        }
        else if (modulith)
        {
            services.AddModulithEFCoreMySqlDbContext("Server=localhost;Database=test", "Test.Migrations");
        }
        else
        {
            services.AddEfCoreMySqlModule("Server=localhost;Database=test", typeof(MySqlUnitOfWork).Assembly, _ => { }, _ => { });
        }

        services.AddSingleton<IModelConfigurationContributor, NullModelConfigurationContributor>();
        services.AddScoped(_ => new DbContextOptionsBuilder<AdncDbContext>().UseSqlite("Data Source=:memory:").Options);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AdncDbContext>());
        Assert.IsAssignableFrom<IUnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
    }

    [Fact]
    public void Single_service_context_uses_the_single_entity_info_registration()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        services.AddEfCoreSqlServerModule("Server=localhost;Database=test", typeof(SqlServerUnitOfWork).Assembly, _ => { }, _ => { });
        services.AddSingleton<IModelConfigurationContributor>(new FirstModelConfigurationContributor());
        services.AddSingleton<IModelConfigurationContributor>(new SecondModelConfigurationContributor());
        services.AddScoped(_ => new DbContextOptionsBuilder<AdncDbContext>()
            .UseSqlite("Data Source=:memory:")
            .ReplaceService<IModelCacheKeyFactory, SingleServiceModelCacheKeyFactory>()
            .Options);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<AdncDbContext>().Model;

        Assert.Null(model.FindEntityType(typeof(FirstEntity)));
        Assert.NotNull(model.FindEntityType(typeof(SecondEntity)));
    }

    [Fact]
    public void Modulith_context_applies_all_registered_entity_info_instances()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        services.AddSingleton<IModelConfigurationContributor>(new FirstModelConfigurationContributor());
        services.AddSingleton<IModelConfigurationContributor>(new SecondModelConfigurationContributor());
        services.AddModulithEFCoreSqlServerDbContext("Server=localhost;Database=test", "Test.Migrations");
        services.AddScoped(_ => new DbContextOptionsBuilder<AdncDbContext>().UseSqlite("Data Source=:memory:").Options);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<AdncDbContext>().Model;

        Assert.NotNull(model.FindEntityType(typeof(FirstEntity)));
        Assert.NotNull(model.FindEntityType(typeof(SecondEntity)));
    }

    private sealed class FirstModelConfigurationContributor : IModelConfigurationContributor
    {
        public void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<FirstEntity>();
    }

    private sealed class SecondModelConfigurationContributor : IModelConfigurationContributor
    {
        public void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<SecondEntity>();
    }

    private sealed class FirstEntity
    {
        public int Id { get; set; }
    }

    private sealed class SecondEntity
    {
        public int Id { get; set; }
    }

    public sealed class SingleServiceModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) => (context.GetType(), designTime);
    }
}
