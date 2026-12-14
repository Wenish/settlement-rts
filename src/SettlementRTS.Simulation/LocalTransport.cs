namespace SettlementRTS.Simulation;

public interface IMatchTransport
{
    void Send(byte[] message);
    event Action<byte[]>? MessageReceived;
}

public sealed class InProcessTransport : IMatchTransport
{
    private InProcessTransport? _peer;

    public event Action<byte[]>? MessageReceived;

    public void Connect(InProcessTransport peer)
    {
        _peer = peer;
        peer._peer = this;
    }

    public void Send(byte[] message)
    {
        if (_peer == null) throw new InvalidOperationException("Transport is not connected.");
        _peer.MessageReceived?.Invoke(message);
    }

    public void Disconnect()
    {
        if (_peer != null) _peer._peer = null;
        _peer = null;
    }
}
