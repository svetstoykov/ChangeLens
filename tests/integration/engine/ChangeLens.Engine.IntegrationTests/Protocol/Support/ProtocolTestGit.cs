using System.Diagnostics;
using System.Globalization;

namespace ChangeLens.Engine.IntegrationTests.Protocol.Support;

/// <summary>
///     Runs controlled Git commands and owns temporary repository roots for protocol tests.
/// </summary>
internal static class ProtocolTestGit
{
    /// <summary>Gets the path of the scripted Git process fixture copied into the test output.</summary>
    internal static string FixtureExecutablePath =>
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "ChangeLens.GitProcessFixture.exe" : "ChangeLens.GitProcessFixture");

    /// <summary>Creates an empty temporary root directory.</summary>
    /// <returns>The full path of the created directory.</returns>
    internal static string CreateTemporaryRoot() =>
        Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "ChangeLens.Engine.IntegrationTests", Guid.NewGuid().ToString("N"))).FullName;

    /// <summary>Deletes a temporary root directory when it exists.</summary>
    /// <param name="path">The directory to delete.</param>
    internal static void DeleteTemporaryRoot(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    /// <summary>Runs Git non-interactively in the C locale within 15 seconds and requires an exit code.</summary>
    /// <param name="arguments">The Git arguments.</param>
    /// <param name="expectedExitCode">The required exit code.</param>
    /// <returns>The captured standard output.</returns>
    /// <exception cref="TimeoutException">Git did not exit within 15 seconds.</exception>
    /// <exception cref="InvalidOperationException">Git did not start or exited with another code.</exception>
    internal static string Run(IReadOnlyList<string> arguments, int expectedExitCode = 0)
    {
        var startInfo = new ProcessStartInfo("git")
        {
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        startInfo.Environment["GCM_INTERACTIVE"] = "Never";
        startInfo.Environment["GIT_PAGER"] = "cat";
        startInfo.Environment["PAGER"] = "cat";
        startInfo.Environment["LC_ALL"] = "C";
        startInfo.Environment["LANG"] = "C";

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("The controlled Git process could not be started.");
        var standardOutputTask = process.StandardOutput.ReadToEndAsync();
        var standardErrorTask = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit((int)TimeSpan.FromSeconds(15).TotalMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            throw new TimeoutException("The controlled Git process exceeded its allowed time.");
        }

        var standardOutput = standardOutputTask.GetAwaiter().GetResult();
        var standardError = standardErrorTask.GetAwaiter().GetResult();
        if (process.ExitCode != expectedExitCode)
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Controlled Git exited with {process.ExitCode}: {standardError}"));
        }

        return standardOutput;
    }
}
