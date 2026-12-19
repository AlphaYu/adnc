using Adnc.DependencyRules.TestSupport;

namespace Adnc.Infra.DependencyRules.ArchitectureTests;

public sealed class InfraDependencyRulesTests
{
    private static readonly IReadOnlyDictionary<string, string[]> AllowedProjectReferences =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Adnc.Infra.Consul"] = ["Adnc.Infra.Core"],
            ["Adnc.Infra.Core"] = [],
            ["Adnc.Infra.EventBus"] = [],
            ["Adnc.Infra.EventBus.Cap"] = ["Adnc.Infra.Core", "Adnc.Infra.EventBus"],
            ["Adnc.Infra.Helper"] = [],
            ["Adnc.Infra.IdGenerater"] = ["Adnc.Infra.Core", "Adnc.Infra.Redis"],
            ["Adnc.Infra.Redis"] = ["Adnc.Infra.Core"],
            ["Adnc.Infra.Redis.Caching"] = ["Adnc.Infra.Core", "Adnc.Infra.Redis"],
            ["Adnc.Infra.Repository"] = [],
            ["Adnc.Infra.Repository.Dapper"] = ["Adnc.Infra.Core", "Adnc.Infra.Repository"],
            ["Adnc.Infra.Repository.EfCore"] = ["Adnc.Infra.Core", "Adnc.Infra.Repository"],
            ["Adnc.Infra.Repository.EfCore.MySql"] = ["Adnc.Infra.Repository", "Adnc.Infra.Repository.EfCore"],
            ["Adnc.Infra.Repository.EfCore.SqlServer"] = ["Adnc.Infra.Repository", "Adnc.Infra.Repository.EfCore"]
        };

    [Fact]
    public void Every_infrastructure_project_has_an_explicit_dependency_rule()
    {
        var infrastructurePath = Path.Combine(ProjectReferenceTestSupport.RepositoryRoot, "src", "Infrastructures");

        Assert.Equal(
            AllowedProjectReferences.Keys.OrderBy(name => name, StringComparer.Ordinal),
            ProjectReferenceTestSupport.ReadProjectNames(infrastructurePath));
    }

    [Theory]
    [MemberData(nameof(InfrastructureProjects))]
    public void Infrastructure_projects_only_reference_allowed_projects(string projectName)
    {
        var projectPath = FindProjectPath(projectName);
        var actual = ProjectReferenceTestSupport.ReadProjectReferenceNames(projectPath);

        Assert.Equal(AllowedProjectReferences[projectName].OrderBy(name => name, StringComparer.Ordinal), actual);
    }

    public static IEnumerable<object[]> InfrastructureProjects
        => AllowedProjectReferences.Keys
            .OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => new object[] { name });

    private static string FindProjectPath(string projectName)
    {
        var infrastructurePath = Path.Combine(ProjectReferenceTestSupport.RepositoryRoot, "src", "Infrastructures");
        var matches = Directory
            .EnumerateFiles(infrastructurePath, $"{projectName}.csproj", SearchOption.AllDirectories)
            .ToArray();

        return Assert.Single(matches);
    }
}
