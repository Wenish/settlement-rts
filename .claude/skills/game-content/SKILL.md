---
name: game-content
description: Add or change data-driven game content and balancing values, such as resources, buildings, units, professions, tools, weapons, production recipes, costs, durations, ranks, and AI difficulty parameters. Use when the user asks for a new building/unit/good, a production chain, or balancing changes (GDD §5, §6.3, §8, §19.10).
---

# Game content and balancing

The GDD requires content to be data-driven (§3.2, §19.10), so that factions and balancing don't need
logic changes.

## Where content lives

- Buildings: `src/SettlementRTS.Simulation/BuildingDefinitions.cs` (`BuildingDefinitions.All`).
- Kinds and resources: enums in `SimulationTypes.cs` (`EntityKind`, `ResourceType`).
- Check with `grep -n "enum \|Definitions" src/SettlementRTS.Simulation/*.cs`, because new definition
  files may exist by now.

## Adding content

1. Check the GDD tables first. Resources are in §5.2, chains in §5.4, the building list in §6.3,
   units in §8.2, tools in §4.3. Keep the English IDs the GDD uses (e.g. `IronSmelter`, `IronBars`).
2. Add the enum value **at the end** of the enum. Enum numbers go into network snapshots, so
   reordering them breaks the protocol (see `netcode`).
3. Add the definition entry with all fields set. Don't rely on silent defaults.
4. A production chain needs these parts: input goods, output goods, worker profession, required
   tool, and a natural resource requirement if there is one. Mines need food (§5.4 table).
5. If a definition kind is missing (e.g. no `UnitDefinitions` yet), create it the same way as
   `BuildingDefinitions`: a record with an immutable static table keyed by kind. Keep it Godot-free.
6. Test: one test per new chain that runs the sim until one output unit exists. Add a "missing
   input → state `MissingResources`" test.

## Balancing

- Keep all balancing values in the definitions. In tests, assert behaviour, not exact numbers,
  unless the number is the point of the test.
- Give times in seconds in the data and convert to ticks in one place (`FixedDeltaSeconds`).
- Note changed values and the reason under the handoff's Decisions, or in a
  `docs/design/Balancing.md` changelog if one exists.
