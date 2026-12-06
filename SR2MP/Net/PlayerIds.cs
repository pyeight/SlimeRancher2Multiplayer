using System.Security.Cryptography;
using System.Text;
using MelonLoader.Utils;

namespace SR2MP.Net;

/// <summary>
/// The identities this machine keeps
/// </summary>
internal static class PlayerIds
{
    private const string Folder = "SR2MP";

    private static string? localInstall;
    private static string? hostSecret;

    private static string Directory_ => Path.Combine(MelonEnvironment.UserDataDirectory, Folder);

    /// <summary>
    /// A random id this install made the first time it ran
    /// </summary>
    internal static string LocalInstall => localInstall ??= LoadOrMake("install.id", 16);

    private static string HostSecret => hostSecret ??= LoadOrMake("host.key", 32);

    /// <summary>
    /// The id the host plays under
    /// </summary>
    internal static string HostId => Hash("host:" + LocalInstall, 16);

    /// <summary>
    /// The id a host gives to a player who joined by address
    /// </summary>
    internal static string DeriveOffline(string installId)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(HostSecret));

        return "L" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(installId))).ToLowerInvariant()[..15];
    }

    /// <summary>
    /// Whether an id is one the host made up rather than one the online service vouched for
    /// </summary>
    internal static bool IsHostMade(string playerId) => playerId.Length > 0 && playerId[0] == 'L';

    private static string Hash(string text, int length)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant()[..length];

    private static string LoadOrMake(string file, int bytes)
    {
        var path = Path.Combine(Directory_, file);

        try
        {
            if (File.Exists(path))
            {
                var existing = Dpapi.Unwrap(File.ReadAllText(path), out var wasPlain)?.Trim();

                if (existing != null && existing.Length >= bytes)
                {
                    if (wasPlain) Save(path, existing);

                    return existing;
                }
            }
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not read {file}: {ex.Message}");
        }

        var made = Convert.ToHexString(RandomNumberGenerator.GetBytes(bytes)).ToLowerInvariant();

        Save(path, made);

        return made;
    }

    private static void Save(string path, string value)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory_);

            string text;

            try
            {
                text = Dpapi.Wrap(value);
            }
            catch (Exception)
            {
                text = value;
            }

            File.WriteAllText(path, text);
        }
        catch (Exception ex)
        {
            SrLogger.LogWarning($"Could not save {Path.GetFileName(path)}: {ex.Message}");
        }
    }
}