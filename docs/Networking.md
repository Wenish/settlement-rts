# Networking

## Model

The current architecture is host-authoritative. Remote players send commands to the host. The host validates ownership and state, executes commands, advances the fixed simulation, and distributes snapshots.

## Protocol

`NetworkProtocol` defines a magic value and explicit protocol version. `ProtocolCodec` serializes numeric entity snapshots with fixed primitive types and stable entity identifiers. Native memory layouts and Godot scene objects are never serialized.

## Transports

`InProcessTransport` provides deterministic local host/remote integration testing. A direct TCP transport and Steam Networking Sockets remain integration boundaries for later milestones. The simulation and protocol do not depend on either transport.

## Steam

Steam App ID 480 is the development default. A project-specific App ID must replace it for release. Lobbies must filter project metadata and protocol version. Steam identities must authenticate participants; command payload player IDs are not authentication.

Real Steam networking is not claimed as verified in this environment.
