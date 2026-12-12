using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Helpers;
using ChangeLens.Core.Analysis.Manifests.Models;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Core.Results.Models;

namespace ChangeLens.Core.Analysis.Symbols.Helpers;

/// <summary>Extracts declarations from parsed manifests and line-based build files.</summary>
public static class ManifestSymbolReader
{
    /// <summary>Reads declarations from a supported manifest and reports file-level skips as errors.</summary>
    /// <param name="language">The manifest language identifier. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The frozen manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="parseTimeout">The maximum time allowed to parse the manifest.</param>
    /// <param name="cancellationToken">The token to observe while reading the manifest.</param>
    /// <returns>The declarations or a file-level skip.</returns>
    /// <exception cref="OperationCanceledException">The cancellation token is canceled.</exception>
    public static Result<SymbolExtractionResult> Read(
        string language, string path, string text, TimeSpan parseTimeout, CancellationToken cancellationToken)
    {
        if (language is SymbolLanguageIds.Make or SymbolLanguageIds.Just)
        {
            return BuildResult(BuildRecipeSymbolReader.Read(text, language == SymbolLanguageIds.Just, cancellationToken), cancellationToken);
        }

        var parsed = ManifestDocumentParser.Parse(path, text, cancellationToken, parseTimeout);
        if (parsed.IsFailure)
        {
            var error = parsed.Errors[0];
            var code = error.Code switch
            {
                ManifestDocumentConstants.ParseTimedOut => SymbolErrorCode.ParseTimedOut,
                ManifestDocumentConstants.DocumentTooLarge => SymbolErrorCode.SourceTooLarge,
                _ => SymbolErrorCode.ParseFailed,
            };
            return Result.Fail<SymbolExtractionResult>(OperationError.UnprocessableInput(error.Message, code));
        }

        var root = parsed.Data!;
        var ecosystem = ManifestPathRules.KnownEcosystem(path);
        if (ecosystem is ManifestEcosystems.OpenApi && ManifestStructureRules.OpenApiVersion(root) is not null)
        {
            return BuildResult(OpenApiSymbols(root), cancellationToken);
        }

        if (ManifestStructureRules.IsCloudFormation(root))
        {
            return BuildResult(CloudFormationSymbols(root), cancellationToken);
        }

        if (ecosystem is not (ManifestEcosystems.Compose or ManifestEcosystems.GitHubActions
            or ManifestEcosystems.GitLabCi or ManifestEcosystems.AzurePipelines))
        {
            return Result.Fail<SymbolExtractionResult>(OperationError.Validation(
                "The document does not declare a supported manifest.", SymbolErrorCode.UnsupportedLanguage));
        }

        var symbols = ecosystem switch
        {
            ManifestEcosystems.Compose => MapSymbols(root.Get(ManifestKeys.Services), SymbolKind.Module),
            ManifestEcosystems.GitHubActions => GitHubSymbols(root),
            ManifestEcosystems.GitLabCi => ManifestStructureRules.GitLabJobs(root)
                .Select(job => Declare(job.Key, null, SymbolKind.Function, job.Value)),
            _ => AzureSymbols(root),
        };
        return BuildResult(symbols, cancellationToken);
    }

    private static Result<SymbolExtractionResult> BuildResult(IEnumerable<DeclaredSymbol> symbols, CancellationToken cancellationToken)
    {
        var retained = new List<DeclaredSymbol>();
        var count = 0;
        foreach (var symbol in symbols)
        {
            cancellationToken.ThrowIfCancellationRequested();
            count++;
            if (retained.Count < SymbolLimits.MaximumSymbolsPerFile)
            {
                retained.Add(symbol);
            }
        }

        return new SymbolExtractionResult(retained, [], [], new SymbolExtractionDiagnostics(retained.Count, 0, 0, 0, [], count > retained.Count));
    }

    private static IEnumerable<DeclaredSymbol> OpenApiSymbols(ManifestNode root)
    {
        foreach (var (path, item) in ManifestStructureRules.PropertiesOf(root.Get(ManifestKeys.Paths)))
        {
            if (!path.StartsWith('/'))
            {
                continue;
            }

            foreach (var (method, operation) in item.Properties)
            {
                if (ManifestKeys.HttpOperations.Contains(method))
                {
                    yield return Declare($"{method.ToUpperInvariant()} {path}", path, SymbolKind.Function, operation);
                }
            }
        }

        foreach (var symbol in MapSymbols(root.Get(ManifestKeys.Components)?.Get(ManifestKeys.Schemas), SymbolKind.Type)
            .Concat(MapSymbols(root.Get(ManifestKeys.Definitions), SymbolKind.Type)))
        {
            yield return symbol;
        }
    }

    private static IEnumerable<DeclaredSymbol> CloudFormationSymbols(ManifestNode root) =>
        MapSymbols(root.Get(ManifestKeys.Resources), SymbolKind.Type)
            .Concat(MapSymbols(root.Get(ManifestKeys.Parameters), SymbolKind.Constant))
            .Concat(MapSymbols(root.Get(ManifestKeys.Outputs), SymbolKind.Field));

    private static IEnumerable<DeclaredSymbol> GitHubSymbols(ManifestNode root)
    {
        foreach (var (name, job) in ManifestStructureRules.PropertiesOf(root.Get(ManifestKeys.Jobs)))
        {
            yield return Declare(name, null, SymbolKind.Function, job);
            foreach (var step in job.Get(ManifestKeys.Steps)?.Items ?? [])
            {
                if (step.Get(ManifestKeys.Id)?.Scalar is { Length: > 0 } id)
                {
                    yield return Declare(id, name, SymbolKind.Method, step);
                }
            }
        }
    }

    private static IEnumerable<DeclaredSymbol> AzureSymbols(ManifestNode root)
    {
        foreach (var stage in root.Get(ManifestKeys.Stages)?.Items ?? [])
        {
            if (stage.Get(ManifestKeys.Stage)?.Scalar is { Length: > 0 } name)
            {
                yield return Declare(name, null, SymbolKind.Module, stage);
                foreach (var job in AzureJobs(stage, name))
                {
                    yield return job;
                }
            }
        }

        foreach (var job in AzureJobs(root, null))
        {
            yield return job;
        }
    }

    private static IEnumerable<DeclaredSymbol> AzureJobs(ManifestNode container, string? stage)
    {
        foreach (var job in container.Get(ManifestKeys.Jobs)?.Items ?? [])
        {
            if ((job.Get(ManifestKeys.Job) ?? job.Get(ManifestKeys.Deployment))?.Scalar is { Length: > 0 } name)
            {
                yield return Declare(name, stage, SymbolKind.Function, job);
            }
        }
    }

    private static IEnumerable<DeclaredSymbol> MapSymbols(ManifestNode? node, SymbolKind kind) =>
        ManifestStructureRules.PropertiesOf(node).Select(entry => Declare(entry.Key, null, kind, entry.Value));

    private static DeclaredSymbol Declare(string name, string? container, SymbolKind kind, ManifestNode node) =>
        new(name, container, kind, node.StartLine, node.EndLine, false);
}
