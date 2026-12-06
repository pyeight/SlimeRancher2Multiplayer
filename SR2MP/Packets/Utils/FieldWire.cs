using Unity.Mathematics;

namespace SR2MP.Packets.Utils;

/// <summary>
/// A description of a record's fields
/// </summary>
internal readonly struct FieldWire
{
    private readonly PacketWriter? writer;
    private readonly PacketReader? reader;

    internal FieldWire(PacketWriter writer)
    {
        this.writer = writer;
        reader = null;
    }

    internal FieldWire(PacketReader reader)
    {
        this.reader = reader;
        writer = null;
    }

    internal bool Reading => reader != null;

    internal void Flag(ref bool value)
    {
        if (writer != null) writer.WriteBool(value);
        else value = reader!.ReadBool();
    }

    internal void PackedFlag(ref bool value)
    {
        if (writer != null) writer.WritePackedBool(value);
        else value = reader!.ReadPackedBool();
    }

    internal void MaybeText(ref string? value)
    {
        if (writer != null) writer.WriteString(value);
        else value = reader!.ReadPooledString();
    }

    internal void Byte(ref byte value)
    {
        if (writer != null) writer.WriteByte(value);
        else value = reader!.ReadByte();
    }

    internal void Int(ref int value)
    {
        if (writer != null) writer.WriteInt(value);
        else value = reader!.ReadInt();
    }

    internal void PackedInt(ref int value)
    {
        if (writer != null) writer.WritePackedInt(value);
        else value = reader!.ReadPackedInt();
    }

    internal void PackedLong(ref long value)
    {
        if (writer != null) writer.WritePackedLong(value);
        else value = reader!.ReadPackedLong();
    }

    internal void Single(ref float value)
    {
        if (writer != null) writer.WriteFloat(value);
        else value = reader!.ReadFloat();
    }

    internal void Double(ref double value)
    {
        if (writer != null) writer.WriteDouble(value);
        else value = reader!.ReadDouble();
    }

    internal void Text(ref string value)
    {
        if (writer != null) writer.WriteString(value);
        else value = reader!.ReadPooledString() ?? string.Empty;
    }

    internal void Vector(ref Vector3 value)
    {
        if (writer != null) writer.WriteVector3(value);
        else value = reader!.ReadVector3();
    }

    internal void Rotation(ref Quaternion value)
    {
        if (writer != null) writer.WriteQuaternion(value);
        else value = reader!.ReadQuaternion();
    }

    internal void Quad(ref float4 value)
    {
        if (writer != null) writer.WriteFloat4(value);
        else value = reader!.ReadFloat4();
    }

    internal void Kind<T>(ref T value) where T : struct, Enum
    {
        if (writer != null) writer.WriteEnum(value);
        else value = reader!.ReadEnum<T>();
    }

    internal void PackedKind<T>(ref T value) where T : struct, Enum
    {
        if (writer != null) writer.WritePackedEnum(value);
        else value = reader!.ReadPackedEnum<T>();
    }

    internal void Records<T>(ref List<T> value) where T : INetObject, new()
    {
        if (writer != null) writer.WriteList(value, PacketWriterDels.NetObject<T>.Writer);
        else value = reader!.ReadList(PacketReaderDels.NetObject<T>.Reader)!;
    }

    internal void Object<T>(ref T value) where T : INetObject, new()
    {
        if (writer != null) writer.WriteNetObject(value);
        else value = reader!.ReadNetObject<T>();
    }
}