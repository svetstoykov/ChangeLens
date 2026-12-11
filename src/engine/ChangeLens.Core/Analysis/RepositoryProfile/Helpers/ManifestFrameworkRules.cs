using ChangeLens.Core.Analysis.RepositoryProfile.Constants;

namespace ChangeLens.Core.Analysis.RepositoryProfile.Helpers;

/// <summary>
///     Provides package-name normalization and framework recognition for manifest readers.
/// </summary>
internal static class ManifestFrameworkRules
{
    private static readonly Dictionary<string, string> NodeFrameworks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["react"] = "React",
        ["react-dom"] = "React",
        ["next"] = "Next.js",
        ["vite"] = "Vite",
        ["vue"] = "Vue",
        ["svelte"] = "Svelte",
        ["astro"] = RepositoryProfileConstants.AstroFrameworkName,
        ["@angular/core"] = "Angular",
        ["nuxt"] = "Nuxt",
    };

    private static readonly Dictionary<string, string> NodeTestFrameworks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vitest"] = "Vitest",
        ["jest"] = "Jest",
        ["playwright"] = "Playwright",
        ["@playwright/test"] = "Playwright",
        ["mocha"] = "Mocha",
        ["ava"] = "AVA",
    };

    private static readonly Dictionary<string, string> PythonFrameworks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["flask"] = "Flask",
        ["django"] = "Django",
        ["fastapi"] = "FastAPI",
        ["aiohttp"] = "Aiohttp",
        ["starlette"] = "Starlette",
        ["pydantic"] = "Pydantic",
    };

    private static readonly Dictionary<string, string> GoFrameworks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gin"] = "Gin",
        ["echo"] = "Echo",
        ["fiber"] = "Fiber",
        ["chi"] = "Chi",
        ["mux"] = "Gorilla Mux",
        ["gorm"] = "GORM",
        ["cobra"] = "Cobra",
    };

    private static readonly Dictionary<string, string> RustFrameworks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tauri"] = "Tauri",
        ["tokio"] = "Tokio",
        ["serde"] = "Serde",
        ["actix-web"] = "Actix Web",
        ["axum"] = "Axum",
        ["rocket"] = "Rocket",
        ["warp"] = "Warp",
    };

    /// <summary>
    ///     Returns the package name from a Python or Go dependency expression.
    /// </summary>
    /// <param name="requirement">The dependency expression. Cannot be <see langword="null" />.</param>
    /// <returns>The bare package name, or <see langword="null" /> when the expression declares none.</returns>
    internal static string? PackageNameFromRequirement(string requirement)
    {
        ArgumentNullException.ThrowIfNull(requirement);
        var trimmed = requirement.Trim().Trim('"', '\'', ',', '[', ']');
        if (trimmed.Length == 0 || trimmed.StartsWith('#') || trimmed.StartsWith('-'))
        {
            return null;
        }

        var end = trimmed.IndexOfAny([' ', '[', '<', '>', '=', '!', '~', ';', '@', '(', ',']);
        var name = (end < 0 ? trimmed : trimmed[..end]).Trim();
        return name.Length == 0 ? null : name;
    }

    /// <summary>
    ///     Returns the final segment of a module path.
    /// </summary>
    /// <param name="modulePath">The module path. Cannot be <see langword="null" />.</param>
    /// <returns>The final non-empty segment, or the trimmed path when it has none.</returns>
    internal static string LastModuleSegment(string modulePath)
    {
        ArgumentNullException.ThrowIfNull(modulePath);
        var segments = modulePath.Trim().Trim('"').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return modulePath.Trim();
        }

        var index = segments.Length - 1;
        if (index > 0
            && segments[index].Length > 1
            && segments[index][0] == 'v'
            && segments[index][1..].All(char.IsAsciiDigit))
        {
            index--;
        }

        return segments[index];
    }

    /// <summary>
    ///     Adds every recognized Node framework for a package name.
    /// </summary>
    /// <param name="packageName">The declared package name. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    internal static void AddNodeFrameworks(string packageName, EcosystemFactsBuilder facts)
    {
        if (NodeFrameworks.TryGetValue(packageName, out var framework))
        {
            facts.AddFramework(framework);
        }

        if (NodeTestFrameworks.TryGetValue(packageName, out var testFramework))
        {
            facts.AddTestFramework(testFramework);
        }
    }

    /// <summary>
    ///     Adds every recognized Python framework for a package name.
    /// </summary>
    /// <param name="packageName">The declared package name. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    internal static void AddPythonFrameworks(string packageName, EcosystemFactsBuilder facts)
    {
        if (PythonFrameworks.TryGetValue(packageName, out var framework))
        {
            facts.AddFramework(framework);
        }

        if (packageName.Equals("pytest", StringComparison.OrdinalIgnoreCase))
        {
            facts.AddTestFramework("pytest");
        }
    }

    /// <summary>
    ///     Adds every recognized Go framework for a module path segment.
    /// </summary>
    /// <param name="modulePath">The declared module path. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    internal static void AddGoFrameworks(string modulePath, EcosystemFactsBuilder facts)
    {
        var segment = LastModuleSegment(modulePath);
        if (GoFrameworks.TryGetValue(segment, out var framework))
        {
            facts.AddFramework(framework);
        }
    }

    /// <summary>
    ///     Adds every recognized Rust framework for a crate name.
    /// </summary>
    /// <param name="crateName">The declared crate name. Cannot be <see langword="null" />.</param>
    /// <param name="facts">The ecosystem facts to update. Cannot be <see langword="null" />.</param>
    internal static void AddRustFrameworks(string crateName, EcosystemFactsBuilder facts)
    {
        if (RustFrameworks.TryGetValue(crateName, out var framework))
        {
            facts.AddFramework(framework);
        }
    }
}
