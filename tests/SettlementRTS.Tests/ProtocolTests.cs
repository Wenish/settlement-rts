using System.Buffers.Binary;
using SettlementRTS.Simulation;

namespace SettlementRTS.Tests;

public class ProtocolTests
{
    [Fact]
    public void EveryCommandTypeRoundTripsUsingVersionedFixedWidthEncoding()
    {
        IGameCommand[] commands =
        [
            new PlaceBuildingCommand(7, EntityKind.Residence, new Vec2(2.5, 3.25)),
            new CancelConstructionCommand(7, 11),
            new DemolishBuildingCommand(7, 12),
            new MoveUnitsCommand(7, [1, 2, 3], new Vec2(4.5, 5.25)),
            new AttackTargetCommand(7, [4, 5], 13),
            new AttackMoveCommand(7, [6], new Vec2(7, 8)),
            new StopUnitsCommand(7, [9, 10]),
            new RecruitUnitCommand(7, 14, EntityKind.Archer),
            new SetBuildingEnabledCommand(7, 15, false),
            new SetConstructionPriorityCommand(7, 16, 200),
            new SetWorkforceAssignmentCommand(7, 17, 18),
            new SetWorkforceAssignmentCommand(7, 17, null),
            new SetProductionPriorityCommand(7, 19, 42),
            new CreateTransportJobCommand(7, ResourceType.Planks, 4, 20, 21),
        ];

        foreach (var command in commands)
        {
            var bytes = ProtocolCodec.EncodeCommand(command, 123);
            var packet = ProtocolCodec.DecodeCommandPacket(bytes);
            Assert.Equal(123, packet.Tick);
            Assert.Equal(command.GetType(), packet.Command.GetType());
            Assert.Equal(bytes, ProtocolCodec.EncodeCommand(packet.Command, packet.Tick));
        }
    }

    [Fact]
    public void SnapshotEncodingHasStableVersionTwoCompatibilityFixture()
    {
        var fixture = Convert.FromHexString("535452530200010000000000000000");
        Assert.Equal((ushort)2, NetworkProtocol.Version);
        Assert.Equal(fixture, ProtocolCodec.Encode(new Snapshot(0, [])));
        var decoded = ProtocolCodec.Decode(fixture);
        Assert.Equal(0, decoded.Tick);
        Assert.Empty(decoded.Entities);
    }

    [Fact]
    public void SnapshotRoundTripsEntityFieldsAndOptionalTargets()
    {
        var snapshot = new Snapshot(456,
        [
            new EntitySnapshot(1, EntityKind.Archer, 3, 1.25f, 9.5f, 45, 80, 2),
            new EntitySnapshot(2, EntityKind.Headquarters, 4, 12, 13, 300, 500, null),
        ]);

        var decoded = ProtocolCodec.Decode(ProtocolCodec.Encode(snapshot));

        Assert.Equal(snapshot.Tick, decoded.Tick);
        Assert.Equal(snapshot.Entities, decoded.Entities);
    }

    [Fact]
    public void DecoderRejectsInvalidHeadersTruncationOversizeTrailingAndInvalidCounts()
    {
        var valid = ProtocolCodec.Encode(new Snapshot(0, []));
        var wrongMagic = valid.ToArray();
        wrongMagic[0] ^= 0xFF;
        var wrongVersion = valid.ToArray();
        wrongVersion[4] = 1;
        var truncated = valid[..^1];
        var trailing = valid.Concat(new byte[] { 0 }).ToArray();
        var oversized = new byte[NetworkProtocol.MaximumPacketBytes + 1];
        var invalidCount = valid.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(invalidCount.AsSpan(11, 4), -1);

        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(wrongMagic));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(wrongVersion));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(truncated));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(trailing));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(oversized));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(invalidCount));
    }

    [Fact]
    public void CommandDecoderRejectsOversizedSelectionAndTrailingData()
    {
        var bytes = ProtocolCodec.EncodeCommand(new StopUnitsCommand(1, [2]), 0);
        var trailing = bytes.Concat(new byte[] { 0 }).ToArray();
        var excessiveSelection = bytes.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(excessiveSelection.AsSpan(16, 4),
            NetworkProtocol.MaximumUnitsPerCommand + 1);
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.DecodeCommand(bytes[..^1]));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.DecodeCommand(trailing));
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.DecodeCommand(excessiveSelection));
    }

    [Fact]
    public void HostAuthorizesSessionPlayerRejectsSpoofsAndOutdatedPacketsAndDisconnectsSafely()
    {
        var hostSimulation = CreateTwoPlayerMatch();
        var unit = hostSimulation.AddEntity(EntityKind.Swordsman, 2, new Vec2(5, 5));
        var hostTransport = new InProcessTransport();
        var remoteTransport = new InProcessTransport();
        using var host = new LocalHostSession(hostSimulation, hostTransport);
        var remoteSimulation = new GameSimulation();
        using var remote = new LocalRemoteSession(remoteSimulation, remoteTransport, 2);

        Assert.True(host.ConnectRemote(remoteTransport, 2));
        host.BroadcastSnapshot();
        Assert.Equal(0, remote.LastSnapshotTick);
        Assert.Contains(unit.Id, remoteSimulation.Entities.Keys);
        Assert.True(remote.SendCommand(new MoveUnitsCommand(2, [unit.Id], new Vec2(9, 9))));
        Assert.Equal(new Vec2(9, 9), unit.MoveTarget);
        Assert.Equal(1, host.AcceptedCommandCount);
        hostTransport.Send([0, 1, 2]);
        Assert.Equal(1, remote.RejectedMessageCount);

        Assert.False(remote.SendCommand(new MoveUnitsCommand(1, [unit.Id], new Vec2(10, 10))));
        remoteTransport.Send(ProtocolCodec.EncodeCommand(
            new MoveUnitsCommand(1, [unit.Id], new Vec2(10, 10)), hostSimulation.Tick));
        Assert.Equal(1, host.AcceptedCommandCount);
        remoteTransport.Send([0, 1, 2]);
        Assert.False(host.IsDisconnected);

        hostSimulation.AdvanceTick();
        remoteTransport.Send(ProtocolCodec.EncodeCommand(
            new StopUnitsCommand(2, [unit.Id]), 0));
        Assert.Equal(1, host.AcceptedCommandCount);

        host.BroadcastSnapshot();
        Assert.Equal(1, remote.LastSnapshotTick);
        var oldSnapshot = ProtocolCodec.Encode(new Snapshot(0, []));
        hostTransport.Send(oldSnapshot);
        Assert.Equal(1, remote.LastSnapshotTick);
        Assert.Equal(2, remote.RejectedMessageCount);

        remoteTransport.Disconnect();
        Assert.True(remote.IsDisconnected);
        Assert.True(host.IsDisconnected);
        Assert.False(remote.SendCommand(new StopUnitsCommand(2, [unit.Id])));
    }

    [Fact]
    public void HostRejectsUnknownPlayerAssignmentAndCompatibilityErrorsWithoutCrashing()
    {
        var simulation = CreateTwoPlayerMatch();
        var hostTransport = new InProcessTransport();
        var remoteTransport = new InProcessTransport();
        using var host = new LocalHostSession(simulation, hostTransport);
        using var remote = new LocalRemoteSession(new GameSimulation(), remoteTransport, 99);

        Assert.False(host.ConnectRemote(remoteTransport, 99));
        Assert.True(host.ConnectRemote(remoteTransport, 2));
        var unsupported = ProtocolCodec.EncodeCommand(new StopUnitsCommand(2, []), 0);
        unsupported[4] = 99;
        remoteTransport.Send(unsupported);
        Assert.Equal(0, host.AcceptedCommandCount);
        Assert.False(host.IsDisconnected);
    }

    private static GameSimulation CreateTwoPlayerMatch()
    {
        var simulation = new GameSimulation();
        simulation.AddPlayer(1, "Host", true);
        simulation.AddPlayer(2, "Remote", true);
        simulation.Start();
        return simulation;
    }
}
