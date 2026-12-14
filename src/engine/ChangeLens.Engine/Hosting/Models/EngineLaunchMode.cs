namespace ChangeLens.Engine.Hosting.Models;

/// <summary>
///     Represents the launch mode the engine process was started with.
/// </summary>
/// <param name="IsDesktop">
///     <see langword="true" /> when the process was started by the desktop shell and resolves provider settings from the
///     saved profile; otherwise, <see langword="false" />.
/// </param>
internal sealed record EngineLaunchMode(bool IsDesktop);
