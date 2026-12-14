---
name: determinism-perf
description: Audit or improve simulation determinism and performance, such as desync risks, RNG use, iteration order, float math, per-tick allocations, pathfinding cost, or scaling to 8,000 units at 20–30 Hz. Use for "performance", "profiling", "desync", "checksum", "benchmark", "scaling", or before choosing lockstep (GDD §19.7, §19.11–19.12).
---

# Determinism and performance

## Determinism checklist (sim code only)

Grep with `grep -nE "<pattern>" src/SettlementRTS.Simulation/*.cs` and judge each hit:

| Risk | Pattern | Fix |
|---|---|---|
| Unseeded or shared RNG | `new Random\(\)`, `Random.Shared` | only the seeded `_random` of `GameSimulation` |
| Wall-clock time | `DateTime`, `Stopwatch`, `Environment.TickCount` | use `Tick` |
| Unordered iteration that affects results | `foreach .* in _entities`, `HashSet`, `.Values` | iterate in sorted id order where the order matters |
| Float drift across platforms | `double`, `float`, `Math.Sqrt` in gameplay rules | fine for host-authoritative. Note it for lockstep (fixed-point later) |
| Parallelism | `Parallel.`, `Task.Run` | not inside the tick |
| Engine dependency | `Godot` | forbidden in sim |

`Dictionary<int,T>` enumeration order holds in practice when the inserts and removes are the same,
but it isn't guaranteed. Flag it and don't rewrite everything. Add a state checksum test first
(two sims, same seed and commands, N ticks, compare the checksum).

## Performance workflow

1. **Measure first.** Write a benchmark test or a small console harness in `tests/` that sets up N units
   (1k / 4k / 8k) and times M ticks. Report ms/tick (budget: 50 ms at 20 Hz, aim for < 10 ms).
   Use Release builds: `dotnet test -c Release --filter <Name>`.
2. Find the hot spots: per-tick LINQ, `ToList()` or allocations in loops, O(n²) neighbour or target
   searches, full territory recalculation on every building change, per-unit A* every tick.
3. Typical fixes: a spatial grid for neighbour queries, cached paths with invalidation on
   changes to `_blocked`, update intervals per subsystem (economy AI does not need 20 Hz, §19.6),
   pooled lists, struct-of-arrays for hot data.
4. Measure again and put before/after numbers in the handoff.

Don't optimize without a number that shows the problem.
