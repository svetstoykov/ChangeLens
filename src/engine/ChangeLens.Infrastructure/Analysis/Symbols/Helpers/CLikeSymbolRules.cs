using ChangeLens.Core.Analysis.Symbols.Models;
using TreeSitter;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Helpers;

/// <summary>Resolves declaration names through C and C++ declarator nodes.</summary>
internal static class CLikeSymbolRules
{
    /// <summary>Identifies type definitions and standalone forward declarations.</summary>
    /// <param name="node">The captured syntax node.</param>
    /// <returns>Whether the capture declares a type.</returns>
    internal static bool IsTypeDeclaration(Node node) =>
        node.Type is not ("class_specifier" or "struct_specifier" or "union_specifier" or "enum_specifier")
        || node.GetChildForField("body") is not null
        || node.Parent?.Type is "translation_unit" or "declaration_list" or "field_declaration_list"
            or "preproc_if" or "preproc_ifdef" or "preproc_else" or "preproc_elif";

    /// <summary>Finds the declared name and classifies a declarator by its innermost binding.</summary>
    /// <param name="declarator">The outer declarator syntax node.</param>
    /// <param name="kind">The symbol kind requested by the query.</param>
    /// <param name="cpp">Whether the declarator uses the C++ grammar.</param>
    /// <returns>The name, inferred kind, and optional qualifier. The name is absent for unmatched declarators.</returns>
    internal static (Node? Name, SymbolKind Kind, string? Scope) ResolveDeclarator(
        Node declarator, SymbolKind kind, bool cpp)
    {
        Node? name = declarator;
        Node? binding = null;
        string? scope = null;
        while (name is not null)
        {
            switch (name.Type)
            {
                case "identifier":
                case "field_identifier":
                case "type_identifier":
                case "operator_name":
                case "destructor_name":
                case "operator_cast":
                    var isFunction = binding?.Type == "function_declarator" || name.Type == "operator_cast";
                    if (kind == SymbolKind.Function && !isFunction)
                    {
                        return (null, kind, scope);
                    }

                    if (cpp && kind == SymbolKind.Field && isFunction)
                    {
                        kind = SymbolKind.Method;
                    }

                    return (name, kind, scope);
                case "qualified_identifier":
                    if (name.GetChildForField("scope") is { } qualifier)
                    {
                        scope = scope is null ? qualifier.Text : $"{scope}::{qualifier.Text}";
                    }

                    name = name.GetChildForField("name");
                    break;
                case "template_function":
                case "template_method":
                    name = name.GetChildForField("name");
                    break;
                case "attributed_declarator":
                case "parenthesized_declarator":
                    name = name.NamedChildren.FirstOrDefault();
                    break;
                case "reference_declarator":
                    binding = name;
                    name = name.NamedChildren.FirstOrDefault();
                    break;
                case "init_declarator":
                    name = name.GetChildForField("declarator");
                    break;
                default:
                    binding = name;
                    name = name.GetChildForField("declarator");
                    break;
            }
        }

        return (null, kind, scope);
    }

    /// <summary>Identifies C++ member functions from their qualifier or enclosing type.</summary>
    /// <param name="declaration">The function declaration.</param>
    /// <param name="scope">The explicit qualifier, when present.</param>
    /// <param name="namespaces">The namespace names declared in the file.</param>
    /// <returns>Whether the function is classified as a method.</returns>
    internal static bool IsCppMethod(Node declaration, string? scope, IReadOnlySet<string> namespaces)
    {
        if (scope is not null)
        {
            return !namespaces.Contains(scope);
        }

        for (var parent = declaration.Parent; parent is not null; parent = parent.Parent)
        {
            switch (parent.Type)
            {
                case "friend_declaration":
                    return false;
                case "class_specifier":
                case "struct_specifier":
                case "union_specifier":
                    return true;
            }
        }

        return false;
    }
}
