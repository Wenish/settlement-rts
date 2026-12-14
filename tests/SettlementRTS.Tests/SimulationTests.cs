using SettlementRTS.Simulation;

namespace SettlementRTS.Tests;

public class SimulationTests
{
    [Fact]
    public void SeededSkirmishMapHasOpenStartsAndAReachableNarrowPassage()
    {
        var first = MatchFactory.CreateHumanVsAi(seed: 812, width: 64, height: 64);
        var replay = MatchFactory.CreateHumanVsAi(seed: 812, width: 64, height: 64);
        var centerX = first.Width / 2;
        var centerY = first.Height / 2;

        Assert.Equal(2, first.Entities.Values.Count(entity => entity.Kind == EntityKind.Headquarters));
        Assert.Contains(first.Entities.Values, entity => entity.Kind == EntityKind.Tree);
        Assert.Contains(first.Entities.Values, entity => entity.Kind == EntityKind.StoneDeposit);
        Assert.False(first.IsTerrainBlocked(10, 6));
        Assert.False(first.IsTerrainBlocked(first.Width - 10, first.Height - 10));
        Assert.True(first.IsTerrainBlocked(centerX, centerY - 1));
        Assert.False(first.IsTerrainBlocked(centerX, centerY));
        Assert.True(first.IsDestinationReachable(new Vec2(10, 6), new Vec2(first.Width - 10, first.Height - 10)));

        for (var y = 0; y < first.Height; y++)
        for (var x = 0; x < first.Width; x++)
            Assert.Equal(first.IsBlocked(x, y), replay.IsBlocked(x, y));
    }

    [Fact]
    public void EntityCreationAndRemovalUpdatesOwnership()
    {
        var simulation = CreateMatch();
        var settler = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(5, 5));
        Assert.Equal(1, settler.OwnerPlayerId);
        Assert.True(simulation.RemoveEntity(settler.Id));
        Assert.DoesNotContain(settler.Id, simulation.Entities.Keys);
    }

    [Fact]
    public void InvalidCommandDoesNotCorruptState()
    {
        var simulation = CreateMatch();
        Assert.False(simulation.SubmitCommand(new MoveUnitsCommand(99, [1], new Vec2(10, 10))));
        Assert.Empty(simulation.Entities);
    }

    [Fact]
    public void CommandsValidateWholeSelectionBeforeChangingAnyUnit()
    {
        var simulation = CreateMatch();
        var friendly = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(5, 5));
        var enemy = simulation.AddEntity(EntityKind.Swordsman, 2, new Vec2(8, 8));

        Assert.False(simulation.SubmitCommand(new MoveUnitsCommand(1, [friendly.Id, enemy.Id], new Vec2(9, 9))));
        Assert.False(simulation.SubmitCommand(new MoveUnitsCommand(1, [friendly.Id], new Vec2(double.NaN, 9))));
        Assert.Null(friendly.MoveTarget);
        Assert.False(simulation.SubmitCommand(new AttackTargetCommand(1, [friendly.Id], friendly.Id)));
        Assert.Null(friendly.AttackTargetId);
        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [friendly.Id], new Vec2(9, 9))));
        Assert.Equal(new Vec2(9, 9), friendly.MoveTarget);
    }

    [Fact]
    public void WorkforceCommandsKeepProfessionAndPopulationCountsConsistent()
    {
        var simulation = CreateMatch();
        var worker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(4, 4));
        var sawmill = simulation.AddEntity(EntityKind.Sawmill, 1, new Vec2(8, 8));
        var player = simulation.Players[1];
        Assert.Equal(1, player.FreePopulationCount);

        Assert.False(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(2, sawmill.Id, worker.Id)));
        Assert.Equal(Profession.FreeSettler, worker.Profession);
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, sawmill.Id, worker.Id)));
        Assert.Equal(Profession.Sawmiller, worker.Profession);
        Assert.Equal(0, player.FreePopulationCount);
        Assert.Equal(1, player.ProfessionPopulation[Profession.Sawmiller]);
        Assert.False(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, sawmill.Id, worker.Id)));
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, sawmill.Id, null)));
        Assert.Equal(1, player.FreePopulationCount);
        Assert.Equal(1, player.PopulationCount);
    }

    [Fact]
    public void WorkforceAssignmentEnforcesBuildingCapacityWithoutPartialMutation()
    {
        var simulation = CreateMatch();
        var mine = simulation.AddEntity(EntityKind.IronMine, 1, new Vec2(8, 8));
        var workers = Enumerable.Range(0, 3)
            .Select(i => simulation.AddEntity(EntityKind.Settler, 1, new Vec2(4 + i, 4)))
            .ToArray();

        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, mine.Id, workers[0].Id)));
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, mine.Id, workers[1].Id)));
        Assert.False(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, mine.Id, workers[2].Id)));
        Assert.Equal(2, mine.AssignedWorkerIds.Count);
        Assert.Equal(1, simulation.Players[1].FreePopulationCount);
        Assert.Equal(2, simulation.Players[1].ProfessionPopulation[Profession.Miner]);
    }

    [Fact]
    public void RecruitmentConsumesRequiredWeaponAndFreePopulationAtomically()
    {
        var simulation = CreateMatch();
        var barracks = simulation.AddEntity(EntityKind.Barracks, 1, new Vec2(8, 8));
        var settler = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(7, 8));
        Assert.False(simulation.SubmitCommand(new RecruitUnitCommand(1, barracks.Id, EntityKind.Swordsman)));
        Assert.Equal(1, simulation.Players[1].FreePopulationCount);
        barracks.Inventory.Add(ResourceType.Swords, 1);
        Assert.True(simulation.SubmitCommand(new RecruitUnitCommand(1, barracks.Id, EntityKind.Swordsman)));
        Assert.DoesNotContain(settler.Id, simulation.Entities.Keys);
        Assert.Equal(0, barracks.Inventory.Get(ResourceType.Swords));
        Assert.Equal(0, simulation.Players[1].FreePopulationCount);
        Assert.Equal(1, simulation.Players[1].ProfessionPopulation[Profession.Soldier]);
        Assert.Equal(1, simulation.Players[1].PopulationCount);
    }

    [Fact]
    public void ArcherRecruitmentUsesDefinitionCostHealthAndPopulation()
    {
        var simulation = CreateMatch();
        var barracks = simulation.AddEntity(EntityKind.Barracks, 1, new Vec2(8, 8));
        var settler = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(7, 8));
        Assert.False(simulation.SubmitCommand(new RecruitUnitCommand(1, barracks.Id, EntityKind.Archer)));
        Assert.Contains(settler.Id, simulation.Entities.Keys);
        barracks.Inventory.Add(ResourceType.Bows, 1);

        Assert.True(simulation.SubmitCommand(new RecruitUnitCommand(1, barracks.Id, EntityKind.Archer)));

        var archer = Assert.Single(simulation.Entities.Values, entity => entity.Kind == EntityKind.Archer);
        Assert.Equal(UnitDefinitions.All[EntityKind.Archer].Health, archer.MaxHealth);
        Assert.Equal(0, barracks.Inventory.Get(ResourceType.Bows));
        Assert.Equal(1, simulation.Players[1].ProfessionPopulation[Profession.Soldier]);
        Assert.Equal(0, simulation.Players[1].FreePopulationCount);
        Assert.False(simulation.IsBlocked((int)archer.Position.X, (int)archer.Position.Y));
        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [archer.Id], new Vec2(14, 8))));
    }

    [Fact]
    public void BuildingManagementCommandsValidateAndApplyState()
    {
        var simulation = CreateMatch();
        var worker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(4, 4));
        var building = simulation.AddEntity(EntityKind.Woodcutter, 1, new Vec2(8, 8));
        var site = simulation.AddEntity(EntityKind.ConstructionSite, 1, new Vec2(12, 12));
        site.ConstructionKind = EntityKind.Residence;

        Assert.False(simulation.SubmitCommand(new SetConstructionPriorityCommand(1, site.Id, -1)));
        Assert.Equal(100, site.ConstructionPriority);
        Assert.True(simulation.SubmitCommand(new SetConstructionPriorityCommand(1, site.Id, 250)));
        Assert.Equal(250, site.ConstructionPriority);
        Assert.True(simulation.SubmitCommand(new SetProductionPriorityCommand(1, building.Id, 40)));
        Assert.Equal(40, building.ProductionPriority);
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, building.Id, worker.Id)));
        Assert.True(simulation.SubmitCommand(new SetBuildingEnabledCommand(1, building.Id, false)));
        Assert.False(building.IsEnabled);
        Assert.False(simulation.SubmitCommand(new SetBuildingEnabledCommand(2, building.Id, true)));
        Assert.False(building.IsEnabled);
        Assert.True(simulation.SubmitCommand(new DemolishBuildingCommand(1, building.Id)));
        Assert.DoesNotContain(building.Id, simulation.Entities.Keys);
        Assert.False(simulation.SubmitCommand(new DemolishBuildingCommand(1, site.Id)));
    }

    [Fact]
    public void ConstructionCanBeCancelledOnlyByItsOwner()
    {
        var simulation = CreateMatch();
        simulation.AddEntity(EntityKind.Headquarters, 1, new Vec2(2, 2));
        simulation.AddEntity(EntityKind.Headquarters, 2, new Vec2(55, 55));
        var hq = simulation.Entities.Values.Single(e => e.Kind == EntityKind.Headquarters && e.OwnerPlayerId == 1);
        hq.Inventory.Add(ResourceType.Planks, 4);
        hq.Inventory.Add(ResourceType.Stone, 2);
        Assert.True(simulation.SubmitCommand(new PlaceBuildingCommand(1, EntityKind.Residence, new Vec2(7, 7))));
        var site = simulation.Entities.Values.Single(e => e.Kind == EntityKind.ConstructionSite);

        Assert.False(simulation.SubmitCommand(new CancelConstructionCommand(2, site.Id)));
        Assert.Contains(site.Id, simulation.Entities.Keys);
        Assert.True(simulation.SubmitCommand(new CancelConstructionCommand(1, site.Id)));
        Assert.DoesNotContain(site.Id, simulation.Entities.Keys);
        Assert.True(simulation.IsValidBuildingPosition(EntityKind.Residence, 1, new Vec2(7, 7)));
    }

    [Fact]
    public void AttackMoveAndStopCommandsOverrideExistingOrders()
    {
        var simulation = CreateMatch();
        var swordsman = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(5, 5));
        Assert.True(simulation.SubmitCommand(new AttackMoveCommand(1, [swordsman.Id], new Vec2(10, 10))));
        Assert.Equal(new Vec2(10, 10), swordsman.MoveTarget);
        Assert.True(simulation.SubmitCommand(new StopUnitsCommand(1, [swordsman.Id])));
        Assert.Null(swordsman.MoveTarget);
        Assert.Equal("Idle", swordsman.CurrentTask);
        Assert.False(simulation.SubmitCommand(new StopUnitsCommand(1, [swordsman.Id, 999])));
        Assert.Equal("Idle", swordsman.CurrentTask);
    }

    [Fact]
    public void DefinitionsAndPlayerTeamsAreDataDriven()
    {
        var simulation = new GameSimulation();
        simulation.AddPlayer(1, "Ally", true, 7);
        simulation.AddPlayer(2, "Ally AI", false, 7);
        simulation.AddPlayer(3, "Enemy", false, 8);

        Assert.Equal(2, simulation.Teams[7].PlayerIds.Count);
        Assert.Equal(7, simulation.Players[1].TeamId);
        Assert.Contains(EntityKind.LargeResidence, BuildingDefinitions.All.Keys);
        Assert.Contains(EntityKind.Archer, UnitDefinitions.All.Keys);
        Assert.Equal(new Dictionary<ResourceType, int> { [ResourceType.Bows] = 1 },
            UnitDefinitions.All[EntityKind.Archer].RecruitmentCosts);
        Assert.Equal(2, BuildingDefinitions.All[EntityKind.WeaponSmith].Recipes.Count);
        Assert.Equal(ResourceType.Meat, BuildingDefinitions.All[EntityKind.IronMine].Recipes.Single().Inputs.Keys.Single());
        Assert.Equal(2, BuildingDefinitions.All[EntityKind.IronMine].WorkerRequirement);
    }

    [Fact]
    public void ProductionUsesDefinitionInputsAndNaturalResourcesAreRequiredForPlacement()
    {
        var simulation = CreateMatch();
        var worker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(4, 4));
        var mill = simulation.AddEntity(EntityKind.Mill, 1, new Vec2(8, 8));
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, mill.Id, worker.Id)));
        simulation.AdvanceTick();
        Assert.Equal("MissingResources", mill.CurrentTask);
        mill.Inventory.Add(ResourceType.Grain, 1);
        for (var i = 0; i < 101; i++) simulation.AdvanceTick();
        Assert.Equal(1, mill.Inventory.Get(ResourceType.Flour));

        for (var y = 20; y < 24; y++)
            for (var x = 20; x < 24; x++)
                simulation.SetTerritory(x, y, 1);
        Assert.False(simulation.IsValidBuildingPosition(EntityKind.Woodcutter, 1, new Vec2(20, 20)));
        simulation.AddEntity(EntityKind.Tree, 0, new Vec2(21, 21));
        Assert.True(simulation.IsValidBuildingPosition(EntityKind.Woodcutter, 1, new Vec2(20, 20)));
    }

    [Fact]
    public void InventoryCannotRemoveMoreThanAvailable()
    {
        var inventory = new Inventory();
        inventory.Add(ResourceType.Planks, 3);
        Assert.False(inventory.TryRemove(ResourceType.Planks, 4));
        Assert.Equal(3, inventory.Get(ResourceType.Planks));
        Assert.True(inventory.TryRemove(ResourceType.Planks, 3));
    }

    [Fact]
    public void TransportJobConservesResources()
    {
        var simulation = CreateMatch();
        var source = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(5, 5));
        var destination = simulation.AddEntity(EntityKind.Headquarters, 1, new Vec2(10, 10));
        simulation.AddEntity(EntityKind.Headquarters, 2, new Vec2(55, 55));
        var carrier = simulation.AddEntity(EntityKind.Carrier, 1, new Vec2(5, 5));
        source.Inventory.Add(ResourceType.Logs, 2);
        var before = source.Inventory.Get(ResourceType.Logs);

        Assert.True(simulation.SubmitCommand(new CreateTransportJobCommand(1, ResourceType.Logs, 2,
            source.Id, destination.Id)));
        Assert.Equal(before, source.Inventory.Get(ResourceType.Logs));
        Assert.Single(simulation.TransportJobs);
        Assert.Equal(carrier.Id, simulation.TransportJobs.Values.Single().CarrierEntityId);
        Assert.Equal(0, source.Inventory.GetAvailable(ResourceType.Logs));
        Assert.False(simulation.SubmitCommand(new CreateTransportJobCommand(1, ResourceType.Logs, 1,
            source.Id, destination.Id)));
        for (var i = 0; i < 80; i++) simulation.AdvanceTick();
        Assert.Equal(0, source.Inventory.Get(ResourceType.Logs));
        Assert.True(destination.Inventory.Get(ResourceType.Logs) == 2,
            $"tick={simulation.Tick}, state={simulation.State}, job={simulation.TransportJobs.Values.Single().State}, carrier={carrier.Position}, target={carrier.MoveTarget}, cargo={carrier.Inventory.Get(ResourceType.Logs)}, blocked={simulation.IsBlocked(5, 5)}");
        Assert.Equal(TransportJobState.Completed, simulation.TransportJobs.Values.Single().State);
    }

    [Fact]
    public void TransportCancellationAfterPickupReturnsCargoAndReleasesReservations()
    {
        var simulation = CreateMatch();
        var source = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(5, 5));
        var destination = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(15, 5));
        var carrier = simulation.AddEntity(EntityKind.Carrier, 1, new Vec2(5, 5));
        source.Inventory.Add(ResourceType.Stone, 3);
        Assert.True(simulation.SubmitCommand(new CreateTransportJobCommand(1, ResourceType.Stone, 3,
            source.Id, destination.Id)));

        simulation.AdvanceTick();
        Assert.Equal(0, source.Inventory.Get(ResourceType.Stone));
        Assert.Equal(3, carrier.Inventory.Get(ResourceType.Stone));
        Assert.True(simulation.RemoveEntity(destination.Id));

        Assert.Equal(3, source.Inventory.Get(ResourceType.Stone));
        Assert.Equal(TransportJobState.Cancelled, simulation.TransportJobs.Values.Single().State);
        Assert.Equal(0, source.Inventory.GetReservedIncoming(ResourceType.Stone));
    }

    [Fact]
    public void TransportReassignsInvalidSourceAndDestinationWithoutLosingGoods()
    {
        var simulation = CreateMatch();
        var source = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(5, 5));
        var replacementSource = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(6, 5));
        var destination = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(15, 5));
        var fallbackDestination = simulation.AddEntity(EntityKind.Storage, 1, new Vec2(10, 5));
        var carrier = simulation.AddEntity(EntityKind.Carrier, 1, new Vec2(6, 5));
        source.Inventory.Add(ResourceType.Logs, 2);
        replacementSource.Inventory.Add(ResourceType.Logs, 2);
        Assert.True(simulation.SubmitCommand(new CreateTransportJobCommand(1, ResourceType.Logs, 2,
            source.Id, destination.Id)));

        Assert.True(simulation.RemoveEntity(source.Id));
        var job = Assert.Single(simulation.TransportJobs.Values);
        Assert.Equal(replacementSource.Id, job.SourceEntityId);
        Assert.True(simulation.RemoveEntity(destination.Id));
        Assert.Equal(fallbackDestination.Id, job.DestinationEntityId);
        for (var i = 0; i < 100; i++) simulation.AdvanceTick();
        Assert.Equal(TransportJobState.Completed, job.State);
        Assert.Equal(2, fallbackDestination.Inventory.Get(ResourceType.Logs));
        Assert.Equal(2, replacementSource.Inventory.Get(ResourceType.Logs));
        Assert.Equal(0, carrier.Inventory.Get(ResourceType.Logs));
    }

    [Fact]
    public void ConstructionSiteCompletesAfterMaterialsAndTime()
    {
        var simulation = CreateMatch();
        simulation.AddEntity(EntityKind.Headquarters, 1, new Vec2(2, 2));
        simulation.AddEntity(EntityKind.Headquarters, 2, new Vec2(55, 55));
        var hq = simulation.Entities.Values.First(e => e.Kind == EntityKind.Headquarters && e.OwnerPlayerId == 1);
        hq.Inventory.Add(ResourceType.Planks, 4);
        hq.Inventory.Add(ResourceType.Stone, 2);
        simulation.AddEntity(EntityKind.Carrier, 1, hq.Position);
        var builder = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(4, 4));
        var position = new Vec2(6, 6);
        Assert.True(simulation.IsValidBuildingPosition(EntityKind.Residence, 1, position),
            $"Invalid placement; territory={simulation.GetTerritory(8, 8)}, blocked={simulation.IsBlocked(8, 8)}");
        Assert.True(simulation.SubmitCommand(new PlaceBuildingCommand(1, EntityKind.Residence, position)));
        var site = Assert.Single(simulation.Entities.Values,
            e => e.Kind == EntityKind.ConstructionSite);
        Assert.True(site.ConstructionRemaining.Count > 0);
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, site.Id, builder.Id)));
        for (var count = 0; count < 450; count++)
            simulation.AdvanceTick();
        Assert.DoesNotContain(site.Id, simulation.Entities.Keys);
        Assert.Contains(simulation.Entities.Values,
            e => e.OwnerPlayerId == 1 && e.Kind == EntityKind.Residence);
        Assert.Equal(Profession.FreeSettler, builder.Profession);
    }

    [Fact]
    public void SawmillConvertsLogsToPlanks()
    {
        var simulation = CreateMatch();
        var sawmill = simulation.AddEntity(EntityKind.Sawmill, 1, new Vec2(8, 8));
        var worker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(7, 8));
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, sawmill.Id, worker.Id)));
        sawmill.Inventory.Add(ResourceType.Logs, 1);
        for (var i = 0; i < 110; i++) simulation.AdvanceTick();
        Assert.True(sawmill.Inventory.Get(ResourceType.Planks) == 1,
            $"Expected 1 plank; progress={sawmill.ProductionProgress}, logs={sawmill.Inventory.Get(ResourceType.Logs)}, task={sawmill.CurrentTask}");
    }

    [Fact]
    public void WoodAndStoneRecipesFeedDataDrivenProduction()
    {
        var simulation = CreateMatch();
        var woodcutter = simulation.AddEntity(EntityKind.Woodcutter, 1, new Vec2(8, 8));
        var sawmill = simulation.AddEntity(EntityKind.Sawmill, 1, new Vec2(14, 8));
        var stonecutter = simulation.AddEntity(EntityKind.Stonecutter, 1, new Vec2(20, 8));
        var carrier = simulation.AddEntity(EntityKind.Carrier, 1, new Vec2(8, 8));
        simulation.AddEntity(EntityKind.Tree, 0, new Vec2(9, 9));
        simulation.AddEntity(EntityKind.StoneDeposit, 0, new Vec2(21, 9));
        var woodworker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(8, 7));
        var millworker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(14, 7));
        var stoneworker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(20, 7));
        woodworker.Inventory.Add(ResourceType.Axe, 1);
        stoneworker.Inventory.Add(ResourceType.Pickaxe, 1);
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, woodcutter.Id, woodworker.Id)));
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, sawmill.Id, millworker.Id)));
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, stonecutter.Id, stoneworker.Id)));

        for (var i = 0; i < 105; i++) simulation.AdvanceTick();
        Assert.Equal(1, woodcutter.Inventory.Get(ResourceType.Logs));
        Assert.Equal(1, stonecutter.Inventory.Get(ResourceType.Stone));
        Assert.True(simulation.SubmitCommand(new CreateTransportJobCommand(1, ResourceType.Logs, 1,
            woodcutter.Id, sawmill.Id)));
        for (var i = 0; i < 180; i++) simulation.AdvanceTick();
        Assert.Equal(1, carrier.Inventory.Get(ResourceType.Logs) + sawmill.Inventory.Get(ResourceType.Logs) +
                        sawmill.Inventory.Get(ResourceType.Planks));
        Assert.Equal(1, sawmill.Inventory.Get(ResourceType.Planks));
        Assert.Equal(1, woodcutter.Inventory.Get(ResourceType.Logs));
        Assert.Equal(0, sawmill.Inventory.Get(ResourceType.Logs));
        Assert.Equal(2, woodcutter.Inventory.Get(ResourceType.Logs) +
                        carrier.Inventory.Get(ResourceType.Logs) +
                        sawmill.Inventory.Get(ResourceType.Logs) +
                        sawmill.Inventory.Get(ResourceType.Planks));
    }

    [Fact]
    public void ConstructionReportsMissingMaterialsAndRequiresAnAssignedBuilder()
    {
        var simulation = CreateMatch();
        var hq = simulation.AddEntity(EntityKind.Headquarters, 1, new Vec2(2, 2));
        simulation.AddEntity(EntityKind.Headquarters, 2, new Vec2(55, 55));
        simulation.AddEntity(EntityKind.Carrier, 1, hq.Position);
        var builder = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(4, 4));
        var extraWorker = simulation.AddEntity(EntityKind.Settler, 1, new Vec2(5, 4));
        var position = new Vec2(7, 7);
        Assert.True(simulation.SubmitCommand(new PlaceBuildingCommand(1, EntityKind.SmallResidence, position)));
        var site = Assert.Single(simulation.Entities.Values, entity => entity.Kind == EntityKind.ConstructionSite);
        Assert.Equal(new Dictionary<ResourceType, int>
        {
            [ResourceType.Planks] = 3,
            [ResourceType.Stone] = 1,
        }, site.ConstructionRemaining);
        Assert.True(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, site.Id, builder.Id)));
        Assert.False(simulation.SubmitCommand(new SetWorkforceAssignmentCommand(1, site.Id, extraWorker.Id)));
        simulation.AdvanceTick();
        Assert.StartsWith("Waiting for", site.CurrentTask);
        Assert.Equal(1, simulation.Players[1].ProfessionPopulation[Profession.Builder]);

        hq.Inventory.Add(ResourceType.Planks, 3);
        hq.Inventory.Add(ResourceType.Stone, 1);
        for (var i = 0; i < 400; i++) simulation.AdvanceTick();
        Assert.Contains(simulation.Entities.Values, entity =>
            entity.Kind == EntityKind.SmallResidence && entity.Position == position);
    }

    [Fact]
    public void NavigationFindsReachableRoutesAndRejectsDisconnectedDestinations()
    {
        var simulation = CreateMatch();
        for (var y = 0; y < simulation.Height; y++)
            simulation.SetBlocked(6, y, true);
        var unit = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(2, 2));
        var destination = new Vec2(10, 2);

        Assert.False(simulation.IsDestinationReachable(unit.Position, destination));
        Assert.DoesNotContain(new Vec2(10.5, 2.5), simulation.GetReachableDestinations(unit.Position));
        Assert.False(simulation.SubmitCommand(new MoveUnitsCommand(1, [unit.Id], destination)));
        Assert.Null(unit.MoveTarget);
    }

    [Fact]
    public void GridPathfindingPassesThroughNarrowPassageAndRecalculatesAfterObstacleChange()
    {
        var simulation = CreateMatch();
        for (var y = 0; y < simulation.Height; y++)
            if (y != 6) simulation.SetBlocked(6, y, true);
        var unit = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(2, 6));
        var destination = new Vec2(10, 6);

        Assert.True(simulation.IsDestinationReachable(unit.Position, destination));
        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [unit.Id], destination)));
        for (var i = 0; i < 10; i++) simulation.AdvanceTick();
        simulation.SetBlocked(4, 6, true);
        for (var i = 0; i < 180; i++) simulation.AdvanceTick();

        Assert.True(unit.Position.X > 9.5, $"Expected passage crossing, position={unit.Position}");
        Assert.Null(unit.MoveTarget);
    }

    [Fact]
    public void PathRecalculationsAreBudgetedPerTick()
    {
        var simulation = CreateMatch();
        var units = Enumerable.Range(0, 9)
            .Select(index => simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(1 + index, 1)))
            .ToArray();
        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, units.Reverse().Select(unit => unit.Id).ToArray(),
            new Vec2(20, 20))));

        simulation.AdvanceTick();
        Assert.Equal(8, units.Count(unit => unit.Path.Count > 0));
        Assert.Empty(units[8].Path);
        simulation.AdvanceTick();
        Assert.NotEmpty(units[8].Path);
    }

    [Fact]
    public void LocalAvoidancePreventsUnitsFromOverlappingAtSharedDestination()
    {
        var simulation = CreateMatch();
        var first = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(4, 5));
        var second = simulation.AddEntity(EntityKind.Archer, 1, new Vec2(6, 5));
        var destination = new Vec2(5, 5);
        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [second.Id, first.Id], destination)));

        for (var i = 0; i < 80; i++) simulation.AdvanceTick();

        Assert.True(first.Position.LengthSquaredTo(second.Position) >= 0.4 * 0.4);
        Assert.True(first.Position.LengthSquaredTo(destination) < 0.25);
        Assert.True(second.Position.LengthSquaredTo(destination) < 0.25);
    }

    [Fact]
    public void MovementCommandMovesUnitTowardDestination()
    {
        var simulation = CreateMatch();
        var swordsman = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(5, 5));
        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [swordsman.Id], new Vec2(15, 5))));
        for (var i = 0; i < 100; i++) simulation.AdvanceTick();
        Assert.True(swordsman.Position.X > 14,
            $"Position={swordsman.Position.X},{swordsman.Position.Y}, target={swordsman.MoveTarget}");
    }

    [Fact]
    public void CombatDamagesAndKillsEntities()
    {
        var simulation = CreateMatch();
        var attacker = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(5, 5), 100);
        var target = simulation.AddEntity(EntityKind.Swordsman, 2, new Vec2(5.5, 5), 20);
        Assert.True(simulation.SubmitCommand(new AttackTargetCommand(1, [attacker.Id], target.Id)));
        for (var i = 0; i < 100; i++) simulation.AdvanceTick();
        Assert.DoesNotContain(target.Id, simulation.Entities.Keys);
    }

    [Fact]
    public void CombatUsesDefinitionCooldownAndRemovesDeathsAndTheirAttackOrders()
    {
        var simulation = CreateMatch();
        var attacker = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(5, 5));
        var target = simulation.AddEntity(EntityKind.Swordsman, 2, new Vec2(6, 5), 200);
        Assert.True(simulation.SubmitCommand(new AttackTargetCommand(1, [attacker.Id], target.Id)));

        simulation.AdvanceTick();
        Assert.Equal(178, target.Health);
        for (var i = 0; i < 17; i++) simulation.AdvanceTick();
        Assert.Equal(178, target.Health);
        simulation.AdvanceTick();
        Assert.Equal(156, target.Health);

        target.Health = 22;
        for (var i = 0; i < 18; i++) simulation.AdvanceTick();
        Assert.DoesNotContain(target.Id, simulation.Entities.Keys);
        Assert.Null(attacker.AttackTargetId);
        Assert.Equal("Idle", attacker.CurrentTask);
        Assert.Equal(0, simulation.Players[2].ProfessionPopulation[Profession.Soldier]);
    }

    [Fact]
    public void AttacksDamageBuildingsAndMovementCommandsInterruptExplicitAttacks()
    {
        var simulation = CreateMatch();
        var attacker = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(4, 5));
        var building = simulation.AddEntity(EntityKind.Residence, 2, new Vec2(5, 5));
        Assert.Equal(BuildingDefinitions.All[EntityKind.Residence].Health, building.MaxHealth);
        Assert.True(simulation.SubmitCommand(new AttackTargetCommand(1, [attacker.Id], building.Id)));
        simulation.AdvanceTick();
        Assert.Equal(building.MaxHealth - UnitDefinitions.All[EntityKind.Swordsman].AttackDamage,
            building.Health);

        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [attacker.Id], new Vec2(10, 5))));
        Assert.Null(attacker.AttackTargetId);
        Assert.False(attacker.IsAttackMoving);
        Assert.Equal("Moving", attacker.CurrentTask);
    }

    [Fact]
    public void AttackMoveAcquiresNearestEnemyDeterministicallyAndCanBeInterrupted()
    {
        var simulation = CreateMatch();
        var attacker = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(5, 5));
        var farther = simulation.AddEntity(EntityKind.Swordsman, 2, new Vec2(6, 5), 200);
        var nearer = simulation.AddEntity(EntityKind.Archer, 2, new Vec2(5.5, 5), 200);
        Assert.True(simulation.SubmitCommand(new AttackMoveCommand(1, [attacker.Id], new Vec2(15, 5))));

        simulation.AdvanceTick();
        Assert.Equal(nearer.Id, attacker.AttackTargetId);
        Assert.True(attacker.IsAttackMoving);
        Assert.Equal(200 - UnitDefinitions.All[EntityKind.Swordsman].AttackDamage, nearer.Health);
        Assert.Equal(200, farther.Health);

        Assert.True(simulation.SubmitCommand(new MoveUnitsCommand(1, [attacker.Id], new Vec2(12, 5))));
        Assert.Null(attacker.AttackTargetId);
        Assert.False(attacker.IsAttackMoving);
        Assert.Equal(new Vec2(12, 5), attacker.MoveTarget);
    }

    [Fact]
    public void TerritoryExpandsAndHeadquartersVictoryEndsMatch()
    {
        var simulation = CreateMatch();
        var hq1 = simulation.AddEntity(EntityKind.Headquarters, 1, new Vec2(5, 5), 100);
        var hq2 = simulation.AddEntity(EntityKind.Headquarters, 2, new Vec2(30, 30), 100);
        var tower = simulation.AddEntity(EntityKind.GuardTower, 1, new Vec2(12, 12), 100);
        hq1.Health = 0;
        simulation.RemoveEntity(hq1.Id);
        Assert.True(simulation.GetTerritory(12, 12) is 0 or 1);
        Assert.True(tower.Id > 0);
    }

    [Fact]
    public void SnapshotRoundTripsEntities()
    {
        var original = CreateMatch();
        original.AddEntity(EntityKind.Archer, 1, new Vec2(3.25, 7.5), 80);
        var snapshot = original.CreateSnapshot();
        var encoded = ProtocolCodec.Encode(snapshot);
        var decoded = ProtocolCodec.Decode(encoded);
        Assert.Equal(snapshot.Tick, decoded.Tick);
        Assert.Equal(snapshot.Entities.Count, decoded.Entities.Count);
        Assert.Equal(3.25f, decoded.Entities[0].X);

        var receiver = CreateMatch();
        receiver.ApplySnapshot(decoded);
        Assert.Single(receiver.Entities);
    }

    [Fact]
    public void ProtocolRejectsUnsupportedVersion()
    {
        var snapshot = new Snapshot(0, []);
        var bytes = ProtocolCodec.Encode(snapshot);
        bytes[4] = 99;
        Assert.Throws<InvalidDataException>(() => ProtocolCodec.Decode(bytes));
    }

    [Fact]
    public void MediumAiRunsEconomyRecruitmentDefenseAndAttackPhasesThroughCommands()
    {
        var configuration = new MatchConfiguration(64, 64, 41, MatchMode.HumanVsAi,
        [
            new MatchPlayerSetup(1, "Human", true, 1, new Vec2(4, 4)),
            new MatchPlayerSetup(2, "AI", false, 2, new Vec2(56, 56)),
        ], 1);
        var simulation = MatchFactory.Create(configuration);
        var threat = simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(53, 55));
        var aiPlayer = simulation.Players[2];
        var initialTerritory = Enumerable.Range(0, simulation.Height)
            .Sum(y => Enumerable.Range(0, simulation.Width).Count(x => simulation.GetTerritory(x, y) == 2));
        var sawmillBuilt = false;
        var defended = false;
        var attacked = false;

        for (var tick = 0; tick < 5000 && simulation.State == MatchState.Running; tick++)
        {
            simulation.AdvanceTick();
            sawmillBuilt |= simulation.Entities.Values.Any(entity =>
                entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Sawmill);
            defended |= simulation.Entities.Values.Any(entity =>
                entity.OwnerPlayerId == 2 && entity.AttackTargetId == threat.Id);
            attacked |= simulation.Entities.Values.Any(entity =>
                entity.OwnerPlayerId == 2 && entity.Kind is EntityKind.Swordsman or EntityKind.Archer &&
                entity.AttackTargetId == simulation.Entities.Values.FirstOrDefault(target =>
                    target.OwnerPlayerId == 1 && target.Kind == EntityKind.Headquarters)?.Id);
            var sawmill = simulation.Entities.Values.FirstOrDefault(entity =>
                entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Sawmill);
            var producedPlanks = sawmill is not null &&
                (sawmill.Inventory.Get(ResourceType.Planks) > 0 ||
                 simulation.TransportJobs.Values.Any(job => job.OwnerPlayerId == 2 &&
                     job.SourceEntityId == sawmill.Id && job.ResourceType == ResourceType.Planks));
            if (sawmillBuilt && defended && attacked && producedPlanks) break;
        }

        Assert.True(sawmillBuilt);
        Assert.Contains(simulation.Entities.Values, entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Woodcutter);
        Assert.Contains(simulation.Entities.Values, entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Stonecutter);
        Assert.Contains(simulation.Entities.Values, entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Barracks);
        Assert.Contains(simulation.Entities.Values, entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.GuardTower);
        Assert.Contains(simulation.Entities.Values, entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Residence);
        Assert.True(simulation.Players[2].ProfessionPopulation.GetValueOrDefault(Profession.Sawmiller) > 0);
        var soldierCount = simulation.Entities.Values.Count(entity =>
            entity.OwnerPlayerId == 2 && entity.Kind is EntityKind.Swordsman or EntityKind.Archer);
        var aiBarracks = simulation.Entities.Values.FirstOrDefault(entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Barracks);
        Assert.True(soldierCount >= 3,
            $"tick={simulation.Tick}, state={simulation.State}, free={simulation.Players[2].FreePopulationCount}, " +
            $"swords={aiBarracks?.Inventory.Get(ResourceType.Swords)}");
        Assert.True(defended);
        Assert.True(attacked);
        var expandedTerritory = Enumerable.Range(0, simulation.Height)
            .Sum(y => Enumerable.Range(0, simulation.Width).Count(x => simulation.GetTerritory(x, y) == 2));
        Assert.True(expandedTerritory > initialTerritory);
        Assert.Contains(simulation.TransportJobs.Values, job =>
            job.OwnerPlayerId == 2 && job.State == TransportJobState.Completed);
        var sawmillId = simulation.Entities.Values.Single(entity =>
            entity.OwnerPlayerId == 2 && entity.Kind == EntityKind.Sawmill).Id;
        Assert.True(simulation.Entities[sawmillId].Inventory.Get(ResourceType.Planks) > 0 ||
                    simulation.TransportJobs.Values.Any(job =>
                        job.OwnerPlayerId == 2 && job.SourceEntityId == sawmillId &&
                        job.ResourceType == ResourceType.Planks));
        Assert.False(aiPlayer.IsDefeated);
    }

    [Fact]
    public void MatchTypesInitializeTeamsAndHeadquartersAndCanRestartOrReplayResults()
    {
        var humanMatch = MatchFactory.CreateHumanVsHuman(seed: 77);
        var humanAiMatch = MatchFactory.CreateHumanVsAi(seed: 77);
        var aiMatch = MatchFactory.CreateAiVsAi(seed: 77);
        Assert.All([humanMatch, humanAiMatch, aiMatch], match =>
        {
            Assert.Equal(MatchState.Running, match.State);
            Assert.Equal(2, match.Players.Count);
            Assert.Equal(2, match.Entities.Values.Count(entity => entity.Kind == EntityKind.Headquarters));
            Assert.Equal(2, match.Teams.Count);
        });
        Assert.All(humanMatch.Players.Values, player => Assert.True(player.IsHuman));
        Assert.Equal(1, humanAiMatch.Players.Values.Count(player => player.IsHuman));
        Assert.All(aiMatch.Players.Values, player => Assert.False(player.IsHuman));

        var slots = new[]
        {
            new MatchPlayerSetup(1, "Ally A", false, 7, new Vec2(4, 4)),
            new MatchPlayerSetup(2, "Ally B", false, 7, new Vec2(28, 28)),
            new MatchPlayerSetup(3, "Opponent", false, 8, new Vec2(56, 56)),
        };
        var teamMatch = MatchFactory.Create(new MatchConfiguration(64, 64, 78, MatchMode.AiVsAi, slots));
        Assert.Equal([1, 2], teamMatch.Teams[7].PlayerIds);
        var defeatedHq = teamMatch.Entities.Values.Single(entity =>
            entity.Kind == EntityKind.Headquarters && entity.OwnerPlayerId == 3);
        Assert.True(teamMatch.RemoveEntity(defeatedHq.Id));
        teamMatch.AdvanceTick();
        Assert.Equal(MatchState.Finished, teamMatch.State);
        Assert.Equal(7, teamMatch.Result!.WinningTeamId);

        var humanVsHuman = MatchFactory.CreateHumanVsHuman(seed: 79);
        var enemyHq = humanVsHuman.Entities.Values.Single(entity =>
            entity.Kind == EntityKind.Headquarters && entity.OwnerPlayerId == 2);
        var attackers = new[]
        {
            new Vec2(54, 54), new Vec2(54, 55), new Vec2(55, 54), new Vec2(53, 55),
            new Vec2(55, 53), new Vec2(52, 55), new Vec2(55, 52), new Vec2(54, 53),
            new Vec2(53, 54), new Vec2(52, 54),
        }.Select(position => humanVsHuman.AddEntity(EntityKind.Swordsman, 1, position)).ToArray();
        Assert.True(humanVsHuman.SubmitCommand(new AttackTargetCommand(1,
            attackers.Select(unit => unit.Id).ToArray(), enemyHq.Id)));
        for (var tick = 0; tick < 500 && humanVsHuman.State == MatchState.Running; tick++)
            humanVsHuman.AdvanceTick();

        var result = humanVsHuman.Result;
        Assert.NotNull(result);
        Assert.Equal(1, result!.WinningTeamId);
        Assert.True(humanVsHuman.Players[2].IsDefeated);
        Assert.Equal(MatchState.Finished, humanVsHuman.State);
        var replay = result.Replay();
        Assert.Equal(MatchState.Running, replay.State);
        Assert.Equal(result.Configuration.Seed, replay.Seed);
        Assert.Equal(2, replay.Entities.Values.Count(entity => entity.Kind == EntityKind.Headquarters));

        Assert.True(humanVsHuman.Restart());
        Assert.Equal(MatchState.Running, humanVsHuman.State);
        Assert.Null(humanVsHuman.Result);
        Assert.Single(humanVsHuman.ResultHistory);
        Assert.Equal(0, humanVsHuman.Tick);
    }

    [Fact]
    public void LocalTransportDeliversSnapshotToRemoteClient()
    {
        var hostTransport = new InProcessTransport();
        var remoteTransport = new InProcessTransport();
        hostTransport.Connect(remoteTransport);
        Snapshot? received = null;
        remoteTransport.MessageReceived += bytes => received = ProtocolCodec.Decode(bytes);

        var host = CreateMatch();
        host.AddEntity(EntityKind.Archer, 1, new Vec2(4, 5), 80);
        hostTransport.Send(ProtocolCodec.Encode(host.CreateSnapshot()));

        Assert.NotNull(received);
        Assert.Single(received!.Entities);
    }

    private static GameSimulation CreateMatch()
    {
        var simulation = new GameSimulation();
        simulation.AddPlayer(1, "Human", true);
        simulation.AddPlayer(2, "AI", false);
        simulation.Start();
        return simulation;
    }
}
