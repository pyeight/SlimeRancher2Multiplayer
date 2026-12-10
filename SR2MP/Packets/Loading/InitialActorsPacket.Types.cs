using Il2CppMonomiPark.SlimeRancher.DataModel;
using Il2CppMonomiPark.SlimeRancher.Drone;
using SR2MP.Packets.Ammo;
using SR2MP.Packets.Utils;
using Unity.Mathematics;

namespace SR2MP.Packets.Loading;

internal partial class InitialActorsPacket
{
    internal enum ActorType : byte
    {
        Basic,
        Plort,
        Slime,
        Resource,
        Chicken,
        Sprinkle,
        Gadget,
        LinkedGadget,
        LinkedGadgetWithAmmo,
        DroneStation,
    }

    private static readonly Dictionary<ActorType, Func<ActorBase>> Factories = new(KindComparer.Shared)
    {
        [ActorType.Basic]                = () => new ActorBase(),
        [ActorType.Slime]                = () => new Slime(),
        [ActorType.Plort]                = () => new Plort(),
        [ActorType.Resource]             = () => new Resource(),
        [ActorType.Sprinkle]             = () => new Sprinkle(),
        [ActorType.Gadget]               = () => new Gadget(),
        [ActorType.LinkedGadget]         = () => new LinkedGadget(),
        [ActorType.LinkedGadgetWithAmmo] = () => new AmmoLinkedGadget(),
        [ActorType.DroneStation]         = () => new DroneStation(),
    };

    private static ActorBase Create(ActorType kind)
        => Factories.TryGetValue(kind, out var make)
            ? make()
            : throw new InvalidDataException($"Unknown actor record {kind}");

    internal class ActorBase : INetObject
    {
        public long ActorId;
        public int ActorTypeId;
        public int Scene;
        public Vector3 Position;
        public Quaternion Rotation;

        public string OwnerId = string.Empty;

        /// <summary>
        /// How many times it has changed hands
        /// </summary>
        public int OwnerNumber;

        private int ownerSlot;

        protected virtual ActorType Type => ActorType.Basic;

        protected virtual void Fields(FieldWire io)
        {
            io.PackedLong(ref ActorId);
            io.PackedInt(ref ActorTypeId);
            io.PackedInt(ref Scene);
            io.Vector(ref Position);
            io.Rotation(ref Rotation);
            io.PackedInt(ref ownerSlot);
            io.PackedInt(ref OwnerNumber);
        }

        public void Serialise(PacketWriter sink)
        {
            sink.WriteEnum(Type);

            ownerSlot = Net.PlayerIndex.SlotOf(OwnerId) is { } slot ? slot + 1 : 0;

            var position = Position;
            var rotation = Rotation;
            SR2MP.Api.Coordinates.Out(ref Position, ref Rotation);

            Fields(new FieldWire(sink));

            Position = position;
            Rotation = rotation;
        }

        public void Deserialise(PacketReader reader)
        {
            Fields(new FieldWire(reader));

            OwnerId = ownerSlot > 0 ? Net.PlayerIndex.IdOf((ushort)(ownerSlot - 1)) ?? string.Empty : string.Empty;

            SR2MP.Api.Coordinates.In(ref Position, ref Rotation);
        }
    }
    
    internal abstract class Destroyable : ActorBase
    {
        public double DestroyTime;
        
        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Double(ref DestroyTime);
        }
    }
    
    internal sealed class Slime : ActorBase
    {
        public float4 Emotions;
        public bool Sleeping;
        public int Radiancy;
        public SlimeAppearance.AppearanceSaveSet PrimaryAppearance;
        public SlimeAppearance.AppearanceSaveSet SecondaryAppearance;

        protected override ActorType Type => ActorType.Slime;

        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Flag(ref Sleeping);
            io.PackedInt(ref Radiancy);
            io.Quad(ref Emotions);
            io.PackedKind(ref PrimaryAppearance);
            io.PackedKind(ref SecondaryAppearance);
        }
    }
    
    internal sealed class Plort : Destroyable
    {
        public bool Invulnerable;
        public float InvulnerablePeriod;
        
        protected override ActorType Type => ActorType.Plort;
        
        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Single(ref InvulnerablePeriod);
            io.Flag(ref Invulnerable);
        }
    }
    
    internal sealed class Resource : Destroyable
    {
        public double ProgressTime;
        public ResourceCycle.State ResourceState;
        public int JointIndex = -1;
        public string PlotID = string.Empty;
        public Vector3 SpawnerPosition;
        public float Scale = 1f;
        
        protected override ActorType Type => ActorType.Resource;
        
        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Text(ref PlotID);
            io.PackedInt(ref JointIndex);
            io.PackedKind(ref ResourceState);
            io.Double(ref ProgressTime);
            io.Vector(ref SpawnerPosition);
            io.Single(ref Scale);
        }
    }
    
    internal sealed class Sprinkle : ActorBase
    {
        public byte MaterialIndex;
        
        protected override ActorType Type => ActorType.Sprinkle;
        
        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Byte(ref MaterialIndex);
        }
    }

    internal class Gadget : ActorBase
    {
        public double ChargeupTime;

        protected override ActorType Type => ActorType.Gadget;

        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Double(ref ChargeupTime);
        }
    }

    internal class LinkedGadget : Gadget
    {
        public long LinkedActorId;
        
        protected override ActorType Type => ActorType.LinkedGadget;

        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.PackedLong(ref LinkedActorId);
        }
    }
    
    internal sealed class AmmoLinkedGadget : LinkedGadget
    {
        protected override ActorType Type { get; } = ActorType.LinkedGadgetWithAmmo;
        
        public NetworkAmmo Stored;

        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Object(ref Stored);
        }
    }

    internal sealed class DroneStation : Gadget
    {
        public float Energy;
        public DroneType Kind;
        public bool Docked;
        public DroneOrders Task;
        public NetworkAmmo Cargo;
        public string DroneOwnerId = string.Empty;
        public int DroneOwnerNumber;

        protected override ActorType Type => ActorType.DroneStation;

        protected override void Fields(FieldWire io)
        {
            base.Fields(io);
            io.Text(ref DroneOwnerId);
            io.PackedInt(ref DroneOwnerNumber);
            io.Kind(ref Kind);
            io.Flag(ref Docked);
            io.Single(ref Energy);
            io.Object(ref Task);
            io.Object(ref Cargo);
        }
    }
    
    internal struct DroneOrders : INetObject
    {
        public int TargetTypeId;
        public DroneTaskTargetType TargetKind;
        public DroneTaskSinkType SinkKind;
        public DroneTaskSourceType SourceKind;

        private void Fields(FieldWire io)
        {
            io.Kind(ref SourceKind);
            io.Kind(ref SinkKind);
            io.Kind(ref TargetKind);
            io.Int(ref TargetTypeId);
        }

        public void Serialise(PacketWriter writer) => Fields(new FieldWire(writer));

        public void Deserialise(PacketReader reader) => Fields(new FieldWire(reader));
    }
    
    private sealed class KindComparer : IEqualityComparer<ActorType>
    {
        public static readonly KindComparer Shared = new();

        public bool Equals(ActorType a, ActorType b) => a == b;

        public int GetHashCode(ActorType kind) => (int)kind;
    }
}