using System.Text.RegularExpressions;
using ChangeLens.Core.Analysis.RelatedTests.Constants;
using ChangeLens.Core.Analysis.Symbols.Constants;
using ChangeLens.Core.Analysis.Symbols.Models;
using TreeSitter;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Helpers;

/// <summary>Recognizes framework test declarations in bundled grammar captures.</summary>
internal static partial class AdditionalTestDeclarationRules
{
    private static readonly HashSet<string> KotestSpecTypes = new(StringComparer.Ordinal)
    {
        "AnnotationSpec", "BehaviorSpec", "DescribeSpec", "ExpectSpec", "FeatureSpec", "FreeSpec", "FunSpec",
        "ShouldSpec", "StringSpec", "WordSpec",
    };

    /// <summary>Recognizes a test in a captured declaration and resolves its name and line.</summary>
    /// <param name="language">The grammar selector.</param>
    /// <param name="path">The repository-relative source path.</param>
    /// <param name="declaration">The captured test declaration.</param>
    /// <param name="name">The name, literal, or declarator inside the capture.</param>
    /// <param name="callee">The called name or type marker, when present.</param>
    /// <param name="attributes">The captured annotation names.</param>
    /// <param name="batsNames">The test names from Bats headers, indexed by source line.</param>
    /// <returns>The test declaration, or <see langword="null" /> when the capture is not a test.</returns>
    internal static TestDeclaration? GetTest(
        string language,
        string path,
        Node declaration,
        Node name,
        string? callee,
        IReadOnlyList<string> attributes,
        IReadOnlyDictionary<int, string>? batsNames)
    {
        var line = name.StartPosition.Row + 1;
        switch (language)
        {
            case SymbolLanguageIds.Java:
                return attributes.Any(attribute => attribute.Split('.')[^1] is
                    "Test" or "ParameterizedTest" or "RepeatedTest" or "TestFactory")
                    ? new TestDeclaration(name.Text, line, null)
                    : null;
            case SymbolLanguageIds.C:
                return CTest(name, callee, line);
            case SymbolLanguageIds.Cpp:
                return CppTest(declaration, name, callee);
            case SymbolLanguageIds.Php:
                return PhpTest(path, declaration, name, callee, line);
            case SymbolLanguageIds.Ruby:
                return RubyTest(path, declaration, name, callee, line);
            case SymbolLanguageIds.Scala:
                return (declaration.Type == "infix_expression" ? callee == "in" : IsScalaTestCall(declaration, callee))
                    && HasAncestor(declaration, "class_definition")
                    ? new TestDeclaration(Unquote(name.Text), line, null)
                    : null;
            case SymbolLanguageIds.Bash:
                return name.Text == TreeSitterSourcePreparation.BatsFunctionName
                    && batsNames is not null && batsNames.TryGetValue(line, out var batsName)
                    ? new TestDeclaration(batsName, line, TestFramework.Bats)
                    : null;
            case SymbolLanguageIds.Kotlin:
                return KotlinTest(declaration, name, callee, attributes, line);
            case SymbolLanguageIds.FSharp:
                return FSharpTest(declaration, name, callee, attributes, line);
            case SymbolLanguageIds.PowerShell:
                return path.EndsWith(RelatedTestConstants.PesterTestSuffix, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(callee, "It", StringComparison.OrdinalIgnoreCase)
                    && name.NamedChildren.Any(child => child.Type == "verbatim_string_characters"
                        || (child.Type == "expandable_string_literal" && child.NamedChildren.Count == 0))
                    ? new TestDeclaration(Unquote(name.Text), line, TestFramework.Pester)
                    : null;
            default:
                return null;
        }
    }

    private static TestDeclaration? KotlinTest(
        Node declaration, Node name, string? callee, IReadOnlyList<string> attributes, int line)
    {
        if (declaration.Type == "function_declaration")
        {
            return attributes.Any(attribute => attribute.Split('.')[^1] == "Test")
                ? new TestDeclaration(Unquote(name.Text), line, TestFramework.Junit)
                : null;
        }

        if (callee is not (null or "test" or "should" or "it")
            || name.NamedChildren.Any(child => child.Type != "string_content"))
        {
            return null;
        }

        for (var ancestor = declaration.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor.Type == "class_declaration")
            {
                var spec = ancestor.NamedChildren.Where(child => child.Type == "delegation_specifier")
                    .SelectMany(child => child.NamedChildren)
                    .Select(type => type.Type == "constructor_invocation"
                        ? type.NamedChildren.FirstOrDefault(child => child.Type == "user_type")
                        : type)
                    .Any(type => type?.NamedChildren.LastOrDefault(child => child.Type == "type_identifier") is { } identifier
                        && KotestSpecTypes.Contains(identifier.Text));
                return spec ? new TestDeclaration(Unquote(name.Text), line, TestFramework.Kotest) : null;
            }
        }

        return null;
    }

    private static TestDeclaration? FSharpTest(
        Node declaration, Node name, string? callee, IReadOnlyList<string> attributes, int line)
    {
        if (callee is null)
        {
            foreach (var attribute in attributes)
            {
                var attributeName = attribute.Split('(', ' ')[0].Split('.')[^1];
                var framework = attributeName switch
                {
                    "Fact" or "Theory" or "FactAttribute" or "TheoryAttribute" => TestFramework.Xunit,
                    "Test" or "TestCase" or "TestAttribute" or "TestCaseAttribute" => TestFramework.Nunit,
                    _ => (TestFramework?)null,
                };
                if (framework is { } recognized)
                {
                    return new TestDeclaration(name.Text, line, recognized);
                }
            }

            return null;
        }

        var call = callee.Split('.')[^1];
        if (call is not ("testCase" or "test" or "testList"))
        {
            return null;
        }

        if (call == "testList"
            && declaration.Parent is { Type: "application_expression" } application
            && application.NamedChildren.LastOrDefault() is { Type: "list_expression" } list
            && list.NamedChildren.Count > 0)
        {
            return null;
        }

        return new TestDeclaration(Unquote(name.Text.TrimStart('@')), line, TestFramework.Expecto);
    }

    /// <summary>Resolves the test framework for declarations whose syntax is shared.</summary>
    /// <param name="language">The grammar selector.</param>
    /// <param name="importSources">The captured import sources.</param>
    /// <returns>The inferred framework, or <see langword="null" /> for generic tests.</returns>
    internal static TestFramework? DefaultFramework(string language, IReadOnlySet<string> importSources) =>
        language switch
        {
            SymbolLanguageIds.Java => importSources.Any(source => HasImportPrefix(source, "org.testng"))
                ? TestFramework.Testng
                : TestFramework.Junit,
            SymbolLanguageIds.C => importSources.Any(source =>
                Path.GetFileName(source.Trim('<', '>', '"')).Equals("unity.h", StringComparison.Ordinal))
                ? TestFramework.Unity
                : null,
            SymbolLanguageIds.Scala => importSources.Contains("munit") ? TestFramework.Munit : TestFramework.Scalatest,
            _ => null,
        };

    /// <summary>Returns the source span of an applied Expecto case, including its body when present.</summary>
    /// <param name="declaration">The label-bearing application.</param>
    /// <returns>The enclosing case expression or the label-bearing application.</returns>
    internal static Node ExpectoCaseSpan(Node declaration)
    {
        var parent = declaration.Parent;
        if (parent?.NamedChildren.FirstOrDefault()?.StartIndex == declaration.StartIndex
            && (parent.Type is "application_expression" or "ce_expression"
                || (parent.Type == "infix_expression" && parent.NamedChildren.Any(child => child.Type == "infix_op" && child.Text == "<|"))))
        {
            return parent;
        }

        return declaration;
    }

    /// <summary>Identifies the implicit terminator at a Catch2 macro header.</summary>
    /// <param name="node">The candidate missing syntax node.</param>
    /// <returns>Whether a Catch2 body follows the terminator.</returns>
    internal static bool IsCatch2Separator(Node node) =>
        node.IsMissing && node.Type == ";" && node.Parent is { } parent && Catch2Body(parent) is not null;

    /// <summary>Identifies GoogleTest macros that introduce a test body.</summary>
    /// <param name="name">The macro name.</param>
    /// <returns>Whether the macro declares a GoogleTest case.</returns>
    internal static bool IsGoogleTestMacro(string name) => name is "TEST" or "TEST_F" or "TEST_P" or "TYPED_TEST";

    private static TestDeclaration? CTest(Node declarator, string? returnType, int line)
    {
        if (returnType == "START_TEST"
            && declarator.Type == "parenthesized_declarator"
            && declarator.NamedChildren.FirstOrDefault() is { Type: "identifier" } checkName)
        {
            return new TestDeclaration(checkName.Text, line, TestFramework.Check);
        }

        if (returnType != "void"
            || declarator.Type != "function_declarator"
            || declarator.GetChildForField("declarator") is not { Type: "identifier" } name
            || !name.Text.StartsWith("test_", StringComparison.Ordinal))
        {
            return null;
        }

        var parameters = declarator.GetChildForField("parameters")?.NamedChildren
            .Where(node => node.Type != "comment").ToArray();
        return parameters is [{ Type: "parameter_declaration" } parameter]
            && parameter.GetChildForField("type") is { Text: "void" }
            && parameter.GetChildForField("declarator") is null
            ? new TestDeclaration(name.Text, line, null)
            : null;
    }

    private static TestDeclaration? CppTest(Node declaration, Node name, string? callee)
    {
        var line = declaration.StartPosition.Row + 1;
        if (callee is not null && IsGoogleTestMacro(callee) && declaration.GetChildForField("type") is null)
        {
            var parameters = name.NamedChildren.Where(node => node.Type != "comment").ToArray();
            if (parameters is [{ Type: "parameter_declaration" } suite, { Type: "parameter_declaration" } test]
                && suite.GetChildForField("type") is { Type: "type_identifier" } suiteName
                && test.GetChildForField("type") is { Type: "type_identifier" } testName
                && suite.GetChildForField("declarator") is null
                && test.GetChildForField("declarator") is null)
            {
                return new TestDeclaration($"{suiteName.Text}.{testName.Text}", line, TestFramework.GoogleTest);
            }
        }

        return (callee is "TEST_CASE" or "SCENARIO") && Catch2Body(declaration) is { HasError: false }
            ? new TestDeclaration(Unquote(name.Text), line, TestFramework.Catch2)
            : null;
    }

    private static Node? Catch2Body(Node statement)
    {
        if (statement.Type != "expression_statement"
            || statement.Children.LastOrDefault() is not { IsMissing: true, Type: ";" }
            || statement.NamedChildren.FirstOrDefault() is not { Type: "call_expression" } call
            || call.GetChildForField("function") is not { Type: "identifier", Text: "TEST_CASE" or "SCENARIO" }
            || call.GetChildForField("arguments")?.NamedChildren.FirstOrDefault(child => child.Type != "comment")
                is not { Type: "string_literal" })
        {
            return null;
        }

        var next = statement.NextNamedSibling;
        while (next is { Type: "comment" })
        {
            next = next.NextNamedSibling;
        }

        return next is { Type: "compound_statement" } ? next : null;
    }

    private static TestDeclaration? PhpTest(string path, Node declaration, Node name, string? callee, int line)
    {
        if (callee is "test" or "it")
        {
            return StaticLabel(name, line, TestFramework.Pest);
        }

        if (declaration.Type != "method_declaration"
            || !path.EndsWith("Test.php", StringComparison.OrdinalIgnoreCase)
            || declaration.Parent?.Parent?.Type != "class_declaration"
            || declaration.NamedChildren.Any(child => child.Type == "visibility_modifier" && child.Text != "public"))
        {
            return null;
        }

        var comment = declaration.PreviousNamedSibling;
        return name.Text.StartsWith("test", StringComparison.Ordinal)
            || HasPhpTestAttribute(declaration)
            || (comment is { Type: "comment" } && comment.Text.StartsWith("/**", StringComparison.Ordinal)
                && PhpDocTestTag().IsMatch(comment.Text))
            ? new TestDeclaration(name.Text, line, TestFramework.Phpunit)
            : null;
    }

    private static bool HasPhpTestAttribute(Node declaration)
    {
        var attributes = declaration.GetChildForField("attributes");
        return attributes is not null && attributes.NamedChildren
            .SelectMany(group => group.NamedChildren)
            .Any(attribute => attribute.NamedChildren.FirstOrDefault()?.Text.Split('\\')[^1] == "Test");
    }

    private static TestDeclaration? RubyTest(string path, Node declaration, Node name, string? callee, int line)
    {
        if (declaration.Type == "call" && declaration.GetChildForField("receiver") is null)
        {
            if ((callee is "it" or "specify" or "example") && path.EndsWith("_spec.rb", StringComparison.OrdinalIgnoreCase))
            {
                return StaticLabel(name, line, TestFramework.Rspec);
            }

            return callee == "test" && path.EndsWith("_test.rb", StringComparison.OrdinalIgnoreCase)
                ? StaticLabel(name, line, TestFramework.Minitest)
                : null;
        }

        return declaration.Type == "method" && name.Text.StartsWith("test_", StringComparison.Ordinal)
            ? new TestDeclaration(name.Text, line, TestFramework.Minitest)
            : null;
    }

    private static TestDeclaration? StaticLabel(Node name, int line, TestFramework framework) =>
        name.NamedChildren.All(child => child.Type is "string_content" or "escape_sequence")
            ? new TestDeclaration(Unquote(name.Text), line, framework)
            : null;

    private static bool IsScalaTestCall(Node declaration, string? callee) =>
        (callee is "test" or "it")
        && !(declaration.Parent is { Type: "call_expression" } parent
            && parent.GetChildForField("function")?.StartIndex == declaration.StartIndex);

    private static string Unquote(string value)
    {
        if (value.Length >= 6 && value.StartsWith("\"\"\"", StringComparison.Ordinal)
            && value.EndsWith("\"\"\"", StringComparison.Ordinal))
        {
            return value[3..^3];
        }

        return value.Length >= 2 && value[0] is '"' or '\'' && value[0] == value[^1] ? value[1..^1] : value;
    }

    private static bool HasAncestor(Node node, string type)
    {
        for (var ancestor = node.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor.Type == type)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasImportPrefix(string source, string prefix) =>
        source.Equals(prefix, StringComparison.Ordinal) || source.StartsWith($"{prefix}.", StringComparison.Ordinal);

    [GeneratedRegex(@"(?<!\w)@test\b", RegexOptions.CultureInvariant)]
    private static partial Regex PhpDocTestTag();
}
