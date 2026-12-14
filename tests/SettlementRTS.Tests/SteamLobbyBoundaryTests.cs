using SettlementRTS.Platform.Steam;
using SettlementRTS.Simulation;

namespace SettlementRTS.Tests;

public class SteamLobbyBoundaryTests
{
    [Fact]
    public async Task LobbyBoundaryUsesConfigurableAppIdAndFiltersDiscoveryByProtocolMetadata()
    {
        var backend = new FakeSteamBackend();
        backend.Discovered =
        [
            Lobby(9, appId: 480, protocol: NetworkProtocol.Version),
            Lobby(4, appId: 481, protocol: NetworkProtocol.Version),
            Lobby(5, appId: 480, protocol: (ushort)(NetworkProtocol.Version + 1)),
            Lobby(2, appId: 480, protocol: NetworkProtocol.Version, members: 5, capacity: 4),
        ];
        var boundary = new SteamLobbyBoundary(backend);

        var found = await boundary.DiscoverAsync(new SteamLobbyQuery());
        var created = await boundary.CreateAsync(new SteamLobbyCreateOptions("test", true, 4));

        Assert.Equal([9UL], found.Select(lobby => lobby.LobbyId));
        Assert.Equal(480U, backend.LastCreateAppId);
        Assert.Equal(NetworkProtocol.Version, backend.LastCreateProtocol);
        Assert.Equal(NetworkProtocol.Version, created.ProtocolVersion);
        Assert.Equal(480U, new SteamPlatformOptions().AppId);
        Assert.Equal(12345U, new SteamPlatformOptions { AppId = 12345 }.Validate().AppId);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            Task.FromResult(new SteamPlatformOptions { AppId = 0 }.Validate()));
    }

    [Fact]
    public async Task LobbyBoundaryExposesJoinLeaveReadyStartFriendInviteAndInviteAcceptance()
    {
        var backend = new FakeSteamBackend();
        var boundary = new SteamLobbyBoundary(backend);

        Assert.Equal(7UL, (await boundary.JoinAsync(7)).LobbyId);
        await boundary.SetReadyAsync(true);
        await boundary.StartAsync();
        await boundary.InviteFriendAsync(21);
        Assert.Equal(8UL, (await boundary.AcceptInviteAsync(8)).LobbyId);
        await boundary.LeaveAsync();

        Assert.True(backend.Ready);
        Assert.True(backend.Started);
        Assert.Equal(21UL, backend.InvitedFriend);
        Assert.True(backend.Left);
        backend.JoinResult = Lobby(7, protocol: (ushort)(NetworkProtocol.Version + 1));
        await Assert.ThrowsAsync<InvalidDataException>(() => boundary.JoinAsync(7));
    }

    [Fact]
    public async Task OfflineBackendLeavesNormalGameIndependentOfSteamAndRejectsSteamActionsClearly()
    {
        var boundary = new SteamLobbyBoundary(new OfflineSteamLobbyBackend());
        await Assert.ThrowsAsync<PlatformNotSupportedException>(() => boundary.DiscoverAsync(new SteamLobbyQuery()));
    }

    private static SteamLobbyDescriptor Lobby(ulong id, uint appId = 480, ushort? protocol = null,
        int members = 1, int capacity = 4) =>
        new(id, appId, protocol ?? NetworkProtocol.Version, $"Lobby {id}", true, members, capacity, false);

    private sealed class FakeSteamBackend : ISteamLobbyBackend
    {
        public IReadOnlyList<SteamLobbyDescriptor> Discovered { get; set; } = [];
        public SteamLobbyDescriptor JoinResult { get; set; } = Lobby(7);
        public uint LastCreateAppId { get; private set; }
        public ushort LastCreateProtocol { get; private set; }
        public bool Ready { get; private set; }
        public bool Started { get; private set; }
        public bool Left { get; private set; }
        public ulong InvitedFriend { get; private set; }

        public Task<IReadOnlyList<SteamLobbyDescriptor>> DiscoverAsync(SteamLobbyQuery query,
            CancellationToken cancellationToken = default) => Task.FromResult(Discovered);
        public Task<SteamLobbyDescriptor> CreateAsync(SteamLobbyCreateOptions options, uint appId,
            ushort protocolVersion, CancellationToken cancellationToken = default)
        {
            LastCreateAppId = appId;
            LastCreateProtocol = protocolVersion;
            return Task.FromResult(Lobby(10, appId, protocolVersion));
        }
        public Task<SteamLobbyDescriptor> JoinAsync(ulong lobbyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(JoinResult);
        public Task LeaveAsync(CancellationToken cancellationToken = default) { Left = true; return Task.CompletedTask; }
        public Task SetReadyAsync(bool ready, CancellationToken cancellationToken = default)
        { Ready = ready; return Task.CompletedTask; }
        public Task StartAsync(CancellationToken cancellationToken = default)
        { Started = true; return Task.CompletedTask; }
        public Task InviteFriendAsync(ulong friendId, CancellationToken cancellationToken = default)
        { InvitedFriend = friendId; return Task.CompletedTask; }
        public Task<SteamLobbyDescriptor> AcceptInviteAsync(ulong lobbyId,
            CancellationToken cancellationToken = default) => Task.FromResult(Lobby(lobbyId));
    }
}
