using System.Text;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>Extracts declared images and stage names from container build instructions.</summary>
internal static class DockerManifestReader
{
    /// <summary>Records the literal base images and stage names declared in a Dockerfile.</summary>
    /// <param name="path">The repository-relative manifest path.</param>
    /// <param name="text">The frozen manifest text.</param>
    /// <param name="facts">The Docker ecosystem facts to update.</param>
    /// <returns>A skip reason when the file cannot be read, or <see langword="null" />.</returns>
    internal static string? Read(string path, string text, EcosystemFactsBuilder facts)
    {
        facts.AddManifest(path);
        var stages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var instruction = new StringBuilder();
        using var reader = new StringReader(text.TrimStart('\uFEFF'));
        var escape = '\\';
        var allowDirective = true;
        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();
            if (allowDirective && trimmed.StartsWith('#'))
            {
                var directive = trimmed[1..].Split('=', 2, StringSplitOptions.TrimEntries);
                if (directive is [{ } key, "\\" or "`"]
                    && key.Equals(RepositoryProfileConstants.DockerEscapeDirective, StringComparison.OrdinalIgnoreCase))
                {
                    escape = directive[1][0];
                }
            }

            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            allowDirective = false;
            var content = line.TrimEnd();
            if (content.EndsWith(escape))
            {
                instruction.Append(content.AsSpan(0, content.Length - 1));
                continue;
            }

            instruction.Append(content);
            ReadInstruction(instruction.ToString(), stages, facts);
            instruction.Clear();
        }

        return null;
    }

    private static void ReadInstruction(string instruction, HashSet<string> stages, EcosystemFactsBuilder facts)
    {
        var tokens = instruction.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 2 || !tokens[0].Equals(RepositoryProfileConstants.DockerFromInstruction, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var index = 1;
        while (index < tokens.Length && tokens[index].StartsWith(RepositoryProfileConstants.DockerInstructionOptionPrefix, StringComparison.Ordinal))
        {
            index++;
        }

        if (index >= tokens.Length)
        {
            return;
        }

        var image = tokens[index];
        if (!stages.Contains(image))
        {
            var digest = image.IndexOf('@');
            facts.AddRuntime(digest < 0 ? image : image[..digest]);
        }

        if (index + 2 < tokens.Length
            && tokens[index + 1].Equals(RepositoryProfileConstants.DockerStageAliasKeyword, StringComparison.OrdinalIgnoreCase))
        {
            var stage = tokens[index + 2];
            stages.Add(stage);
            facts.AddPackage(stage);
        }
    }
}
