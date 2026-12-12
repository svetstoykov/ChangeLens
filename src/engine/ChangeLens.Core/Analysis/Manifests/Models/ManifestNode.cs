namespace ChangeLens.Core.Analysis.Manifests.Models;

/// <summary>Represents literal manifest data and its inclusive source lines.</summary>
internal sealed class ManifestNode(int startLine, int endLine, string? scalar = null, bool mapping = false, bool sequence = false)
{
    internal static readonly IReadOnlyDictionary<string, ManifestNode> EmptyProperties = new Dictionary<string, ManifestNode>();
    private readonly Dictionary<string, ManifestNode>? _properties = mapping ? new(StringComparer.Ordinal) : null;
    private readonly List<ManifestNode>? _items = sequence ? [] : null;
    private ManifestNode? _pendingKey;

    internal int StartLine { get; private set; } = startLine;
    internal int EndLine { get; set; } = endLine;
    internal int NodeWeight { get; set; } = 1;
    internal string? Scalar { get; } = scalar;
    internal bool IsMapping => this._properties is not null;
    internal bool IsSequence => this._items is not null;
    internal IReadOnlyDictionary<string, ManifestNode> Properties => this._properties ?? EmptyProperties;
    internal IReadOnlyList<ManifestNode> Items => this._items is null ? [] : this._items;

    internal ManifestNode? Get(string key) => this._properties?.GetValueOrDefault(key);

    internal bool AddChild(ManifestNode child)
    {
        this.NodeWeight += child.NodeWeight;
        this.EndLine = Math.Max(this.EndLine, child.EndLine);
        if (this._properties is null)
        {
            this._items!.Add(child);
            return true;
        }

        if (this._pendingKey is null)
        {
            this._pendingKey = child;
            return true;
        }

        var key = this._pendingKey;
        this._pendingKey = null;
        child.StartLine = key.StartLine;
        return key.Scalar is null || this._properties.TryAdd(key.Scalar, child);
    }
}
