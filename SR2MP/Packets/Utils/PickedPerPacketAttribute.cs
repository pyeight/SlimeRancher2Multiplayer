namespace SR2MP.Packets.Utils;

/// <summary>
/// Marks a packet whose type or delivery is set per packet, so the types it sends carry their delivery with them
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
internal sealed class PickedPerPacketAttribute : Attribute
{
}