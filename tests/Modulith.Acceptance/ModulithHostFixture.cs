using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Modulith.Catalog.Repository;
using Adnc.Modulith.Customer.Repository;
using Adnc.Modulith.Ordering.Repository;
using DotNetCore.CAP;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace Adnc.Modulith.AcceptanceTests;

public sealed class ModulithHostFixture : IAsyncLifetime
{
    public const string TestConnectionStringEnvironmentVariable = "ADNC_MODULITH_TEST_CONNECTION_STRING";

    private const string TestDatabasePrefix = "adnc_modulith_test_";
    private readonly StringBuilder _output = new();
    private Process? _process;
    private IHost? _publisherHost;
    private string _connectionString = string.Empty;
    private string? _testDatabaseName;
    private bool _useTestDatabase;
    private int _port;

    public HttpClient Client { get; private set; } = default!;
    public string ConnectionString => _connectionString;

    public async Task InitializeAsync()
    {
        try
        {
            var configuredConnectionString = Environment.GetEnvironmentVariable(TestConnectionStringEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(configuredConnectionString))
            {
                return;
            }

            await CreateTestDatabaseAsync(configuredConnectionString);
            await StartPublisherHostAsync();
            await StartHostAsync();
        }
        catch
        {
            await StopHostAsync();
            if (_publisherHost is not null)
            {
                await _publisherHost.StopAsync();
                _publisherHost.Dispose();
                _publisherHost = null;
            }

            await DropTestDatabaseAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        await StopHostAsync();

        if (_publisherHost is not null)
        {
            await _publisherHost.StopAsync();
            _publisherHost.Dispose();
            _publisherHost = null;
        }

        await DropTestDatabaseAsync();
    }

    public string GetOutput() => _output.ToString();

    public async Task StartHostAsync()
    {
        if (_process is { HasExited: false })
        {
            throw new InvalidOperationException("The Modulith host is already running.");
        }

        _port = GetFreeTcpPort();
        var hostDllPath = GetHostDllPath();
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"\"{hostDllPath}\" --urls http://127.0.0.1:{_port}",
            WorkingDirectory = Path.GetDirectoryName(hostDllPath)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        if (_useTestDatabase)
        {
            startInfo.Environment["Mysql__ConnectionString"] = _connectionString;
        }

        _process = new Process { StartInfo = startInfo };
        _process.OutputDataReceived += (_, args) => AppendOutput(args.Data);
        _process.ErrorDataReceived += (_, args) => AppendOutput(args.Data);

        if (!_process.Start())
        {
            throw new InvalidOperationException("Failed to start modulith host process.");
        }

        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        Client = new HttpClient
        {
            BaseAddress = new Uri($"http://127.0.0.1:{_port}")
        };

        await WaitForHostReadyAsync();
    }

    public async Task StopHostAsync()
    {
        Client?.Dispose();

        if (_process is null)
        {
            return;
        }

        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
        }
        finally
        {
            await _process.WaitForExitAsync();
            _process.Dispose();
            _process = null;
        }
    }

    public Task<MySqlRowLock> LockProductRowAsync(long productId)
        => LockRowAsync("mod_catalog_product", productId);

    public Task<MySqlRowLock> LockCustomerRowAsync(long customerId)
        => LockRowAsync("mod_customer_customer", customerId);

    private async Task<MySqlRowLock> LockRowAsync(string tableName, long id)
    {
        var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        var transaction = await connection.BeginTransactionAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"SELECT id FROM `{tableName}` WHERE id = @id FOR UPDATE";
            command.Parameters.AddWithValue("@id", id);

            if (await command.ExecuteScalarAsync() is null)
            {
                throw new InvalidOperationException($"Row {id} does not exist in table '{tableName}' in the Modulith test database.");
            }

            return new MySqlRowLock(connection, transaction);
        }
        catch
        {
            await transaction.RollbackAsync();
            await transaction.DisposeAsync();
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task WaitForDatabaseLockWaitAsync(TimeSpan timeout)
    {
        var startedAt = DateTime.UtcNow;
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        while (DateTime.UtcNow - startedAt < timeout)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT COUNT(*)
                FROM information_schema.innodb_trx
                WHERE trx_state = 'LOCK WAIT'
                  AND trx_mysql_thread_id <> CONNECTION_ID()
                """;

            if (Convert.ToInt64(await command.ExecuteScalarAsync()) > 0)
            {
                return;
            }

            if (_process is { HasExited: true })
            {
                throw new InvalidOperationException($"Modulith host exited before reaching the database lock wait.{Environment.NewLine}{GetOutput()}");
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"No MySQL lock wait was observed.{Environment.NewLine}{GetOutput()}");
    }

    public async Task<long> ExecuteScalarAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    public async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    public async Task WaitForOperationLogAsync(string logName, long inputId, bool succeed, TimeSpan timeout)
    {
        var builder = new MySqlConnectionStringBuilder(_connectionString)
        {
            Database = "adnc_syslog"
        };
        await using var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        var startedAt = DateTime.UtcNow;
        while (DateTime.UtcNow - startedAt < timeout)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT COUNT(*)
                FROM operation_log
                WHERE LogName = @logName
                  AND Succeed = @succeed
                  AND Message LIKE @inputIdPattern
                """;
            command.Parameters.AddWithValue("@logName", logName);
            command.Parameters.AddWithValue("@succeed", succeed);
            command.Parameters.AddWithValue("@inputIdPattern", $"%{inputId}%");

            if (Convert.ToInt64(await command.ExecuteScalarAsync()) > 0)
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Operation log '{logName}' with success state '{succeed}' was not persisted.");
    }

    public async Task WaitForSuccessfulDeliveriesAsync<TEvent>(long eventId, int expectedCount, TimeSpan timeout)
        where TEvent : class
    {
        var startedAt = DateTime.UtcNow;
        var eventIdPattern = $"%{eventId}%";

        while (DateTime.UtcNow - startedAt < timeout)
        {
            var count = await ExecuteScalarAsync(
                """
                SELECT COUNT(*)
                FROM `cap.received`
                WHERE `Name` = @eventName
                  AND `Content` LIKE @eventIdPattern
                  AND `StatusName` = 'Succeeded'
                """,
                ("@eventName", typeof(TEvent).Name),
                ("@eventIdPattern", eventIdPattern));

            if (count >= expectedCount)
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"CAP did not successfully deliver {expectedCount} copies of event {eventId}.{Environment.NewLine}{GetOutput()}");
    }

    public async Task PublishTwiceAsync<TEvent>(TEvent eventDto)
        where TEvent : class
    {
        var publisherHost = _publisherHost
            ?? throw new InvalidOperationException("CAP publishing is only enabled for the dedicated Modulith test database.");
        var publisher = publisherHost.Services.GetRequiredService<ICapPublisher>();
        var eventName = typeof(TEvent).Name;

        await publisher.PublishAsync(eventName, eventDto);
        await publisher.PublishAsync(eventName, eventDto);
    }

    private async Task CreateTestDatabaseAsync(string configuredConnectionString)
    {
        var builder = new MySqlConnectionStringBuilder(configuredConnectionString);
        if (!builder.Database.StartsWith("adnc_modulith_test", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Modulith integration tests require a dedicated adnc_modulith_test database connection.");
        }

        builder.Database = $"{TestDatabasePrefix}{Guid.NewGuid():N}";
        _connectionString = builder.ConnectionString;
        _testDatabaseName = builder.Database;
        _useTestDatabase = true;

        var serverBuilder = new MySqlConnectionStringBuilder(_connectionString)
        {
            Database = "mysql"
        };

        try
        {
            await using (var connection = new MySqlConnection(serverBuilder.ConnectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = $"CREATE DATABASE `{_testDatabaseName}` CHARACTER SET utf8mb4";
                await command.ExecuteNonQueryAsync();
            }

            var options = new DbContextOptionsBuilder<AdncDbContext>()
                .UseMySql(
                    _connectionString,
                    ServerVersion.AutoDetect(_connectionString),
                    mysql => mysql.MigrationsAssembly("Adnc.Modulith.Migrations"))
                .Options;
            var entityInfos = new IModelConfigurationContributor[]
            {
                new Adnc.Modulith.Customer.Repository.ModelConfigurationContributor(),
                new Adnc.Modulith.Catalog.Repository.ModelConfigurationContributor(),
                new Adnc.Modulith.Ordering.Repository.ModelConfigurationContributor()
            };
            await using var dbContext = new AdncDbContext(
                options,
                entityInfos,
                new Operater { Id = 1, Account = "modulith-test", Name = "Modulith Test" });
            await dbContext.Database.MigrateAsync();
        }
        catch
        {
            await DropTestDatabaseAsync();
            throw;
        }
    }

    private async Task StartPublisherHostAsync()
    {
        var rabbitMq = ReadRabbitMqSettings();
        _publisherHost = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureServices(services =>
            {
                services.AddCap(options =>
                {
                    options.UseMySql(mysql =>
                    {
                        mysql.ConnectionString = _connectionString;
                        mysql.TableNamePrefix = "cap";
                    });
                    options.UseRabbitMQ(rabbit =>
                    {
                        rabbit.HostName = rabbitMq.HostName;
                        rabbit.Port = rabbitMq.Port;
                        rabbit.VirtualHost = rabbitMq.VirtualHost;
                        rabbit.UserName = rabbitMq.UserName;
                        rabbit.Password = rabbitMq.Password;
                    });
                    options.DefaultGroupName = "cap.modulith.test-publisher";
                    var hostAssemblyPath = Path.Combine(AppContext.BaseDirectory, "Adnc.Modulith.Host.dll");
                    options.Version = System.Reflection.AssemblyName.GetAssemblyName(hostAssemblyPath).Version?.ToString()
                        ?? throw new InvalidOperationException("Could not determine the Modulith host assembly version.");
                });
            })
            .Build();

        await _publisherHost.StartAsync();
    }

    private async Task WaitForHostReadyAsync()
    {
        var timeout = TimeSpan.FromSeconds(240);
        var startedAt = DateTime.UtcNow;

        while (DateTime.UtcNow - startedAt < timeout)
        {
            if (_process is { HasExited: true })
            {
                throw new InvalidOperationException($"Modulith host exited during startup.{Environment.NewLine}{GetOutput()}");
            }

            try
            {
                using var response = await Client.GetAsync("/");
                if ((int)response.StatusCode < 500)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }

            await Task.Delay(250);
        }

        throw new TimeoutException($"Timed out waiting for Modulith host to start.{Environment.NewLine}{GetOutput()}");
    }

    private async Task DropTestDatabaseAsync()
    {
        if (_testDatabaseName is null)
        {
            return;
        }

        var serverBuilder = new MySqlConnectionStringBuilder(_connectionString)
        {
            Database = "mysql"
        };
        await using var connection = new MySqlConnection(serverBuilder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS `{_testDatabaseName}`";
        await command.ExecuteNonQueryAsync();
        _testDatabaseName = null;
    }

    private static RabbitMqSettings ReadRabbitMqSettings()
    {
        using var settings = JsonDocument.Parse(File.ReadAllText(GetHostSettingsPath()));
        var rabbitMq = settings.RootElement.GetProperty("RabbitMq");
        return new RabbitMqSettings(
            rabbitMq.GetProperty("HostName").GetString()!,
            int.Parse(rabbitMq.GetProperty("Port").GetString()!, System.Globalization.CultureInfo.InvariantCulture),
            rabbitMq.GetProperty("VirtualHost").GetString()!,
            rabbitMq.GetProperty("UserName").GetString()!,
            rabbitMq.GetProperty("Password").GetString()!);
    }

    private void AppendOutput(string? data)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            return;
        }

        lock (_output)
        {
            _output.AppendLine(data);
            if (_output.Length > 64_000)
            {
                _output.Remove(0, _output.Length - 32_000);
            }
        }
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var srcPath = Path.Combine(directory.FullName, "src");
            var testsPath = Path.Combine(directory.FullName, "tests");
            if (Directory.Exists(srcPath) && Directory.Exists(testsPath))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root could not be located.");
    }

    private static string GetHostSettingsPath()
        => Path.Combine(FindRepositoryRoot(), "src", "Demos/Modulith", "Host", "appsettings.Development.json");

    private static string GetHostDllPath()
    {
        var hostDllPath = Path.Combine(FindRepositoryRoot(), "src", "Demos/Modulith", "Host", "bin", "Debug", "net10.0", "Adnc.Modulith.Host.dll");
        if (!File.Exists(hostDllPath))
        {
            throw new FileNotFoundException($"Modulith host dll was not found at '{hostDllPath}'. Build the solution before running acceptance tests.");
        }

        return hostDllPath;
    }

    private sealed record RabbitMqSettings(string HostName, int Port, string VirtualHost, string UserName, string Password);
}

public sealed class MySqlRowLock(MySqlConnection connection, MySqlTransaction transaction) : IAsyncDisposable
{
    private MySqlConnection? _connection = connection;
    private MySqlTransaction? _transaction = transaction;

    public async Task ReleaseAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }

    public ValueTask DisposeAsync() => new(ReleaseAsync());
}

public sealed class ModulithMySqlFactAttribute : FactAttribute
{
    public ModulithMySqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ModulithHostFixture.TestConnectionStringEnvironmentVariable)))
        {
            Skip = $"Set {ModulithHostFixture.TestConnectionStringEnvironmentVariable} to run Modulith MySQL integration tests.";
        }
    }
}
