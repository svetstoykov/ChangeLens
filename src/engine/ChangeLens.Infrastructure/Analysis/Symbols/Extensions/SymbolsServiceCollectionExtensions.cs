using ChangeLens.Core.Analysis.Symbols.Interfaces;
using ChangeLens.Infrastructure.Analysis.Symbols.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Infrastructure.Analysis.Symbols.Extensions;

/// <summary>
///     Registers the Tree-sitter symbol extraction adapter.
/// </summary>
public static class SymbolsServiceCollectionExtensions
{
    /// <summary>
    ///     Adds the Tree-sitter grammar catalog, embedded query packs, and singleton symbol extractor.
    /// </summary>
    /// <param name="services">The service collection to configure. Cannot be <see langword="null" />.</param>
    /// <returns>The supplied service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
    public static IServiceCollection AddSymbolsInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<TreeSitterLanguageCatalog>();
        services.AddSingleton<TreeSitterQueryPackProvider>();
        services.AddSingleton<ISymbolExtractor>(serviceProvider => new TreeSitterSymbolExtractor(
            serviceProvider.GetRequiredService<TreeSitterLanguageCatalog>(),
            serviceProvider.GetRequiredService<TreeSitterQueryPackProvider>(),
            serviceProvider.GetRequiredService<ILogger<TreeSitterSymbolExtractor>>()));
        return services;
    }
}
