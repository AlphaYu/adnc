using System.Xml.Linq;

namespace Adnc.DependencyRules.TestSupport;

internal static class ProjectReferenceTestSupport
{
    public static string RepositoryRoot { get; } = FindRepositoryRoot();

    public static string[] ReadProjectReferenceNames(string projectPath)
    {
        var document = XDocument.Load(projectPath);

        return document
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Where(include => !string.IsNullOrWhiteSpace(include))
            .Select(include => Path.GetFileNameWithoutExtension(include!))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    public static string[] ReadProjectNames(string directoryPath)
        => Directory
            .EnumerateFiles(directoryPath, "Adnc.*.csproj", SearchOption.AllDirectories)
            .Select(path => Path.GetFileNameWithoutExtension(path)!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "src"))
                && Directory.Exists(Path.Combine(directory.FullName, "tests")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root could not be located.");
    }
}
