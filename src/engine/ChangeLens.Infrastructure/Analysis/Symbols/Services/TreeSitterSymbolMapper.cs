using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Helpers;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Infrastructure.Analysis.Symbols.Models;
using TreeSitter;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Services;

/// <summary>
///     Maps Tree-sitter query captures to language-neutral declarations, test declarations, and references.
/// </summary>
internal static class TreeSitterSymbolMapper
{
    private const int MaximumSyntaxErrorSpans = 200;

    /// <summary>
    ///     Maps one parsed syntax tree and its query matches to the extraction result.
    /// </summary>
    /// <param name="root">The parsed root node. Cannot be <see langword="null" />.</param>
    /// <param name="matches">The query matches to consume once. Cannot be <see langword="null" />.</param>
    /// <param name="grammar">The resolved grammar metadata. Cannot be <see langword="null" />.</param>
    /// <param name="path">The repository-relative path. Cannot be <see langword="null" />.</param>
    /// <returns>The extracted structure and diagnostics.</returns>
    internal static SymbolExtractionResult Map(
        Node root,
        IEnumerable<QueryMatch> matches,
        TreeSitterGrammar grammar,
        string path)
    {
        var errorNodes = CollectErrorNodes(root);
        var symbols = new List<DeclaredSymbol>();
        var tests = new List<TestDeclaration>();
        var references = new List<SymbolReference>();
        var referenceKeys = new HashSet<(string Name, SymbolReferenceKind Kind, string? Container)>();
        var testKeys = new HashSet<(string Name, int Line, TestFramework? Framework)>();
        var importSources = new HashSet<string>(StringComparer.Ordinal);
        var pendingTypeScriptTests = new List<(string Name, int Line)>();
        var truncated = false;
        foreach (var match in matches)
        {
            Node? definition = null;
            string? kindName = null;
            Node? nameNode = null;
            Node? testDeclaration = null;
            Node? testNameNode = null;
            string? testCallee = null;
            Node? referenceContainer = null;
            string? importSource = null;
            var attributes = new List<string>();
            var calls = new List<string>();
            var imports = new List<string>();
            var identifiers = new List<string>();
            foreach (var capture in match.Captures)
            {
                switch (capture.Name)
                {
                    case "symbol.name":
                        nameNode = capture.Node;
                        break;
                    case "test.name":
                        testNameNode = capture.Node;
                        break;
                    case "test.declaration":
                        testDeclaration = capture.Node;
                        break;
                    case "test.attribute":
                        attributes.Add(capture.Node.Text);
                        break;
                    case "test.callee":
                        testCallee = capture.Node.Text;
                        break;
                    case "reference.import":
                        imports.Add(capture.Node.Text);
                        break;
                    case "reference.import_source":
                        importSource = capture.Node.Text;
                        break;
                    case "reference.call":
                        calls.Add(capture.Node.Text);
                        break;
                    case "reference.container":
                        referenceContainer = capture.Node;
                        break;
                    case "reference.identifier":
                        identifiers.Add(capture.Node.Text);
                        break;
                    default:
                        if (capture.Name.StartsWith("symbol.", StringComparison.Ordinal))
                        {
                            kindName = capture.Name["symbol.".Length..];
                            definition = capture.Node;
                        }

                        break;
                }
            }

            if (importSource is not null)
            {
                importSources.Add(importSource);
            }

            var container = referenceContainer is null ? null : Normalize(referenceContainer.Text);
            foreach (var import in imports)
            {
                AddReference(
                    references, referenceKeys, NormalizeImport(grammar.LanguageId, import),
                    SymbolReferenceKind.Imported, null, ref truncated);
            }

            foreach (var call in calls)
            {
                AddReference(references, referenceKeys, Normalize(call), SymbolReferenceKind.Called, container, ref truncated);
            }

            foreach (var identifier in identifiers)
            {
                AddReference(references, referenceKeys, Normalize(identifier), SymbolReferenceKind.Identifier, null, ref truncated);
            }

            if (definition is not null && kindName is not null && nameNode is not null)
            {
                AddSymbol(symbols, definition, kindName, nameNode, grammar, errorNodes, ref truncated);
            }

            if (testDeclaration is not null && testNameNode is not null)
            {
                AddTestDeclaration(
                    tests, testKeys, testDeclaration, testNameNode, testCallee, attributes,
                    pendingTypeScriptTests, grammar, path, ref truncated);
            }
        }

        if (pendingTypeScriptTests.Count > 0)
        {
            var framework = TypeScriptFramework(importSources);
            foreach (var (name, line) in pendingTypeScriptTests)
            {
                AddTest(tests, testKeys, name, line, framework, ref truncated);
            }
        }

        var syntaxErrorSpans = errorNodes
            .Take(MaximumSyntaxErrorSpans)
            .Select(node => new SymbolLineSpan(StartLine(node), EndLine(node)))
            .ToArray();
        var diagnostics = new SymbolExtractionDiagnostics(
            symbols.Count,
            symbols.Count(symbol => symbol.HasSyntaxError),
            tests.Count,
            references.Count,
            syntaxErrorSpans,
            truncated);
        return new SymbolExtractionResult(symbols, tests, references, diagnostics);
    }

    private static void AddSymbol(
        List<DeclaredSymbol> symbols,
        Node definition,
        string kindName,
        Node nameNode,
        TreeSitterGrammar grammar,
        IReadOnlyList<Node> errorNodes,
        ref bool truncated)
    {
        if (IsInLocalScope(definition, grammar))
        {
            return;
        }

        if (symbols.Count >= SymbolLimits.MaximumSymbolsPerFile)
        {
            truncated = true;
            return;
        }

        var name = Normalize(nameNode.Text);
        if (name.Length == 0)
        {
            return;
        }

        var kind = AdjustKind(MapKind(kindName), definition, grammar);
        symbols.Add(new DeclaredSymbol(
            name,
            ResolveContainer(definition, grammar),
            kind,
            StartLine(definition),
            EndLine(definition),
            Intersects(definition, errorNodes)));
    }

    private static void AddTestDeclaration(
        List<TestDeclaration> tests,
        HashSet<(string Name, int Line, TestFramework? Framework)> testKeys,
        Node declaration,
        Node nameNode,
        string? callee,
        IReadOnlyList<string> attributes,
        List<(string Name, int Line)> pendingTypeScriptTests,
        TreeSitterGrammar grammar,
        string path,
        ref bool truncated)
    {
        var name = Normalize(nameNode.Text);
        if (name.Length == 0)
        {
            return;
        }

        var line = StartLine(nameNode);
        switch (grammar.LanguageId)
        {
            case SymbolLanguageIds.CSharp:
                var csharpFramework = CSharpFramework(attributes);
                if (csharpFramework is not null)
                {
                    AddTest(tests, testKeys, name, line, csharpFramework.Value, ref truncated);
                }

                break;
            case SymbolLanguageIds.TypeScript:
            case SymbolLanguageIds.JavaScript:
                if ((callee is "test" or "it") && IsTypeScriptTestPath(path))
                {
                    pendingTypeScriptTests.Add((name, line));
                }

                break;
            case SymbolLanguageIds.Python:
                if (name.StartsWith("test_", StringComparison.Ordinal))
                {
                    var className = FindAncestor(declaration, "class_definition")?.GetChildForField("name")?.Text;
                    var framework = className is not null && className.StartsWith("Test", StringComparison.Ordinal)
                        ? TestFramework.Unittest
                        : TestFramework.Pytest;
                    AddTest(tests, testKeys, name, line, framework, ref truncated);
                }

                break;
            case SymbolLanguageIds.Go:
                if (path.EndsWith("_test.go", StringComparison.OrdinalIgnoreCase) && IsGoTestName(name))
                {
                    AddTest(tests, testKeys, name, line, TestFramework.GoTest, ref truncated);
                }

                break;
            case SymbolLanguageIds.Rust:
                if (HasRustTestAttribute(declaration))
                {
                    AddTest(tests, testKeys, name, line, TestFramework.RustTest, ref truncated);
                }

                break;
        }
    }

    private static void AddTest(
        List<TestDeclaration> tests,
        HashSet<(string Name, int Line, TestFramework? Framework)> testKeys,
        string name,
        int line,
        TestFramework? framework,
        ref bool truncated)
    {
        if (tests.Count >= SymbolLimits.MaximumTestDeclarationsPerFile)
        {
            truncated = true;
            return;
        }

        if (testKeys.Add((name, line, framework)))
        {
            tests.Add(new TestDeclaration(name, line, framework));
        }
    }

    private static void AddReference(
        List<SymbolReference> references,
        HashSet<(string Name, SymbolReferenceKind Kind, string? Container)> keys,
        string name,
        SymbolReferenceKind kind,
        string? container,
        ref bool truncated)
    {
        if (name.Length == 0)
        {
            return;
        }

        if (references.Count >= SymbolLimits.MaximumReferencesPerFile)
        {
            truncated = true;
            return;
        }

        if (keys.Add((name, kind, container)))
        {
            references.Add(new SymbolReference(name, kind, container));
        }
    }

    private static SymbolKind MapKind(string kindName) => kindName switch
    {
        "type" => SymbolKind.Type,
        "interface" => SymbolKind.Interface,
        "method" => SymbolKind.Method,
        "function" => SymbolKind.Function,
        "property" => SymbolKind.Property,
        "field" => SymbolKind.Field,
        "module" => SymbolKind.Module,
        "constant" => SymbolKind.Constant,
        _ => SymbolKind.Function,
    };

    private static SymbolKind AdjustKind(SymbolKind kind, Node definition, TreeSitterGrammar grammar)
    {
        if (grammar.LanguageId == SymbolLanguageIds.CSharp && kind == SymbolKind.Field && IsConstField(definition))
        {
            return SymbolKind.Constant;
        }

        if (grammar.LanguageId == SymbolLanguageIds.Python
            && kind == SymbolKind.Function
            && FindAncestor(definition, "class_definition") is not null)
        {
            return SymbolKind.Method;
        }

        if (grammar.LanguageId == SymbolLanguageIds.Rust
            && kind == SymbolKind.Function
            && (FindAncestor(definition, "impl_item") is not null || FindAncestor(definition, "trait_item") is not null))
        {
            return SymbolKind.Method;
        }

        if ((grammar.LanguageId == SymbolLanguageIds.TypeScript || grammar.LanguageId == SymbolLanguageIds.JavaScript)
            && kind == SymbolKind.Field
            && definition.Type == "lexical_declaration"
            && definition.Text.TrimStart().StartsWith("const ", StringComparison.Ordinal))
        {
            return SymbolKind.Constant;
        }

        return kind;
    }

    private static bool IsConstField(Node definition)
    {
        foreach (var child in definition.Children)
        {
            if (child.Type == "modifier" && child.Text == "const")
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInLocalScope(Node definition, TreeSitterGrammar grammar)
    {
        if (grammar.LocalScopeNodeTypes.Count == 0)
        {
            return false;
        }

        for (var current = definition.Parent; current is not null; current = current.Parent)
        {
            if (grammar.LocalScopeNodeTypes.Contains(current.Type))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ResolveContainer(Node definition, TreeSitterGrammar grammar)
    {
        if (grammar.LanguageId == SymbolLanguageIds.Go && definition.Type == "method_declaration")
        {
            var receiverType = FindDescendant(definition.GetChildForField("receiver"), "type_identifier");
            if (receiverType is not null)
            {
                return Normalize(receiverType.Text);
            }
        }

        for (var current = definition.Parent; current is not null; current = current.Parent)
        {
            if (!grammar.ContainerNodeTypes.Contains(current.Type))
            {
                continue;
            }

            var nameNode = current.Type == "impl_item"
                ? current.GetChildForField("type")
                : current.GetChildForField("name");
            if (nameNode is not null)
            {
                return Normalize(nameNode.Text);
            }
        }

        return null;
    }

    private static Node? FindAncestor(Node? node, string type)
    {
        for (var current = node?.Parent; current is not null; current = current.Parent)
        {
            if (current.Type == type)
            {
                return current;
            }
        }

        return null;
    }

    private static Node? FindDescendant(Node? node, string type)
    {
        if (node is null)
        {
            return null;
        }

        var stack = new Stack<Node>();
        stack.Push(node);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current.Type == type)
            {
                return current;
            }

            foreach (var child in current.Children)
            {
                stack.Push(child);
            }
        }

        return null;
    }

    private static bool HasRustTestAttribute(Node function)
    {
        for (var sibling = function.PreviousNamedSibling; sibling is not null && sibling.Type == "attribute_item";
             sibling = sibling.PreviousNamedSibling)
        {
            var text = sibling.Text.Trim();
            var arguments = text.IndexOf('(');
            if (arguments >= 0)
            {
                text = text[..arguments];
            }

            var normalized = text.Trim('#', '[', ']').Trim();
            if (normalized == "test" || normalized.EndsWith("::test", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTypeScriptTestPath(string path)
    {
        if (path.Contains(".test.", StringComparison.OrdinalIgnoreCase)
            || path.Contains(".spec.", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var segments = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (segments[index].Equals("tests", StringComparison.OrdinalIgnoreCase)
                || segments[index].Equals("test", StringComparison.OrdinalIgnoreCase)
                || segments[index].Equals("__tests__", StringComparison.OrdinalIgnoreCase)
                || segments[index].EndsWith(".Tests", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGoTestName(string name) =>
        name.StartsWith("Test", StringComparison.Ordinal)
        || name.StartsWith("Benchmark", StringComparison.Ordinal)
        || name.StartsWith("Fuzz", StringComparison.Ordinal);

    private static TestFramework? CSharpFramework(IReadOnlyList<string> attributes)
    {
        foreach (var attribute in attributes)
        {
            switch (AttributeName(attribute))
            {
                case "Fact":
                case "Theory":
                    return TestFramework.Xunit;
                case "Test":
                case "TestCase":
                    return TestFramework.Nunit;
                case "TestMethod":
                case "DataTestMethod":
                    return TestFramework.Mstest;
            }
        }

        return null;
    }

    private static string AttributeName(string attribute)
    {
        var text = attribute.Trim();
        var arguments = text.IndexOf('(');
        if (arguments >= 0)
        {
            text = text[..arguments];
        }

        var separator = text.LastIndexOf('.');
        return separator >= 0 ? text[(separator + 1)..].Trim() : text;
    }

    private static TestFramework? TypeScriptFramework(IReadOnlySet<string> importSources)
    {
        if (importSources.Any(source => source.Contains("playwright", StringComparison.OrdinalIgnoreCase)))
        {
            return TestFramework.Playwright;
        }

        if (importSources.Any(source => source.Contains("vitest", StringComparison.OrdinalIgnoreCase)))
        {
            return TestFramework.Vitest;
        }

        if (importSources.Any(source => source.Contains("jest", StringComparison.OrdinalIgnoreCase)))
        {
            return TestFramework.Jest;
        }

        return importSources.Any(source => source.Contains("mocha", StringComparison.OrdinalIgnoreCase))
            ? TestFramework.Mocha
            : null;
    }

    private static string NormalizeImport(string languageId, string text)
    {
        var value = text.Trim();
        switch (languageId)
        {
            case SymbolLanguageIds.CSharp:
                value = value.TrimEnd(';').Trim();
                if (value.StartsWith("global ", StringComparison.Ordinal))
                {
                    value = value["global ".Length..];
                }

                if (value.StartsWith("using ", StringComparison.Ordinal))
                {
                    value = value["using ".Length..];
                }

                if (value.StartsWith("static ", StringComparison.Ordinal))
                {
                    value = value["static ".Length..];
                }

                var equals = value.IndexOf('=');
                if (equals >= 0)
                {
                    value = value[(equals + 1)..];
                }

                return Normalize(value.Split('.').LastOrDefault() ?? value);
            case SymbolLanguageIds.Go:
                return Normalize(value.Trim('"').Split('/').LastOrDefault() ?? value);
            case SymbolLanguageIds.Rust:
                return Normalize(value.Split("::", StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? value);
            case SymbolLanguageIds.Python:
                return Normalize(value.Split('.').LastOrDefault() ?? value);
            default:
                return Normalize(value);
        }
    }

    private static string Normalize(string value) => SymbolNameNormalizer.Normalize(value);

    private static bool Intersects(Node definition, IReadOnlyList<Node> errorNodes)
    {
        foreach (var errorNode in errorNodes)
        {
            if (definition.StartIndex <= errorNode.EndIndex && errorNode.StartIndex <= definition.EndIndex)
            {
                return true;
            }
        }

        return false;
    }

    private static List<Node> CollectErrorNodes(Node root)
    {
        var errors = new List<Node>();
        var stack = new Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.IsError || node.IsMissing)
            {
                errors.Add(node);
            }

            for (var index = node.Children.Count - 1; index >= 0; index--)
            {
                stack.Push(node.Children[index]);
            }
        }

        return errors;
    }

    private static int StartLine(Node node) => node.StartPosition.Row + 1;

    private static int EndLine(Node node) =>
        node.EndPosition.Column == 0 && node.EndPosition.Row > node.StartPosition.Row
            ? node.EndPosition.Row
            : node.EndPosition.Row + 1;
}
