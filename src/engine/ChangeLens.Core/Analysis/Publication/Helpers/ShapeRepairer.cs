using ChangeLens.Core.Analysis.MentalModels.Models;
using ChangeLens.Core.Analysis.Publication.Models;
using ChangeLens.Core.Analysis.Shared.Constants;

namespace ChangeLens.Core.Analysis.Publication.Helpers;

/// <summary>Repairs a track shape when its declared field is empty.</summary>
public static class ShapeRepairer
{
    /// <summary>Repairs all track shapes and returns the repairs in track order.</summary>
    /// <param name="model">The published mental model.</param>
    /// <returns>The repaired model and the applied repairs.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="model" /> is <see langword="null" />.</exception>
    public static (MentalModel Model, IReadOnlyList<ShapeRepair> Repairs) Repair(MentalModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var repairs = new List<ShapeRepair>();
        var tracks = model.Tracks.Select(track => RepairTrack(track, repairs)).ToArray();
        return (new MentalModel(model.Thesis, tracks), repairs);
    }

    private static MentalModelTrack RepairTrack(MentalModelTrack track, ICollection<ShapeRepair> repairs)
    {
        var declared = track.Shape;
        var declaredPopulated = declared switch
        {
            CuratorContractConstants.Walk => track.OrderedSteps.Count > 0,
            CuratorContractConstants.ParticipantMap => track.Relationships.Count > 0,
            CuratorContractConstants.PurposeCards => track.Purposes.Count > 0,
            _ => false,
        };
        if (declaredPopulated)
        {
            return track;
        }

        var published = track.OrderedSteps.Count > 0
            ? CuratorContractConstants.Walk
            : track.Relationships.Count > 0
                ? CuratorContractConstants.ParticipantMap
                : track.Purposes.Count > 0
                    ? CuratorContractConstants.PurposeCards
                    : declared;
        if (!string.Equals(declared, published, StringComparison.Ordinal))
        {
            repairs.Add(new ShapeRepair(track.Id, declared, published));
            return track with { Shape = published };
        }

        return track;
    }
}
