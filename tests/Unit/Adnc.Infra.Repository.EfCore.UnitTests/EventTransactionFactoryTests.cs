using System.Data;
using System.Reflection;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Adnc.Infra.Repository.EfCore.SqlServer.Transaction;
using Adnc.Infra.Repository.EfCore.Transaction;
using DotNetCore.CAP;
using DotNetCore.CAP.Transport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cap_factory_failure_after_database_begin_releases_transaction(bool sqlServer)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>().UseSqlite(connection).Options);
        using var services = new ServiceCollection().BuildServiceProvider();
        var publisher = DispatchProxy.Create<ICapPublisher, PublisherProxy>();
        ((PublisherProxy)publisher).Services = services;

        Assert.Throws<InvalidOperationException>(() =>
        {
            if (sqlServer)
            {
                new SqlServerCapEventTransactionFactory(publisher).BeginTransaction(context, IsolationLevel.Serializable);
            }
            else
            {
                new MySqlCapEventTransactionFactory(publisher).BeginTransaction(context, IsolationLevel.Serializable);
            }
        });

        Assert.Null(context.Database.CurrentTransaction);
        Assert.Null(publisher.Transaction);
        using var nextTransaction = context.Database.BeginTransaction();
        nextTransaction.Rollback();
    }

    [Fact]
    public async Task MySql_cap_wrapper_can_be_reused_after_rollback_and_commit()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>().UseSqlite(connection).Options);
        var dispatcher = DispatchProxy.Create<IDispatcher, NoopDispatcherProxy>();
        using var services = new ServiceCollection().AddSingleton(dispatcher).BuildServiceProvider();
        var publisher = DispatchProxy.Create<ICapPublisher, PublisherProxy>();
        ((PublisherProxy)publisher).Services = services;
        using var unit = new MySqlUnitOfWork(context, eventTransactions: new MySqlCapEventTransactionFactory(publisher));

        unit.BeginTransaction(IsolationLevel.Serializable, distributed: true);
        Assert.NotNull(publisher.Transaction?.DbTransaction);
        await unit.RollbackAsync();
        Assert.Null(publisher.Transaction?.DbTransaction);
        Assert.Null(context.Database.CurrentTransaction);
        unit.BeginTransaction(IsolationLevel.Serializable, distributed: true);
        await unit.CommitAsync();
        Assert.Null(publisher.Transaction?.DbTransaction);
        Assert.Null(context.Database.CurrentTransaction);
    }

    private static TestDbContext CreateContext()
        => new(new DbContextOptionsBuilder<TestDbContext>().UseSqlite("Data Source=:memory:").Options);
}

public class PublisherProxy : DispatchProxy
{
    public IServiceProvider Services { get; set; } = default!;
    private ICapTransaction? _transaction;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
    {
        "get_ServiceProvider" => Services,
        "get_Transaction" => _transaction,
        "set_Transaction" => SetTransaction((ICapTransaction?)args![0]),
        _ => throw new NotSupportedException(targetMethod?.Name)
    };

    private object? SetTransaction(ICapTransaction? value)
    {
        _transaction = value;
        return null;
    }
}

public class NoopDispatcherProxy : DispatchProxy
{
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        => throw new InvalidOperationException($"Unexpected dispatcher call: {targetMethod?.Name}");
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
