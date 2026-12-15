using System.Net.Http;
using ChangeLens.Core.ModelCompletion.Interfaces;
using ChangeLens.Core.ProviderSettings.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Constants;
using ChangeLens.Infrastructure.ModelCompletion.Models;
using ChangeLens.Infrastructure.ModelCompletion.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ChangeLens.Infrastructure.ModelCompletion.Extensions;

/// <summary>
///     Registers the model completion adapters and selects one from the configured provider.
/// </summary>
public static class ModelCompletionServiceCollectionExtensions
{
    /// <summary>
    ///     Adds the typed completion HTTP clients and the scoped provider-neutral completion port.
    /// </summary>
    /// <param name="services">The service collection to configure. Cannot be <see langword="null" />.</param>
    /// <returns>The supplied service collection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
    public static IServiceCollection AddModelCompletionInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddHttpClient(ModelCompletionRouteConstants.LocalHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false });
        services.AddHttpClient<OpenAiCompatibleModelCompletionClient>()
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddHttpClient<AnthropicMessagesModelCompletionClient>()
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddScoped<IModelCompletionClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ModelCompletionOptions>>().Value;
            return string.Equals(options.Provider?.Trim(), ProviderSettingsConstants.AnthropicProvider, StringComparison.Ordinal)
                ? serviceProvider.GetRequiredService<AnthropicMessagesModelCompletionClient>()
                : serviceProvider.GetRequiredService<OpenAiCompatibleModelCompletionClient>();
        });
        return services;
    }
}
