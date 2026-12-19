using System.Reflection;
using Adnc.Infra.Repository;
using Adnc.Shared;
using Adnc.Shared.Application.Registrar;
using DotNetCore.CAP;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Adnc.Shared.WebApi.UnitTests;

public sealed class AddCapEventBusTests
{
    [Theory]
    [InlineData(DbTypes.MYSQL, "Mysql:ConnectionString", "mysql-connection")]
    [InlineData(DbTypes.SQLSERVER, "SqlServer:ConnectionString", "sqlserver-connection")]
    public void AddCapEventBus_uses_connection_string_for_selected_provider(DbTypes dbType, string expectedKey, string expectedConnectionString)
    {
        var previousEnvironment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Mysql:ConnectionString"] = "mysql-connection",
                    ["SqlServer:ConnectionString"] = "sqlserver-connection",
                    ["RabbitMq:HostName"] = "localhost",
                    ["RabbitMq:Port"] = "5672",
                    ["RabbitMq:VirtualHost"] = "/",
                    ["RabbitMq:UserName"] = "guest",
                    ["RabbitMq:Password"] = "guest"
                })
                .Build();
            var services = new ServiceCollection();
            services.AddLogging();
            var registrar = new TestAppRegistrar(services, new TestServiceInfo(), configuration);

            registrar.RegisterCap(dbType);
            using var provider = services.BuildServiceProvider();
            _ = provider.GetRequiredService<IOptions<CapOptions>>().Value;

            Assert.Equal(expectedKey, registrar.ConnectionStringKey);
            Assert.Equal(expectedConnectionString, registrar.ConnectionString);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", previousEnvironment);
        }
    }

    [Fact]
    public void AddCapEventBus_rejects_unsupported_provider()
    {
        var configuration = new ConfigurationBuilder().Build();
        var registrar = new TestAppRegistrar(new ServiceCollection(), new TestServiceInfo(), configuration);

        Assert.Throws<NotSupportedException>(() => registrar.RegisterCap(DbTypes.ORACLE));
    }

    private sealed class TestAppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration)
        : AbstractAppRegistrar(services, serviceInfo, configuration)
    {
        protected override Assembly ApplicationLayerAssembly => typeof(AddCapEventBusTests).Assembly;

        protected override Assembly RepositoryLayerAssembly => typeof(AddCapEventBusTests).Assembly;

        public string? ConnectionStringKey { get; private set; }

        public string? ConnectionString { get; private set; }

        public override void AddApplication()
        {
        }

        public void RegisterCap(DbTypes dbType)
            => AddCapEventBus(dbType, [typeof(TestSubscriber)]);

        protected override void SetCapMySqlInfo(CapOptions capOptions, string connectionString)
        {
            ConnectionStringKey = "Mysql:ConnectionString";
            ConnectionString = connectionString;
        }

        protected override void SetCapSqlServerInfo(CapOptions capOptions, string connectionString)
        {
            ConnectionStringKey = "SqlServer:ConnectionString";
            ConnectionString = connectionString;
        }

    }

    private sealed class TestSubscriber
    {
    }

    private sealed class TestServiceInfo : IServiceInfo
    {
        public string Id => "test";

        public string ServiceName => "test";

        public string CorsPolicy { get; set; } = string.Empty;

        public string ShortName => "test";

        public string RelativeRootPath => "test";

        public string Version => "1.0.0";

        public string Description => string.Empty;

        public Assembly StartAssembly => typeof(AddCapEventBusTests).Assembly;
    }
}
