namespace SettlementRTS.Simulation;

public sealed class LocalHostSession : IDisposable
{
    private readonly GameSimulation _simulation;
    private readonly InProcessTransport _transport;
    private int? _remotePlayerId;

    public bool IsDisconnected { get; private set; }
    public int AcceptedCommandCount { get; private set; }

    public LocalHostSession(GameSimulation simulation, InProcessTransport transport)
    {
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _transport.MessageReceived += OnMessage;
        _transport.Disconnected += OnDisconnected;
    }

    public bool ConnectRemote(InProcessTransport remoteTransport, int playerId)
    {
        if (remoteTransport is null || IsDisconnected || _remotePlayerId is not null ||
            _transport.IsConnected || remoteTransport.IsConnected ||
            !_simulation.Players.TryGetValue(playerId, out var player) || !player.IsHuman)
            return false;
        _remotePlayerId = playerId;
        _transport.Connect(remoteTransport);
        return true;
    }

    public void BroadcastSnapshot()
    {
        if (IsDisconnected || !_transport.IsConnected) return;
        _transport.Send(ProtocolCodec.Encode(_simulation.CreateSnapshot()));
    }

    private void OnMessage(byte[] bytes)
    {
        if (IsDisconnected || _remotePlayerId is not int assignedPlayerId) return;
        try
        {
            var packet = ProtocolCodec.DecodeCommandPacket(bytes);
            if (packet.Tick != _simulation.Tick || packet.Command.PlayerId != assignedPlayerId) return;
            if (_simulation.SubmitCommand(packet.Command)) AcceptedCommandCount++;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or
                                           ArgumentException or OverflowException)
        {
            // Invalid, incompatible, and truncated input must never escape the transport callback.
        }
    }

    private void OnDisconnected() => IsDisconnected = true;

    public void Dispose()
    {
        _transport.MessageReceived -= OnMessage;
        _transport.Disconnected -= OnDisconnected;
        _transport.Disconnect();
        IsDisconnected = true;
    }
}

public sealed class LocalRemoteSession : IDisposable
{
    private readonly InProcessTransport _transport;
    private readonly GameSimulation _simulation;

    public int PlayerId { get; }
    public bool IsDisconnected { get; private set; }
    public int LastSnapshotTick { get; private set; } = -1;
    public int RejectedMessageCount { get; private set; }

    public LocalRemoteSession(GameSimulation simulation, InProcessTransport transport, int playerId)
    {
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        PlayerId = playerId;
        _transport.MessageReceived += OnMessage;
        _transport.Disconnected += OnDisconnected;
    }

    public bool SendCommand(IGameCommand command)
    {
        if (IsDisconnected || !_transport.IsConnected || command is null || command.PlayerId != PlayerId)
            return false;
        _transport.Send(ProtocolCodec.EncodeCommand(command, Math.Max(0, LastSnapshotTick)));
        return true;
    }

    private void OnMessage(byte[] bytes)
    {
        if (IsDisconnected) return;
        try
        {
            var snapshot = ProtocolCodec.Decode(bytes);
            if (snapshot.Tick < LastSnapshotTick)
            {
                RejectedMessageCount++;
                return;
            }
            _simulation.ApplySnapshot(snapshot);
            LastSnapshotTick = snapshot.Tick;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or
                                           ArgumentException or OverflowException)
        {
            RejectedMessageCount++;
        }
    }

    private void OnDisconnected() => IsDisconnected = true;

    public void Dispose()
    {
        _transport.MessageReceived -= OnMessage;
        _transport.Disconnected -= OnDisconnected;
        _transport.Disconnect();
        IsDisconnected = true;
    }
}
