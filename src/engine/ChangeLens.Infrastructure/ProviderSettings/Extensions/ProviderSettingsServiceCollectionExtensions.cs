using ChangeLens.Core.ProviderSettings.Interfaces;
using ChangeLens.Infrastructure.LocalState.Models;
using ChangeLens.Infrastructure.ProviderSettings.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ChangeLens.Infrastructure.ProviderSettings.Extensions;

/// <summary>
///     Registers provider profile persistence services.
/// </summary>
public static class ProviderSettingsServiceCollectionExtensions
{
    /// <summary>
    ///     Adds the scoped file-backed provider profile store.
    /// </summary>
    /// <param name="services">The service collection to configure. Cannot be <see langword="null" />.</param>
    /// <returns>The supplied service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
    public static IServiceCollection AddProviderSettingsInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IProviderProfileStore>(serviceProvider =>
            new FileProviderProfileStore(
                serviceProvider.GetRequiredService<LocalStatePaths>().DirectoryPath,
                serviceProvider.GetRequiredService<ILogger<FileProviderProfileStore>>()));
        return services;
    }
}
