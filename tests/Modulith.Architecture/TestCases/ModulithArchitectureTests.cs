using System.Xml.Linq;

namespace Adnc.Modulith.ArchitectureTests.TestCases;

public class ModulithArchitectureTests
{
    public static IEnumerable<object[]> ModuleNames =>
    [
        ["Customer"],
        ["Catalog"],
        ["Ordering"]
    ];

    public static IEnumerable<object[]> SubscriberFiles =>
        Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "src", "Demos/Modulith"), "*Subscriber.cs", SearchOption.AllDirectories)
            .Where(x => x.Contains($"{Path.DirectorySeparatorChar}Application{Path.DirectorySeparatorChar}Subscribers{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Select(x => new object[] { Path.GetRelativePath(RepositoryRoot, x), x });

    public static IEnumerable<object[]> HostControllerFiles =>
        Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "src", "Demos/Modulith", "Host", "Controllers"), "*Controller.cs", SearchOption.AllDirectories)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Select(x => new object[] { Path.GetRelativePath(RepositoryRoot, x), x });

    public static IEnumerable<object[]> FacadeFiles =>
        Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "src", "Demos/Modulith"), "*Facade.cs", SearchOption.AllDirectories)
            .Where(x => x.Contains($"{Path.DirectorySeparatorChar}Application{Path.DirectorySeparatorChar}Facades{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Select(x => new object[] { Path.GetRelativePath(RepositoryRoot, x), x });

    public static IEnumerable<object[]> AppServiceFiles =>
        Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "src", "Demos/Modulith"), "*AppService.cs", SearchOption.AllDirectories)
            .Where(x => x.Contains($"{Path.DirectorySeparatorChar}Application{Path.DirectorySeparatorChar}Services{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Select(x => new object[] { Path.GetRelativePath(RepositoryRoot, x), x });

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Application_projects_should_only_reference_allowed_projects(string moduleName)
    {
        var module = ModuleDefinition.All[moduleName];

        var actual = ReadProjectReferenceNames(module.ApplicationProjectPath);

        Assert.Equal(module.AllowedApplicationProjectReferences, actual);
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Application_contract_projects_should_not_reference_other_modules(string moduleName)
    {
        var module = ModuleDefinition.All[moduleName];

        var actual = ReadProjectReferenceNames(module.ApplicationContractsProjectPath);

        Assert.Equal(module.AllowedApplicationContractsProjectReferences, actual);
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Repository_projects_should_not_reference_other_modules(string moduleName)
    {
        var module = ModuleDefinition.All[moduleName];

        var actual = ReadProjectReferenceNames(module.RepositoryProjectPath);

        Assert.Equal(module.AllowedRepositoryProjectReferences, actual);
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Application_code_should_only_use_other_modules_via_events_or_facades(string moduleName)
    {
        var module = ModuleDefinition.All[moduleName];

        var violations = new List<string>();
        foreach (var file in Directory.EnumerateFiles(module.ApplicationDirectoryPath, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match match in NamespacePattern.Matches(lines[i]))
                {
                    var namespaceValue = match.Groups["namespace"].Value;
                    if (IsForbiddenCrossModuleNamespace(moduleName, namespaceValue))
                    {
                        var relativePath = Path.GetRelativePath(RepositoryRoot, file);
                        violations.Add($"{relativePath}:{i + 1} -> {namespaceValue}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, $"Forbidden cross-module dependencies:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Theory]
    [MemberData(nameof(SubscriberFiles))]
    public void Concrete_subscribers_should_keep_HandleAsync_as_thin_transactional_entrypoint(string relativePath, string filePath)
    {
        var source = File.ReadAllText(filePath);
        var match = ThinHandleAsyncPattern.Match(source);

        Assert.True(match.Success, $"Subscriber entrypoint should delegate directly to ExecuteInTransactionAsync: {relativePath}");
        Assert.Contains("protected override async Task HandleCoreAsync(", source, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(HostControllerFiles))]
    public void Host_controllers_should_only_depend_on_modulith_application_contracts(string relativePath, string filePath)
    {
        var violations = new List<string>();
        var lines = File.ReadAllLines(filePath);

        for (var i = 0; i < lines.Length; i++)
        {
            foreach (Match match in NamespacePattern.Matches(lines[i]))
            {
                var namespaceValue = match.Groups["namespace"].Value;
                if (IsForbiddenHostControllerNamespace(namespaceValue))
                {
                    violations.Add($"{relativePath}:{i + 1} -> {namespaceValue}");
                }
            }
        }

        Assert.True(violations.Count == 0, $"Host controllers must depend on modulith contracts only:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Theory]
    [MemberData(nameof(FacadeFiles))]
    public void Facades_should_not_publish_events_or_depend_on_subscribers_or_controllers(string relativePath, string filePath)
    {
        var source = File.ReadAllText(filePath);
        var violations = new List<string>();

        if (source.Contains("IEventPublisher", StringComparison.Ordinal))
        {
            violations.Add("IEventPublisher");
        }

        foreach (Match match in NamespacePattern.Matches(source))
        {
            var namespaceValue = match.Groups["namespace"].Value;
            if (namespaceValue.Contains(".Application.Subscribers", StringComparison.Ordinal)
                || namespaceValue.Contains(".Host.Controllers", StringComparison.Ordinal))
            {
                violations.Add(namespaceValue);
            }
        }

        Assert.True(violations.Count == 0, $"Facades should stay query-only and avoid event/subscriber/controller dependencies: {relativePath}{Environment.NewLine}{string.Join(Environment.NewLine, violations.Distinct(StringComparer.Ordinal))}");
    }

    [Theory]
    [MemberData(nameof(AppServiceFiles))]
    public void App_services_should_not_depend_on_other_modules_repository_or_entity_namespaces(string relativePath, string filePath)
    {
        var moduleName = ExtractModuleName(filePath);
        var source = File.ReadAllText(filePath);
        var violations = new List<string>();

        foreach (Match match in NamespacePattern.Matches(source))
        {
            var namespaceValue = match.Groups["namespace"].Value;
            if (IsForbiddenAppServiceNamespace(moduleName, namespaceValue))
            {
                violations.Add(namespaceValue);
            }
        }

        Assert.True(violations.Count == 0, $"App services must use other modules through contracts/facades instead of repository or entity namespaces: {relativePath}{Environment.NewLine}{string.Join(Environment.NewLine, violations.Distinct(StringComparer.Ordinal))}");
    }

    [Fact]
    public void Modulith_public_types_should_stay_within_allowed_surface_areas()
    {
        var violations = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "src", "Demos/Modulith"), "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(RepositoryRoot, file);
            var source = File.ReadAllText(file);
            if (!PublicTypePattern.IsMatch(source))
            {
                continue;
            }

            if (!AllowedPublicSurfacePatterns.Any(pattern => Regex.IsMatch(relativePath, pattern, RegexOptions.IgnoreCase)))
            {
                violations.Add(relativePath);
            }
        }

        Assert.True(violations.Count == 0, $"Public modulith types must stay within contracts, repositories, or host controllers:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void Source_should_not_use_exportedtypes_based_discovery()
    {
        var violations = Directory
            .EnumerateFiles(Path.Combine(RepositoryRoot, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Select(file => new
            {
                RelativePath = Path.GetRelativePath(RepositoryRoot, file),
                Source = File.ReadAllText(file)
            })
            .Where(x => x.Source.Contains(".ExportedTypes", StringComparison.Ordinal) || x.Source.Contains("GetExportedTypes(", StringComparison.Ordinal))
            .Select(x => x.RelativePath)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        Assert.True(violations.Length == 0, $"Use GetTypes-based discovery instead of ExportedTypes/GetExportedTypes:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void Host_source_should_not_reference_modulith_implementation_namespaces()
    {
        var violations = new List<string>();
        var hostRoot = Path.Combine(RepositoryRoot, "src", "Demos/Modulith", "Host");
        foreach (var file in Directory.EnumerateFiles(hostRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(RepositoryRoot, file);
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match match in NamespacePattern.Matches(lines[i]))
                {
                    var namespaceValue = match.Groups["namespace"].Value;
                    if (IsForbiddenHostImplementationNamespace(namespaceValue))
                    {
                        violations.Add($"{relativePath}:{i + 1} -> {namespaceValue}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, $"Host must not depend on modulith implementation namespaces:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void Migrations_should_not_create_cross_module_foreign_keys()
    {
        var violations = new List<string>();
        var migrationsRoot = Path.Combine(RepositoryRoot, "src", "Demos/Modulith", "Migrations", "Migrations");

        foreach (var file in Directory.EnumerateFiles(migrationsRoot, "*.cs", SearchOption.AllDirectories))
        {
            var fileName = Path.GetFileName(file);
            if (fileName.EndsWith(".Designer.cs", StringComparison.Ordinal)
                || fileName.Equals("AdncDbContextModelSnapshot.cs", StringComparison.Ordinal))
            {
                continue;
            }

            var source = File.ReadAllText(file);
            foreach (var tableBlock in source.Split("migrationBuilder.CreateTable(", StringSplitOptions.RemoveEmptyEntries).Skip(1))
            {
                var sourceTableMatch = Regex.Match(tableBlock, @"name:\s*""(?<name>[^""]+)""");
                var principalTableMatches = Regex.Matches(tableBlock, @"principalTable:\s*""(?<name>[^""]+)""");
                if (!sourceTableMatch.Success)
                {
                    continue;
                }

                var sourceModule = ExtractTableModule(sourceTableMatch.Groups["name"].Value);
                foreach (Match principalTableMatch in principalTableMatches)
                {
                    var principalTable = principalTableMatch.Groups["name"].Value;
                    var principalModule = ExtractTableModule(principalTable);
                    if (sourceModule != null
                        && principalModule != null
                        && !string.Equals(sourceModule, principalModule, StringComparison.Ordinal))
                    {
                        violations.Add($"{fileName}: {sourceTableMatch.Groups["name"].Value} -> {principalTable}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, $"Migrations must not create cross-module foreign keys:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    private static bool IsForbiddenCrossModuleNamespace(string currentModuleName, string namespaceValue)
    {
        if (!namespaceValue.StartsWith("Adnc.Modulith.", StringComparison.Ordinal))
        {
            return false;
        }

        var segments = namespaceValue.Split('.');
        if (segments.Length < 4)
        {
            return false;
        }

        var targetModuleName = segments[2];
        if (string.Equals(targetModuleName, currentModuleName, StringComparison.Ordinal))
        {
            return false;
        }

        if (string.Equals(segments[3], "Application", StringComparison.Ordinal))
        {
            var allowedPrefixes = new[]
            {
                $"Adnc.Modulith.{targetModuleName}.Application.Contracts.Events",
                $"Adnc.Modulith.{targetModuleName}.Application.Contracts.Facades"
            };

            return !allowedPrefixes.Any(namespaceValue.StartsWith);
        }

        return true;
    }

    private static bool IsForbiddenHostControllerNamespace(string namespaceValue)
    {
        if (!namespaceValue.StartsWith("Adnc.Modulith.", StringComparison.Ordinal))
        {
            return false;
        }

        var allowedPrefixes = new[]
        {
            "Adnc.Modulith.Customer.Application.Contracts",
            "Adnc.Modulith.Catalog.Application.Contracts",
            "Adnc.Modulith.Ordering.Application.Contracts"
        };

        return !allowedPrefixes.Any(namespaceValue.StartsWith);
    }

    private static bool IsForbiddenAppServiceNamespace(string currentModuleName, string namespaceValue)
    {
        if (!namespaceValue.StartsWith("Adnc.Modulith.", StringComparison.Ordinal))
        {
            return false;
        }

        var segments = namespaceValue.Split('.');
        if (segments.Length < 4)
        {
            return false;
        }

        var targetModuleName = segments[2];
        if (string.Equals(targetModuleName, currentModuleName, StringComparison.Ordinal))
        {
            return false;
        }

        return namespaceValue.StartsWith($"Adnc.Modulith.{targetModuleName}.Repository", StringComparison.Ordinal);
    }

    private static bool IsForbiddenHostImplementationNamespace(string namespaceValue)
        => namespaceValue.Contains(".Application.Services", StringComparison.Ordinal)
            || namespaceValue.Contains(".Application.Subscribers", StringComparison.Ordinal)
            || namespaceValue.Contains(".Application.Validators", StringComparison.Ordinal)
            || namespaceValue.Contains(".Repository", StringComparison.Ordinal);

    private static string ExtractModuleName(string filePath)
    {
        var segments = filePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var demosIndex = Array.FindIndex(segments, segment => string.Equals(segment, "Demos", StringComparison.OrdinalIgnoreCase));
        if (demosIndex >= 0
            && demosIndex + 2 < segments.Length
            && string.Equals(segments[demosIndex + 1], "Modulith", StringComparison.OrdinalIgnoreCase))
        {
            return segments[demosIndex + 2];
        }

        throw new InvalidOperationException($"Unable to determine module name from path '{filePath}'.");
    }

    private static string? ExtractTableModule(string tableName)
    {
        var match = Regex.Match(tableName, @"^mod_(customer|catalog|ordering)_", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value.ToLowerInvariant() : null;
    }

    private static IReadOnlyList<string> ReadProjectReferenceNames(string projectPath)
    {
        var document = XDocument.Load(projectPath);

        return document
            .Descendants()
            .Where(x => x.Name.LocalName == "ProjectReference")
            .Select(x => x.Attribute("Include")?.Value)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => Path.GetFileNameWithoutExtension(x!))
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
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

    private static readonly string RepositoryRoot = FindRepositoryRoot();
    private static readonly Regex NamespacePattern = new(@"(?<namespace>Adnc\.Modulith\.(Customer|Catalog|Ordering)\.[A-Za-z0-9_.]+)", RegexOptions.Compiled);
    private static readonly Regex ThinHandleAsyncPattern = new(
        @"public\s+override\s+Task\s+HandleAsync\s*\(\s*[^)]+\s+(?<arg>\w+)\s*\)\s*=>\s*ExecuteInTransactionAsync\s*\(\s*\k<arg>(?:\s*,\s*distributed:\s*(?:true|false))?\s*\)\s*;",
        RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex PublicTypePattern = new(@"^\s*public\s+(?:sealed\s+|static\s+|abstract\s+|partial\s+)*(?:class|interface|record|enum)\s+", RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly string[] AllowedPublicSurfacePatterns =
    [
        @"^src\\Demos\\Modulith\\(Customer|Catalog|Ordering)\\Application\.Contracts\\.+\.cs$",
        @"^src\\Demos\\Modulith\\Host\\Controllers\\Catalog\\ProductController\.cs$",
        @"^src\\Demos\\Modulith\\Host\\Controllers\\Customer\\CustomerController\.cs$",
        @"^src\\Demos\\Modulith\\Host\\Controllers\\Ordering\\OrderController\.cs$",
        @"^src\\Demos\\Modulith\\Migrations\\Migrations\\.+\.cs$"
    ];

    private sealed record ModuleDefinition(
        string ApplicationProjectPath,
        string ApplicationContractsProjectPath,
        string RepositoryProjectPath,
        string ApplicationDirectoryPath,
        IReadOnlyList<string> AllowedApplicationProjectReferences,
        IReadOnlyList<string> AllowedApplicationContractsProjectReferences,
        IReadOnlyList<string> AllowedRepositoryProjectReferences)
    {
        public static IReadOnlyDictionary<string, ModuleDefinition> All { get; } = new Dictionary<string, ModuleDefinition>(StringComparer.Ordinal)
        {
            ["Customer"] = Create(
                "Customer",
                ["Adnc.Modulith.Customer.Application.Contracts", "Adnc.Modulith.Customer.Repository", "Adnc.Modulith.Ordering.Application.Contracts", "Adnc.Shared.Application"],
                ["Adnc.Infra.EventBus", "Adnc.Shared.Application.Contracts"],
                ["Adnc.Infra.Repository", "Adnc.Infra.Repository.EfCore.MySql", "Adnc.Shared.Repository"]),
            ["Catalog"] = Create(
                "Catalog",
                ["Adnc.Modulith.Catalog.Application.Contracts", "Adnc.Modulith.Catalog.Repository", "Adnc.Modulith.Ordering.Application.Contracts", "Adnc.Shared.Application"],
                ["Adnc.Infra.EventBus", "Adnc.Shared.Application.Contracts"],
                ["Adnc.Infra.Repository", "Adnc.Infra.Repository.EfCore.MySql", "Adnc.Shared.Repository"]),
            ["Ordering"] = Create(
                "Ordering",
                ["Adnc.Modulith.Catalog.Application.Contracts", "Adnc.Modulith.Customer.Application.Contracts", "Adnc.Modulith.Ordering.Application.Contracts", "Adnc.Modulith.Ordering.Repository", "Adnc.Shared.Application"],
                ["Adnc.Infra.EventBus", "Adnc.Infra.Repository", "Adnc.Shared.Application.Contracts"],
                ["Adnc.Infra.Repository", "Adnc.Infra.Repository.EfCore.MySql", "Adnc.Shared.Repository"])
        };

        private static ModuleDefinition Create(
            string moduleName,
            IReadOnlyList<string> allowedApplicationProjectReferences,
            IReadOnlyList<string> allowedApplicationContractsProjectReferences,
            IReadOnlyList<string> allowedRepositoryProjectReferences)
        {
            var moduleRoot = Path.Combine(RepositoryRoot, "src", "Demos/Modulith", moduleName);
            return new ModuleDefinition(
                Path.Combine(moduleRoot, "Application", $"Adnc.Modulith.{moduleName}.Application.csproj"),
                Path.Combine(moduleRoot, "Application.Contracts", $"Adnc.Modulith.{moduleName}.Application.Contracts.csproj"),
                Path.Combine(moduleRoot, "Repository", $"Adnc.Modulith.{moduleName}.Repository.csproj"),
                Path.Combine(moduleRoot, "Application"),
                allowedApplicationProjectReferences.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                allowedApplicationContractsProjectReferences.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                allowedRepositoryProjectReferences.OrderBy(x => x, StringComparer.Ordinal).ToArray());
        }
    }
}
