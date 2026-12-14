namespace Adnc.Modulith.AcceptanceTests;

public sealed class ModulithHostFixture : IAsyncLifetime
{
    private readonly StringBuilder _output = new();
    private Process? _process;
    private int _port;

    public HttpClient Client { get; private set; } = default!;

    public async Task InitializeAsync()
    {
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

    public async Task DisposeAsync()
    {
        Client.Dispose();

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
        }
    }

    public string GetOutput() => _output.ToString();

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

            if (GetOutput().Contains("Now listening on:", StringComparison.Ordinal))
            {
                await Task.Delay(1000);
                return;
            }

            try
            {
                using var response = await Client.GetAsync("/");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException($"Timed out waiting for modulith host to start.{Environment.NewLine}{GetOutput()}");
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

    private static string GetHostDllPath()
    {
        var repositoryRoot = FindRepositoryRoot();
        var hostDllPath = Path.Combine(repositoryRoot, "src", "ModulithDemo", "Host", "bin", "Debug", "net10.0", "Adnc.Modulith.Host.dll");
        if (!File.Exists(hostDllPath))
        {
            throw new FileNotFoundException($"Modulith host dll was not found at '{hostDllPath}'. Build the solution before running acceptance tests.");
        }

        return hostDllPath;
    }
}
