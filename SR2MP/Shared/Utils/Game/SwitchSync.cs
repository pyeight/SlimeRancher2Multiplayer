using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.World;

namespace SR2MP.Shared.Utils;

/// <summary>
/// World switch helper class
/// </summary>
internal static class SwitchSync
{
    /// <param name="rebind"> Hand the live switch its model again first, needed after a load </param>
    internal static void Apply(string id, SwitchHandler.State state, bool immediate, bool rebind)
    {
        var switches = GameState.switches;

        if (!switches.TryGetValue(id, out var model))
        {
            switches.Add(id, new WorldSwitchModel { gameObj = null, state = state });
            return;
        }

        model.state = state;

        if (!model.gameObj) return;

        var participant = model.gameObj.GetComponent<WorldSwitchModel.Participant>();

        if (rebind) participant.SetModel(model);

        HandlingPacket = true;

        try
        {
            participant.TryCast<WorldStatePrimarySwitch>()?.SetStateForAll(state, immediate);
            participant.TryCast<WorldStateSecondarySwitch>()?.SetState(state, immediate);
            participant.TryCast<WorldStateInvisibleSwitch>()?.SetStateForAll(state, immediate);
        }
        finally
        {
            HandlingPacket = false;
        }
    }
}