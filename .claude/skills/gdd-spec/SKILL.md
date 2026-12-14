---
name: gdd-spec
description: Write or update a detailed design/technical specification derived from the Game Design Document, e.g. LogisticsSystem.md, CombatSystem.md, UnitDefinitions.md, Pathfinding.md, listed in GDD §24. Also use to answer "what does the GDD say about X", to resolve "wird separat spezifiziert" gaps, or to track open design decisions (§23).
argument-hint: "[spec name, e.g. LogisticsSystem]"
---

# GDD → spec documents

The GDD (`docs/GameDesignDocument.md`, German, 2,600+ lines) is the umbrella document. §24 lists the
detail specs, which belong in:

- `docs/gameplay/`: Economy, Resources, ProductionChains, Buildings, Construction, Population,
  Professions, Logistics, Storage, Territory, Military, Units, UnitControl, Combat, Religion, AI
- `docs/game-modes/`: Skirmish, MatchConfiguration, VictoryConditions
- `docs/technical/`: Simulation, EntityManagement, CommandSystem, SteamIntegration, Pathfinding,
  Performance, Testing (Architecture.md and Networking.md already exist in `docs/`)
- `docs/design/`: ArtDirection, BuildingDesign, CharacterDesign, WorldDesign, MapDesign, UI, Audio

## Reading the GDD cheaply

```bash
grep -n "^#" docs/GameDesignDocument.md          # table of contents with line numbers
grep -n -i "<keyword>" docs/GameDesignDocument.md # find mentions
```

Then `Read` with offset/limit for those sections only. §23 lists open design decisions.

## Writing a spec

1. Collect the relevant GDD sections and the current implementation (`grep` in `src/`). Note
   where the code and the GDD differ.
2. Structure: Purpose · GDD references (§ numbers) · Rules (numbered, testable) · Data
   (fields, units, defaults) · States and transitions · Edge cases · Open questions · Test cases.
3. Write rules so that each one can become an xUnit test ("When X, then Y within N ticks").
4. Language: German, like the GDD. Keep technical IDs (class, enum, command names) in English.
5. Don't decide open design questions on your own. List them under "Open questions"
   with a recommendation, and ask the user.
6. When the user decides something, record it with the `design-decision` skill (log + GDD/spec).
   Don't change the GDD based on your own assumptions.
7. Commit and push the spec (`docs(spec): add LogisticsSystem`).
