using SettlementRTS.Simulation;

namespace SettlementRTS.Platform.Steam;

public sealed record SteamPlatformOptions
{
    public uint AppId { get; init; } = 480;

    public SteamPlatformOptions Validate()
    {
        if (AppId == 0) throw new ArgumentOutOfRangeException(nameof(AppId));
        return this;
    }
}

public sealed record SteamLobbyQuery(string? NameContains = null);
public sealed record SteamLobbyCreateOptions(string Name, bool IsPublic, int Capacity);
public sealed record SteamLobbyDescriptor(ulong LobbyId, uint AppId, ushort ProtocolVersion,
    string Name, bool IsPublic, int MemberCount, int Capacity, bool IsStarted);

/// <summary>
/// Platform-facing operations expected from a native Steam adapter. This project has no Steam SDK
/// dependency; ordinary builds and tests can use a fake backend or the offline implementation.
/// </summary>
public interface ISteamLobbyBackend
{
    Task<IReadOnlyList<SteamLobbyDescriptor>> DiscoverAsync(SteamLobbyQuery query,
        CancellationToken cancellationToken = default);
    Task<SteamLobbyDescriptor> CreateAsync(SteamLobbyCreateOptions options, uint appId,
        ushort protocolVersion, CancellationToken cancellationToken = default);
    Task<SteamLobbyDescriptor> JoinAsync(ulong lobbyId, CancellationToken cancellationToken = default);
    Task LeaveAsync(CancellationToken cancellationToken = default);
    Task SetReadyAsync(bool ready, CancellationToken cancellationToken = default);
    Task StartAsync(CancellationToken cancellationToken = default);
    Task InviteFriendAsync(ulong friendId, CancellationToken cancellationToken = default);
    Task<SteamLobbyDescriptor> AcceptInviteAsync(ulong lobbyId, CancellationToken cancellationToken = default);
}

/// <summary>Applies application/protocol compatibility rules around a Steam lobby backend.</summary>
public sealed class SteamLobbyBoundary
{
    private readonly ISteamLobbyBackend _backend;
    private readonly SteamPlatformOptions _options;

    public SteamLobbyBoundary(ISteamLobbyBackend backend, SteamPlatformOptions? options = null)
    {
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _options = (options ?? new SteamPlatformOptions()).Validate();
    }

    public async Task<IReadOnlyList<SteamLobbyDescriptor>> DiscoverAsync(SteamLobbyQuery query,
        CancellationToken cancellationToken = default)
    {
        var lobbies = await _backend.DiscoverAsync(query, cancellationToken).ConfigureAwait(false);
        return lobbies.Where(IsCompatible).OrderBy(lobby => lobby.LobbyId).ToArray();
    }

    public async Task<SteamLobbyDescriptor> CreateAsync(SteamLobbyCreateOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        var lobby = await _backend.CreateAsync(options, _options.AppId, NetworkProtocol.Version,
            cancellationToken).ConfigureAwait(false);
        return RequireCompatible(lobby);
    }

    public async Task<SteamLobbyDescriptor> JoinAsync(ulong lobbyId,
        CancellationToken cancellationToken = default) =>
        RequireCompatible(await _backend.JoinAsync(lobbyId, cancellationToken).ConfigureAwait(false));

    public Task LeaveAsync(CancellationToken cancellationToken = default) =>
        _backend.LeaveAsync(cancellationToken);

    public Task SetReadyAsync(bool ready, CancellationToken cancellationToken = default) =>
        _backend.SetReadyAsync(ready, cancellationToken);

    public Task StartAsync(CancellationToken cancellationToken = default) =>
        _backend.StartAsync(cancellationToken);

    public Task InviteFriendAsync(ulong friendId, CancellationToken cancellationToken = default)
    {
        if (friendId == 0) throw new ArgumentOutOfRangeException(nameof(friendId));
        return _backend.InviteFriendAsync(friendId, cancellationToken);
    }

    public async Task<SteamLobbyDescriptor> AcceptInviteAsync(ulong lobbyId,
        CancellationToken cancellationToken = default) =>
        RequireCompatible(await _backend.AcceptInviteAsync(lobbyId, cancellationToken).ConfigureAwait(false));

    private bool IsCompatible(SteamLobbyDescriptor lobby) =>
        lobby.AppId == _options.AppId && lobby.ProtocolVersion == NetworkProtocol.Version &&
        lobby.MemberCount >= 0 && lobby.Capacity > 0 && lobby.MemberCount <= lobby.Capacity;

    private SteamLobbyDescriptor RequireCompatible(SteamLobbyDescriptor lobby) =>
        IsCompatible(lobby) ? lobby :
            throw new InvalidDataException("Steam lobby application, protocol, or capacity metadata is incompatible.");
}

/// <summary>Default offline behavior: Steam actions fail explicitly while offline gameplay remains available.</summary>
public sealed class OfflineSteamLobbyBackend : ISteamLobbyBackend
{
    private static PlatformNotSupportedException Unavailable() =>
        new("Steam native runtime is not configured; offline gameplay is unaffected.");

    public Task<IReadOnlyList<SteamLobbyDescriptor>> DiscoverAsync(SteamLobbyQuery query,
        CancellationToken cancellationToken = default) => Task.FromException<IReadOnlyList<SteamLobbyDescriptor>>(Unavailable());
    public Task<SteamLobbyDescriptor> CreateAsync(SteamLobbyCreateOptions options, uint appId,
        ushort protocolVersion, CancellationToken cancellationToken = default) =>
        Task.FromException<SteamLobbyDescriptor>(Unavailable());
    public Task<SteamLobbyDescriptor> JoinAsync(ulong lobbyId, CancellationToken cancellationToken = default) =>
        Task.FromException<SteamLobbyDescriptor>(Unavailable());
    public Task LeaveAsync(CancellationToken cancellationToken = default) => Task.FromException(Unavailable());
    public Task SetReadyAsync(bool ready, CancellationToken cancellationToken = default) => Task.FromException(Unavailable());
    public Task StartAsync(CancellationToken cancellationToken = default) => Task.FromException(Unavailable());
    public Task InviteFriendAsync(ulong friendId, CancellationToken cancellationToken = default) =>
        Task.FromException(Unavailable());
    public Task<SteamLobbyDescriptor> AcceptInviteAsync(ulong lobbyId, CancellationToken cancellationToken = default) =>
        Task.FromException<SteamLobbyDescriptor>(Unavailable());
}
