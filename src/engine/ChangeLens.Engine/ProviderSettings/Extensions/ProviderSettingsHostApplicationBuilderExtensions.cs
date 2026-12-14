using ChangeLens.Engine.ProviderSettings.Interfaces;
using ChangeLens.Engine.ProviderSettings.Services;
using ChangeLens.Infrastructure.ProviderSettings.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ChangeLens.Engine.ProviderSettings.Extensions;

/// <summary>
///     Registers provider settings services on <see cref="HostApplicationBuilder" />.
/// </summary>
internal static class ProviderSettingsHostApplicationBuilderExtensions
{
    /// <summary>Registers provider profile persistence, model catalog, and settings action services.</summary>
    /// <param name="builder">The host application builder to configure. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder" /> is <see langword="null" />.</exception>
    internal static void AddProviderSettingsServices(this HostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddProviderSettingsInfrastructure();
        builder.Services.AddScoped<IProviderSettingsService, ProviderSettingsService>();
    }
}
