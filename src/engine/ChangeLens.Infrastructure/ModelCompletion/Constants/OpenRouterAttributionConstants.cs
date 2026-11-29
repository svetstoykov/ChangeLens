namespace ChangeLens.Infrastructure.ModelCompletion.Constants;

/// <summary>
///     Provides the OpenRouter app-attribution headers sent with completion requests to the OpenRouter host.
/// </summary>
internal static class OpenRouterAttributionConstants
{
    /// <summary>The endpoint host that receives the attribution headers.</summary>
    internal const string Host = "openrouter.ai";

    /// <summary>The header that carries the application URL.</summary>
    internal const string RefererHeaderName = "HTTP-Referer";

    /// <summary>The application URL sent in the referer header.</summary>
    internal const string Referer = "https://github.com/svetstoykov/ChangeLens";

    /// <summary>The header that carries the application name.</summary>
    internal const string TitleHeaderName = "X-OpenRouter-Title";

    /// <summary>The application name sent in the title header.</summary>
    internal const string Title = "ChangeLens";
}
