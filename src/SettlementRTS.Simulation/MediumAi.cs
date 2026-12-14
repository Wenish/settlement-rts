namespace SettlementRTS.Simulation;

public sealed class MediumAi
{
    private static readonly EntityKind[] EconomyBuildings =
    [
        EntityKind.Woodcutter,
        EntityKind.Sawmill,
        EntityKind.Stonecutter,
        EntityKind.Residence,
        EntityKind.Barracks,
        EntityKind.GuardTower,
    ];

    private readonly GameSimulation _simulation;
    private readonly int _playerId;
    private readonly int _decisionIntervalTicks;
    private int _decisionTick;

    public MediumAi(GameSimulation simulation, int playerId, int decisionIntervalTicks = 40)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        if (decisionIntervalTicks <= 0) throw new ArgumentOutOfRangeException(nameof(decisionIntervalTicks));
        _simulation = simulation;
        _playerId = playerId;
        _decisionIntervalTicks = decisionIntervalTicks;
        _decisionTick = -decisionIntervalTicks;
    }

    public void Advance(int decisionIntervalTicks = 0)
    {
        if (_simulation.State != MatchState.Running ||
            !_simulation.Players.TryGetValue(_playerId, out var player) ||
            player.IsHuman || player.IsDefeated)
            return;

        var interval = decisionIntervalTicks > 0 ? decisionIntervalTicks : _decisionIntervalTicks;
        if (_simulation.Tick - _decisionTick < interval) return;
        _decisionTick = _simulation.Tick;

        var defending = Defend();
        ManageWorkforce();
        ManageLogisticsAndProduction();
        EnsureEconomyBuildings();
        ManageRecruitment();
        if (!defending) Attack();
    }

    private bool Defend()
    {
        var headquarters = Owned(EntityKind.Headquarters).FirstOrDefault();
        if (headquarters is null) return false;
        var threat = EnemyMilitary()
            .Where(enemy => enemy.Position.LengthSquaredTo(headquarters.Position) <= 14 * 14)
            .OrderBy(enemy => enemy.Position.LengthSquaredTo(headquarters.Position))
            .ThenBy(enemy => enemy.Id)
            .FirstOrDefault();
        if (threat is null) return false;
        var defenders = Military().Where(unit => unit.AttackTargetId != threat.Id)
            .OrderBy(unit => unit.Id).Select(unit => unit.Id).ToArray();
        if (defenders.Length > 0)
            _simulation.SubmitCommand(new AttackTargetCommand(_playerId, defenders, threat.Id));
        return true;
    }

    private void ManageWorkforce()
    {
        var availableWorkers = _simulation.Entities.Values
            .Where(entity => entity.OwnerPlayerId == _playerId &&
                             entity.Profession == Profession.FreeSettler &&
                             entity.AssignedWorkerId is null)
            .OrderBy(entity => entity.Id).ToList();

        foreach (var site in _simulation.Entities.Values
                     .Where(entity => entity.OwnerPlayerId == _playerId &&
                                     entity.Kind == EntityKind.ConstructionSite &&
                                     entity.ConstructionKind is not null &&
                                     entity.AssignedWorkerIds.Count == 0)
                     .OrderBy(entity => entity.Id))
        {
            if (availableWorkers.Count == 0) return;
            var worker = availableWorkers[0];
            if (_simulation.SubmitCommand(new SetWorkforceAssignmentCommand(_playerId, site.Id, worker.Id)))
                availableWorkers.RemoveAt(0);
        }

        foreach (var building in _simulation.Entities.Values
                     .Where(entity => entity.OwnerPlayerId == _playerId &&
                                     BuildingDefinitions.All.TryGetValue(entity.Kind, out var definition) &&
                                     definition.WorkerRequirement > entity.AssignedWorkerIds.Count)
                     .OrderBy(entity => entity.Id))
        {
            var capacity = BuildingDefinitions.All[building.Kind].WorkerRequirement;
            while (building.AssignedWorkerIds.Count < capacity && availableWorkers.Count > 0)
            {
                var worker = availableWorkers[0];
                if (!_simulation.SubmitCommand(
                        new SetWorkforceAssignmentCommand(_playerId, building.Id, worker.Id)))
                    break;
                availableWorkers.RemoveAt(0);
            }
        }
    }

    private void ManageLogisticsAndProduction()
    {
        var hq = Owned(EntityKind.Headquarters).FirstOrDefault();
        if (hq is null) return;

        foreach (var woodcutter in Owned(EntityKind.Woodcutter))
        foreach (var sawmill in Owned(EntityKind.Sawmill))
        {
            var needed = Math.Max(0, 2 - sawmill.Inventory.Get(ResourceType.Logs) -
                ActiveTransportAmount(woodcutter.Id, sawmill.Id, ResourceType.Logs));
            CreateTransfer(woodcutter, sawmill, ResourceType.Logs, needed);
        }

        foreach (var barracks in Owned(EntityKind.Barracks))
        {
            if (barracks.Inventory.Get(ResourceType.Swords) +
                ActiveTransportAmount(hq.Id, barracks.Id, ResourceType.Swords) < 2)
                CreateTransfer(hq, barracks, ResourceType.Swords, 2 - barracks.Inventory.Get(ResourceType.Swords));
            if (barracks.Inventory.Get(ResourceType.Bows) +
                ActiveTransportAmount(hq.Id, barracks.Id, ResourceType.Bows) < 2)
                CreateTransfer(hq, barracks, ResourceType.Bows, 2 - barracks.Inventory.Get(ResourceType.Bows));
        }

        foreach (var building in _simulation.Entities.Values
                     .Where(entity => entity.OwnerPlayerId == _playerId &&
                                     BuildingDefinitions.All.TryGetValue(entity.Kind, out var definition) &&
                                     definition.Recipes.Count > 0)
                     .OrderBy(entity => entity.Id))
        {
            var desiredPriority = building.Kind is EntityKind.Woodcutter or EntityKind.Stonecutter ? 120 : 110;
            if (building.ProductionPriority != desiredPriority)
                _simulation.SubmitCommand(new SetProductionPriorityCommand(_playerId, building.Id, desiredPriority));
        }

        foreach (var producer in Owned(EntityKind.Sawmill).Concat(Owned(EntityKind.Stonecutter)))
        {
            var resource = producer.Kind == EntityKind.Sawmill ? ResourceType.Planks : ResourceType.Stone;
            if (hq.Inventory.Get(resource) + ActiveTransportAmount(producer.Id, hq.Id, resource) < 18)
                CreateTransfer(producer, hq, resource, 18 - hq.Inventory.Get(resource));
        }
    }

    private void EnsureEconomyBuildings()
    {
        foreach (var kind in EconomyBuildings)
        {
            if (_simulation.Entities.Values.Any(entity => entity.OwnerPlayerId == _playerId &&
                    (entity.Kind == kind ||
                     entity.Kind == EntityKind.ConstructionSite && entity.ConstructionKind == kind)))
                continue;

            var hq = Owned(EntityKind.Headquarters).FirstOrDefault();
            if (hq is null) return;
            var definition = BuildingDefinitions.All[kind];
            var position = Enumerable.Range(0, _simulation.Height)
                .SelectMany(y => Enumerable.Range(0, _simulation.Width)
                    .Select(x => new Vec2(x, y)))
                .Where(candidate => _simulation.IsValidBuildingPosition(kind, _playerId, candidate))
                .OrderBy(candidate => candidate.LengthSquaredTo(hq.Position))
                .ThenBy(candidate => candidate.Y).ThenBy(candidate => candidate.X)
                .Select(candidate => (Vec2?)candidate).FirstOrDefault();
            if (position is null) return;
            _simulation.SubmitCommand(new PlaceBuildingCommand(_playerId, kind, position.Value));
            return;
        }
    }

    private void ManageRecruitment()
    {
        var barracks = Owned(EntityKind.Barracks).FirstOrDefault();
        if (barracks is null) return;
        var militaryCount = Military().Length;
        if (militaryCount >= 6) return;
        var kind = barracks.Inventory.Get(ResourceType.Swords) > 0
            ? EntityKind.Swordsman
            : barracks.Inventory.Get(ResourceType.Bows) > 0 ? EntityKind.Archer : (EntityKind?)null;
        if (kind is { } unitKind)
            _simulation.SubmitCommand(new RecruitUnitCommand(_playerId, barracks.Id, unitKind));
    }

    private void Attack()
    {
        var army = Military().OrderBy(entity => entity.Id).ToArray();
        if (army.Length < 3) return;
        var enemyHeadquarters = EnemyPlayers()
            .SelectMany(player => _simulation.Entities.Values.Where(entity =>
                entity.OwnerPlayerId == player.Id && entity.Kind == EntityKind.Headquarters))
            .OrderBy(entity => entity.Position.LengthSquaredTo(
                Owned(EntityKind.Headquarters).FirstOrDefault()?.Position ?? Vec2.Zero))
            .ThenBy(entity => entity.Id).FirstOrDefault();
        if (enemyHeadquarters is null || army.All(unit => unit.AttackTargetId == enemyHeadquarters.Id)) return;
        _simulation.SubmitCommand(new AttackTargetCommand(_playerId,
            army.Where(unit => unit.AttackTargetId != enemyHeadquarters.Id).Select(unit => unit.Id).ToArray(),
            enemyHeadquarters.Id));
    }

    private void CreateTransfer(Entity source, Entity destination, ResourceType resource, int amount)
    {
        var transfer = Math.Min(amount, source.Inventory.GetAvailable(resource));
        if (transfer <= 0 || HasActiveTransport(source.Id, destination.Id, resource)) return;
        _simulation.SubmitCommand(new CreateTransportJobCommand(_playerId, resource, transfer,
            source.Id, destination.Id));
    }

    private int ActiveTransportAmount(int sourceId, int destinationId, ResourceType resource) =>
        _simulation.TransportJobs.Values.Where(job => job.OwnerPlayerId == _playerId &&
                job.SourceEntityId == sourceId && job.DestinationEntityId == destinationId &&
                job.ResourceType == resource &&
                job.State is not (TransportJobState.Completed or TransportJobState.Cancelled))
            .Sum(job => job.Amount);

    private bool HasActiveTransport(int sourceId, int destinationId, ResourceType resource) =>
        ActiveTransportAmount(sourceId, destinationId, resource) > 0;

    private IEnumerable<Entity> Owned(EntityKind kind) =>
        _simulation.Entities.Values.Where(entity => entity.OwnerPlayerId == _playerId && entity.Kind == kind)
            .OrderBy(entity => entity.Id);

    private Entity[] Military() => _simulation.Entities.Values.Where(entity =>
            entity.OwnerPlayerId == _playerId &&
            UnitDefinitions.All.TryGetValue(entity.Kind, out var definition) && definition.AttackDamage > 0)
        .OrderBy(entity => entity.Id).ToArray();

    private IEnumerable<Entity> EnemyMilitary() => EnemyPlayers()
        .SelectMany(player => _simulation.Entities.Values.Where(entity =>
            entity.OwnerPlayerId == player.Id &&
            UnitDefinitions.All.TryGetValue(entity.Kind, out var definition) && definition.AttackDamage > 0))
        .OrderBy(entity => entity.Id);

    private IEnumerable<Player> EnemyPlayers() =>
        _simulation.Players.Values.Where(player => player.Id != _playerId && !player.IsDefeated &&
            player.TeamId != _simulation.Players[_playerId].TeamId).OrderBy(player => player.Id);

}
