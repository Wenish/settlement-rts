# Networking

## Model

The current architecture is host-authoritative. Remote players send commands to the host. The host validates ownership and state, executes commands, advances the fixed simulation, and distributes snapshots.

## Protocol

`NetworkProtocol` defines a magic value and explicit protocol version. `ProtocolCodec` serializes numeric entity snapshots with fixed primitive types and stable entity identifiers. Native memory layouts and Godot scene objects are never serialized.

## Transports

`InProcessTransport` provides deterministic local host/remote integration testing.
`TcpMatchListener` and `TcpMatchTransport` provide direct development connections without changing
the host-authoritative session model. TCP uses a four-byte big-endian payload length followed by
the existing protocol message; lengths are bounded and the message magic/version are checked
before delivery. `SendAsync`, `ConnectAsync`, listener acceptance, cancellation, and disconnect
notifications are available to a client/session adapter. The current menu does not wire TCP into a
playable remote match yet.

## Steam

`SettlementRTS.Platform.Steam` is isolated from the pure simulation and has no Steam SDK/native
dependency. `ISteamLobbyBackend` defines discovery, create/join/leave, ready/start, friend
invitation, and invite acceptance. `SteamLobbyBoundary` supplies configurable metadata (development
App ID 480 by default) and filters returned lobbies by App ID, protocol version, and capacity.
`OfflineSteamLobbyBackend` reports unavailable platform actions; offline play does not initialize
Steam or depend on credentials. A native adapter must authenticate Steam identities and bind them
to host-assigned player IDs; command payload player IDs are not authentication.

### Using the current build

Run **QUICK PLAY** or select an offline option in **SKIRMISH SETUP**; no Steam login is needed.
The menu's networking and Steam entries display status only. App ID 480 is metadata for
development/testing, not a configured production application ID. There is no user-facing
Steam initialization, lobby flow, or direct-TCP match connection to launch.

No native Steam adapter, Steam Networking Sockets transport, lobby UI workflow, or real Steam
multiplayer is implemented or verified. TCP transport and lobby metadata tests use local
loopback/fakes only; neither implies external multiplayer verification.
