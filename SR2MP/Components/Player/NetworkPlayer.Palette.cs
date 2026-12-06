using Il2CppInterop.Runtime;
using Il2CppMonomiPark.SlimeRancher.Ranch;
using SR2MP.Packets.Palette;
using SR2MP.Shared.Managers;

namespace SR2MP.Components.Player;

/// <summary>
/// The vac's colors
/// </summary>
internal partial class NetworkPlayer
{
    private const float PaletteCheckSeconds = 1f;
    private const float PaletteResendSeconds = 8f;

    private float nextPaletteCheck;
    private float nextPaletteSend;
    private string? sentPalette;
    private string? appliedPalette;
    private ApplyPalette? remoteVacPalette;
    private bool reportedNoPalette;

    private void SyncPalette()
    {
        if (UnityEngine.Time.unscaledTime < nextPaletteCheck) return;

        nextPaletteCheck = UnityEngine.Time.unscaledTime + PaletteCheckSeconds;

        try
        {
            if (IsLocal) SendLocalPalette();
            else ApplyRemotePalette();
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"NetworkPlayer: syncing the vac palette failed ({ex.GetType().Name}: {ex.Message}).");
        }
    }

    private void SendLocalPalette()
    {
        if (!Main.Server.IsRunning && !Main.Client.IsConnected) return;
        if (NetworkPaletteManager.Director == null) return;

        var current = NetworkPaletteManager.LocalVacPaletteId();

        if (current == sentPalette && UnityEngine.Time.unscaledTime < nextPaletteSend) return;

        sentPalette     = current;
        nextPaletteSend = UnityEngine.Time.unscaledTime + PaletteResendSeconds;

        Main.SendToAllOrServer(new PaletteSelectPacket { PlayerId = LocalID, PaletteId = current });
    }

    private void ApplyRemotePalette()
    {
        if (model == null) return;

        var wanted = model.VacPaletteId ?? string.Empty;

        if (wanted == appliedPalette) return;

        var director = NetworkPaletteManager.Director;
        var target   = NetworkPaletteManager.VacTarget;

        if (director == null || target == null) return;

        remoteVacPalette ??= FindRemoteVacPalette(target);

        if (remoteVacPalette == null)
        {
            if (!reportedNoPalette)
            {
                reportedNoPalette = true;

                SrLogger.LogWarning("NetworkPlayer: the remote model has no vac palette object to colour.");
            }

            return;
        }

        var palette = string.IsNullOrEmpty(wanted) ? target.DefaultPalette : NetworkPaletteManager.FindPalette(wanted);

        if (palette == null) return;

        var vacPalette = palette.TryCast<VacPalette>();
        var applicator = director._applicators.ContainsKey(target) ? director._applicators[target]?.TryCast<VacPaletteApplicator>() : null;

        if (vacPalette == null || applicator == null) return;

        director.Unregister(remoteVacPalette);

        applicator.Apply(remoteVacPalette, vacPalette);

        appliedPalette = wanted;
    }

    private ApplyPalette? FindRemoteVacPalette(PaletteTarget target)
    {
        foreach (var found in GetComponentsInChildren(Il2CppType.Of<ApplyPalette>(), true))
        {
            var apply = found?.TryCast<ApplyPalette>();

            if (apply != null && apply._targetType != null && apply._targetType.GetInstanceID() == target.GetInstanceID()) return apply;
        }

        return null;
    }
}