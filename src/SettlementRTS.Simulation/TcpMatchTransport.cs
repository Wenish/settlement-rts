using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace SettlementRTS.Simulation;

/// <summary>A length-prefixed TCP transport for development and direct connections.</summary>
public sealed class TcpMatchTransport : IMatchTransport, IAsyncDisposable
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly Task _receiveTask;
    private int _disconnected;

    public event Action<byte[]>? MessageReceived;
    public event Action? Disconnected;
    public bool IsConnected => Volatile.Read(ref _disconnected) == 0;

    private TcpMatchTransport(TcpClient client)
    {
        _client = client;
        _stream = client.GetStream();
        _receiveTask = ReceiveLoopAsync();
    }

    public static async Task<TcpMatchTransport> ConnectAsync(string host, int port,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        var client = new TcpClient();
        try
        {
            await client.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);
            return new TcpMatchTransport(client);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    internal static TcpMatchTransport FromAcceptedClient(TcpClient client) => new(client);

    public void Send(byte[] message) => SendAsync(message).GetAwaiter().GetResult();

    public async Task SendAsync(byte[] message, CancellationToken cancellationToken = default)
    {
        ValidateMessage(message);
        if (!IsConnected) return;

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!IsConnected) return;
            var frame = new byte[sizeof(int) + message.Length];
            BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(0, sizeof(int)), message.Length);
            message.CopyTo(frame, sizeof(int));
            await _stream.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or SocketException or ObjectDisposedException)
        {
            Disconnect();
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Disconnect()
    {
        if (Interlocked.Exchange(ref _disconnected, 1) != 0) return;
        _client.Dispose();
        Disconnected?.Invoke();
    }

    private async Task ReceiveLoopAsync()
    {
        try
        {
            var prefix = new byte[sizeof(int)];
            while (IsConnected)
            {
                await _stream.ReadExactlyAsync(prefix).ConfigureAwait(false);
                var length = BinaryPrimitives.ReadInt32BigEndian(prefix);
                if (length < 7 || length > NetworkProtocol.MaximumPacketBytes)
                    throw new InvalidDataException("Invalid TCP frame length.");
                var message = new byte[length];
                await _stream.ReadExactlyAsync(message).ConfigureAwait(false);
                ValidateMessage(message);
                MessageReceived?.Invoke(message);
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException or
                                           ObjectDisposedException or InvalidDataException)
        {
            // Framing or protocol errors terminate this connection without reaching gameplay code.
        }
        finally
        {
            Disconnect();
        }
    }

    private static void ValidateMessage(byte[]? message)
    {
        if (message is null || message.Length < 7 || message.Length > NetworkProtocol.MaximumPacketBytes)
            throw new InvalidDataException("Invalid protocol message length.");
        if (BinaryPrimitives.ReadUInt32LittleEndian(message.AsSpan(0, 4)) != NetworkProtocol.Magic)
            throw new InvalidDataException("Invalid protocol magic.");
        if (BinaryPrimitives.ReadUInt16LittleEndian(message.AsSpan(4, 2)) != NetworkProtocol.Version)
            throw new InvalidDataException("Unsupported protocol version.");
    }

    public async ValueTask DisposeAsync()
    {
        Disconnect();
        try { await _receiveTask.ConfigureAwait(false); }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException) { }
        _writeLock.Dispose();
    }
}

/// <summary>Accepts direct development connections; each accepted client is a framed transport.</summary>
public sealed class TcpMatchListener : IAsyncDisposable
{
    private readonly TcpListener _listener;

    public IPEndPoint LocalEndpoint => (IPEndPoint)_listener.LocalEndpoint;

    public TcpMatchListener(IPAddress address, int port = 0)
    {
        ArgumentNullException.ThrowIfNull(address);
        _listener = new TcpListener(address, port);
        _listener.Start();
    }

    public async Task<TcpMatchTransport> AcceptAsync(CancellationToken cancellationToken = default)
    {
        var client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
        return TcpMatchTransport.FromAcceptedClient(client);
    }

    public ValueTask DisposeAsync()
    {
        _listener.Stop();
        return ValueTask.CompletedTask;
    }
}
