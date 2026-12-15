using ChangeLens.Core.ModelCompletion.Models;
using ChangeLens.Infrastructure.ModelCompletion.Constants;

namespace ChangeLens.Infrastructure.ModelCompletion.Helpers;

/// <summary>
///     Provides the embedded structured-output schema for each response kind.
/// </summary>
internal static class ModelCompletionJsonSchemaCatalog
{
    private static readonly IReadOnlyDictionary<ModelCompletionResponseKind, string> ResourceNames =
        new Dictionary<ModelCompletionResponseKind, string>(Enum.GetValues<ModelCompletionResponseKind>().Length)
        {
            [ModelCompletionResponseKind.Probe] = ModelCompletionSchemaConstants.ProbeResource,
            [ModelCompletionResponseKind.Curation] = ModelCompletionSchemaConstants.CurationResource,
            [ModelCompletionResponseKind.Review] = ModelCompletionSchemaConstants.ReviewResource,
            [ModelCompletionResponseKind.ClaimChecking] = ModelCompletionSchemaConstants.ClaimCheckingResource,
        };

    private static readonly IReadOnlyDictionary<ModelCompletionResponseKind, string> Schemas = LoadSchemas();

    /// <summary>
    ///     Gets the schema JSON for a response kind.
    /// </summary>
    /// <param name="kind">The response kind. Must have an embedded schema.</param>
    /// <returns>The schema JSON text.</returns>
    /// <exception cref="InvalidOperationException">The kind has no embedded schema resource.</exception>
    internal static string Get(ModelCompletionResponseKind kind) =>
        Schemas.TryGetValue(kind, out var schema)
            ? schema
            : throw new InvalidOperationException($"No model completion schema is defined for response kind '{kind}'.");

    private static IReadOnlyDictionary<ModelCompletionResponseKind, string> LoadSchemas()
    {
        var assembly = typeof(ModelCompletionJsonSchemaCatalog).Assembly;
        var loaded = new Dictionary<ModelCompletionResponseKind, string>(ResourceNames.Count);
        foreach (var resource in ResourceNames)
        {
            using var stream = assembly.GetManifestResourceStream(resource.Value)
                ?? throw new InvalidOperationException($"The model completion schema resource '{resource.Value}' is missing.");
            using var reader = new StreamReader(stream);
            loaded[resource.Key] = reader.ReadToEnd();
        }

        return loaded;
    }
}
