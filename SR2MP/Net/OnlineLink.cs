using Lattice.Online;
using MelonLoader.Utils;

namespace SR2MP.Net;

/// <summary>
/// The mod's connection to the online service
/// </summary>
internal static class OnlineLink
{
    private const string DefaultApi = "https://api.py8.dev/v1";
    private const string ManifestUrl = "https://raw.githubusercontent.com/pyeight/lookup/refs/heads/main/ranching-together/api.json";

    private static OnlineDirectory? directory;

    internal static OnlineDirectory Directory => directory ??= new OnlineDirectory(Options());

    private static OnlineOptions Options() => new()
    {
        Api = DefaultApi,
        ManifestUrl = ManifestUrl,
        ApiKey = string.Empty,
        ClientVersion = BuildInfo.Version,
        IdentityPath = Path.Combine(MelonEnvironment.UserDataDirectory, "SR2MP", "online.json"),
        AcceptLegal = OnlineGate.Ask,
        HeartbeatInterval = TimeSpan.FromSeconds(30)
    };
}