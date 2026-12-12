using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ChangeLens.Core.Analysis.Manifests.Constants;
using ChangeLens.Core.Analysis.Manifests.Models;
using ChangeLens.Core.Analysis.RepositoryProfile.Constants;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Results.Models;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace ChangeLens.Core.Analysis.Manifests.Helpers;

/// <summary>Reads bounded manifest data while retaining source lines and leaving YAML aliases opaque.</summary>
internal static class ManifestDocumentParser
{
    /// <summary>Parses bounded manifest data while preserving source lines.</summary>
    /// <param name="path">The repository-relative manifest path. Cannot be <see langword="null" />.</param>
    /// <param name="text">The manifest text. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">The token to observe while parsing.</param>
    /// <param name="parseTimeout">The parse limit, or <see langword="null" /> to use the default.</param>
    /// <returns>The parsed manifest or a parse failure.</returns>
    /// <exception cref="OperationCanceledException">The cancellation token is canceled.</exception>
    internal static Result<ManifestNode> Parse(string path, string text, CancellationToken cancellationToken = default, TimeSpan? parseTimeout = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Encoding.UTF8.GetByteCount(text) > RepositoryProfileConstants.MaximumManifestBytes)
        {
            return Failure("The manifest exceeds the size bound.", ManifestDocumentConstants.DocumentTooLarge);
        }

        var timeout = parseTimeout ?? SymbolLimits.ParseTimeout;
        var started = Stopwatch.GetTimestamp();
        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        var json = path.EndsWith(ManifestDocumentConstants.JsonExtension, StringComparison.OrdinalIgnoreCase);
        var template = path.EndsWith(ManifestFileNames.Template, StringComparison.OrdinalIgnoreCase);
        if (json || (template && text.AsSpan().TrimStart().StartsWith("{")))
        {
            try
            {
                return ParseJson(text, started, timeout, cancellationToken);
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                if (json)
                {
                    return InvalidDocument();
                }
            }
        }

        try
        {
            return ParseYaml(text, ManifestPathRules.KnownEcosystem(path) == ManifestEcosystems.GitLabCi, started, timeout, cancellationToken);
        }
        catch (Exception exception) when (exception is YamlException or ArgumentOutOfRangeException { ParamName: "utf32" })
        {
            return InvalidDocument();
        }
    }

    private static Result<ManifestNode> ParseYaml(string text, bool gitLab, long started, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var input = new StringReader(text);
        var parser = new Parser(input);
        var ancestors = new Stack<(ManifestNode Node, AnchorName Anchor, bool Flow)>();
        var anchors = new Dictionary<AnchorName, int>();
        ManifestNode? root = null;
        var nodeCount = 0;
        while (parser.MoveNext())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Stopwatch.GetElapsedTime(started) >= timeout)
            {
                return TimedOut();
            }

            var item = parser.Current!;
            if (item is NodeEvent && ++nodeCount > ManifestDocumentConstants.MaximumNodes)
            {
                return NodeLimitExceeded();
            }

            var startLine = checked((int)item.Start.Line);
            var endLine = checked((int)item.End.Line) - (item.End.Column == 1 ? 1 : 0);
            ManifestNode node;
            AnchorName anchor;
            switch (item)
            {
                case MappingStart mapping:
                    ancestors.Push((new ManifestNode(startLine, startLine, mapping: true), mapping.Anchor, mapping.Style == MappingStyle.Flow));
                    if (!mapping.Anchor.IsEmpty)
                    {
                        anchors.Remove(mapping.Anchor);
                    }

                    continue;
                case SequenceStart sequence:
                    ancestors.Push((new ManifestNode(startLine, startLine, sequence: true), sequence.Anchor, sequence.Style == SequenceStyle.Flow));
                    if (!sequence.Anchor.IsEmpty)
                    {
                        anchors.Remove(sequence.Anchor);
                    }

                    continue;
                case MappingEnd or SequenceEnd:
                    var collection = ancestors.Pop();
                    node = collection.Node;
                    anchor = collection.Anchor;
                    if (collection.Flow)
                    {
                        node.EndLine = Math.Max(node.EndLine, endLine);
                    }

                    break;
                case Scalar scalar:
                    node = new ManifestNode(startLine, Math.Max(startLine, endLine), scalar.Value);
                    anchor = scalar.Anchor;
                    break;
                case AnchorAlias alias:
                    if (!anchors.TryGetValue(alias.Value, out var weight))
                    {
                        return InvalidDocument();
                    }

                    node = new ManifestNode(startLine, startLine) { NodeWeight = weight };
                    anchor = AnchorName.Empty;
                    // Charge the referenced subtree against the budget without copying or traversing it.
                    nodeCount += weight;
                    break;
                case DocumentStart:
                    anchors.Clear();
                    continue;
                default:
                    continue;
            }

            if (nodeCount > ManifestDocumentConstants.MaximumNodes)
            {
                return NodeLimitExceeded();
            }

            if (!anchor.IsEmpty)
            {
                anchors[anchor] = node.NodeWeight;
            }

            if (ancestors.Count == 0 && gitLab && root?.Properties.Count == 1 && root.Get(ManifestKeys.GitLabSpec) is not null)
            {
                root = null;
            }

            if (!TryAddNode(ancestors.Count == 0 ? null : ancestors.Peek().Node, node, ref root))
            {
                return InvalidDocument();
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Stopwatch.GetElapsedTime(started) >= timeout ? TimedOut() : root ?? InvalidDocument();
    }

    private static Result<ManifestNode> ParseJson(string text, long started, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { MaxDepth = ManifestDocumentConstants.MaximumNodes });
        var ancestors = new Stack<ManifestNode>();
        ManifestNode? root = null;
        var nodeCount = 0;
        var line = 1;
        var offset = 0;
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Stopwatch.GetElapsedTime(started) >= timeout)
            {
                return TimedOut();
            }

            var start = (int)reader.TokenStartIndex;
            for (; offset < start; offset++)
            {
                if (bytes[offset] == (byte)'\n' || (bytes[offset] == (byte)'\r' && bytes[offset + 1] != (byte)'\n'))
                {
                    line++;
                }
            }

            ManifestNode node;
            if (reader.TokenType is JsonTokenType.EndObject or JsonTokenType.EndArray)
            {
                node = ancestors.Pop();
                node.EndLine = line;
            }
            else
            {
                if (++nodeCount > ManifestDocumentConstants.MaximumNodes)
                {
                    return NodeLimitExceeded();
                }

                var mapping = reader.TokenType == JsonTokenType.StartObject;
                var sequence = reader.TokenType == JsonTokenType.StartArray;
                if (mapping || sequence)
                {
                    ancestors.Push(new ManifestNode(line, line, mapping: mapping, sequence: sequence));
                    continue;
                }

                var scalar = reader.TokenType switch
                {
                    JsonTokenType.PropertyName or JsonTokenType.String => reader.GetString(),
                    JsonTokenType.Number or JsonTokenType.True or JsonTokenType.False => Encoding.UTF8.GetString(reader.ValueSpan),
                    _ => null,
                };
                node = new ManifestNode(line, line, scalar);
            }

            if (!TryAddNode(ancestors.Count == 0 ? null : ancestors.Peek(), node, ref root))
            {
                return InvalidDocument();
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return Stopwatch.GetElapsedTime(started) >= timeout ? TimedOut() : root ?? InvalidDocument();
    }

    private static bool TryAddNode(ManifestNode? parent, ManifestNode node, ref ManifestNode? root)
    {
        if (parent is null)
        {
            root ??= node;
            return true;
        }

        return parent.AddChild(node);
    }

    private static Result<ManifestNode> InvalidDocument() =>
        Failure("The manifest is malformed or has an invalid alias.", ManifestDocumentConstants.InvalidDocument);

    private static Result<ManifestNode> NodeLimitExceeded() =>
        Failure("The manifest exceeds the node bound.", ManifestDocumentConstants.NodeLimitExceeded);

    private static Result<ManifestNode> TimedOut() =>
        Failure("The manifest parse exceeded its time limit.", ManifestDocumentConstants.ParseTimedOut);

    private static Result<ManifestNode> Failure(string message, string code) =>
        Result.Fail<ManifestNode>(OperationError.UnprocessableInput(message, code));
}
