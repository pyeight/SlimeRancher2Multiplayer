using Il2CppMonomiPark.SlimeRancher.DataModel;

namespace SR2MP.Shared.Utils;

/// <summary>
/// Gordo Slime (model) utility class
/// </summary>
internal static class GordoSlimeModels
{
    /// <summary>
    /// The record for <paramref name="id"/>, made from <paramref name="create"/> when there is none
    /// </summary>
    internal static GordoModel Fetch(string id, Func<GordoModel> create)
    {
        if (GameState.gordos.TryGetValue(id, out var existing)) return existing;

        var made = create();

        GameState.gordos.Add(id, made);

        return made;
    }

    /// <summary>
    /// A record for a Gordo slime that isn't in the world yet
    /// </summary>
    internal static GordoModel Blank(int eaten, int target, int typeId = -1)
    {
        var model = new GordoModel
        {
            fashions = new CppCollections.List<IdentifiableType>(0),
            gordoEatCount = eaten,
            targetCount = target,
            gordoSeen = false,
            gameObj = null
        };

        if (typeId >= 0) model.identifiableType = ActorManager.ActorTypes[typeId];

        return model;
    }
}