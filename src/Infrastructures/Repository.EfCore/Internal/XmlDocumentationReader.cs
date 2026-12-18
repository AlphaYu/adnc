using System.Collections.Concurrent;
using System.Reflection;
using System.Xml;

namespace Adnc.Infra.Repository.EfCore.Internal;

internal static class XmlDocumentationReader
{
    private static readonly ConcurrentDictionary<Assembly, XmlDocument> XmlDocumentCache = new();

    internal static string GetSummary(Type? type)
    {
        var summaryElement = type is null
            ? null
            : GetDocumentation(type)?.SelectSingleNode("summary");
        return summaryElement?.InnerText.Trim() ?? string.Empty;
    }

    internal static string GetSummary(MemberInfo? memberInfo)
    {
        var summaryElement = memberInfo is null
            ? null
            : GetDocumentation(memberInfo)?.SelectSingleNode("summary");
        return summaryElement?.InnerText.Trim() ?? string.Empty;
    }

    private static XmlElement? GetDocumentation(Type type)
        => XmlFromName(type, 'T', "");

    private static XmlElement? GetDocumentation(MemberInfo memberInfo)
    {
        if (memberInfo.DeclaringType is null)
        {
            return default;
        }

        return XmlFromName(
            memberInfo.DeclaringType,
            memberInfo.MemberType.ToString()[0],
            memberInfo.Name);
    }

    private static XmlElement? XmlFromName(Type type, char prefix, string name)
    {
        var fullName = string.IsNullOrEmpty(name)
            ? $"{prefix}:{type.FullName}"
            : $"{prefix}:{type.FullName}.{name}";

        var xmlDocument = XmlFromAssembly(type.Assembly);
        return xmlDocument?["doc"]?["members"]?
            .SelectSingleNode($"member[@name='{fullName}']") as XmlElement;
    }

    private static XmlDocument? XmlFromAssembly(Assembly assembly)
    {
        var assemblyName = assembly.GetName().Name;
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            return default;
        }

        try
        {
            return XmlDocumentCache.GetOrAdd(assembly, XmlFromAssemblyNonCached);
        }
        catch (FileNotFoundException)
        {
            return default;
        }
        catch (DirectoryNotFoundException)
        {
            return default;
        }
    }

    private static XmlDocument XmlFromAssemblyNonCached(Assembly assembly)
    {
        if (string.IsNullOrWhiteSpace(assembly.Location))
        {
            throw new FileNotFoundException("Assembly location is not available.");
        }

        var xmlPath = Path.ChangeExtension(assembly.Location, ".xml");
        try
        {
            using var streamReader = new StreamReader(xmlPath);
            var xmlDocument = new XmlDocument();
            xmlDocument.Load(streamReader);
            return xmlDocument;
        }
        catch (FileNotFoundException exception)
        {
            throw new FileNotFoundException("XML documentation not present (make sure it is turned on in project properties when building)", exception);
        }
    }
}
