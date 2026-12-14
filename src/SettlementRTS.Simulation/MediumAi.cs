namespace SettlementRTS.Simulation;

public sealed class MediumAi
{
    private readonly GameSimulation _simulation;
    private readonly int _playerId;
    private int _decisionTick;

    public MediumAi(GameSimulation simulation, int playerId)
    {
        _simulation = simulation;
        _playerId = playerId;
    }

    public void Advance(int decisionIntervalTicks = 40)
    {
        if (_simulation.State != MatchState.Running) return;
        if (_simulation.Tick - _decisionTick < decisionIntervalTicks) return;
        _decisionTick = _simulation.Tick;

        var soldiers = _simulation.Entities.Values
            .Where(e => e.OwnerPlayerId == _playerId &&
                        e.Kind is EntityKind.Swordsman or EntityKind.Archer)
            .ToList();
        if (soldiers.Count >= 6)
        {
            var enemy = _simulation.Entities.Values
                .FirstOrDefault(e => e.OwnerPlayerId != _playerId &&
                                     e.Kind is EntityKind.Swordsman or EntityKind.Archer or EntityKind.Headquarters);
            if (enemy != null)
                _simulation.SubmitCommand(new AttackTargetCommand(
                    _playerId, soldiers.Select(e => e.Id).ToArray(), enemy.Id));
            return;
        }

        var barracks = _simulation.Entities.Values
            .FirstOrDefault(e => e.OwnerPlayerId == _playerId && e.Kind == EntityKind.Barracks);
        if (barracks != null)
            _simulation.SubmitCommand(new RecruitUnitCommand(
                _playerId, barracks.Id, EntityKind.Swordsman));
    }
}
