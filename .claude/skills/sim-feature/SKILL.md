---
name: sim-feature
description: Implement or change a gameplay rule in the authoritative C# simulation (src/SettlementRTS.Simulation), such as production, logistics/transport jobs, construction, territory, population, combat, unit commands, or victory. Covers the command → validation → tick → snapshot → test flow. Use whenever gameplay behaviour changes, or a new IGameCommand is added.
---

# Simulation feature workflow

## Rules (from CLAUDE.md, not negotiable)

- `src/SettlementRTS.Simulation` must not reference Godot.
- State changes only inside `GameSimulation` (or systems it owns), triggered by a tick or an `IGameCommand`.
- The 20 Hz fixed tick (`GameSimulation.FixedDeltaSeconds`) owns match state.
- Player identity comes from the session, never from the command payload. `PlayerId` in a command is
  filled in by the host or transport layer.

## Steps

1. **Spec**: find the GDD section (`grep -n "^#" docs/GameDesignDocument.md`) and any spec in
   `docs/gameplay/`. If the rule is "separat spezifiziert" and no spec exists, use the `gdd-spec`
   skill first, or record the assumption in the handoff's Decisions.
2. **Locate**: `grep -n` for the system in `GameSimulation.cs`. The tick order is in
   `docs/Architecture.md` (Movement → Construction → Production → Combat → Transport → Victory).
   Put new logic in the right phase, and say why if you change the order.
3. **Command** (if player-facing): add a `sealed record XCommand(int PlayerId, …) : IGameCommand` to
   `Commands.cs`. Handle it in `SubmitCommand`/the dispatch with **full validation first**: owner,
   entity exists, correct kind, state allows it, resources available. Reject invalid commands
   with no partial mutation (return false). AI uses the same command (GDD §12.5).
4. **Data before code**: costs, durations, recipes and stats go in definition tables
   (see `game-content`), not as magic numbers in the logic.
5. **Snapshot**: if the client must see the new state, extend the snapshot and the protocol together.
   Use the `netcode` skill for that.
6. **Tests** in `tests/SettlementRTS.Tests` (xUnit). At minimum:
   - Happy path across ticks (step N ticks, assert the outcome).
   - An invalid command is rejected and the state is unchanged.
   - Conservation: resources are neither created nor lost by transport or production unless the rule says so.
   - Determinism: two sims with the same seed and the same commands give the same state (when relevant).
7. **Verify** with the `verify` skill.

## Pitfalls

- Don't mutate a `Dictionary` while iterating over it. Collect the changes, then apply them.
- When an entity is removed, cancel or reassign the transport jobs and reservations that refer to it (GDD §5.7).
- Reserve goods and target capacity when a job is created, not when it's delivered.
- Unit behaviour: an explicit player command overrides automatic behaviour (GDD §9.5). A unit
  that was ordered to retreat must not re-acquire targets on its own.
