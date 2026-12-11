using System.Data;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Adnc.Infra.Repository.EfCore.SqlServer.Transaction;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.Tests;

public sealed class EventTransactionFactoryTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Provider_registration_selects_its_factory_and_reports_missing_cap(bool sqlServer, bool modulith)
    {
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        if (sqlServer)
        {
            if (modulith)
            {
                services.AddModulithEFCoreSqlServerDbContext("Server=localhost;Database=test", "Test.Migrations");
            }
            else
            {
                services.AddEfCoreSqlServerModule("Server=localhost;Database=test", typeof(SqlServerUnitOfWork).Assembly, _ => { }, _ => { });
            }
        }
        else if (modulith)
        {
            services.AddModulithEFCoreMySqlDbContext("Server=localhost;Database=test", "Test.Migrations");
        }
        else
        {
            services.AddEfCoreMySqlModule("Server=localhost;Database=test", typeof(MySqlUnitOfWork).Assembly, _ => { }, _ => { });
        }

        using var context = CreateContext();
        services.AddSingleton<AdncDbContext>(context);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        if (sqlServer)
        {
            Assert.IsType<SqlServerUnitOfWork>(unit);
            Assert.IsType<SqlServerCapEventTransactionFactory>(scope.ServiceProvider.GetRequiredService<IEventTransactionFactory<SqlServerUnitOfWork>>());
        }
        else
        {
            Assert.IsType<MySqlUnitOfWork>(unit);
            Assert.IsType<MySqlCapEventTransactionFactory>(scope.ServiceProvider.GetRequiredService<IEventTransactionFactory<MySqlUnitOfWork>>());
        }

        var error = Assert.Throws<InvalidOperationException>(() => unit.BeginTransaction(distributed: true));
        Assert.Contains("CAP publisher is not configured", error.Message);
        Assert.Null(context.Database.CurrentTransaction);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Custom_factory_receives_context_and_isolation_level(bool sqlServer)
    {
        using var context = CreateContext();
        using var transaction = new TestDbContextTransaction();
        if (sqlServer)
        {
            var factory = new RecordingFactory<SqlServerUnitOfWork>(transaction);
            using var unit = new SqlServerUnitOfWork(context, eventTransactions: factory);
            unit.BeginTransaction(IsolationLevel.Serializable, distributed: true);
            Assert.Same(context, factory.Context);
            Assert.Equal(IsolationLevel.Serializable, factory.IsolationLevel);
            unit.Commit();
        }
        else
        {
            var factory = new RecordingFactory<MySqlUnitOfWork>(transaction);
            using var unit = new MySqlUnitOfWork(context, eventTransactions: factory);
            unit.BeginTransaction(IsolationLevel.Serializable, distributed: true);
            Assert.Same(context, factory.Context);
            Assert.Equal(IsolationLevel.Serializable, factory.IsolationLevel);
            unit.Commit();
        }

        Assert.Equal(1, transaction.CommitCount);
    }

    [Fact]
    public void Provider_specific_factories_coexist_and_custom_registration_is_preserved()
    {
        var services = new ServiceCollection();
        using var transaction = new TestDbContextTransaction();
        var mysqlFactory = new RecordingFactory<MySqlUnitOfWork>(transaction);
        services.AddSingleton<IEventTransactionFactory<MySqlUnitOfWork>>(mysqlFactory);
        services.AddModulithEFCoreMySqlDbContext("Server=localhost;Database=test", "Test.Migrations");
        services.AddModulithEFCoreSqlServerDbContext("Server=localhost;Database=test", "Test.Migrations");
        using var context = CreateContext();
        services.AddSingleton<AdncDbContext>(context);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.Same(mysqlFactory, scope.ServiceProvider.GetRequiredService<IEventTransactionFactory<MySqlUnitOfWork>>());
        Assert.IsType<SqlServerCapEventTransactionFactory>(scope.ServiceProvider.GetRequiredService<IEventTransactionFactory<SqlServerUnitOfWork>>());
        var unit = Assert.IsType<MySqlUnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        unit.BeginTransaction(distributed: true);
        Assert.Same(context, mysqlFactory.Context);
    }

    private static TestDbContext CreateContext()
        => new(new DbContextOptionsBuilder<TestDbContext>().UseSqlite("Data Source=:memory:").Options);
}

internal sealed class RecordingFactory<TUnitOfWork>(IDbContextTransaction transaction) : IEventTransactionFactory<TUnitOfWork>
{
    public AdncDbContext? Context { get; private set; }

    public IsolationLevel IsolationLevel { get; private set; }

    public IDbContextTransaction BeginTransaction(AdncDbContext context, IsolationLevel isolationLevel)
    {
        Context = context;
        IsolationLevel = isolationLevel;
        return transaction;
    }
}
