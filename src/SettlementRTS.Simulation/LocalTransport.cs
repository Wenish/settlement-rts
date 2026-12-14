namespace SettlementRTS.Simulation;

public interface IMatchTransport
{
    void Send(byte[] message);
    event Action<byte[]>? MessageReceived;
    event Action? Disconnected;
    bool IsConnected { get; }
}

public sealed class InProcessTransport : IMatchTransport
{
    private InProcessTransport? _peer;

    public event Action<byte[]>? MessageReceived;
    public event Action? Disconnected;
    public bool IsConnected => _peer is not null;

    public void Connect(InProcessTransport peer)
    {
        ArgumentNullException.ThrowIfNull(peer);
        if (ReferenceEquals(peer, this)) throw new ArgumentException("Cannot connect transport to itself.", nameof(peer));
        if (IsConnected) Disconnect();
        if (peer.IsConnected) peer.Disconnect();
        _peer = peer;
        peer._peer = this;
    }

    public void Send(byte[] message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var peer = _peer;
        if (peer == null) return;
        peer.MessageReceived?.Invoke(message.ToArray());
    }

    public void Disconnect()
    {
        var peer = _peer;
        if (peer is null) return;
        _peer = null;
        peer._peer = null;
        peer.Disconnected?.Invoke();
        Disconnected?.Invoke();
    }
}
