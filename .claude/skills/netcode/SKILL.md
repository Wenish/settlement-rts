---
name: netcode
description: Change multiplayer code, such as the network protocol/ProtocolCodec, snapshots, transports (in-process, TCP, Steam), lobby/session, command routing, host-authoritative validation, or latency handling. Use for any change to NetworkProtocol.cs, LocalTransport.cs, snapshot contents, enum values sent over the wire, or Steam integration.
---

# Netcode workflow

Read `docs/Networking.md` first (it's short). The model is **host-authoritative**: clients send commands,
the host validates and executes them and sends snapshots. Lockstep is still being evaluated
(GDD §19.7–19.8). Don't add anything that rules it out, such as wall-clock or unseeded randomness in the sim.

## Rules

- **Explicit encoding only.** Fixed primitive types in a fixed order. Never serialize Godot
  objects, `BinaryFormatter`, reflection-based JSON of sim classes, or memory layouts.
- **Version bump**: any change to the wire format (new field, changed order, new enum value used
  in snapshots) bumps the protocol version in `NetworkProtocol`. Old versions must be rejected
  cleanly, without crashing.
- **Auth**: the host sets `PlayerId` from the session or connection. Never trust it from the payload.
  Validate ownership for every entity id in a command.
- **Isolation**: Steam code lives behind a transport interface in its own project or folder. The
  simulation and tests must build and run without Steamworks.
- **Bounds**: the decoder checks lengths and counts before allocating. Malformed packets must
  not throw out of the receive loop or allocate unbounded memory.

## Tests (required for protocol changes)

- Round-trip encode/decode of a snapshot and of each command type.
- A wrong magic value or version is rejected.
- A truncated or oversized payload is rejected.
- Host and remote over `InProcessTransport`: a remote command arrives, is validated, and the
  remote's snapshot matches the host state.
- A spoofed `PlayerId` in a remote command has no effect.

## Latency

Responsiveness is a top priority (§9.13, §13.7). If a change adds a round trip before
local feedback appears, flag it in the handoff and to the user.
