using System.Xml;
using System.Xml.Linq;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Extracts declared Java facts from Maven and Gradle manifests.
/// </summary>
internal static class JavaManifestReader
{
    private static readonly string[] JavaVersionProperties = ["maven.compiler.release", "maven.compiler.source", "java.version"];

    /// <summary>
    ///     Reads one Java manifest and records its declared facts.
    /// </summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    /// <returns>A short skip reason when the manifest could not be parsed; otherwise, <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var fileName = RepositoryManifestPathRules.FileName(path);
        if (fileName.Equals(RepositoryProfileConstants.JavaMavenManifestFileName, StringComparison.OrdinalIgnoreCase))
        {
            return ReadMaven(text, facts);
        }
        else if (fileName.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))
        {
            ReadVersionCatalog(text, facts);
        }
        else
        {
            ReadGradle(text, facts);
        }

        return null;
    }

    private static string? ReadMaven(string text, EcosystemFactsBuilder facts)
    {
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
            return "malformed Maven manifest";
        }

        if (document.Root is null)
        {
            return "empty Maven manifest";
        }

        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in document.Root.Descendants().Where(element => element.Parent?.Name.LocalName == "properties"))
        {
            properties[property.Name.LocalName] = property.Value.Trim();
        }

        foreach (var element in document.Root.Descendants())
        {
            var name = element.Name.LocalName;
            if (JavaVersionProperties.Contains(name, StringComparer.Ordinal)
                || (name == "release" && element.Parent?.Name.LocalName == "properties"))
            {
                AddJavaVersion(ResolveMavenProperty(element.Value, properties), facts);
            }
        }

        foreach (var dependency in document.Root.Descendants().Where(element => element.Name.LocalName == "dependency"))
        {
            var group = ChildValue(dependency, "groupId");
            var artifact = ChildValue(dependency, "artifactId");
            var version = ChildValue(dependency, "version");
            if (version is not null)
            {
                version = ResolveMavenProperty(version, properties);
            }
            AddCoordinate(group, artifact, version, facts);
        }

        foreach (var plugin in document.Root.Descendants().Where(element => element.Name.LocalName == "plugin"))
        {
            AddJavaFramework(ChildValue(plugin, "groupId"), ChildValue(plugin, "artifactId"), facts);
        }

        return null;
    }

    private static void ReadGradle(string text, EcosystemFactsBuilder facts)
    {
        var tokens = TokenizeGradle(text);
        var pluginBlocks = new HashSet<int>();
        var braceDepth = 0;
        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];
            if (token.IsString)
            {
                continue;
            }

            if (token.Value == "{")
            {
                braceDepth++;
                if (index > 0 && tokens[index - 1].Value == "plugins")
                {
                    pluginBlocks.Add(braceDepth);
                }

                continue;
            }

            if (token.Value == "}")
            {
                pluginBlocks.Remove(braceDepth);
                braceDepth = Math.Max(0, braceDepth - 1);
                continue;
            }

            if (token.Value == "sourceCompatibility" || token.Value == "languageVersion")
            {
                var lineEnd = FindLineEnd(tokens, index);
                AddJavaVersion(string.Join(' ', tokens.Skip(index + 1).Take(lineEnd - index - 1)
                    .Select(next => next.Value)), facts);
            }

            if (pluginBlocks.Contains(braceDepth) && token.Value is "id" or "kotlin")
            {
                var nameIndex = index + 1;
                if (nameIndex < tokens.Count && tokens[nameIndex].Value == "(")
                {
                    nameIndex++;
                }

                if (nameIndex < tokens.Count && tokens[nameIndex].IsString)
                {
                    var plugin = token.Value == "kotlin"
                        ? RepositoryProfileConstants.KotlinGradlePluginPrefix + tokens[nameIndex].Value
                        : tokens[nameIndex].Value;
                    var versionIndex = nameIndex + 1;
                    if (versionIndex < tokens.Count && tokens[versionIndex].Value == ")")
                    {
                        versionIndex++;
                    }

                    var version = versionIndex < tokens.Count && tokens[versionIndex].Value == "version"
                        ? NextString(tokens, versionIndex + 1, 2)
                        : null;
                    AddGradlePlugin(plugin, version, facts);
                }
            }

            if (token.Value == "apply" && tokens.Skip(index + 1).Take(4).Any(next => next.Value == "plugin"))
            {
                var plugin = NextString(tokens, index + 1, 8);
                if (plugin is not null)
                {
                    AddGradlePlugin(plugin, null, facts);
                }
            }

            if (IsDependencyConfiguration(token.Value))
            {
                var coordinate = NextString(tokens, index + 1, 5);
                if (coordinate == "stdlib"
                    && tokens.Skip(index + 1).Take(2).Any(next => next is ("kotlin", false)))
                {
                    AddGradleDependency(
                        RepositoryProfileConstants.KotlinPackageGroup, RepositoryProfileConstants.KotlinStandardLibraryPackage, null, facts);
                }
                else if (coordinate is not null)
                {
                    AddGradleCoordinate(coordinate, facts);
                }
            }

            if (token.Value == "add")
            {
                var strings = tokens.Skip(index + 1).Take(8).Where(next => next.IsString).Take(2).ToArray();
                if (strings.Length == 2 && IsDependencyConfiguration(strings[0].Value))
                {
                    AddGradleCoordinate(strings[1].Value, facts);
                }
            }
        }
    }

    private static void ReadVersionCatalog(string text, EcosystemFactsBuilder facts)
    {
        var versions = ReadCatalogVersions(text);
        var section = string.Empty;
        var currentAlias = string.Empty;
        string? currentGroup = null;
        string? currentArtifact = null;
        string? currentVersion = null;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripTomlComment(rawLine).Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                FlushCatalogEntry(currentGroup, currentArtifact, currentVersion, facts);
                currentAlias = string.Empty;
                currentGroup = currentArtifact = currentVersion = null;
                section = line;
                continue;
            }

            if (section == "[plugins]")
            {
                var pluginId = TomlProperty(line, "id");
                if (pluginId is not null)
                {
                    var reference = TomlProperty(line, "version.ref");
                    var version = reference is null ? TomlProperty(line, "version") : versions.GetValueOrDefault(reference);
                    AddGradlePlugin(pluginId, version, facts);
                }
            }

            if (section != "[libraries]" || !line.Contains('='))
            {
                continue;
            }

            var equals = line.IndexOf('=');
            var leftKey = equals >= 0 ? line[..equals].Trim().Trim('{', '}').Trim() : string.Empty;
            var isNewEntry = leftKey.Length > 0
                && leftKey is not "group" and not "name" and not "module" and not "version" and not "version.ref";
            if (isNewEntry && currentAlias.Length > 0)
            {
                FlushCatalogEntry(currentGroup, currentArtifact, currentVersion, facts);
                currentGroup = currentArtifact = currentVersion = null;
            }

            if (isNewEntry)
            {
                currentAlias = leftKey;
            }

            if (isNewEntry && line.IndexOf('{') < 0)
            {
                var separator = line.IndexOf('=');
                var coordinate = QuotedValues(line[(separator + 1)..]).FirstOrDefault();
                if (coordinate is not null)
                {
                    if (coordinate.Contains(':'))
                    {
                        AddGradleCoordinate(coordinate, facts);
                        continue;
                    }
                }
            }

            var module = TomlProperty(line, "module");
            if (module is not null)
            {
                var moduleFields = module.Split(':');
                if (moduleFields.Length >= 2)
                {
                    currentGroup = moduleFields[0];
                    currentArtifact = moduleFields[1];
                    currentVersion = moduleFields.Length > 2 ? moduleFields[2] : null;
                }
            }

            currentGroup = TomlProperty(line, "group") ?? currentGroup;
            currentArtifact = TomlProperty(line, "name") ?? currentArtifact;
            var versionReference = TomlProperty(line, "version.ref");
            if (versionReference is not null)
            {
                currentVersion = versions.GetValueOrDefault(versionReference);
            }
            else if (!line.Contains("version.ref", StringComparison.Ordinal))
            {
                currentVersion = TomlProperty(line, "version") ?? currentVersion;
            }
        }

        FlushCatalogEntry(currentGroup, currentArtifact, currentVersion, facts);
    }

    private static Dictionary<string, string> ReadCatalogVersions(string text)
    {
        var versions = new Dictionary<string, string>(StringComparer.Ordinal);
        var inVersions = false;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripTomlComment(rawLine).Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                inVersions = line.Equals("[versions]", StringComparison.Ordinal);
                continue;
            }

            if (!inVersions)
            {
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var alias = line[..separator].Trim();
            var version = QuotedValues(line[(separator + 1)..]).FirstOrDefault();
            if (version is not null)
            {
                versions[alias] = version;
            }
        }

        return versions;
    }

    private static void FlushCatalogEntry(string? group, string? artifact, string? version, EcosystemFactsBuilder facts)
    {
        AddCatalogCoordinate(group, artifact, version, facts);
    }

    private static void AddCatalogCoordinate(string? group, string? artifact, string? version, EcosystemFactsBuilder facts)
    {
        if (group is not null && artifact is not null)
        {
            AddGradleDependency(group, artifact, version, facts);
        }
    }

    private static void AddCoordinate(string? group, string? artifact, string? version, EcosystemFactsBuilder facts)
    {
        if (string.IsNullOrWhiteSpace(artifact))
        {
            return;
        }

        facts.AddPackage(string.IsNullOrWhiteSpace(group) ? artifact.Trim() : $"{group.Trim()}:{artifact.Trim()}");
        AddJavaFramework(group, artifact, facts);
        if (artifact.Equals("scala-library", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(version))
        {
            var scalaVersion = new string(version.Trim().TakeWhile(character => char.IsAsciiDigit(character) || character == '.').ToArray());
            if (scalaVersion.Length > 0)
            {
                facts.AddRuntime($"Scala {scalaVersion}");
            }
        }

        if (artifact.Equals("junit", StringComparison.OrdinalIgnoreCase)
            && group?.Equals("junit", StringComparison.OrdinalIgnoreCase) == true)
        {
            facts.AddTestFramework(RepositoryProfileConstants.JUnitFrameworkName);
        }
        else if (artifact.StartsWith("junit-jupiter", StringComparison.OrdinalIgnoreCase)
                 || group?.Equals("org.junit.jupiter", StringComparison.OrdinalIgnoreCase) == true)
        {
            facts.AddTestFramework(RepositoryProfileConstants.JUnitFrameworkName);
        }
        else if (group?.Equals("org.testng", StringComparison.OrdinalIgnoreCase) == true
                 || artifact.Equals("testng", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework(RepositoryProfileConstants.TestNgFrameworkName);
        }
    }

    private static void AddPlugin(string plugin, EcosystemFactsBuilder facts)
    {
        if (plugin.Equals("org.springframework.boot", StringComparison.OrdinalIgnoreCase)
            || plugin.Contains("spring-boot", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.SpringBootFrameworkName);
        }
        else if (plugin.Contains("quarkus", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.QuarkusFrameworkName);
        }
        else if (plugin.Contains("micronaut", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.MicronautFrameworkName);
        }
        else if (plugin.StartsWith(RepositoryProfileConstants.AndroidGradlePluginPrefix, StringComparison.Ordinal))
        {
            facts.AddFramework(RepositoryProfileConstants.AndroidFrameworkName);
        }
    }

    private static void AddGradlePlugin(string plugin, string? version, EcosystemFactsBuilder facts)
    {
        if (plugin.StartsWith(RepositoryProfileConstants.KotlinGradlePluginPrefix, StringComparison.Ordinal))
        {
            AddKotlin(version, facts);
        }

        AddPlugin(plugin, facts);
    }

    private static void AddGradleDependency(string group, string artifact, string? version, EcosystemFactsBuilder facts)
    {
        if (group == RepositoryProfileConstants.KotlinPackageGroup
            && (artifact == RepositoryProfileConstants.KotlinStandardLibraryPackage
                || artifact.StartsWith(RepositoryProfileConstants.KotlinStandardLibraryPackage + "-", StringComparison.Ordinal)))
        {
            AddKotlin(version, facts);
        }

        if (group == RepositoryProfileConstants.KotestPackageGroup)
        {
            facts.AddTestFramework(RepositoryProfileConstants.KotestFrameworkName);
        }

        AddCoordinate(group, artifact, version, facts);
    }

    private static void AddKotlin(string? version, EcosystemFactsBuilder facts)
    {
        facts.DeclaresKotlin = true;
        if (version is { Length: > 0 } && char.IsAsciiDigit(version[0])
            && version.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '+'))
        {
            facts.AddRuntime($"{RepositoryProfileConstants.KotlinEcosystemName} {version}");
        }
    }

    private static void AddJavaFramework(string? group, string? artifact, EcosystemFactsBuilder facts)
    {
        var value = $"{group} {artifact}";
        if (value.Contains("spring-boot", StringComparison.OrdinalIgnoreCase)
            || value.Contains("org.springframework.boot", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.SpringBootFrameworkName);
        }
        else if (value.Contains("quarkus", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.QuarkusFrameworkName);
        }
        else if (value.Contains("micronaut", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddFramework(RepositoryProfileConstants.MicronautFrameworkName);
        }
        else if (artifact is "com.android.application" or "com.android.library")
        {
            facts.AddFramework(RepositoryProfileConstants.AndroidFrameworkName);
        }
    }

    private static void AddJavaVersion(string value, EcosystemFactsBuilder facts)
    {
        var digits = new string(value.SkipWhile(character => !char.IsAsciiDigit(character)).TakeWhile(character =>
            char.IsAsciiDigit(character) || character == '.').ToArray());
        if (digits.Length > 0)
        {
            facts.AddRuntime($"Java {digits}");
        }
    }

    private static void AddGradleCoordinate(string coordinate, EcosystemFactsBuilder facts)
    {
        var fields = coordinate.Split(':');
        if (fields.Length >= 2)
        {
            AddGradleDependency(fields[0], fields[1], fields.Length > 2 ? fields[2] : null, facts);
        }
    }

    private static bool IsDependencyConfiguration(string name) =>
        name is "implementation" or "api" or "compileOnly" or "runtimeOnly" or "testImplementation"
            or "testCompileOnly" or "testRuntimeOnly" or "annotationProcessor" or "kapt" or "classpath"
            or "androidTestImplementation" or "debugImplementation" or "releaseImplementation"
        || name.EndsWith("Implementation", StringComparison.Ordinal)
        || name.EndsWith("CompileOnly", StringComparison.Ordinal)
        || name.EndsWith("RuntimeOnly", StringComparison.Ordinal);

    private static string? NextString(IReadOnlyList<(string Value, bool IsString)> tokens, int start, int count)
    {
        for (var index = start; index < Math.Min(tokens.Count, start + count); index++)
        {
            if (tokens[index].Value == "\n")
            {
                return null;
            }

            if (tokens[index].IsString)
            {
                return tokens[index].Value;
            }
        }

        return null;
    }

    private static int FindLineEnd(IReadOnlyList<(string Value, bool IsString)> tokens, int start)
    {
        for (var index = start + 1; index < tokens.Count; index++)
        {
            if (tokens[index].Value == "\n")
            {
                return index;
            }
        }

        return tokens.Count;
    }

    private static List<(string Value, bool IsString)> TokenizeGradle(string text)
    {
        var tokens = new List<(string Value, bool IsString)>();
        var blockComment = false;
        for (var index = 0; index < text.Length;)
        {
            var character = text[index];
            if (blockComment)
            {
                if (character == '*' && index + 1 < text.Length && text[index + 1] == '/')
                {
                    blockComment = false;
                    index += 2;
                }
                else
                {
                    index++;
                }

                continue;
            }

            if (character == '/' && index + 1 < text.Length && text[index + 1] == '*')
            {
                blockComment = true;
                index += 2;
                continue;
            }

            if (character == '/' && index + 1 < text.Length && text[index + 1] == '/')
            {
                while (index < text.Length && text[index] != '\n')
                {
                    index++;
                }

                continue;
            }

            if (character == '\n')
            {
                tokens.Add(("\n", false));
                index++;
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                index++;
                continue;
            }

            if (character is '"' or '\'')
            {
                var quote = character;
                var start = ++index;
                while (index < text.Length && text[index] != quote)
                {
                    if (text[index] == '\\' && index + 1 < text.Length)
                    {
                        index++;
                    }

                    index++;
                }

                tokens.Add((text[start..index], true));
                if (index < text.Length)
                {
                    index++;
                }

                continue;
            }

            if (char.IsAsciiLetterOrDigit(character) || character is '_' or '$')
            {
                var start = index++;
                while (index < text.Length
                    && (char.IsAsciiLetterOrDigit(text[index]) || text[index] is '_' or '$'))
                {
                    index++;
                }

                tokens.Add((text[start..index], false));
                continue;
            }

            tokens.Add((character.ToString(), false));
            index++;
        }

        return tokens;
    }

    private static string? ChildValue(XElement parent, string name) =>
        parent.Elements().FirstOrDefault(element => element.Name.LocalName == name)?.Value.Trim();

    private static string ResolveMavenProperty(string value, IReadOnlyDictionary<string, string> properties)
    {
        for (var depth = 0; depth < 8; depth++)
        {
            if (!value.StartsWith("${", StringComparison.Ordinal) || !value.EndsWith('}'))
            {
                return value;
            }

            var name = value[2..^1];
            if (!properties.TryGetValue(name, out var resolved))
            {
                return value;
            }

            value = resolved;
        }

        return value;
    }

    private static string? TomlProperty(string line, string name)
    {
        var objectStart = line.IndexOf('{');
        if (objectStart >= 0)
        {
            line = line[(objectStart + 1)..];
        }

        var properties = line.Split(',');
        foreach (var property in properties)
        {
            var separator = property.IndexOf('=');
            if (separator < 0 || !property[..separator].Trim().Trim('{', '}').Equals(name, StringComparison.Ordinal))
            {
                continue;
            }

            return QuotedValues(property[(separator + 1)..]).FirstOrDefault();
        }

        return null;
    }

    private static string StripTomlComment(string line)
    {
        var quote = '\0';
        for (var index = 0; index < line.Length; index++)
        {
            if (quote == '\0' && line[index] is '"' or '\'')
            {
                quote = line[index];
            }
            else if (quote != '\0' && line[index] == quote)
            {
                quote = '\0';
            }
            else if (quote == '\0' && line[index] == '#')
            {
                return line[..index];
            }
        }

        return line;
    }

    private static List<string> QuotedValues(string line)
    {
        var values = new List<string>();
        var quote = '\0';
        var start = -1;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (quote == '\0' && character is '"' or '\'')
            {
                quote = character;
                start = index + 1;
            }
            else if (quote != '\0' && character == quote)
            {
                values.Add(line[start..index]);
                quote = '\0';
            }
        }

        return values;
    }
}
