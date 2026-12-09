using Lattice.Online;
using SR2MP.Components.UI.Native;
using SR2MP.Shared.Utils;

namespace SR2MP.Net;

/// <summary>
/// The player's agreement to the Terms of Service and the Privacy Policy
/// </summary>
internal static class OnlineGate
{
    private static readonly object Lock = new();

    private static TaskCompletionSource<bool>? answer;
    private static int asking;

    /// <summary>
    /// What the player is being asked to accept right now, or null
    /// </summary>
    internal static LegalOffer? Pending { get; private set; }

    /// <summary>
    /// When the player started being shown it
    /// </summary>
    /// <remarks> For the minimum time before accepting </remarks>
    internal static DateTime Shown { get; private set; }

    /// <summary>
    /// Called by the online client on a worker thread when the service requires an acceptance
    /// </summary>
    internal static Task<bool> Ask(LegalOffer offer)
    {
        if (Volatile.Read(ref asking) == 0) return Task.FromResult(false);

        var source = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        lock (Lock)
        {
            answer?.TrySetResult(false);
            answer  = source;
            Pending = offer;
            Shown   = DateTime.UtcNow;
        }

        MainThreadDispatcher.Instance.Enqueue(() => MultiplayerMenu.OpenOn(MultiplayerMenu.TabTermsFull));

        return source.Task;
    }

    /// <summary>
    /// The player's answer to the acceptance request
    /// </summary>
    internal static void Answer(bool accepted)
    {
        TaskCompletionSource<bool>? waiting;

        lock (Lock)
        {
            waiting = answer;
            answer  = null;
            Pending = null;
        }

        waiting?.TrySetResult(accepted);
    }

    /// <summary>
    /// Runs <paramref name="accepted"/> once the current documents are accepted, or <paramref name="refused"/>
    /// </summary>
    internal static void Require(Action accepted, Action<string> refused)
    {
        Interlocked.Increment(ref asking);

        _ = Task.Run(async () =>
        {
            var ok = false;

            try
            {
                ok = await OnlineLink.Directory.EnsureAccepted();
            }
            catch (Exception ex)
            {
                SrLogger.LogWarning($"Could not check the online terms: {ex.Message}");
            }
            finally
            {
                Interlocked.Decrement(ref asking);
            }

            var error = OnlineLink.Directory.LastError;

            MainThreadDispatcher.Instance.Enqueue(() =>
            {
                if (ok)
                    accepted();
                else
                    refused(error.Length > 0 ? error : "The online features need you to accept the Terms of Service and the Privacy Policy");
            });
        });
    }
}