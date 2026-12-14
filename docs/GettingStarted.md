# Getting Started

## Quick Play

Open the project in Godot 4.8 .NET and press Play. The Quick Play scene creates a two-player test match.

## Testing Scenarios

- **Military Sandbox:** launch `Quick Play`, which currently creates two military groups and placeholder terrain.
- **Economy Sandbox:** execute the complete economic test through the simulation test suite and construction scenario.
- **Local Multiplayer:** use `InProcessTransport` tests; two in-process host/remote endpoints are available.
- **Direct development transport:** `TcpMatchListener`/`TcpMatchTransport` support reliable framed TCP messages and protocol version checks. This is a transport boundary only; the Godot match UI does not yet create networked sessions.
- **Offline Skirmish:** press Play without Steam credentials.
- **Steam lobby boundary:** create/discover/join/leave/ready/start/friend-invite/invite-accept operations are scaffolded behind `ISteamLobbyBackend`. App ID 480 is the default and is configurable. The offline backend leaves Quick Play usable without Steam.
- **Steam Multiplayer:** native Steam integration and real multiplayer are not implemented or verified. A Steam SDK/native backend and authenticated session adapter are still required.
