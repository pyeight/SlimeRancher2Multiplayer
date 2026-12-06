using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Slime;
using SR2MP.Packets.Actor;

namespace SR2MP.Shared.Managers;

/// <summary>
/// What makes a slime radiant
/// </summary>
internal static class SlimeRadiancy
{
    private static readonly Dictionary<long, ActorAppearanceType> Expected = new();

    /// <summary>
    /// What a slime's model says about its radiance
    /// </summary>
    internal static ActorAppearanceType Of(SlimeModel model)
    {
        if (model == null) return ActorAppearanceType.Default;

        var radiantBase = model.RadiantBaseType;

        if (!radiantBase) return ActorAppearanceType.Default;

        var definition = model.ident?.TryCast<SlimeDefinition>();

        if (!definition || !definition!.IsLargo) return ActorAppearanceType.BaseRadiant;

        var parents = definition.BaseSlimes;

        if (parents != null && parents.Length > 0 && radiantBase == parents[0]) return ActorAppearanceType.LargoRadiant0;
        if (parents != null && parents.Length > 1 && radiantBase == parents[1]) return ActorAppearanceType.LargoRadiant1;

        return ActorAppearanceType.LargoRadiant0;
    }

    private static SlimeDefinition? BaseFor(SlimeDefinition definition, ActorAppearanceType kind)
    {
        if (!definition) return null;

        var parents = definition.BaseSlimes;

        return kind switch
        {
            ActorAppearanceType.BaseRadiant => definition,
            ActorAppearanceType.LargoRadiant0 when parents != null && parents.Length > 0 => parents[0],
            ActorAppearanceType.LargoRadiant1 when parents != null && parents.Length > 1 => parents[1],
            _ => null
        };
    }

    /// <summary>
    /// Makes a slime radiant
    /// </summary>
    /// <returns> Whether the model now carries the radiance </returns>
    internal static bool Apply(SlimeModel model, ActorAppearanceType kind)
    {
        if (model == null || kind == ActorAppearanceType.Default) return false;

        var definition = model.ident?.TryCast<SlimeDefinition>();

        if (!definition) return false;

        var radiantBase = BaseFor(definition!, kind);

        if (!radiantBase) return false;

        model.RadiantBaseType = radiantBase;
        model.GetAmmoMetadata().Radiant = true;

        var gameObject = model.GetGameObject();

        if (!gameObject) return true;

        try
        {
            var radiant = gameObject.GetComponent<SlimeRadiant>();

            if (radiant)
            {
                radiant.SetRadiant(radiantBase);
                radiant.SetRadiantAppearance(radiantBase);
            }

            var applicator = gameObject.GetComponent<SlimeAppearanceApplicator>();
            var appearance = definition!.GetRadiantAppearance(radiantBase);

            if (applicator && appearance)
            {
                applicator.Appearance = appearance;
                applicator.ApplyAppearance();
                applicator.HandleChosenAppearanceChanged(definition, appearance);
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not show radiance on actor {model.actorId.Value}: {ex.Message}");
        }

        return true;
    }

    /// <summary>
    /// Whether a slime is the way it is supposed to be, model and, when there is one, object
    /// </summary>
    internal static bool IsIntact(SlimeModel model, ActorAppearanceType kind)
    {
        if (Of(model) != kind) return false;

        var definition = model.ident?.TryCast<SlimeDefinition>();
        var radiantBase = definition ? BaseFor(definition!, kind) : null;

        if (!radiantBase || model.RadiantBaseType != radiantBase) return false;

        var gameObject = model.GetGameObject();

        if (!gameObject) return true;

        var applicator = gameObject.GetComponent<SlimeAppearanceApplicator>();

        if (!applicator) return true;

        var appearance = definition!.GetRadiantAppearance(radiantBase);

        return !appearance || applicator.Appearance == appearance;
    }

    /// <summary>
    /// Records that this actor is meant to be radiant, wherever that came from
    /// </summary>
    internal static void Expect(long actorId, ActorAppearanceType kind)
    {
        if (kind == ActorAppearanceType.Default) return;

        Expected[actorId] = kind;
    }

    internal static void Forget(long actorId) => Expected.Remove(actorId);

    /// <summary>
    /// Applies radiance and, whatever the result, keeps trying until the slime is the way it should be
    /// </summary>
    internal static void ApplyAndEnsure(SlimeModel model, ActorAppearanceType kind)
    {
        if (model == null || kind == ActorAppearanceType.Default) return;

        var id = model.actorId.Value;

        Expect(id, kind);
        Apply(model, kind);

        ActorQueue.Run(id, "radiance", () =>
        {
            if (!ActorManager.Actors.TryGetValue(id, out var current)) return true;

            var slime = current.TryCast<SlimeModel>();

            if (slime == null) return true;

            if (IsIntact(slime, kind)) return slime.GetGameObject() != null;

            Apply(slime, kind);

            return false;
        });
    }

    /// <summary>
    /// Learns which slimes are radiant here and repairs any that stopped being radiant
    /// </summary>
    internal static void Repair()
    {
        foreach (var (id, model) in ActorManager.Actors.ToArray())
        {
            var slime = model.TryCast<SlimeModel>();

            if (slime == null) continue;

            var seen = Of(slime);

            if (seen != ActorAppearanceType.Default && !Expected.ContainsKey(id))
                Expected[id] = seen;
        }

        foreach (var (id, kind) in Expected.ToArray())
        {
            if (!ActorManager.Actors.TryGetValue(id, out var model))
            {
                Expected.Remove(id);
                continue;
            }

            var slime = model.TryCast<SlimeModel>();

            if (slime == null)
            {
                Expected.Remove(id);
                continue;
            }

            if (IsIntact(slime, kind)) continue;

            SrLogger.LogDebug($"Slime {id} lost its radiance; putting it back.");

            ApplyAndEnsure(slime, kind);
        }
    }
}