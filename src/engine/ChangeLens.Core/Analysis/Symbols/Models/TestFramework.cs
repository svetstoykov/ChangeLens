namespace ChangeLens.Core.Analysis.Symbols.Models;

/// <summary>
///     Defines the recognized test frameworks for AST-confirmed test declarations.
/// </summary>
public enum TestFramework
{
    /// <summary>
    ///     The xUnit framework for C#.
    /// </summary>
    Xunit,

    /// <summary>
    ///     The NUnit framework for C#.
    /// </summary>
    Nunit,

    /// <summary>
    ///     The MSTest framework for C#.
    /// </summary>
    Mstest,

    /// <summary>
    ///     The Vitest framework for TypeScript and JavaScript.
    /// </summary>
    Vitest,

    /// <summary>
    ///     The Jest framework for TypeScript and JavaScript.
    /// </summary>
    Jest,

    /// <summary>
    ///     The Playwright test framework for TypeScript and JavaScript.
    /// </summary>
    Playwright,

    /// <summary>
    ///     The Mocha framework for TypeScript and JavaScript.
    /// </summary>
    Mocha,

    /// <summary>
    ///     The pytest framework for Python.
    /// </summary>
    Pytest,

    /// <summary>
    ///     The standard-library unittest framework for Python.
    /// </summary>
    Unittest,

    /// <summary>
    ///     The standard-library testing package for Go.
    /// </summary>
    GoTest,

    /// <summary>
    ///     The built-in test harness for Rust.
    /// </summary>
    RustTest,
}
