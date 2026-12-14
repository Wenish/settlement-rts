using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using SettlementRTS.Simulation;

namespace SettlementRTS.Tests;

public class TcpTransportTests
{
    [Fact]
    public async Task TcpTransportFramesMultipleMessagesAndSignalsDisconnect()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var listener = new TcpMatchListener(IPAddress.Loopback);
        var acceptedTask = listener.AcceptAsync(timeout.Token);
        await using var client = await TcpMatchTransport.ConnectAsync("127.0.0.1",
            listener.LocalEndpoint.Port, timeout.Token);
        await using var server = await acceptedTask;

        var received = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReceived = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var messageCount = 0;
        server.MessageReceived += bytes =>
        {
            if (Interlocked.Increment(ref messageCount) == 1) received.TrySetResult(bytes);
            else secondReceived.TrySetResult(bytes);
        };
        var first = ProtocolCodec.Encode(new Snapshot(2, []));
        var second = ProtocolCodec.EncodeCommand(new StopUnitsCommand(1, [9]), 2);

        await client.SendAsync(first, timeout.Token);
        await client.SendAsync(second, timeout.Token);

        Assert.Equal(first, await received.Task.WaitAsync(timeout.Token));
        Assert.Equal(second, await secondReceived.Task.WaitAsync(timeout.Token));
        Assert.True(server.IsConnected);
        Assert.True(client.IsConnected);

        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Disconnected += () => disconnected.TrySetResult();
        server.Disconnect();
        await disconnected.Task.WaitAsync(timeout.Token);
        Assert.False(server.IsConnected);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task TcpTransportDisconnectsOnUnsupportedProtocolVersion()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var listener = new TcpMatchListener(IPAddress.Loopback);
        var acceptedTask = listener.AcceptAsync(timeout.Token);
        using var rawClient = new TcpClient();
        await rawClient.ConnectAsync("127.0.0.1", listener.LocalEndpoint.Port, timeout.Token);
        await using var server = await acceptedTask;
        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        server.Disconnected += () => disconnected.TrySetResult();

        var invalidMessage = ProtocolCodec.Encode(new Snapshot(0, []));
        invalidMessage[4] = (byte)(NetworkProtocol.Version + 1);
        var frame = new byte[sizeof(int) + invalidMessage.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(0, sizeof(int)), invalidMessage.Length);
        invalidMessage.CopyTo(frame, sizeof(int));
        await rawClient.GetStream().WriteAsync(frame, timeout.Token);

        await disconnected.Task.WaitAsync(timeout.Token);
        Assert.False(server.IsConnected);
    }
}
