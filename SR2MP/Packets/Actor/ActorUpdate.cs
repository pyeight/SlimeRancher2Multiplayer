using System.Runtime.InteropServices;
using Il2CppMonomiPark.SlimeRancher.DataModel;

namespace SR2MP.Packets.Actor;

/// <summary>
/// One actor's entry in an <see cref="ActorUpdateBatchPacket"/>
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal struct ActorUpdate
{
    public ActorId ActorId;

    public Quaternion Rotation;
    public Vector3 Position;
    public Vector3 Velocity;
}