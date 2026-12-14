using System.Text;

namespace SettlementRTS.Simulation;

public static class NetworkProtocol
{
    public const uint Magic = 0x53525453;
    public const ushort Version = 1;
}

public sealed record Snapshot(int Tick, IReadOnlyList<EntitySnapshot> Entities);
public sealed record EntitySnapshot(int Id, EntityKind Kind, int OwnerPlayerId,
    float X, float Y, int Health, int MaxHealth, int? TargetId);

public static class ProtocolCodec
{
    public static byte[] Encode(Snapshot snapshot)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write(NetworkProtocol.Magic);
        writer.Write(NetworkProtocol.Version);
        writer.Write(snapshot.Tick);
        writer.Write(snapshot.Entities.Count);
        foreach (var entity in snapshot.Entities)
        {
            writer.Write(entity.Id);
            writer.Write((int)entity.Kind);
            writer.Write(entity.OwnerPlayerId);
            writer.Write(entity.X);
            writer.Write(entity.Y);
            writer.Write(entity.Health);
            writer.Write(entity.MaxHealth);
            writer.Write(entity.TargetId ?? -1);
        }
        writer.Flush();
        return stream.ToArray();
    }

    public static Snapshot Decode(byte[] bytes)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes), Encoding.UTF8);
        var magic = reader.ReadUInt32();
        var version = reader.ReadUInt16();
        if (magic != NetworkProtocol.Magic) throw new InvalidDataException("Invalid protocol magic.");
        if (version != NetworkProtocol.Version) throw new InvalidDataException("Unsupported protocol version.");
        var tick = reader.ReadInt32();
        var count = reader.ReadInt32();
        var entities = new List<EntitySnapshot>(count);
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt32();
            var kind = (EntityKind)reader.ReadInt32();
            var owner = reader.ReadInt32();
            var x = reader.ReadSingle();
            var y = reader.ReadSingle();
            var health = reader.ReadInt32();
            var maxHealth = reader.ReadInt32();
            var target = reader.ReadInt32();
            entities.Add(new EntitySnapshot(id, kind, owner, x, y, health, maxHealth, target >= 0 ? target : null));
        }
        return new Snapshot(tick, entities);
    }
}
