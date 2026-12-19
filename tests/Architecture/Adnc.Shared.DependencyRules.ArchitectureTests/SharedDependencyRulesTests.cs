using Adnc.DependencyRules.TestSupport;

namespace Adnc.Shared.DependencyRules.ArchitectureTests;

public sealed class SharedDependencyRulesTests
{
    private static readonly IReadOnlyDictionary<string, string[]> AllowedProjectReferences =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Adnc.Shared"] = [],
            ["Adnc.Shared.Application"] =
            [
                "Adnc.Infra.Consul",
                "Adnc.Infra.Core",
                "Adnc.Infra.EventBus",
                "Adnc.Infra.EventBus.Cap",
                "Adnc.Infra.IdGenerater",
                "Adnc.Infra.Redis.Caching",
                "Adnc.Infra.Repository.Dapper",
                "Adnc.Infra.Repository.EfCore",
                "Adnc.Infra.Repository.EfCore.MySql",
                "Adnc.Shared",
                "Adnc.Shared.Application.Contracts",
                "Adnc.Shared.Remote",
                "Adnc.Shared.Repository"
            ],
            ["Adnc.Shared.Application.Contracts"] = ["Adnc.Infra.Core"],
            ["Adnc.Shared.Domain"] = ["Adnc.Shared"],
            ["Adnc.Shared.Remote"] = ["Adnc.Infra.Core", "Adnc.Infra.Helper", "Adnc.Shared"],
            ["Adnc.Shared.Repository"] = ["Adnc.Infra.Repository"],
            ["Adnc.Shared.WebApi"] =
            [
                "Adnc.Infra.Consul",
                "Adnc.Infra.Redis.Caching",
                "Adnc.Shared",
                "Adnc.Shared.Application.Contracts",
                "Adnc.Shared.Remote"
            ]
        };

    [Fact]
    public void Every_shared_project_has_an_explicit_dependency_rule()
    {
        var sharedPath = Path.Combine(ProjectReferenceTestSupport.RepositoryRoot, "src", "ServiceShared");

        Assert.Equal(
            AllowedProjectReferences.Keys.OrderBy(name => name, StringComparer.Ordinal),
            ProjectReferenceTestSupport.ReadProjectNames(sharedPath));
    }

    [Theory]
    [MemberData(nameof(SharedProjects))]
    public void Shared_projects_only_reference_allowed_projects(string projectName)
    {
        var projectPath = FindProjectPath(projectName);
        var actual = ProjectReferenceTestSupport.ReadProjectReferenceNames(projectPath);

        Assert.Equal(AllowedProjectReferences[projectName].OrderBy(name => name, StringComparer.Ordinal), actual);
    }

    public static IEnumerable<object[]> SharedProjects
        => AllowedProjectReferences.Keys
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => new object[] { name });

    private static string FindProjectPath(string projectName)
    {
        var sharedPath = Path.Combine(ProjectReferenceTestSupport.RepositoryRoot, "src", "ServiceShared");
        var matches = Directory
            .EnumerateFiles(sharedPath, $"{projectName}.csproj", SearchOption.AllDirectories)
            .ToArray();

        return Assert.Single(matches);
    }
}
