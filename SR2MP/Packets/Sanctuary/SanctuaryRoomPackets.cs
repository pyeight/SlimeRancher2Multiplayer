using SR2MP.Packets.Utils;

namespace SR2MP.Packets.Sanctuary;

internal sealed class DecoSpawnerStatePacket : IPacket
{
    public double NextSpawnTime;
    public double ExpireTime;
    public int CurrentDeco = -1;
    public bool FirstTime;
    public List<int> SpawnedThisRound = new();

    public PacketType Type => PacketType.DecoSpawnerState;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteDouble(NextSpawnTime);
        writer.WriteDouble(ExpireTime);
        writer.WritePackedInt(CurrentDeco);
        writer.WriteBool(FirstTime);
        writer.WritePackedInt(SpawnedThisRound.Count);

        foreach (var id in SpawnedThisRound) writer.WritePackedInt(id);
    }

    public void Deserialise(PacketReader reader)
    {
        NextSpawnTime = reader.ReadDouble();
        ExpireTime    = reader.ReadDouble();
        CurrentDeco   = reader.ReadPackedInt();
        FirstTime     = reader.ReadBool();

        SpawnedThisRound = new List<int>();

        var count = reader.ReadPackedInt();

        for (var i = 0; i < count; i++) SpawnedThisRound.Add(reader.ReadPackedInt());
    }
}

internal sealed class RadiantLostPacket : IPacket
{
    public int TypeId;
    public double LostTime;
    public bool IsLargo;
    public int Count = 1;

    public PacketType Type => PacketType.RadiantLost;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedInt(TypeId);
        writer.WriteDouble(LostTime);
        writer.WriteBool(IsLargo);
        writer.WritePackedInt(Count);
    }

    public void Deserialise(PacketReader reader)
    {
        TypeId   = reader.ReadPackedInt();
        LostTime = reader.ReadDouble();
        IsLargo  = reader.ReadBool();
        Count    = reader.ReadPackedInt();
    }
}

internal sealed class RadiantReturnedPacket : IPacket
{
    public int TypeId;
    public double ReturnedTime;

    public PacketType Type => PacketType.RadiantReturned;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedInt(TypeId);
        writer.WriteDouble(ReturnedTime);
    }

    public void Deserialise(PacketReader reader)
    {
        TypeId       = reader.ReadPackedInt();
        ReturnedTime = reader.ReadDouble();
    }
}

internal sealed class RadiantBagPacket : IPacket
{
    public int TypeId;
    public int CurrentIndex;
    public int RadiantIndex;
    public int Size;

    public PacketType Type => PacketType.RadiantBag;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedInt(TypeId);
        writer.WritePackedInt(CurrentIndex);
        writer.WritePackedInt(RadiantIndex);
        writer.WritePackedInt(Size);
    }

    public void Deserialise(PacketReader reader)
    {
        TypeId       = reader.ReadPackedInt();
        CurrentIndex = reader.ReadPackedInt();
        RadiantIndex = reader.ReadPackedInt();
        Size         = reader.ReadPackedInt();
    }
}

internal sealed class RadiantCollectedPacket : IPacket
{
    public int TypeId;
    public double Time;

    public PacketType Type => PacketType.RadiantCollected;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WritePackedInt(TypeId);
        writer.WriteDouble(Time);
    }

    public void Deserialise(PacketReader reader)
    {
        TypeId = reader.ReadPackedInt();
        Time   = reader.ReadDouble();
    }
}

internal sealed class InitialRadiantPacket : IPacket
{
    public List<int> Types = new();
    public List<double> Times = new();
    public double LastReturned;

    public List<int[]> Bags = new();
    public List<(int Type, int Count)> Collected = new();
    public double LastCollected;

    public PacketType Type => PacketType.InitialRadiant;
    public PacketReliability Reliability => PacketReliability.Reliable;
    public NetworkChannel Channel => NetworkChannel.WorldState;

    public void Serialise(PacketWriter writer)
    {
        writer.WriteDouble(LastReturned);
        writer.WritePackedInt(Types.Count);

        for (var i = 0; i < Types.Count; i++)
        {
            writer.WritePackedInt(Types[i]);
            writer.WriteDouble(Times[i]);
        }

        writer.WriteDouble(LastCollected);
        writer.WritePackedInt(Bags.Count);

        foreach (var bag in Bags)
            for (var i = 0; i < 4; i++) writer.WritePackedInt(bag[i]);

        writer.WritePackedInt(Collected.Count);

        foreach (var (type, count) in Collected)
        {
            writer.WritePackedInt(type);
            writer.WritePackedInt(count);
        }
    }

    public void Deserialise(PacketReader reader)
    {
        LastReturned = reader.ReadDouble();

        Types = new List<int>();
        Times = new List<double>();

        var count = reader.ReadPackedInt();

        for (var i = 0; i < count; i++)
        {
            Types.Add(reader.ReadPackedInt());
            Times.Add(reader.ReadDouble());
        }

        LastCollected = reader.ReadDouble();

        Bags = new List<int[]>();

        var bags = reader.ReadPackedInt();

        for (var i = 0; i < bags; i++)
            Bags.Add(new[] { reader.ReadPackedInt(), reader.ReadPackedInt(), reader.ReadPackedInt(), reader.ReadPackedInt() });

        Collected = new List<(int, int)>();

        var collected = reader.ReadPackedInt();

        for (var i = 0; i < collected; i++)
            Collected.Add((reader.ReadPackedInt(), reader.ReadPackedInt()));
    }
}