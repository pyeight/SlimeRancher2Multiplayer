using Il2CppInterop.Runtime;
using Il2CppMonomiPark.SlimeRancher.Ranch;

namespace SR2MP.Shared.Managers;

/// <summary>
/// The manager for vac palettes
/// </summary>
internal static class NetworkPaletteManager
{
    private static PaletteDirector? director;

    internal static PaletteDirector? Director
    {
        get
        {
            if (director != null) return director;

            director = Object.FindObjectOfType(Il2CppType.Of<PaletteDirector>())?.TryCast<PaletteDirector>();

            return director;
        }
    }

    /// <summary>
    /// The palette with this reference id, or null
    /// </summary>
    internal static Palette? FindPalette(string id)
    {
        var palettes = Director?._palettes;

        if (palettes == null || string.IsNullOrEmpty(id)) return null;

        for (var i = 0; i < palettes.Count; i++)
        {
            var palette = palettes[i];

            if (palette != null && palette.ReferenceId == id) return palette;
        }

        return null;
    }

    /// <summary>
    /// The target the vacpack's colours are applied to
    /// </summary>
    internal static PaletteTarget? VacTarget
    {
        get
        {
            var targets = Director?._paletteTargets;

            if (targets == null) return null;

            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];

                if (target != null && target.name.Contains("Vac", StringComparison.OrdinalIgnoreCase)) return target;
            }

            return null;
        }
    }

    /// <summary>
    /// The reference id of the palette on the local vac, empty when it is the default
    /// </summary>
    internal static string LocalVacPaletteId()
    {
        var target = VacTarget;
        var palette = target == null ? null : Director!.GetPaletteForTarget(target);

        return palette == null || palette == target!.DefaultPalette ? string.Empty : palette.ReferenceId;
    }
}