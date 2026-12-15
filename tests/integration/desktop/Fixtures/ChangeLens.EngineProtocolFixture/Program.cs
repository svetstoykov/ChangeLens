using System.Text.Json;

var mode = args.FirstOrDefault() ?? "success";
var repositoryRequestLogPath = args.Skip(1).FirstOrDefault();
var requestCount = 0;

while (await Console.In.ReadLineAsync() is { } requestLine)
{
    using var request = JsonDocument.Parse(requestLine);
    var requestId = request.RootElement.GetProperty("requestId").GetString()
        ?? throw new InvalidOperationException("The fixture request identifier is required.");
    var action = request.RootElement.GetProperty("action").GetString();

    if (action == "repositories.open")
    {
        var expectedRequest = JsonSerializer.Serialize(new
        {
            protocolVersion = 1,
            requestId,
            action = "repositories.open",
            parameters = new
            {
                path = "/projects/change_lens",
            },
        });

        if (requestLine != expectedRequest)
        {
            throw new InvalidOperationException("The repository request does not match the expected shape.");
        }

        if (repositoryRequestLogPath is not null)
        {
            await File.AppendAllTextAsync(
                repositoryRequestLogPath,
                requestLine + Environment.NewLine);
        }
    }
    else if (action is "repositories.restoreLast" or "repositories.listRecent" or
             "repositories.removeRecent" or "preferences.getColorTheme" or
             "preferences.setColorTheme")
    {
        ValidateLocalStateRequest(requestLine, requestId, action);
    }
    else if (action is "comparisons.listTargets" or "comparisons.prepare" or "comparisons.checkFreshness")
    {
        ValidateComparisonRequest(requestLine, request.RootElement, requestId, action);
    }
    else if (action is "analysis.start" or "analysis.getActive" or "analysis.getLast" or "analysis.pollRun" or
             "analysis.cancel" or "analysis.listChangedFiles" or "analysis.getFileContent" or
             "analysis.listRuns" or "analysis.deleteRun")
    {
        ValidateAnalysisRequest(requestLine, request.RootElement, requestId, action);
    }
    else if (action is "providerSettings.get" or "providerSettings.models" or
             "providerSettings.testAndSave" or "providerSettings.remove")
    {
        ValidateProviderSettingsRequest(request.RootElement, requestId, action);
    }
    else if (action != "engine.checkStatus")
    {
        throw new InvalidOperationException("The fixture received an unsupported action.");
    }

    requestCount++;

    if (mode == "timeout-once" && requestId == "desktop-1")
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        continue;
    }

    if (mode == "repository-delay-first" && requestId == "desktop-1")
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        continue;
    }

    if (mode == "comparison-delay-first" && requestId == "desktop-1")
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        continue;
    }

    if (mode == "analysis-delay-first" && requestId == "desktop-1")
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        continue;
    }

    if (mode == "exit")
    {
        return;
    }

    if (mode == "invalid-json")
    {
        await Console.Out.WriteLineAsync("not-json");
        await Console.Out.FlushAsync();
        continue;
    }

    if (mode == "invalid-utf8")
    {
        await using var output = Console.OpenStandardOutput();
        await output.WriteAsync(new byte[] { 0xff, 0x0a });
        await output.FlushAsync();
        continue;
    }

    if (mode == "oversized")
    {
        await Console.Out.WriteLineAsync(new string('a', 2 * 1024 * 1024 + 1));
        await Console.Out.FlushAsync();
        continue;
    }

    if (mode == "correlation")
    {
        await WriteStatusResultAsync("other-request");
        continue;
    }

    if (mode == "uncorrelated-error-once" && requestCount == 1)
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "error",
            requestId = (string?)null,
            errors = new[]
            {
                new
                {
                    type = "Validation",
                    code = "protocol.invalidRequest",
                    message = "The request does not match the engine protocol schema.",
                },
            },
        });
        continue;
    }

    if (mode == "ordered-error-once" && requestCount == 1)
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "error",
            requestId,
            errors = new[]
            {
                new
                {
                    type = "Validation",
                    code = "fixture.first",
                    message = "The first fixture value is invalid.",
                },
                new
                {
                    type = "Conflict",
                    code = "fixture.second",
                    message = "The second fixture value conflicts with current state.",
                },
            },
        });
        continue;
    }

    if (action == "repositories.open")
    {
        if (mode == "repository-ordered-error-once" && requestCount == 1)
        {
            await WriteOrderedErrorAsync(requestId);
            continue;
        }

        await WriteRepositoryResultAsync(requestId, mode, requestCount);
        continue;
    }

    if (action is "repositories.restoreLast" or "repositories.listRecent" or
        "repositories.removeRecent" or "preferences.getColorTheme" or
        "preferences.setColorTheme")
    {
        await WriteLocalStateResultAsync(requestId, action, mode);
        continue;
    }

    if (action.StartsWith("comparisons.", StringComparison.Ordinal))
    {
        if (mode == "comparison-ordered-error-once" && requestCount == 1)
        {
            await WriteOrderedErrorAsync(requestId);
            continue;
        }

        await WriteComparisonResultAsync(requestId, action, mode);
        continue;
    }

    if (action.StartsWith("analysis.", StringComparison.Ordinal))
    {
        if (mode == "analysis-ordered-error-once" && requestCount == 1)
        {
            await WriteAnalysisUnknownRunErrorAsync(requestId);
            continue;
        }

        await WriteAnalysisResultAsync(requestId, action, mode);
        continue;
    }

    if (action.StartsWith("providerSettings.", StringComparison.Ordinal))
    {
        await WriteProviderSettingsResultAsync(requestId, action, request.RootElement, mode, requestCount);
        continue;
    }

    await WriteStatusResultAsync(requestId);
}

if (mode == "record-eof")
{
    if (repositoryRequestLogPath is null)
    {
        throw new InvalidOperationException("The EOF marker path is required.");
    }

    await File.WriteAllTextAsync(repositoryRequestLogPath, "eof");
}

if (mode == "ignore-eof")
{
    await Task.Delay(Timeout.InfiniteTimeSpan);
}


static void ValidateProviderSettingsRequest(JsonElement request, string requestId, string action)
{
    if (action == "providerSettings.get")
    {
        var expectedGet = JsonSerializer.Serialize(new { protocolVersion = 1, requestId, action });
        if (request.GetRawText() != expectedGet)
        {
            throw new InvalidOperationException("The provider-settings get request does not match the expected shape.");
        }

        return;
    }

    if (!request.TryGetProperty("parameters", out var parameters) || parameters.ValueKind != JsonValueKind.Object)
    {
        throw new InvalidOperationException("The provider-settings request parameters are required.");
    }

    string[] required = action switch
    {
        "providerSettings.models" => ["provider"],
        "providerSettings.remove" => ["expectedRevision"],
        _ => ["expectedRevision", "proposedRevision", "provider", "connection", "model", "contextWindowTokens", "maxOutputTokens"],
    };
    foreach (var name in required)
    {
        if (!parameters.TryGetProperty(name, out _))
        {
            throw new InvalidOperationException($"The provider-settings {action} request is missing {name}.");
        }
    }
}

const string ProviderSettingsRecoveryRevision =
    "8f14e45fceea167a5a36dedd4bea2543f0e6b3b2e4a9c7d1e2f3a4b5c6d7e8f9";

async Task WriteProviderSettingsResultAsync(
    string requestId,
    string action,
    JsonElement request,
    string fixtureMode,
    int currentRequestCount)
{
    if (action == "providerSettings.get")
    {
        if (fixtureMode == "provider-settings-storage-failed")
        {
            await WriteProviderSettingsErrorAsync(requestId, "ExternalDependencyFailure", "providerSettings.storageFailed",
                "The provider profile file could not be accessed.");
            return;
        }

        if (fixtureMode == "provider-settings-unreadable")
        {
            await WriteJsonAsync(new
            {
                protocolVersion = 1,
                type = "result",
                requestId,
                result = new { state = "unreadable", recoveryRevision = ProviderSettingsRecoveryRevision },
            });
            return;
        }

        if (fixtureMode == "provider-settings-configured")
        {
            await WriteJsonAsync(new
            {
                protocolVersion = 1,
                type = "result",
                requestId,
                result = new { state = "configured", profile = ProviderSettingsLocalProfile() },
            });
            return;
        }

        await WriteJsonAsync(new { protocolVersion = 1, type = "result", requestId, result = new { state = "absent" } });
        return;
    }

    if (action == "providerSettings.models")
    {
        var provider = request.GetProperty("parameters").GetProperty("provider").GetString();
        object result = provider == "local"
            ? new { models = Array.Empty<object>(), manualEntryAllowed = true }
            : new
            {
                models = new[]
                {
                    new { id = "fixture-model", displayName = "Fixture Model", contextWindowTokens = 128000, maxOutputTokens = 8192 },
                },
                manualEntryAllowed = true,
            };
        await WriteJsonAsync(new { protocolVersion = 1, type = "result", requestId, result });
        return;
    }

    if (action == "providerSettings.testAndSave")
    {
        if (fixtureMode.StartsWith("provider-settings-test-", StringComparison.Ordinal)
            && fixtureMode.EndsWith("-once", StringComparison.Ordinal)
            && currentRequestCount == 1)
        {
            var kind = fixtureMode["provider-settings-test-".Length..^"-once".Length];
            var (errorType, code, message) = kind switch
            {
                "bad-credentials" => ("Unauthorized", "providerSettings.test.badCredentials", "The provider rejected the supplied credentials."),
                "model-unavailable" => ("ExternalDependencyFailure", "providerSettings.test.modelUnavailable", "The provider did not find the selected model."),
                "invalid-response" => ("ExternalDependencyFailure", "providerSettings.test.invalidResponse", "The provider did not return the required connection-test reply."),
                "rate-limited" => ("ExternalDependencyFailure", "providerSettings.test.rateLimited", "The provider rate limit was reached."),
                "timed-out" => ("Timeout", "providerSettings.test.timedOut", "The provider did not answer before the connection-test deadline."),
                "unreachable" => ("ExternalDependencyFailure", "providerSettings.test.unreachable", "The provider could not be reached."),
                _ => ("ExternalDependencyFailure", "providerSettings.test.requestFailed", "The provider connection test failed."),
            };
            await WriteProviderSettingsErrorAsync(requestId, errorType, code, message);
            return;
        }

        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new { state = "saved", profile = ProviderSettingsLocalProfile() },
        });
        return;
    }

    await WriteJsonAsync(new { protocolVersion = 1, type = "result", requestId, result = new { state = "removed" } });
}

async Task WriteProviderSettingsErrorAsync(string requestId, string errorType, string code, string message)
{
    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "error",
        requestId,
        errors = new[] { new { type = errorType, code, message } },
    });
}

static object ProviderSettingsLocalProfile() => new
{
    revision = "rev-local-0123456789",
    provider = "local",
    connection = "local",
    model = "qwen2.5-coder",
    contextWindowTokens = 32768,
    maxOutputTokens = 8192,
    port = 11434,
    keySaved = false,
    destination = "http://127.0.0.1:11434/v1",
};

async Task WriteStatusResultAsync(string requestId)
{
    JsonElement? result = null;
    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "result",
        requestId,
        result,
    });
}

async Task WriteRepositoryResultAsync(string requestId, string fixtureMode, int currentRequestCount)
{
    const string revision = "0123456789abcdef0123456789abcdef01234567";

    object head = fixtureMode switch
    {
        "repository-detached" => new
        {
            kind = "detached",
            revision,
        },
        "repository-wrong-kind-once" when currentRequestCount == 1 => new
        {
            kind = "other",
            revision,
        },
        "repository-detached-name-once" when currentRequestCount == 1 => new
        {
            kind = "detached",
            name = "main",
            revision,
        },
        "repository-branch-missing-name-once" when currentRequestCount == 1 => new
        {
            kind = "branch",
            revision,
        },
        "repository-blank-branch-once" when currentRequestCount == 1 => new
        {
            kind = "branch",
            name = " ",
            revision,
        },
        "repository-uppercase-revision-once" when currentRequestCount == 1 => new
        {
            kind = "branch",
            name = "main",
            revision = revision.ToUpperInvariant(),
        },
        "repository-short-revision-once" when currentRequestCount == 1 => new
        {
            kind = "branch",
            name = "main",
            revision = "0123456789abcdef",
        },
        "repository-nonhex-revision-once" when currentRequestCount == 1 => new
        {
            kind = "branch",
            name = "main",
            revision = "g123456789abcdef0123456789abcdef01234567",
        },
        _ => new
        {
            kind = "branch",
            name = "main",
            revision,
        },
    };

    var name = fixtureMode == "repository-blank-name-once" && currentRequestCount == 1
        ? " "
        : "change_lens";
    var canonicalPath = fixtureMode == "repository-blank-path-once" && currentRequestCount == 1
        ? "\t"
        : "/projects/change_lens";

    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "result",
        requestId,
        result = new
        {
            repositoryId = "01234567-89ab-cdef-0123-456789abcdef",
            repository = new
            {
                name,
                canonicalPath,
                head,
            },
            preferredTarget = (string?)null,
        },
    });
}

async Task WriteOrderedErrorAsync(string requestId)
{
    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "error",
        requestId,
        errors = new[]
        {
            new
            {
                type = "Validation",
                code = "fixture.first",
                message = "The first fixture value is invalid.",
            },
            new
            {
                type = "Conflict",
                code = "fixture.second",
                message = "The second fixture value conflicts with current state.",
            },
        },
    });
}

static void ValidateLocalStateRequest(string requestLine, string requestId, string action)
{
    object? expectedParameters = action switch
    {
        "repositories.removeRecent" => new
        {
            repositoryId = "01234567-89ab-cdef-0123-456789abcdef",
        },
        "preferences.setColorTheme" => new
        {
            colorTheme = "dark",
        },
        _ => null,
    };
    var expectedRequest = expectedParameters is null
        ? JsonSerializer.Serialize(new
        {
            protocolVersion = 1,
            requestId,
            action,
        })
        : JsonSerializer.Serialize(new
        {
            protocolVersion = 1,
            requestId,
            action,
            parameters = expectedParameters,
        });

    if (requestLine != expectedRequest)
    {
        throw new InvalidOperationException("The local-state request does not match the expected shape.");
    }
}

async Task WriteLocalStateResultAsync(string requestId, string action, string mode)
{
    object? result = action switch
    {
        "repositories.restoreLast" when mode == "local-state-restored" => new
        {
            state = "restored",
            repositoryId = "01234567-89ab-cdef-0123-456789abcdef",
            repository = new
            {
                name = "change_lens",
                canonicalPath = "/projects/change_lens",
                head = new
                {
                    kind = "branch",
                    name = "main",
                    revision = "0123456789abcdef0123456789abcdef01234567",
                },
            },
            preferredTarget = (string?)null,
        },
        "repositories.restoreLast" => new
        {
            state = "none",
        },
        "repositories.listRecent" => new
        {
            lastRepositoryId = "01234567-89ab-cdef-0123-456789abcdef",
            repositories = new[]
            {
                new
                {
                    repositoryId = "01234567-89ab-cdef-0123-456789abcdef",
                    name = "change_lens",
                    canonicalPath = "/projects/change_lens",
                    lastOpenedAtUnixMilliseconds = 1785081600000L,
                    preferredTarget = "refs/remotes/origin/main",
                },
            },
        },
        "preferences.getColorTheme" => new
        {
            colorTheme = "dark",
        },
        _ => null,
    };

    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "result",
        requestId,
        result,
    });
}

static void ValidateComparisonRequest(
    string requestLine,
    JsonElement request,
    string requestId,
    string action)
{
    object expectedParameters = action switch
    {
        "comparisons.listTargets" when request.GetProperty("parameters").TryGetProperty("query", out _) =>
            new
            {
                path = "/projects/change_lens",
                query = "main",
            },
        "comparisons.listTargets" => new
        {
            path = "/projects/change_lens",
        },
        "comparisons.prepare" => new
        {
            path = "/projects/change_lens",
            target = "refs/remotes/origin/main",
        },
        "comparisons.checkFreshness" => new
        {
            path = "/projects/change_lens",
            target = "refs/remotes/origin/main",
            freshnessToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
        },
        _ => throw new InvalidOperationException("The comparison action is not supported by this fixture."),
    };
    var expectedRequest = JsonSerializer.Serialize(new
    {
        protocolVersion = 1,
        requestId,
        action,
        parameters = expectedParameters,
    });

    if (requestLine != expectedRequest)
    {
        throw new InvalidOperationException("The comparison request does not match the expected shape.");
    }
}

static void ValidateAnalysisRequest(
    string requestLine,
    JsonElement request,
    string requestId,
    string action)
{
    object? expectedParameters = action switch
    {
        "analysis.start" => new
        {
            path = "/projects/change_lens",
            target = "refs/remotes/origin/main",
            freshnessToken = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef",
            providerRevision = "rev-local-0123456789",
        },
        "analysis.getActive" or "analysis.getLast" or "analysis.listRuns" => new
        {
            path = "/projects/change_lens",
        },
        "analysis.pollRun" or "analysis.cancel" or "analysis.listChangedFiles" or "analysis.deleteRun" => new
        {
            runId = "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
        },
        "analysis.getFileContent" => new
        {
            runId = "0198a1b2-3c4d-4e5f-8a9b-0123456789ab",
            path = "src/Renamed.cs",
            side = "after",
        },
        _ => throw new InvalidOperationException("The analysis action is not supported by this fixture."),
    };
    var expectedRequest = JsonSerializer.Serialize(new
    {
        protocolVersion = 1,
        requestId,
        action,
        parameters = expectedParameters,
    });

    if (requestLine != expectedRequest)
    {
        throw new InvalidOperationException("The analysis request does not match the expected shape.");
    }
}

async Task WriteAnalysisUnknownRunErrorAsync(string requestId)
{
    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "error",
        requestId,
        errors = new[]
        {
            new
            {
                type = "NotFound",
                code = "analysis.unknownRun",
                message = "No analysis run matches the supplied identifier.",
            },
        },
    });
}

async Task WriteAnalysisResultAsync(string requestId, string action, string fixtureMode)
{
    const string runId = "0198a1b2-3c4d-4e5f-8a9b-0123456789ab";
    const string repositoryId = "5298a1b2-3c4d-4e5f-8a9b-0123456789ab";
    const string head = "0123456789abcdef0123456789abcdef01234567";
    const string targetRevision = "89abcdef0123456789abcdef0123456789abcdef";
    const string token = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    if (action == "analysis.start")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                state = "accepted",
                runId,
                requestedAt = 1720000000000L,
            },
        });
        return;
    }

    if (action == "analysis.getActive")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                state = "active",
                run = AnalysisSummary(runId, repositoryId, head, targetRevision, token, "capturing"),
            },
        });
        return;
    }

    if (action == "analysis.getLast")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                state = "none",
            },
        });
        return;
    }

    if (action == "analysis.listRuns")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                runs = new[]
                {
                    new
                    {
                        runId,
                        requestedAt = 1720000000000L,
                        terminalAt = 1720000000500L,
                        state = "completed",
                        target = "refs/remotes/origin/main",
                        source = "refs/heads/feature",
                        findingCounts = new
                        {
                            critical = 1,
                            warning = 2,
                            question = 3,
                        },
                        excludedUncommittedTotal = 0,
                        freshness = "current",
                    },
                },
            },
        });
        return;
    }

    if (action == "analysis.deleteRun")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                state = "deleted",
            },
        });
        return;
    }

    if (action == "analysis.listChangedFiles")
    {
        if (fixtureMode == "analysis-list-changed-files-missing-kind")
        {
            await WriteJsonAsync(new
            {
                protocolVersion = 1,
                type = "result",
                requestId,
                result = new
                {
                    files = new[]
                    {
                        new
                        {
                            path = "src/Renamed.cs",
                            previousPath = (string?)"src/Original.cs",
                            status = "renamed",
                            withheld = false,
                        },
                    },
                },
            });
            return;
        }

        if (fixtureMode == "analysis-list-changed-files-unknown-kind")
        {
            await WriteJsonAsync(new
            {
                protocolVersion = 1,
                type = "result",
                requestId,
                result = new
                {
                    files = new[]
                    {
                        new
                        {
                            path = "src/Renamed.cs",
                            previousPath = (string?)"src/Original.cs",
                            status = "renamed",
                            withheld = false,
                            kind = "other",
                        },
                    },
                },
            });
            return;
        }

        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                files = new[]
                {
                    new
                    {
                        path = "src/Renamed.cs",
                        previousPath = (string?)"src/Original.cs",
                        status = "renamed",
                        withheld = false,
                        kind = "code",
                    },
                    new
                    {
                        path = "tests/ModifiedTests.cs",
                        previousPath = (string?)null,
                        status = "modified",
                        withheld = false,
                        kind = "test",
                    },
                    new
                    {
                        path = "src/bench/RemovedBenchmark.cs",
                        previousPath = (string?)null,
                        status = "deleted",
                        withheld = false,
                        kind = "benchmark",
                    },
                },
            },
        });
        return;
    }

    if (action == "analysis.getFileContent")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                path = "src/Renamed.cs",
                previousPath = (string?)"src/Original.cs",
                status = "renamed",
                side = "after",
                state = "available",
                text = (string?)"namespace Demo;",
                redactedLineCount = 0,
                changedLines = new[] { new { startLine = 1, endLine = 1 } },
                exceededAnalysisBlobLimit = false,
            },
        });
        return;
    }

    if (action == "analysis.cancel")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = (object?)null,
        });
        return;
    }

    var summary = AnalysisSummary(runId, repositoryId, head, targetRevision, token, "pendingCapture");
    if (fixtureMode == "analysis-invalid-result-once")
    {
        summary = summary with { runId = "not-a-uuid" };
    }

    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "result",
        requestId,
        result = summary,
    });
}

static AnalysisSummaryValue AnalysisSummary(
    string runId,
    string repositoryId,
    string head,
    string targetRevision,
    string token,
    string state)
{
    return new AnalysisSummaryValue(
        runId,
        state,
        new AnalysisRepositoryValue(repositoryId, "change_lens", "/projects/change_lens", head),
        new AnalysisComparisonValue("refs/remotes/origin/main", targetRevision, token),
        1720000000000L,
        null,
        null,
        null,
        false,
        false,
        Array.Empty<object>(),
        null,
        null,
        null,
        null,
        null);
}

async Task WriteComparisonResultAsync(string requestId, string action, string fixtureMode)
{
    const string revision = "0123456789abcdef0123456789abcdef01234567";
    const string targetRevision = "89abcdef0123456789abcdef0123456789abcdef";
    const string token = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    if (action == "comparisons.listTargets")
    {
        if (fixtureMode == "comparison-invalid-result-once")
        {
            await WriteJsonAsync(new
            {
                protocolVersion = 1,
                type = "result",
                requestId,
                result = new
                {
                    targets = new[]
                    {
                        new
                        {
                            kind = "remoteTracking",
                            name = "origin/main",
                            fullName = "refs/tags/main",
                            revision,
                        },
                    },
                    suggestedTarget = (object?)null,
                    nextCursor = (string?)null,
                    targetSetToken = token,
                    unsupportedTargetCount = 0,
                },
            });
            return;
        }

        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                targets = new[]
                {
                    new
                    {
                        kind = "remoteTracking",
                        name = "origin/main",
                        fullName = "refs/remotes/origin/main",
                        revision,
                    },
                },
                suggestedTarget = (object?)null,
                nextCursor = (string?)null,
                targetSetToken = token,
                unsupportedTargetCount = 0,
            },
        });
        return;
    }

    if (action == "comparisons.prepare")
    {
        await WriteJsonAsync(new
        {
            protocolVersion = 1,
            type = "result",
            requestId,
            result = new
            {
                repository = new
                {
                    name = "change_lens",
                    canonicalPath = "/projects/change_lens",
                    head = new
                    {
                        kind = "branch",
                        name = "main",
                        revision,
                    },
                },
                target = new
                {
                    kind = "remoteTracking",
                    name = "origin/main",
                    fullName = "refs/remotes/origin/main",
                    revision = targetRevision,
                },
                mergeBaseRevision = revision,
                currentWorkCommitCount = 3,
                targetOnlyCommitCount = 1,
                changedFileTotal = 7,
                uncommittedFileTotal = 3,
                stagedFileCount = 1,
                unstagedFileCount = 2,
                untrackedFileCount = 1,
                readiness = new
                {
                    state = "ready",
                },
                freshnessToken = token,
            },
        });
        return;
    }

    await WriteJsonAsync(new
    {
        protocolVersion = 1,
        type = "result",
        requestId,
        result = new
        {
            state = "current",
        },
    });
}

async Task WriteJsonAsync<T>(T value)
{
    await Console.Out.WriteLineAsync(JsonSerializer.Serialize(value));
    await Console.Out.FlushAsync();
}

record AnalysisSummaryValue(
    string runId,
    string state,
    AnalysisRepositoryValue repository,
    AnalysisComparisonValue comparison,
    long requestedAt,
    long? captureStartedAt,
    long? capturedAt,
    string? snapshotId,
    bool cancellationRequested,
    bool changeContextProvided,
    object[] facts,
    object? terminal,
    long? interruptedAt,
    string? interruptionReason,
    object? readingModel,
    object? validationRemovals);

record AnalysisRepositoryValue(string repositoryId, string displayName, string canonicalPath, string head);

record AnalysisComparisonValue(string target, string targetRevision, string freshnessToken);
