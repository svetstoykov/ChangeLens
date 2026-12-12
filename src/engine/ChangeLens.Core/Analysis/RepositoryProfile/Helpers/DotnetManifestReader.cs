using System.Xml;
using System.Xml.Linq;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared facts from .NET project, solution, and SDK manifests.
/// </summary>
internal static class DotnetManifestReader
{
    /// <summary>
    ///     Reads one .NET manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var fileName = RepositoryManifestPathRules.FileName(path);
        if (fileName.Equals(RepositoryProfileConstants.DotnetGlobalJsonFileName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var isProject = fileName.EndsWith(RepositoryProfileConstants.CSharpProjectExtension, StringComparison.OrdinalIgnoreCase)
            || fileName.EndsWith(RepositoryProfileConstants.FSharpProjectExtension, StringComparison.OrdinalIgnoreCase);
        if (!isProject
            && !fileName.Equals(RepositoryProfileConstants.DotnetCentralPackagesFileName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        XDocument document;
        try
        {
            using var stringReader = new StringReader(text.TrimStart('\uFEFF'));
            using var xmlReader = XmlReader.Create(stringReader, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
            });
            document = XDocument.Load(xmlReader);
        }
        catch (XmlException)
        {
            return "malformed .NET manifest";
        }

        if (document.Root is null)
        {
            return "empty .NET manifest";
        }

        if (isProject)
        {
            ReadProject(document.Root, facts);
        }
        else
        {
            ReadCentralPackages(document.Root, facts);
        }

        return null;
    }

    private static void ReadProject(XElement root, EcosystemFactsBuilder facts)
    {
        foreach (var element in root.Descendants())
        {
            switch (element.Name.LocalName)
            {
                case "TargetFramework":
                    AddRuntime(element.Value, facts);
                    break;
                case "TargetFrameworks":
                    foreach (var runtime in element.Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        AddRuntime(runtime, facts);
                    }

                    break;
                case "PackageReference":
                    ReadPackage(element.Attribute("Include")?.Value, facts);
                    break;
                case "FrameworkReference" when element.Attribute("Include")?.Value == "Microsoft.AspNetCore.App":
                    facts.AddFramework("ASP.NET Core");
                    break;
            }
        }

        if (root.Attribute("Sdk")?.Value.Contains(".Web", StringComparison.OrdinalIgnoreCase) == true)
        {
            facts.AddFramework("ASP.NET Core");
        }
    }

    private static void AddRuntime(string runtime, EcosystemFactsBuilder facts)
    {
        if (!runtime.Contains(RepositoryProfileConstants.MsBuildPropertyReferenceMarker, StringComparison.Ordinal))
        {
            facts.AddRuntime(runtime);
        }
    }

    private static void ReadCentralPackages(XElement root, EcosystemFactsBuilder facts)
    {
        foreach (var element in root.Descendants())
        {
            if (element.Name.LocalName == "PackageVersion")
            {
                ReadPackage(element.Attribute("Include")?.Value, facts);
            }
        }
    }

    private static void ReadPackage(string? package, EcosystemFactsBuilder facts)
    {
        if (string.IsNullOrWhiteSpace(package))
        {
            return;
        }

        var name = package.Trim();
        facts.AddPackage(name);
        if (name.Contains("xunit", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework("xUnit");
        }
        else if (name.Contains("nunit", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework("NUnit");
        }
        else if (name.Equals(RepositoryProfileConstants.ExpectoFrameworkName, StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.ExpectoFrameworkName);
        }
        else if (name.Contains("mstest", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework("MSTest");
        }
        else if (name.Equals("TUnit", StringComparison.OrdinalIgnoreCase)
                 || name.StartsWith("TUnit.", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework("TUnit");
        }
    }
}
