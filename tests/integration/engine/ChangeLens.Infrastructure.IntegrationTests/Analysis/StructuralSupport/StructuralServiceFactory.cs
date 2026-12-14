using ChangeLens.Core.Analysis.RelatedTests.Services;
using ChangeLens.Core.Analysis.RepositoryProfile.Services;
using ChangeLens.Core.Analysis.Snapshots.Models;
using ChangeLens.Core.Analysis.Snapshots.Services;
using ChangeLens.Core.Analysis.Symbols.Services;
using ChangeLens.Infrastructure.Analysis.Symbols.Services;
using ChangeLens.Infrastructure.Git.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChangeLens.Infrastructure.IntegrationTests.Analysis.StructuralSupport;

/// <summary>
///     Creates the real structural services that integration tests run against.
/// </summary>
internal static class StructuralServiceFactory
{
    /// <summary>
    ///     The parse budget structural integration tests allow one source file or manifest, so a cold-start JIT under
    ///     parallel test load cannot turn a semantic check into a timeout. Timeout behavior is asserted separately with a
    ///     zero budget.
    /// </summary>
    private static readonly TimeSpan DefaultParseTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     Creates a frozen-tree reader factory over the installed Git executable.
    /// </summary>
    /// <param name="options">The reader bounds, or <see langword="null" /> for defaults.</param>
    /// <returns>The reader factory.</returns>
    internal static FrozenGitTreeReaderFactory CreateReaderFactory(FrozenGitTreeReaderOptions? options = null) =>
        new(new GitCliCommandRunner(), options ?? new FrozenGitTreeReaderOptions(), NullLoggerFactory.Instance);

    /// <summary>
    ///     Creates the real Tree-sitter symbol extractor.
    /// </summary>
    /// <param name="logger">The extractor logger, or <see langword="null" /> for a null logger.</param>
    /// <param name="parseTimeout">The parse timeout, or <see langword="null" /> for the integration-test bound.</param>
    /// <returns>The symbol extractor.</returns>
    internal static TreeSitterSymbolExtractor CreateExtractor(
        ILogger<TreeSitterSymbolExtractor>? logger = null,
        TimeSpan? parseTimeout = null) =>
        new(
            new TreeSitterLanguageCatalog(),
            new TreeSitterQueryPackProvider(),
            logger ?? NullLogger<TreeSitterSymbolExtractor>.Instance,
            parseTimeout ?? DefaultParseTimeout);

    /// <summary>
    ///     Creates the repository profile service.
    /// </summary>
    /// <param name="readerFactory">The frozen-tree reader factory. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The profile logger, or <see langword="null" /> for a null logger.</param>
    /// <returns>The repository profile service.</returns>
    internal static RepositoryProfileService CreateProfileService(
        FrozenGitTreeReaderFactory readerFactory,
        ILogger<RepositoryProfileService>? logger = null) =>
        new(readerFactory, logger ?? NullLogger<RepositoryProfileService>.Instance, DefaultParseTimeout);

    /// <summary>
    ///     Creates the enclosing-symbol index service.
    /// </summary>
    /// <param name="readerFactory">The frozen-tree reader factory. Cannot be <see langword="null" />.</param>
    /// <param name="extractor">The symbol extractor. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The index logger, or <see langword="null" /> for a null logger.</param>
    /// <returns>The symbol index service.</returns>
    internal static SymbolIndexService CreateIndexService(
        FrozenGitTreeReaderFactory readerFactory,
        TreeSitterSymbolExtractor extractor,
        ILogger<SymbolIndexService>? logger = null) =>
        new(readerFactory, extractor, logger ?? NullLogger<SymbolIndexService>.Instance);

    /// <summary>
    ///     Creates the related-test discovery service.
    /// </summary>
    /// <param name="readerFactory">The frozen-tree reader factory. Cannot be <see langword="null" />.</param>
    /// <param name="extractor">The symbol extractor. Cannot be <see langword="null" />.</param>
    /// <param name="logger">The discovery logger, or <see langword="null" /> for a null logger.</param>
    /// <returns>The related-test discovery service.</returns>
    internal static RelatedTestDiscoveryService CreateDiscoveryService(
        FrozenGitTreeReaderFactory readerFactory,
        TreeSitterSymbolExtractor extractor,
        ILogger<RelatedTestDiscoveryService>? logger = null) =>
        new(readerFactory, extractor, logger ?? NullLogger<RelatedTestDiscoveryService>.Instance);
}
