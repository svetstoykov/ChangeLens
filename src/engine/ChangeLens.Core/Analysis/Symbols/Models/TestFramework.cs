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

    /// <summary>The JUnit framework for Java.</summary>
    Junit,

    /// <summary>The TestNG framework for Java.</summary>
    Testng,

    /// <summary>The Kotest framework for Kotlin.</summary>
    Kotest,

    /// <summary>The GoogleTest framework for C++.</summary>
    GoogleTest,

    /// <summary>The Catch2 framework for C++.</summary>
    Catch2,

    /// <summary>The Unity framework for C.</summary>
    Unity,

    /// <summary>The Check framework for C.</summary>
    Check,

    /// <summary>The PHPUnit framework for PHP.</summary>
    Phpunit,

    /// <summary>The Pest framework for PHP.</summary>
    Pest,

    /// <summary>The RSpec framework for Ruby.</summary>
    Rspec,

    /// <summary>The Minitest framework for Ruby.</summary>
    Minitest,

    /// <summary>The ScalaTest framework for Scala.</summary>
    Scalatest,

    /// <summary>The MUnit framework for Scala.</summary>
    Munit,

    /// <summary>The Bats framework for shell.</summary>
    Bats,

    /// <summary>The Pester framework for PowerShell.</summary>
    Pester,

    /// <summary>The Expecto framework for F#.</summary>
    Expecto,
}
