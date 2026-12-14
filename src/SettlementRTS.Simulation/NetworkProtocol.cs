using System.Text;

namespace SettlementRTS.Simulation;

public static class NetworkProtocol
{
    public const uint Magic = 0x53525453;
    public const ushort Version = 2;
    public const int MaximumPacketBytes = 1_048_576;
    public const int MaximumEntities = 65_000;
    public const int MaximumUnitsPerCommand = 4_096;
}

public sealed record Snapshot(int Tick, IReadOnlyList<EntitySnapshot> Entities);
public sealed record EntitySnapshot(int Id, EntityKind Kind, int OwnerPlayerId,
    float X, float Y, int Health, int MaxHealth, int? TargetId);

public sealed record CommandPacket(int Tick, IGameCommand Command);

public static class ProtocolCodec
{
    private enum PacketType : byte { Snapshot = 1, Command = 2 }

    public static byte[] Encode(Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Tick < 0 || snapshot.Entities.Count > NetworkProtocol.MaximumEntities)
            throw new ArgumentOutOfRangeException(nameof(snapshot));

        using var stream = new MemoryStream();
        using var writer = CreateWriter(stream);
        WriteHeader(writer, PacketType.Snapshot);
        writer.Write(snapshot.Tick);
        writer.Write(snapshot.Entities.Count);
        var ids = new HashSet<int>();
        foreach (var entity in snapshot.Entities)
        {
            if (entity.Id <= 0 || !ids.Add(entity.Id) || !Enum.IsDefined(entity.Kind) ||
                !float.IsFinite(entity.X) || !float.IsFinite(entity.Y) ||
                entity.Health < 0 || entity.MaxHealth < 0 ||
                entity.TargetId is < 0)
                throw new ArgumentException("Snapshot contains invalid entity data.", nameof(snapshot));
            writer.Write(entity.Id);
            writer.Write((int)entity.Kind);
            writer.Write(entity.OwnerPlayerId);
            writer.Write(entity.X);
            writer.Write(entity.Y);
            writer.Write(entity.Health);
            writer.Write(entity.MaxHealth);
            writer.Write(entity.TargetId ?? -1);
        }
        return Finish(stream, writer);
    }

    public static Snapshot Decode(byte[] bytes)
    {
        try { return DecodeSnapshot(bytes); }
        catch (EndOfStreamException exception)
        {
            throw new InvalidDataException("Truncated packet.", exception);
        }
    }

    private static Snapshot DecodeSnapshot(byte[] bytes)
    {
        using var reader = Open(bytes, PacketType.Snapshot);
        var tick = ReadNonNegative(reader, "tick");
        var count = reader.ReadInt32();
        if (count < 0 || count > NetworkProtocol.MaximumEntities)
            throw new InvalidDataException("Invalid snapshot entity count.");
        EnsureRemaining(reader, checked((long)count * 32));
        var entities = new List<EntitySnapshot>(count);
        var ids = new HashSet<int>();
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt32();
            var kindValue = reader.ReadInt32();
            var owner = reader.ReadInt32();
            var x = reader.ReadSingle();
            var y = reader.ReadSingle();
            var health = reader.ReadInt32();
            var maxHealth = reader.ReadInt32();
            var target = reader.ReadInt32();
            if (id <= 0 || !ids.Add(id) || !Enum.IsDefined(typeof(EntityKind), kindValue) ||
                !float.IsFinite(x) || !float.IsFinite(y) || health < 0 || maxHealth < 0 || target < -1)
                throw new InvalidDataException("Invalid snapshot entity data.");
            entities.Add(new EntitySnapshot(id, (EntityKind)kindValue, owner, x, y,
                health, maxHealth, target == -1 ? null : target));
        }
        EnsureEnd(reader);
        return new Snapshot(tick, entities);
    }

    public static byte[] Encode(IGameCommand command) => EncodeCommand(command, 0);

    public static byte[] EncodeCommand(IGameCommand command, int tick)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
        using var stream = new MemoryStream();
        using var writer = CreateWriter(stream);
        WriteHeader(writer, PacketType.Command);
        writer.Write(tick);
        WriteCommand(writer, command);
        return Finish(stream, writer);
    }

    public static IGameCommand DecodeCommand(byte[] bytes) => DecodeCommandPacket(bytes).Command;

    public static CommandPacket DecodeCommandPacket(byte[] bytes)
    {
        try { return DecodeCommandPacketCore(bytes); }
        catch (EndOfStreamException exception)
        {
            throw new InvalidDataException("Truncated packet.", exception);
        }
    }

    private static CommandPacket DecodeCommandPacketCore(byte[] bytes)
    {
        using var reader = Open(bytes, PacketType.Command);
        var tick = ReadNonNegative(reader, "command tick");
        var playerId = reader.ReadInt32();
        var type = reader.ReadByte();
        IGameCommand command = type switch
        {
            1 => new PlaceBuildingCommand(playerId, ReadEnum<EntityKind>(reader), ReadPosition(reader)),
            2 => new CancelConstructionCommand(playerId, reader.ReadInt32()),
            3 => new DemolishBuildingCommand(playerId, reader.ReadInt32()),
            4 => new MoveUnitsCommand(playerId, ReadIds(reader), ReadPosition(reader)),
            5 => new AttackTargetCommand(playerId, ReadIds(reader), reader.ReadInt32()),
            6 => new AttackMoveCommand(playerId, ReadIds(reader), ReadPosition(reader)),
            7 => new StopUnitsCommand(playerId, ReadIds(reader)),
            8 => new RecruitUnitCommand(playerId, reader.ReadInt32(), ReadEnum<EntityKind>(reader)),
            9 => new SetBuildingEnabledCommand(playerId, reader.ReadInt32(), ReadBoolean(reader)),
            10 => new SetConstructionPriorityCommand(playerId, reader.ReadInt32(), reader.ReadInt32()),
            11 => new SetWorkforceAssignmentCommand(playerId, reader.ReadInt32(), ReadNullableInt32(reader)),
            12 => new SetProductionPriorityCommand(playerId, reader.ReadInt32(), reader.ReadInt32()),
            13 => new CreateTransportJobCommand(playerId, ReadEnum<ResourceType>(reader), reader.ReadInt32(),
                reader.ReadInt32(), reader.ReadInt32()),
            _ => throw new InvalidDataException("Unknown command type.")
        };
        EnsureEnd(reader);
        return new CommandPacket(tick, command);
    }

    private static void WriteCommand(BinaryWriter writer, IGameCommand command)
    {
        writer.Write(command.PlayerId);
        switch (command)
        {
            case PlaceBuildingCommand value:
                writer.Write((byte)1); writer.Write((int)value.BuildingKind); WritePosition(writer, value.Position); break;
            case CancelConstructionCommand value:
                writer.Write((byte)2); writer.Write(value.ConstructionSiteId); break;
            case DemolishBuildingCommand value:
                writer.Write((byte)3); writer.Write(value.BuildingId); break;
            case MoveUnitsCommand value:
                writer.Write((byte)4); WriteIds(writer, value.UnitIds); WritePosition(writer, value.Destination); break;
            case AttackTargetCommand value:
                writer.Write((byte)5); WriteIds(writer, value.UnitIds); writer.Write(value.TargetId); break;
            case AttackMoveCommand value:
                writer.Write((byte)6); WriteIds(writer, value.UnitIds); WritePosition(writer, value.Destination); break;
            case StopUnitsCommand value:
                writer.Write((byte)7); WriteIds(writer, value.UnitIds); break;
            case RecruitUnitCommand value:
                writer.Write((byte)8); writer.Write(value.BarracksId); writer.Write((int)value.UnitKind); break;
            case SetBuildingEnabledCommand value:
                writer.Write((byte)9); writer.Write(value.BuildingId); writer.Write(value.Enabled); break;
            case SetConstructionPriorityCommand value:
                writer.Write((byte)10); writer.Write(value.ConstructionSiteId); writer.Write(value.Priority); break;
            case SetWorkforceAssignmentCommand value:
                writer.Write((byte)11); writer.Write(value.BuildingId); writer.Write(value.WorkerId ?? -1); break;
            case SetProductionPriorityCommand value:
                writer.Write((byte)12); writer.Write(value.BuildingId); writer.Write(value.Priority); break;
            case CreateTransportJobCommand value:
                writer.Write((byte)13); writer.Write((int)value.ResourceType); writer.Write(value.Amount);
                writer.Write(value.SourceEntityId); writer.Write(value.DestinationEntityId); break;
            default: throw new ArgumentException("Unsupported command type.", nameof(command));
        }
    }

    private static BinaryWriter CreateWriter(Stream stream) => new(stream, Encoding.UTF8, leaveOpen: true);

    private static void WriteHeader(BinaryWriter writer, PacketType type)
    {
        writer.Write(NetworkProtocol.Magic);
        writer.Write(NetworkProtocol.Version);
        writer.Write((byte)type);
    }

    private static byte[] Finish(MemoryStream stream, BinaryWriter writer)
    {
        writer.Flush();
        if (stream.Length > NetworkProtocol.MaximumPacketBytes)
            throw new InvalidDataException("Packet exceeds the protocol size limit.");
        return stream.ToArray();
    }

    private static BinaryReader Open(byte[]? bytes, PacketType expectedType)
    {
        if (bytes is null || bytes.Length > NetworkProtocol.MaximumPacketBytes || bytes.Length < 7)
            throw new InvalidDataException("Invalid packet size.");
        var reader = new BinaryReader(new MemoryStream(bytes, writable: false), Encoding.UTF8);
        try
        {
            if (reader.ReadUInt32() != NetworkProtocol.Magic)
                throw new InvalidDataException("Invalid protocol magic.");
            if (reader.ReadUInt16() != NetworkProtocol.Version)
                throw new InvalidDataException("Unsupported protocol version.");
            if (reader.ReadByte() != (byte)expectedType)
                throw new InvalidDataException("Unexpected packet type.");
            return reader;
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    private static int ReadNonNegative(BinaryReader reader, string name)
    {
        var value = reader.ReadInt32();
        return value >= 0 ? value : throw new InvalidDataException($"Invalid {name}.");
    }

    private static void EnsureRemaining(BinaryReader reader, long required)
    {
        if (required > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Truncated packet.");
    }

    private static void EnsureEnd(BinaryReader reader)
    {
        if (reader.BaseStream.Position != reader.BaseStream.Length)
            throw new InvalidDataException("Trailing packet data.");
    }

    private static T ReadEnum<T>(BinaryReader reader) where T : struct, Enum
    {
        var value = reader.ReadInt32();
        return Enum.IsDefined(typeof(T), value)
            ? (T)Enum.ToObject(typeof(T), value)
            : throw new InvalidDataException($"Invalid {typeof(T).Name}.");
    }

    private static Vec2 ReadPosition(BinaryReader reader)
    {
        var position = new Vec2(reader.ReadDouble(), reader.ReadDouble());
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
            throw new InvalidDataException("Invalid command position.");
        return position;
    }

    private static void WritePosition(BinaryWriter writer, Vec2 position)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
            throw new ArgumentException("Command position must be finite.");
        writer.Write(position.X);
        writer.Write(position.Y);
    }

    private static int[] ReadIds(BinaryReader reader)
    {
        var count = reader.ReadInt32();
        if (count < 0 || count > NetworkProtocol.MaximumUnitsPerCommand)
            throw new InvalidDataException("Invalid command selection size.");
        EnsureRemaining(reader, checked((long)count * sizeof(int)));
        var ids = new int[count];
        for (var i = 0; i < count; i++) ids[i] = reader.ReadInt32();
        return ids;
    }

    private static void WriteIds(BinaryWriter writer, int[] ids)
    {
        if (ids is null || ids.Length > NetworkProtocol.MaximumUnitsPerCommand)
            throw new ArgumentException("Invalid command selection.", nameof(ids));
        writer.Write(ids.Length);
        foreach (var id in ids) writer.Write(id);
    }

    private static bool ReadBoolean(BinaryReader reader)
    {
        var value = reader.ReadByte();
        return value switch { 0 => false, 1 => true, _ => throw new InvalidDataException("Invalid boolean.") };
    }

    private static int? ReadNullableInt32(BinaryReader reader)
    {
        var value = reader.ReadInt32();
        if (value < -1) throw new InvalidDataException("Invalid nullable integer.");
        return value == -1 ? null : value;
    }
}
