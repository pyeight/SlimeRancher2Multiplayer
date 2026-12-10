using JetBrains.Annotations;

namespace SR2MP.Api;

/// <summary>
/// Coordinate networking transformations
/// </summary>
[PublicApi]
public static class Coordinates
{
    /// <summary>
    /// Turns a position and rotation of this machine's world into what is sent. The flag is true for a player
    /// </summary>
    public static Func<Vector3, Quaternion, bool, (Vector3, Quaternion)>? ToWire;

    /// <summary>
    /// Turns a position and rotation that were sent into this machine's world. The flag is true for a player
    /// </summary>
    public static Func<Vector3, Quaternion, bool, (Vector3, Quaternion)>? FromWire;

    private static bool failed;

    internal static Vector3 Out(Vector3 position, bool player = false)
    {
        var rotation = Quaternion.identity;
        Convert(ToWire, ref position, ref rotation, player);
        return position;
    }

    internal static Vector3 In(Vector3 position, bool player = false)
    {
        var rotation = Quaternion.identity;
        Convert(FromWire, ref position, ref rotation, player);
        return position;
    }

    internal static void Out(ref Vector3 position, ref Quaternion rotation) => Convert(ToWire, ref position, ref rotation, false);

    internal static void In(ref Vector3 position, ref Quaternion rotation) => Convert(FromWire, ref position, ref rotation, false);

    internal static void Out(ref Vector3 position, ref Quaternion rotation, ref Vector3 velocity) => Convert(ToWire, ref position, ref rotation, ref velocity);

    internal static void In(ref Vector3 position, ref Quaternion rotation, ref Vector3 velocity) => Convert(FromWire, ref position, ref rotation, ref velocity);

    private static void Convert(Func<Vector3, Quaternion, bool, (Vector3, Quaternion)>? conversion, ref Vector3 position, ref Quaternion rotation, ref Vector3 velocity)
    {
        if (conversion == null) return;

        var before = rotation;
        Convert(conversion, ref position, ref rotation, false);

        velocity = rotation * Quaternion.Inverse(before) * velocity;
    }

    private static void Convert(Func<Vector3, Quaternion, bool, (Vector3, Quaternion)>? conversion, ref Vector3 position, ref Quaternion rotation, bool player)
    {
        if (conversion == null) return;

        try
        {
            (position, rotation) = conversion(position, rotation, player);
        }
        catch (Exception exception)
        {
            if (failed) return;

            failed = true;
            SrLogger.LogError($"A mod's coordinate conversion threw, positions are sent unconverted where it does: {exception}");
        }
    }
}