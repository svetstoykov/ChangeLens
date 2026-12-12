using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Symbols.Models;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.Snapshots.Support;
using ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;
using Xunit;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.Symbols;

/// <summary>
///     Verifies enclosing-symbol resolution against real frozen Git fixtures.
/// </summary>
public sealed class SymbolIndexServiceIntegrationTests
{
    /// <summary>
    ///     Resolves the innermost clean symbol on the after side and the before side.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesAfterAndBeforeSymbols()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed client", [
            ("src/PaymentClient.cs", """
public class PaymentClient
{
    public void Refund()
    {
        Helper.Run();
    }
}
"""),
        ]);
        var after = StructuralSnapshotFixture.CommitFiles(repository, "change client", [
            ("src/PaymentClient.cs", """
public class PaymentClient
{
    public void Process()
    {
        Helper.Run();
    }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, before, after, [StructuralSnapshotFixture.Modified(repository, before, after, "src/PaymentClient.cs")]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());
        var path = Path.GetFullPath(repository.RootPath);

        var afterResult = await service.FindEnclosingAsync(
            path, snapshot, new SymbolCitation("src/PaymentClient.cs", SymbolSide.After, 4, 4), TestContext.Current.CancellationToken);
        var beforeResult = await service.FindEnclosingAsync(
            path, snapshot, new SymbolCitation("src/PaymentClient.cs", SymbolSide.Before, 4, null), TestContext.Current.CancellationToken);

        Assert.True(afterResult.IsSuccess);
        Assert.True(beforeResult.IsSuccess);
        var afterSymbol = Assert.IsType<DeclaredSymbol>(afterResult.Data!.Symbol);
        Assert.Equal("Process", afterSymbol.Name);
        Assert.Equal("PaymentClient", afterSymbol.ContainerName);
        Assert.Equal(3, afterSymbol.StartLine);
        Assert.Equal(6, afterSymbol.EndLine);
        Assert.Equal("csharp", afterResult.Data.Language);
        Assert.Contains("csharp", afterResult.Data.Diagnostics.Summary);
        Assert.True(afterResult.Data.Diagnostics.DeclarationsParsed >= 2);
        var beforeSymbol = Assert.IsType<DeclaredSymbol>(beforeResult.Data!.Symbol);
        Assert.Equal("Refund", beforeSymbol.Name);
    }

    /// <summary>
    ///     Resolves a before-side symbol for a renamed file cited by its original path.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesBeforeSymbolOnRenamedFile()
    {
        using var repository = new TemporaryGitRepository();
        var before = StructuralSnapshotFixture.CommitFiles(repository, "seed renamed client", [
            ("src/OldClient.cs", """
public class OldClient
{
    public void Refund()
    {
        Helper.Run();
    }
}
"""),
        ]);
        repository.Move("src/OldClient.cs", "src/NewClient.cs");
        var after = StructuralSnapshotFixture.CommitFiles(repository, "rename and modify client", [
            ("src/NewClient.cs", """
public class NewClient
{
    public void Process()
    {
        Helper.Run();
    }
}
"""),
        ]);
        var rename = SnapshotManifestEntryFixtures.CreateEntry(
            repository, before, after, "src/OldClient.cs", "src/NewClient.cs", SnapshotChangeCategory.Renamed);
        var snapshot = StructuralSnapshotFixture.CreateManifest(repository, before, after, [rename]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.FindEnclosingAsync(
            Path.GetFullPath(repository.RootPath),
            snapshot,
            new SymbolCitation("src/OldClient.cs", SymbolSide.Before, 4, 4),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var symbol = Assert.IsType<DeclaredSymbol>(result.Data!.Symbol);
        Assert.Equal("Refund", symbol.Name);
        Assert.Equal("OldClient", symbol.ContainerName);
        Assert.Null(result.Data.Diagnostics.SkipReason);
    }

    /// <summary>
    ///     Resolves the innermost nested declaration rather than its enclosing type.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesInnermostNestedDeclaration()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed nested", [
            ("src/Outer.cs", """
public class Outer
{
    public void Inner()
    {
        var value = 1;
    }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, head, head, [StructuralSnapshotFixture.Added(repository, head, "src/Outer.cs")]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.FindEnclosingAsync(
            Path.GetFullPath(repository.RootPath),
            snapshot,
            new SymbolCitation("src/Outer.cs", SymbolSide.After, 5, 5),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var symbol = Assert.IsType<DeclaredSymbol>(result.Data!.Symbol);
        Assert.Equal("Inner", symbol.Name);
        Assert.Equal(SymbolKind.Method, symbol.Kind);
    }

    /// <summary>Asynchronously resolves the OpenAPI operation that encloses an after-side citation.</summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ResolvesOpenApiOperation()
    {
        const string manifestPath = "api/openapi.yaml";
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "add OpenAPI operations", [
            (manifestPath, """
                openapi: 3.1.0
                paths:
                  /users/{id}:
                    get:
                      summary: Read a user
                      responses:
                        '200':
                          description: User found
                    delete:
                      summary: Delete a user
                """),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, head, head, [StructuralSnapshotFixture.Added(repository, head, manifestPath)]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.FindEnclosingAsync(
            repository.RootPath, snapshot, new SymbolCitation(manifestPath, SymbolSide.After, 7, 7), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var symbol = Assert.IsType<DeclaredSymbol>(result.Data!.Symbol);
        Assert.Equal("GET /users/{id}", symbol.Name);
        Assert.Equal("/users/{id}", symbol.ContainerName);
        Assert.Equal(SymbolKind.Function, symbol.Kind);
        Assert.Equal(4, symbol.StartLine);
        Assert.Equal(8, symbol.EndLine);
    }

    /// <summary>
    ///     Returns no symbol when the focus line is inside a syntax-error span.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ReturnsNoneInsideSyntaxErrorSpan()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed broken", [
            ("src/Broken.cs", """
public class Broken
{
    void M( { }
}
"""),
        ]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, head, head, [StructuralSnapshotFixture.Added(repository, head, "src/Broken.cs")]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());

        var result = await service.FindEnclosingAsync(
            Path.GetFullPath(repository.RootPath),
            snapshot,
            new SymbolCitation("src/Broken.cs", SymbolSide.After, 3, 3),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Data!.Symbol);
        Assert.Equal("focus line is inside a syntax-error span", result.Data.Diagnostics.SkipReason);
    }

    /// <summary>
    ///     Returns no symbol for an unsupported language or a path outside the snapshot.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Fact]
    public async Task FindEnclosingAsync_ReturnsNoneForUnsupportedLanguageAndUnknownPath()
    {
        using var repository = new TemporaryGitRepository();
        var head = StructuralSnapshotFixture.CommitFiles(repository, "seed notes", [("README.md", "# Notes\n")]);
        var snapshot = StructuralSnapshotFixture.CreateManifest(
            repository, head, head, [StructuralSnapshotFixture.Added(repository, head, "README.md")]);
        var service = StructuralServiceFactory.CreateIndexService(
            StructuralServiceFactory.CreateReaderFactory(), StructuralServiceFactory.CreateExtractor());
        var path = Path.GetFullPath(repository.RootPath);

        var unsupported = await service.FindEnclosingAsync(
            path, snapshot, new SymbolCitation("README.md", SymbolSide.After, 1, null), TestContext.Current.CancellationToken);
        var unknown = await service.FindEnclosingAsync(
            path, snapshot, new SymbolCitation("src/Missing.cs", SymbolSide.After, 1, null), TestContext.Current.CancellationToken);

        Assert.True(unsupported.IsSuccess);
        Assert.Null(unsupported.Data!.Symbol);
        Assert.Null(unsupported.Data.Language);
        Assert.Equal("unsupported language", unsupported.Data.Diagnostics.SkipReason);
        Assert.True(unknown.IsSuccess);
        Assert.Null(unknown.Data!.Symbol);
        Assert.Equal("citation path is not part of the snapshot", unknown.Data.Diagnostics.SkipReason);
    }
}
