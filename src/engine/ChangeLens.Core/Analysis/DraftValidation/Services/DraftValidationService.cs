using System.Diagnostics;
using ChangeLens.Core.Analysis.Curation.Models;
using ChangeLens.Core.Analysis.DraftValidation.Interfaces;
using ChangeLens.Core.Analysis.DraftValidation.Models;
using ChangeLens.Core.Analysis.Shared.Constants;
using ChangeLens.Core.Analysis.Shared.Helpers;
using ChangeLens.Core.Analysis.Shared.Models;
using Microsoft.Extensions.Logging;
using EvidenceBinderModel = ChangeLens.Core.Analysis.EvidenceBinder.Models.EvidenceBinder;

namespace ChangeLens.Core.Analysis.DraftValidation.Services;

/// <summary>
///     Validates curator output against the evidence and contract disclosed by one binder.
/// </summary>
/// <remarks>
///     The Engine registers this service as scoped. It serves one analysis request and does not need to be thread-safe.
/// </remarks>
public sealed class DraftValidationService : IDraftValidationService
{
    private static readonly HashSet<string> RelationshipKinds = CuratorContractConstants.RelationshipKinds.ToHashSet(StringComparer.Ordinal);

    private static readonly HashSet<string> TrackShapes = CuratorContractConstants.TrackShapes.ToHashSet(StringComparer.Ordinal);

    private readonly ILogger<DraftValidationService> _logger;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DraftValidationService" /> class.
    /// </summary>
    /// <param name="logger">The logger for validation outcomes. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger" /> is <see langword="null" />.</exception>
    public DraftValidationService(ILogger<DraftValidationService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
    }

    /// <inheritdoc />
    public DraftValidationOutcome Validate(MentalModelDraft draft, EvidenceBinderModel binder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(binder);
        cancellationToken.ThrowIfCancellationRequested();
        var startedAt = Stopwatch.GetTimestamp();

        var state = new DraftValidationState(binder);
        var thesis = ValidateStatement(draft.Thesis, "thesis", state);
        var tracks = new List<DraftTrack>();
        var trackIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var track in Capped(draft.Tracks, state.Limits.MaximumTracks, "track", "tracks", item => item.Id, state))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ValidateTrack(track, trackIds, state) is { } validTrack)
            {
                tracks.Add(validTrack);
            }
        }

        var dropped = KeepDroppedNodeIds(draft.DroppedNodeIds, state);
        var cited = CitedNodeIds(draft);
        var undeclaredNodeCount = state.NodeIds.Count(nodeId => !cited.Contains(nodeId) && !dropped.Contains(nodeId));
        var validatedDraft = new MentalModelDraft(thesis ?? new BoundStatement(string.Empty, []), tracks, dropped);
        var outcome = new DraftValidationOutcome(
            validatedDraft, state.Removals, state.InvalidReferenceCount, state.InvalidKindCount, undeclaredNodeCount, state.UncitedEndpointCount);
        this._logger.LogInformation(
            "Draft validation completed for run {RunId} with {TrackCount} tracks, {RemovalCount} removals, " +
            "{InvalidReferenceCount} invalid references, {InvalidKindCount} invalid kinds, {UndeclaredNodeCount} undeclared nodes, " +
            "and {UncitedEndpointCount} uncited endpoints in {ElapsedMilliseconds:0.000} ms.",
            binder.Comparison.RunId, tracks.Count, state.Removals.Count, state.InvalidReferenceCount, state.InvalidKindCount,
            undeclaredNodeCount, state.UncitedEndpointCount, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        return outcome;
    }

    private static DraftTrack? ValidateTrack(DraftTrack track, HashSet<string> trackIds, DraftValidationState state)
    {
        if (TrackRejection(track, trackIds) is { } trackRejection)
        {
            state.Remove("track", track.Id, trackRejection);
            return null;
        }

        var limits = state.Limits;
        var summary = ValidateStatement(track.Summary, $"track:{track.Id}:summary", state);
        if (summary is null)
        {
            state.Remove("track", track.Id, "summary is not evidence-bound");
            return null;
        }

        var participants = ValidateParticipants(track, state);
        if (participants.Count == 0)
        {
            state.Remove("track", track.Id, "no valid participants remain");
            return null;
        }

        var relationships = ValidateRelationships(track, participants, state);
        var steps = ValidateStatements(track.OrderedSteps, $"track:{track.Id}:step", limits.MaximumItemsPerTrack, state);
        var purposes = ValidateStatements(track.Purposes, $"track:{track.Id}:purpose", limits.MaximumItemsPerTrack, state);
        return track with
        {
            Summary = summary,
            Participants = participants,
            Relationships = relationships,
            OrderedSteps = steps,
            Purposes = purposes,
        };
    }

    private static List<DraftParticipant> ValidateParticipants(DraftTrack track, DraftValidationState state)
    {
        var participants = new List<DraftParticipant>();
        var participantIds = new HashSet<string>(StringComparer.Ordinal);
        var capped = Capped(
            track.Participants, state.Limits.MaximumParticipantsPerTrack, "participant", "participants per track", item => item.Id, state);
        foreach (var participant in capped)
        {
            if (ParticipantRejection(participant, participantIds) is { } participantRejection)
            {
                state.Remove("participant", participant.Id, participantRejection);
                continue;
            }

            var kept = KeepDisclosedIds(participant.EvidenceNodeIds, "participant", participant.Id, state);
            if (kept is not null)
            {
                participants.Add(participant with { EvidenceNodeIds = kept });
            }
        }

        return participants;
    }

    private static List<DraftRelationship> ValidateRelationships(DraftTrack track, List<DraftParticipant> participants, DraftValidationState state)
    {
        var participantsById = participants.ToDictionary(participant => participant.Id, StringComparer.Ordinal);
        var relationships = new List<DraftRelationship>();
        var relationshipIds = new HashSet<string>(StringComparer.Ordinal);
        var capped = Capped(
            track.Relationships, state.Limits.MaximumRelationshipsPerTrack, "relationship", "relationships per track", item => item.Id, state);
        foreach (var relationship in capped)
        {
            var keptNodes = KeepDisclosedIds(relationship.EvidenceNodeIds, "relationship", relationship.Id, state);
            if (keptNodes is null)
            {
                continue;
            }

            if (!RelationshipKinds.Contains(relationship.Kind))
            {
                state.InvalidKindCount++;
            }

            var candidate = relationship with { EvidenceNodeIds = keptNodes, MatchEdgeIds = Distinct(relationship.MatchEdgeIds) };
            if (RelationshipRejection(candidate, relationshipIds, participantsById, state) is { } relationshipRejection)
            {
                state.Remove("relationship", relationship.Id, relationshipRejection);
                continue;
            }

            relationships.Add(candidate);
        }

        return relationships;
    }

    private static IEnumerable<T> Capped<T>(
        IReadOnlyList<T> items, int limit, string scope, string noun, Func<T, string> id, DraftValidationState state)
    {
        var boundedLimit = Math.Max(0, limit);
        for (var index = boundedLimit; index < items.Count; index++)
        {
            state.Remove(scope, id(items[index]), $"beyond the {limit}-{noun} limit, so it was never read");
        }

        return items.Take(boundedLimit);
    }

    private static IReadOnlyList<BoundStatement> ValidateStatements(
        IReadOnlyList<BoundStatement> statements, string scope, int limit, DraftValidationState state)
    {
        var boundedLimit = Math.Max(0, limit);
        for (var index = boundedLimit; index < statements.Count; index++)
        {
            state.Remove("statement", $"{scope}:{index}", $"beyond the {limit}-item limit for orderedSteps and purposes, so it was never read");
        }

        var valid = new List<BoundStatement>();
        foreach (var (statement, index) in statements.Take(boundedLimit).Select((statement, index) => (statement, index)))
        {
            if (ValidateStatement(statement, $"{scope}:{index}", state) is { } checkedStatement)
            {
                valid.Add(checkedStatement);
            }
        }

        return valid;
    }

    private static BoundStatement? ValidateStatement(BoundStatement? statement, string scope, DraftValidationState state)
    {
        if (StatementTextRejection(statement, state.Limits.MaximumStatementCharacters) is { } rejection)
        {
            state.Remove("statement", scope, rejection);
            return null;
        }

        var kept = KeepDisclosedIds(statement!.EvidenceNodeIds, "statement", scope, state);
        return kept is null ? null : statement with { EvidenceNodeIds = kept };
    }

    private static IReadOnlyList<string>? KeepDisclosedIds(IReadOnlyList<string> cited, string scope, string id, DraftValidationState state)
    {
        var distinct = Distinct(cited);
        var known = distinct.Where(state.NodeIds.Contains).ToArray();
        var unknown = distinct.Where(idValue => !state.NodeIds.Contains(idValue)).ToArray();
        state.InvalidReferenceCount += unknown.Length;
        if (unknown.Length > 0 && known.Length == 0)
        {
            state.Remove(scope, id, $"cites only undisclosed evidence node id(s): {JoinIds(unknown)}");
            return null;
        }

        if (unknown.Length > 0)
        {
            state.Remove(scope, id, $"stripped undisclosed evidence node id(s): {JoinIds(unknown)}");
        }
        else if (known.Length == 0)
        {
            state.Remove(scope, id, "cites no evidence nodes");
            return null;
        }

        return known;
    }

    private static IReadOnlyList<string> KeepDroppedNodeIds(IReadOnlyList<string> droppedNodeIds, DraftValidationState state)
    {
        var distinct = Distinct(droppedNodeIds);
        var known = distinct.Where(state.NodeIds.Contains).ToArray();
        state.InvalidReferenceCount += distinct.Count - known.Length;
        return known;
    }

    private static string? TrackRejection(DraftTrack track, HashSet<string> trackIds)
    {
        if (!DraftFieldValidator.ValidIdentifier(track.Id))
        {
            return "id is empty, too long, or uses characters outside the allowed set";
        }

        if (!trackIds.Add(track.Id))
        {
            return "duplicate track id within the draft";
        }

        if (!HasText(track.Title))
        {
            return "title is empty";
        }

        if (!TrackShapes.Contains(track.Shape))
        {
            return $"shape '{track.Shape}' is outside the closed vocabulary";
        }

        return null;
    }

    private static string? ParticipantRejection(DraftParticipant participant, HashSet<string> participantIds)
    {
        if (!DraftFieldValidator.ValidIdentifier(participant.Id))
        {
            return "id is empty, too long, or uses characters outside the allowed set";
        }

        if (!participantIds.Add(participant.Id))
        {
            return "duplicate participant id within the track";
        }

        if (!HasText(participant.Name))
        {
            return "name is empty";
        }

        if (!HasText(participant.Role))
        {
            return "role is empty";
        }

        return null;
    }

    private static string? RelationshipRejection(
        DraftRelationship relationship, HashSet<string> relationshipIds, IReadOnlyDictionary<string, DraftParticipant> participantsById,
        DraftValidationState state)
    {
        if (!DraftFieldValidator.ValidIdentifier(relationship.Id))
        {
            return "id is empty, too long, or uses characters outside the allowed set";
        }

        if (!relationshipIds.Add(relationship.Id))
        {
            return "duplicate relationship id within the track";
        }

        if (!DraftFieldValidator.ValidText(relationship.Explanation, state.Limits.MaximumStatementCharacters))
        {
            return "explanation is empty or exceeds the statement character limit";
        }

        if (string.Equals(relationship.FromParticipantId, relationship.ToParticipantId, StringComparison.Ordinal))
        {
            return $"from and to are the same participant '{relationship.FromParticipantId}'";
        }

        if (!participantsById.TryGetValue(relationship.FromParticipantId, out var from))
        {
            return $"from participant '{relationship.FromParticipantId}' is not a surviving participant of this track";
        }

        if (!participantsById.TryGetValue(relationship.ToParticipantId, out var to))
        {
            return $"to participant '{relationship.ToParticipantId}' is not a surviving participant of this track";
        }

        if (!RelationshipKinds.Contains(relationship.Kind))
        {
            return $"kind '{relationship.Kind}' is outside the closed vocabulary";
        }

        var unknownMatchEdgeIds = relationship.MatchEdgeIds.Where(id => !state.EdgeIds.Contains(id)).Distinct(StringComparer.Ordinal).ToArray();
        state.InvalidReferenceCount += unknownMatchEdgeIds.Length;
        if (unknownMatchEdgeIds.Length > 0)
        {
            return "cites match edge id(s) the binder never disclosed";
        }

        if (!HasEvidenceForBothEndpoints(relationship.EvidenceNodeIds, from, to))
        {
            state.UncitedEndpointCount++;
            return UncitedEndpointReason(relationship, from, to);
        }

        if (relationship.Kind == CuratorContractConstants.Supersedes && !state.MatchGraph.HasPath(from, to))
        {
            return "'supersedes' requires a match edge chain linking the two participants' evidence, and the binder discloses none";
        }

        return null;
    }

    private static bool HasText(string? text) => !string.IsNullOrWhiteSpace(text);

    private static IReadOnlyList<string> Distinct(IEnumerable<string> values) => values.Distinct(StringComparer.Ordinal).ToArray();

    private static string JoinIds(IReadOnlyList<string> ids) => string.Join(", ", ids.Take(5));

    private static bool HasEvidenceForBothEndpoints(
        IReadOnlyList<string> relationshipNodeIds,
        DraftParticipant from,
        DraftParticipant to)
    {
        var evidence = relationshipNodeIds.ToHashSet(StringComparer.Ordinal);
        return from.EvidenceNodeIds.Any(evidence.Contains) && to.EvidenceNodeIds.Any(evidence.Contains);
    }

    private static string UncitedEndpointReason(DraftRelationship relationship, DraftParticipant from, DraftParticipant to)
    {
        var evidence = relationship.EvidenceNodeIds.ToHashSet(StringComparer.Ordinal);
        var uncited = (from.EvidenceNodeIds.Any(evidence.Contains), to.EvidenceNodeIds.Any(evidence.Contains)) switch
        {
            (false, false) => $"either endpoint ('{from.Id}', '{to.Id}')",
            (false, true) => $"the from endpoint '{from.Id}'",
            _ => $"the to endpoint '{to.Id}'",
        };
        return $"cites no evidence node held by {uncited}";
    }

    private static HashSet<string> CitedNodeIds(MentalModelDraft draft)
    {
        var cited = new HashSet<string>(draft.Thesis?.EvidenceNodeIds ?? [], StringComparer.Ordinal);
        foreach (var track in draft.Tracks)
        {
            cited.UnionWith(track.Summary?.EvidenceNodeIds ?? []);
            foreach (var participant in track.Participants)
            {
                cited.UnionWith(participant.EvidenceNodeIds);
            }

            foreach (var relationship in track.Relationships)
            {
                cited.UnionWith(relationship.EvidenceNodeIds);
            }

            foreach (var step in track.OrderedSteps)
            {
                cited.UnionWith(step.EvidenceNodeIds);
            }

            foreach (var purpose in track.Purposes)
            {
                cited.UnionWith(purpose.EvidenceNodeIds);
            }
        }

        return cited;
    }

    private static string? StatementTextRejection(BoundStatement? statement, int maximumStatementCharacters)
    {
        if (statement is null)
        {
            return "no statement was supplied";
        }

        if (string.IsNullOrWhiteSpace(statement.Text))
        {
            return "text is empty";
        }

        return statement.Text.Length > maximumStatementCharacters
            ? $"text is {statement.Text.Length} characters, over the {maximumStatementCharacters}-character limit"
            : null;
    }
}
