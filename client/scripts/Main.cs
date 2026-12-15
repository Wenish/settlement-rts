using Godot;
using SettlementRTS.Simulation;
using System;
using System.Collections.Generic;
using System.Linq;

[GlobalClass]
public partial class Main : Node
{
    private sealed record VisualParts(
        Node3D Root,
        MeshInstance3D Body,
        MeshInstance3D SelectionRing,
        MeshInstance3D HealthBack,
        MeshInstance3D HealthFill,
        MeshInstance3D Cargo,
        Vector3 CenterOffset);

    private const int LocalPlayerId = 1;
    private const float CameraBackOffset = 30f;
    private const int SelectionPageSize = 8;
    private GameSimulation? _simulation;
    private Node3D? _world;
    private Camera3D? _camera;
    private Control? _screen;
    private readonly Dictionary<int, VisualParts> _visuals = new();
    private readonly Dictionary<int, Vec2> _previousPositions = new();
    private readonly List<int> _selected = new();
    private int _selectionPickerPage;
    private int _selectionUnitPage;
    private readonly List<Button> _miniCells = new();
    private readonly List<(Node3D Node, float Remaining)> _commandMarkers = new();
    private Node3D? _territoryPosts;
    private int _territoryVisualTick = -1;
    private int[] _territoryOwnership = Array.Empty<int>();
    private bool _hasTerritorySnapshot;
    private Node3D? _placementPreview;
    private MeshInstance3D? _placementPreviewBody;
    private MeshInstance3D? _placementPreviewFootprint;
    private StandardMaterial3D? _placementPreviewMaterial;
    private Vec2? _placementPreviewAnchor;
    private int _placementPreviewValidationTick = -1;
    private bool? _placementPreviewIsValid;
    private double _accumulator;
    private bool _paused;
    private bool _placingBuilding;
    private EntityKind _buildingToPlace;
    private int _seed = 12345;
    private int _mapSize = 64;
    private Label? _resourceLabel;
    private HBoxContainer? _topGoods;
    private string _topGoodsSignature = "";
    private Label? _matchLabel;
    private Label? _selectionLabel;
    private Label? _noticeLabel;
    private VBoxContainer? _noticeCards;
    private Label? _settlerLabel;
    private VBoxContainer? _selectionActions;
    private readonly List<Action> _selectionUpdates = new();
    private VBoxContainer? _contextContent;
    private PanelContainer? _buildPanel;
    private PanelContainer? _selectionPanel;
    private Control? _managementOverlay;
    private Control? _managementBody;
    private Label? _managementTitle;
    private int _managementTab;
    private int _managementRefreshTick = -1;
    private string? _managementGoodsSignature;
    private bool _buildMenuOpen = true;
    private readonly Queue<string> _noticeHistory = new();
    private GridContainer? _minimap;
    private Control? _pauseOverlay;
    private Control? _settingsOverlay;
    private bool _fullscreen;
    private bool _attackMoveArmed;
    private readonly Dictionary<int, List<int>> _controlGroups = new();
    private bool _draggingCamera;
    private bool _selecting;
    private Vector2 _selectionStart;
    private ColorRect? _selectionRect;
    private static readonly (string Name, EntityKind[] Buildings)[] BuildCategories =
    [
        ("Housing", [EntityKind.SmallResidence, EntityKind.Residence, EntityKind.MediumResidence, EntityKind.LargeResidence]),
        ("Wood", [EntityKind.Woodcutter, EntityKind.Forester, EntityKind.Sawmill]),
        ("Stone", [EntityKind.Stonecutter, EntityKind.StoneMine]),
        ("Food", [EntityKind.Fisherman, EntityKind.GrainFarm, EntityKind.Mill, EntityKind.Bakery, EntityKind.Waterworks, EntityKind.LivestockFarm, EntityKind.Slaughterhouse]),
        ("Mining", [EntityKind.CoalMine, EntityKind.IronMine, EntityKind.GoldMine, EntityKind.IronSmelter, EntityKind.GoldSmelter]),
        ("Crafts", [EntityKind.ToolSmith, EntityKind.WeaponSmith]),
        ("Military", [EntityKind.Barracks, EntityKind.SmallTower, EntityKind.LargeTower, EntityKind.Castle, EntityKind.LookoutTower, EntityKind.MedicalBuilding]),
        ("Temple", [EntityKind.Winery, EntityKind.SmallTemple, EntityKind.LargeTemple]),
        ("Logistics", [EntityKind.Storage]),
    ];
    private int _buildCategory;
    private int _lastHudTick = -1;
    private int _lastMinimapTick = -1;
    private static FontFile? _titleFont;

    public override void _Ready() => ShowMainMenu();

    private void ShowMainMenu() => ShowDesignedMainMenu();

    private void StartMatch(GameSimulation simulation)
    {
        ClearScreen();
        _simulation = simulation;
        _paused = false;
        _placingBuilding = false;
        _attackMoveArmed = false;
        _selected.Clear();
        _visuals.Clear();
        _previousPositions.Clear();
        _commandMarkers.Clear();
        _territoryPosts = null;
        _territoryVisualTick = -1;
        _territoryOwnership = Array.Empty<int>();
        _hasTerritorySnapshot = false;
        _placementPreview = null;
        _placementPreviewBody = null;
        _placementPreviewFootprint = null;
        _placementPreviewMaterial = null;
        _placementPreviewAnchor = null;
        _placementPreviewValidationTick = -1;
        _placementPreviewIsValid = null;
        _accumulator = 0;
        _lastHudTick = -1;
        _lastMinimapTick = -1;
        _buildMenuOpen = true;
        BuildWorld();
        BuildGameHud();
    }

    private void BuildWorld()
    {
        _world = new Node3D { Name = "World" };
        AddChild(_world);
        var surroundings = new MeshInstance3D
        {
            Position = new Vector3(_simulation!.Width / 2f, -0.03f, _simulation.Height / 2f),
            Mesh = new PlaneMesh { Size = new Vector2(_simulation.Width + 160, _simulation.Height + 160) },
        };
        surroundings.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("718b62"), Roughness = 1 });
        _world.AddChild(surroundings);
        var ground = new StaticBody3D { Name = "Ground", Position = new Vector3(_simulation!.Width / 2f, -0.1f, _simulation.Height / 2f) };
        var groundMesh = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(_simulation.Width, 0.2f, _simulation.Height) },
        };
        groundMesh.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("91b875"), Roughness = 1 });
        ground.AddChild(groundMesh);
        var collider = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(_simulation.Width, 0.2f, _simulation.Height) } };
        ground.AddChild(collider);
        _world.AddChild(ground);
        AddGrassPatches();
        AddTerrainObstacles();
        _camera = new Camera3D
        {
            Name = "RTSCamera",
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = 28,
            Position = new Vector3(_simulation.Width / 2f, 42, _simulation.Height / 2f + CameraBackOffset),
            Current = true,
        };
        _world.AddChild(_camera);
        var headquarters = _simulation.Entities.Values.OrderBy(entity => entity.Id).FirstOrDefault(entity =>
            entity.OwnerPlayerId == LocalPlayerId && entity.Kind == EntityKind.Headquarters);
        var initialFocus = headquarters is null
            ? new Vec2(_simulation.Width / 2f, _simulation.Height / 2f)
            : GetVisualCenter(headquarters);
        _camera.Position = new Vector3((float)initialFocus.X, 42, (float)initialFocus.Y + CameraBackOffset);
        _camera.LookAt(new Vector3((float)initialFocus.X, 0, (float)initialFocus.Y), Vector3.Up);
        _world.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -30, 0),
            LightColor = new Color("fff1d2"),
            LightEnergy = 1.15f,
            ShadowEnabled = true,
        });
    }

    private void AddGrassPatches()
    {
        if (_simulation is null || _world is null) return;
        var random = new Random(unchecked(_simulation.Seed ^ 0x47524153));
        var colors = new[] { "a4c985", "9bc47c", "b0ce8b", "8fba74" };
        for (var gridZ = 0; gridZ < _simulation.Height / 4; gridZ++)
        for (var gridX = 0; gridX < _simulation.Width / 4; gridX++)
        {
            var radius = random.Next(65, 106) / 100f;
            var patch = new MeshInstance3D
            {
                Position = new Vector3(2 + gridX * 4 + random.Next(-40, 41) / 100f, 0.02f,
                    2 + gridZ * 4 + random.Next(-40, 41) / 100f),
                Scale = new Vector3(radius, 1, radius * random.Next(75, 111) / 100f),
                Mesh = new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 0.025f, RadialSegments = 7 },
            };
            patch.SetSurfaceOverrideMaterial(0, new StandardMaterial3D
            {
                AlbedoColor = new Color(colors[random.Next(colors.Length)]),
                Roughness = 1,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
            });
            _world.AddChild(patch);
        }
    }

    private VBoxContainer? ManagementBodyContainer()
        => _managementBody as VBoxContainer;

    private void ClearManagementBody()
    {
        if (ManagementBodyContainer() is not { } body) return;
        foreach (var child in body.GetChildren()) child.QueueFree();
    }

    private void SetManagementText(string text)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        AddLabel(body, text, 13, new Color("463b2b"));
    }

    private void BuildGoodsGrid(Dictionary<ResourceType, int> goods)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 6);
        grid.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        body.AddChild(grid);
        var featured = new[]
        {
            ResourceType.Logs, ResourceType.Planks, ResourceType.Stone, ResourceType.Grain,
            ResourceType.Flour, ResourceType.Bread, ResourceType.Fish, ResourceType.Meat,
            ResourceType.Coal, ResourceType.IronOre, ResourceType.IronBars, ResourceType.Tools,
        };
        var extra = goods.Where(pair => pair.Value > 0 && !featured.Contains(pair.Key))
            .OrderBy(pair => pair.Key).ToArray();
        var columns = new[]
        {
            featured.Take(6).Select(type => KeyValuePair.Create(type, goods.GetValueOrDefault(type)))
                .Concat(extra.Take((extra.Length + 1) / 2)).ToArray(),
            featured.Skip(6).Select(type => KeyValuePair.Create(type, goods.GetValueOrDefault(type)))
                .Concat(extra.Skip((extra.Length + 1) / 2)).ToArray(),
        };
        for (var column = 0; column < 2; column++)
        {
            var columnBox = new VBoxContainer();
            columnBox.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            columnBox.AddThemeConstantOverride("separation", 5);
            var heading = new HBoxContainer();
            heading.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            heading.CustomMinimumSize = new Vector2(300, 26);
            columnBox.AddChild(heading);
            var goodHeading = AddLabel(heading, "Good", 11, new Color("704b35"));
            goodHeading.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            foreach (var headingText in new[] { "Stock", "Made", "Used" })
            {
                var headingLabel = AddLabel(heading, headingText, 11,
                    headingText == "Made" ? new Color("70753a") :
                    headingText == "Used" ? new Color("c85b53") : new Color("704b35"));
                headingLabel.CustomMinimumSize = new Vector2(48, 24);
                headingLabel.HorizontalAlignment = HorizontalAlignment.Right;
                headingLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                headingLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                headingLabel.ClipText = true;
            }
            foreach (var pair in columns[column])
            {
                var card = new PanelContainer();
                card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                var windowHeight = Math.Clamp(GetViewport().GetVisibleRect().Size.Y * 0.72f, 420f, 620f);
                card.CustomMinimumSize = new Vector2(300, Math.Clamp((windowHeight - 212f) / 6f, 35f, 68f));
                var style = new StyleBoxFlat
                {
                    BgColor = new Color("fff8e8"),
                    BorderColor = new Color("d6c6a5"),
                    ContentMarginLeft = 8,
                    ContentMarginRight = 8,
                    ContentMarginTop = 5,
                    ContentMarginBottom = 5,
                };
                style.SetBorderWidthAll(1);
                style.SetCornerRadiusAll(7);
                card.AddThemeStyleboxOverride("panel", style);
                var row = new HBoxContainer();
                row.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                card.AddChild(row);
                var icon = AddResourceShape(pair.Key);
                icon.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
                icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                row.AddChild(icon);
                var name = AddLabel(row, pair.Key.ToString(), 13, new Color("463b2b"));
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                name.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                name.ClipText = true;
                name.CustomMinimumSize = new Vector2(0, 20);
                var stock = AddLabel(row, pair.Value.ToString(), 14,
                    pair.Value == 0 ? new Color("c85b53") : new Color("463b2b"));
                stock.CustomMinimumSize = new Vector2(48, 24);
                stock.HorizontalAlignment = HorizontalAlignment.Right;
                stock.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                stock.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                var made = AddLabel(row, "—", 12, new Color("70753a"));
                made.CustomMinimumSize = new Vector2(48, 24);
                made.HorizontalAlignment = HorizontalAlignment.Right;
                made.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                var used = AddLabel(row, "—", 12, new Color("c85b53"));
                used.CustomMinimumSize = new Vector2(48, 24);
                used.HorizontalAlignment = HorizontalAlignment.Right;
                used.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                columnBox.AddChild(card);
            }
            grid.AddChild(columnBox);
        }
        if (goods.Count == 0)
            AddLabel(body, "No stored goods.", 13, new Color("704b35"));
    }

    private void BuildChains(Entity[] owned)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 4);
        body.AddChild(tabs);
        foreach (var name in new[] { "Bread", "Meat", "Tools", "Weapons", "Mana" })
        {
            var tab = AddButton(tabs, name, () => { }, 0);
            tab.CustomMinimumSize = new Vector2(0, 34);
            tab.AddThemeFontSizeOverride("font_size", 12);
            tab.Disabled = true;
            tab.TooltipText = "Chain filtering is not implemented.";
        }
        var chain = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        chain.AddThemeConstantOverride("separation", 12);
        body.AddChild(chain);
        var chainEntities = owned.Where(entity => BuildingDefinitions.All.TryGetValue(entity.Kind, out var def) && def.Recipes.Count > 0)
            .Take(6).ToArray();
        if (chainEntities.Length == 0)
        {
            AddLabel(body, "No production chains are currently available.", 13, new Color("704b35"));
            return;
        }
        for (var i = 0; i < chainEntities.Length; i++)
        {
            var entity = chainEntities[i];
            var def = BuildingDefinitions.All[entity.Kind];
            var card = new PanelContainer { CustomMinimumSize = new Vector2(150, 110) };
            var style = new StyleBoxFlat
            {
                BgColor = new Color("fff8e8"),
                BorderColor = entity.IsEnabled ? new Color("c8bda5") : new Color("c85b53"),
                ContentMarginLeft = 8,
                ContentMarginRight = 8,
                ContentMarginTop = 8,
                ContentMarginBottom = 8,
            };
            style.SetBorderWidthAll(1);
            style.SetCornerRadiusAll(9);
            card.AddThemeStyleboxOverride("panel", style);
            var cardContent = new VBoxContainer();
            card.AddChild(cardContent);
            cardContent.AddChild(AddBuildingIllustration(entity.Kind));
            AddLabel(cardContent, def.DisplayName, 13, new Color("463b2b")).HorizontalAlignment = HorizontalAlignment.Center;
            AddLabel(cardContent, $"{entity.AssignedWorkerIds.Count} assigned  {entity.ProductionProgress:P0}", 11,
                entity.IsEnabled ? new Color("704b35") : new Color("c85b53")).HorizontalAlignment = HorizontalAlignment.Center;
            chain.AddChild(card);
            if (i < chainEntities.Length - 1 &&
                def.Recipes.SelectMany(recipe => recipe.Outputs.Keys)
                    .Intersect(BuildingDefinitions.All[chainEntities[i + 1].Kind].Recipes
                        .SelectMany(recipe => recipe.Inputs.Keys)).Any())
            {
                var arrow = AddLabel(chain, "➜", 22, new Color("b84e3d"));
                arrow.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                arrow.TooltipText = "The first recipe produces an input for the next.";
            }
        }
        var blocked = chainEntities.FirstOrDefault(entity => !entity.IsEnabled);
        if (blocked is not null)
        {
            var callout = NewHudPanel(0, 52);
            callout.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            AddLabel(callout,
                $"{DisplayEntityName(blocked)} is paused. Resume it from the selected building panel (P).",
                12, new Color("c85b53"));
            body.AddChild(callout);
        }
    }

    private PanelContainer ManagementCard(string title, string detail, Color accent, float height = 76)
    {
        var card = NewHudPanel(0, height);
        card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 3);
        card.AddChild(content);
        AddLabel(content, title, 14, new Color("463b2b"));
        AddLabel(content, detail, 11, accent);
        return card;
    }

    private void BuildDistribution(Entity[] owned, Dictionary<ResourceType, int> goods)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        AddLabel(body, "Distribution", 18, new Color("704b35"));
        AddLabel(body, "Transport jobs are automatic. Manual routing is unavailable.", 11, new Color("8a7560"));
        foreach (var building in owned.Where(entity => BuildingDefinitions.All.ContainsKey(entity.Kind))
                     .Where(entity => BuildingDefinitions.All[entity.Kind].Recipes.Count > 0).Take(8))
        {
            var recipe = BuildingDefinitions.All[building.Kind].Recipes[0];
            var input = recipe.Inputs.Count > 0 ? (ResourceType?)recipe.Inputs.Keys.First() : null;
            var inputStatus = input.HasValue
                ? $"{input.Value}  ·  {goods.GetValueOrDefault(input.Value)} available"
                : "No input";
            var row = ManagementCard(DisplayEntityName(building),
                $"{inputStatus}  ·  share unavailable",
                new Color("655744"));
            body.AddChild(row);
        }
        if (!body.GetChildren().OfType<PanelContainer>().Any())
            AddLabel(body, "No consuming buildings are currently available.", 13, new Color("704b35"));
    }

    private void BuildTools(Dictionary<ResourceType, int> goods)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        AddLabel(body, "Tools and weapons", 18, new Color("704b35"));
        AddLabel(body, "Stock is live; production queues and weapon ratios are not implemented.", 11, new Color("8a7560"));
        foreach (var tool in new[] { ResourceType.Axe, ResourceType.Pickaxe, ResourceType.Scythe,
                     ResourceType.FishingRod, ResourceType.Hammer, ResourceType.Shovel })
        {
            var professions = BuildingDefinitions.All.Values
                .Where(definition => definition.Recipes.Any(recipe => recipe.RequiredTool == tool))
                .Select(definition => definition.WorkerProfession.ToString()).Distinct().ToArray();
            var card = ManagementCard(tool.ToString(), $"Stock  {goods.GetValueOrDefault(tool)}   ·   Needed by {(
                professions.Length == 0 ? "—" : string.Join(", ", professions))}", new Color("704b35"), 62);
            var row = new HBoxContainer();
            row.AddChild(card);
            var next = AddButton(row, "Make next  −  +", () => SetNotice("Tool production controls are unavailable."), 0);
            next.Disabled = true;
            next.CustomMinimumSize = new Vector2(160, 0);
            next.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            next.AddThemeStyleboxOverride("disabled", ButtonStyle(new Color("e7ddc9"), new Color("c8bda5")));
            next.AddThemeColorOverride("font_disabled_color", new Color("897d69"));
            body.AddChild(row);
        }
        var ratio = ManagementCard("Weapon ratio", $"Swords  {goods.GetValueOrDefault(ResourceType.Swords)}   ·   Bows  {goods.GetValueOrDefault(ResourceType.Bows)}",
            new Color("704b35"), 62);
        body.AddChild(ratio);
    }

    private void BuildWorkers(Entity[] owned)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        var player = _simulation!.Players.GetValueOrDefault(LocalPlayerId);
        AddLabel(body, "Workforce", 18, new Color("704b35"));
        AddLabel(body, $"Free settlers  {player?.FreePopulationCount ?? 0} / {player?.PopulationCount ?? 0}", 13, new Color("463b2b"));
        var professions = owned.Where(entity => UnitDefinitions.All.ContainsKey(entity.Kind) && entity.Profession != Profession.None)
            .GroupBy(entity => entity.Profession).OrderBy(group => group.Key.ToString());
        foreach (var group in professions)
            body.AddChild(ManagementCard(group.Key.ToString(), $"Current  {group.Count()}",
                new Color("704b35"), 58));
        AddLabel(body, "Assign workers at buildings; carriers are assigned to transport jobs automatically. Fixed quotas are unavailable.",
            11, new Color("8a7560"));
    }

    private void BuildStorage(Entity[] owned)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        AddLabel(body, "Storage", 18, new Color("704b35"));
        AddLabel(body, "Storehouse selector and preference controls are unavailable. Amounts are live.", 11, new Color("8a7560"));
        foreach (var store in owned.Where(entity => entity.Kind is EntityKind.Storage or EntityKind.Headquarters))
        {
            var card = ManagementCard($"{DisplayEntityName(store)}  #{store.Id}", FormatGoods(store.Inventory.Amounts),
                new Color("704b35"), 82);
            body.AddChild(card);
        }
        if (!body.GetChildren().OfType<PanelContainer>().Any())
            AddLabel(body, "No storehouses are owned.", 13, new Color("704b35"));
    }

    private void BuildMilitaryForces(Entity[] forces)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 10);
        columns.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        body.AddChild(columns);

        var troops = MilitaryColumn("Troops");
        columns.AddChild(troops);
        foreach (var kind in new[] { EntityKind.Swordsman, EntityKind.Archer, EntityKind.Medic, EntityKind.Priest })
        {
            var count = forces.Count(entity => entity.Kind == kind);
            var row = AddMilitaryRow(kind.ToString(), count);
            troops.AddChild(row);
        }

        var recruit = MilitaryColumn("Recruit");
        columns.AddChild(recruit);
        foreach (var kind in new[] { EntityKind.Swordsman, EntityKind.Archer })
        {
            var definition = UnitDefinitions.All[kind];
            var costs = string.Join("  ", definition.RecruitmentCosts.Select(pair => $"{pair.Value} {pair.Key}"));
            var card = ManagementCard(definition.DisplayName, $"Cost  {costs}   ·   queue unavailable",
                new Color("704b35"), 66);
            recruit.AddChild(card);
            var stepper = AddButton(recruit, "−   —   +", () => SetNotice("Recruitment is available only through a selected Barracks."), 0);
            stepper.Disabled = true;
        }
        AddLabel(recruit, "Select a Barracks for live recruitment controls.", 11, new Color("8a7560"));

        var towers = MilitaryColumn("Towers");
        columns.AddChild(towers);
        foreach (var tower in _simulation!.Entities.Values.Where(entity => entity.OwnerPlayerId == LocalPlayerId &&
                     entity.Kind is EntityKind.SmallTower or EntityKind.LargeTower or EntityKind.Castle).OrderBy(entity => entity.Id))
        {
            var status = tower.Health < tower.MaxHealth ? "  ·  damaged" : "  ·  undamaged";
            towers.AddChild(ManagementCard(DisplayEntityName(tower),
                $"{tower.Health}/{tower.MaxHealth} HP{status}", tower.Health < tower.MaxHealth * 0.5
                    ? new Color("c85b53") : new Color("704b35"), 62));
        }
        if (!towers.GetChildren().OfType<PanelContainer>().Any()) AddLabel(towers, "No towers", 12, new Color("655744"));
    }

    private VBoxContainer MilitaryColumn(string title)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.CustomMinimumSize = new Vector2(220, 0);
        column.AddThemeConstantOverride("separation", 6);
        AddLabel(column, title, 18, new Color("704b35"));
        return column;
    }

    private PanelContainer AddMilitaryRow(string name, int count)
    {
        var row = new PanelContainer { CustomMinimumSize = new Vector2(220, 52) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("fff8e8"),
            BorderColor = new Color("c8bda5"),
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(8);
        row.AddThemeStyleboxOverride("panel", style);
        var h = new HBoxContainer();
        row.AddChild(h);
        AddLabel(h, name, 13, new Color("463b2b")).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        AddLabel(h, count.ToString(), 14, new Color("463b2b"));
        return row;
    }

    private void BuildMilitaryBuildings(Entity[] buildings)
    {
        ClearManagementBody();
        if (ManagementBodyContainer() is not { } body) return;
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        body.AddChild(grid);
        foreach (var building in buildings)
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(300, 70) };
            var style = new StyleBoxFlat
            {
                BgColor = new Color("fff8e8"),
                BorderColor = building.Health < building.MaxHealth * 0.5 ? new Color("c85b53") : new Color("c8bda5"),
                ContentMarginLeft = 8,
                ContentMarginRight = 8,
                ContentMarginTop = 6,
                ContentMarginBottom = 6,
            };
            style.SetBorderWidthAll(1);
            style.SetCornerRadiusAll(8);
            card.AddThemeStyleboxOverride("panel", style);
            var content = new VBoxContainer();
            card.AddChild(content);
            AddLabel(content, DisplayEntityName(building), 14, new Color("463b2b"));
            AddLabel(content, $"{building.Health}/{building.MaxHealth} HP", 12, new Color("704b35"));
            grid.AddChild(card);
        }
        if (buildings.Length == 0)
            SetManagementText("No military buildings are owned.");
    }

    private string DescribeEntityDetails(Entity entity)
    {
        var typeName = DisplayEntityName(entity);
        if (entity.Kind == EntityKind.ConstructionSite)
        {
            var remaining = entity.ConstructionRemaining.Count == 0 ? "Materials delivered" :
                string.Join(", ", entity.ConstructionRemaining.OrderBy(pair => pair.Key)
                    .Select(pair => $"{pair.Value} {pair.Key}"));
            var builderCount = entity.AssignedWorkerIds.Count;
            return $"{typeName} site   {entity.Health}/{entity.MaxHealth} HP\n" +
                $"Construction {entity.ConstructionProgress:P0}   Builders {builderCount}\n" +
                (remaining == "Materials delivered" ? remaining : $"Still needed: {remaining}");
        }

        if (BuildingDefinitions.All.TryGetValue(entity.Kind, out var building))
        {
            var lines = new List<string>
            {
                $"{building.DisplayName}   {entity.Health}/{entity.MaxHealth} HP",
                $"Task: {entity.CurrentTask ?? "Idle"}",
            };
            if (building.Recipes.Count > 0)
                lines.Insert(1, entity.IsEnabled ? "Production enabled" : "Production paused");
            if (building.WorkerRequirement > 0)
            {
                var assigned = entity.AssignedWorkerIds.Order().Select(id =>
                    _simulation!.Entities.TryGetValue(id, out var worker) ? worker.Kind.ToString() : "Worker").ToArray();
                lines.Add($"Workers: {assigned.Length}/{building.WorkerRequirement}" +
                    (assigned.Length == 0 ? "" : $"  ({string.Join(", ", assigned)})"));
            }
            if (building.Recipes.Count > 0)
            {
                var recipe = building.Recipes[0];
                lines.Add($"Input: {(recipe.Inputs.Count == 0 ? "none" : string.Join(", ", recipe.Inputs.Select(pair => $"{pair.Value} {pair.Key}")))}");
                lines.Add($"Output: {string.Join(", ", recipe.Outputs.Select(pair => $"{pair.Value} {pair.Key}"))}");
                lines.Add($"Production: {entity.ProductionProgress:P0}");
                var goods = GetLocalGoods(_simulation!.Entities.Values.Where(candidate => candidate.OwnerPlayerId == LocalPlayerId));
                var missing = recipe.Inputs.Where(pair => goods.GetValueOrDefault(pair.Key) < pair.Value)
                    .Select(pair => pair.Key.ToString()).ToList();
                if (recipe.RequiredTool is { } tool && goods.GetValueOrDefault(tool) == 0) missing.Add(tool.ToString());
                if (missing.Count > 0) lines.Add($"Missing goods or tools: {string.Join(", ", missing)}");
            }
            return string.Join("\n", lines);
        }

        if (UnitDefinitions.All.TryGetValue(entity.Kind, out var unit))
        {
            var lines = new List<string>
            {
                $"{unit.Kind}   {entity.Health}/{entity.MaxHealth} HP",
                $"Task: {entity.CurrentTask ?? "Idle"}",
            };
            if (unit.AttackDamage > 0)
                lines.Add($"Attack {unit.AttackDamage} damage   Range {unit.AttackRange:0.#}");
            if (entity.MoveTarget is { } target) lines.Add($"Moving to {target.X:0}, {target.Y:0}");
            lines.Add("Special abilities are not implemented.");
            return string.Join("\n", lines);
        }
        return $"{typeName}   {entity.Health}/{entity.MaxHealth} HP\n{entity.CurrentTask ?? "Idle"}";
    }

    private string DescribeSelectionGroup(Entity[] entities)
    {
        if (entities.Length == 1) return DescribeEntityDetails(entities[0]);
        if (entities.Length > 1 && entities.All(entity => UnitDefinitions.All.ContainsKey(entity.Kind)))
        {
            var composition = entities.GroupBy(entity => entity.Kind).OrderBy(group => group.Key)
                .Select(group => $"{group.Key} {group.Count()}");
            return $"{entities.Length} units selected\n{string.Join(", ", composition)}\n" +
                $"Health {entities.Sum(entity => entity.Health)} / {entities.Sum(entity => entity.MaxHealth)}";
        }
        return string.Join("\n\n", entities.Take(2).Select(DescribeEntityDetails)) +
            (entities.Length > 2 ? $"\n\nand {entities.Length - 2} more selected" : "");
    }

    private void AssignBuilder(int constructionSiteId)
    {
        if (_simulation is null) return;
        var worker = _simulation.Entities.Values.OrderBy(entity => entity.Id).FirstOrDefault(entity =>
            entity.OwnerPlayerId == LocalPlayerId && entity.Profession == Profession.FreeSettler &&
            entity.AssignedWorkerId is null);
        if (worker is null)
        {
            SetNotice("No free settler available to become a builder.");
            return;
        }
        Submit(new SetWorkforceAssignmentCommand(LocalPlayerId, constructionSiteId, worker.Id));
    }

    private void AddTerrainObstacles()
    {
        if (_simulation is null || _world is null) return;
        for (var z = 0; z < _simulation.Height; z++)
        for (var x = 0; x < _simulation.Width; x++)
        {
            if (!_simulation.IsTerrainBlocked(x, z)) continue;
            var random = new Random(unchecked(_simulation.Seed ^ (x * 73856093) ^ (z * 19349663)));
            var rockPile = new Node3D { Position = new Vector3(x + 0.5f, 0, z + 0.5f) };
            for (var piece = 0; piece < 3; piece++)
            {
                var radius = random.Next(28, 48) / 100f;
                var rock = new MeshInstance3D
                {
                    Position = new Vector3((random.Next(15, 86) - 50) / 100f, radius * 0.62f,
                        (random.Next(15, 86) - 50) / 100f),
                    RotationDegrees = new Vector3(random.Next(-12, 13), random.Next(0, 360), random.Next(-12, 13)),
                    Scale = new Vector3(1.2f, 0.8f, 0.95f),
                    Mesh = new SphereMesh { Radius = radius, Height = radius * 1.65f, RadialSegments = 6, Rings = 3 },
                };
                rock.SetSurfaceOverrideMaterial(0, new StandardMaterial3D
                {
                    AlbedoColor = new Color(piece == 1 ? "b6b5a6" : "898d81"),
                    Roughness = 1,
                });
                rockPile.AddChild(rock);
            }
            _world.AddChild(rockPile);
        }
    }

    private void BuildGameHud()
    {
        var root = NewScreen();
        _noticeHistory.Clear();
        var viewportSize = GetViewport().GetVisibleRect().Size;
        var sidePanelWidth = Math.Clamp((viewportSize.X - 712f) / 2f, 180f, 290f);
        var contextWidth = Math.Clamp(viewportSize.X - 2 * sidePanelWidth - 52f, 500f, 1000f);
        var bottomHeight = Math.Clamp(viewportSize.Y * 0.232f, 210f, 250f);
        var bottomTop = -12f - bottomHeight;

        var top = NewHudPanel(0, 70);
        top.AnchorLeft = 0; top.AnchorTop = 0; top.AnchorRight = 1; top.AnchorBottom = 0;
        top.OffsetLeft = 12; top.OffsetRight = -12; top.OffsetTop = 10; top.OffsetBottom = 80;
        var topRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        topRow.AddThemeConstantOverride("separation", 8);
        top.AddChild(topRow);
        _resourceLabel = AddLabel(topRow, "", 13, new Color("463b2b"));
        _resourceLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _resourceLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _resourceLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _resourceLabel.Visible = false;
        _resourceLabel.TooltipText = "Settlement-wide goods totals. Economy lists every good.";
        _topGoods = new HBoxContainer();
        _topGoods.AddThemeConstantOverride("separation", 5);
        _topGoods.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _topGoods.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        topRow.AddChild(_topGoods);
        _matchLabel = AddLabel(topRow, "", 14, new Color("463b2b"));
        _matchLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _matchLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _matchLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        topRow.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        AddFixedButton(topRow, "Economy F1", () => OpenManagementWindow(false), 96);
        AddFixedButton(topRow, "Military F2", () => OpenManagementWindow(true), 96);
        AddFixedButton(topRow, "Build", ShowConstructionMenu, 58);
        AddFixedButton(topRow, "Chat", () => SetNotice("Team chat is not available in this offline match."), 58);
        AddFixedButton(topRow, "Menu", TogglePause, 58);
        root.AddChild(top);

        var notice = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        notice.AnchorLeft = 1; notice.AnchorTop = 0; notice.AnchorRight = 1; notice.AnchorBottom = 0;
        notice.OffsetLeft = -372; notice.OffsetTop = 90; notice.OffsetRight = -12; notice.OffsetBottom = 321;
        _noticeCards = notice;
        _noticeCards.AddThemeConstantOverride("separation", 5);
        root.AddChild(notice);

        var mapSize = Math.Clamp(viewportSize.Y * 0.268f, 160f, 290f);
        var mapPanel = NewHudPanel(sidePanelWidth, mapSize);
        mapPanel.AnchorLeft = 0; mapPanel.AnchorTop = 1; mapPanel.AnchorRight = 0; mapPanel.AnchorBottom = 1;
        mapPanel.OffsetLeft = 12; mapPanel.OffsetTop = -12f - mapSize; mapPanel.OffsetRight = 12 + sidePanelWidth; mapPanel.OffsetBottom = -12;
        var mapBox = new VBoxContainer();
        mapPanel.AddChild(mapBox);
        AddLabel(mapBox, "Map", 15, new Color("704b35"));
        _minimap = new GridContainer { Columns = 8, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _minimap.AddThemeConstantOverride("h_separation", 1);
        _minimap.AddThemeConstantOverride("v_separation", 1);
        mapBox.AddChild(_minimap);
        root.AddChild(mapPanel);
        for (var i = 0; i < 64; i++)
        {
            var cell = new Button { Text = "", CustomMinimumSize = new Vector2(12, 12),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            var index = i;
            cell.Pressed += () => CenterCameraOnMapCell(index);
            _minimap.AddChild(cell);
            _miniCells.Add(cell);
        }

        _buildPanel = NewHudPanel(contextWidth, bottomHeight);
        _buildPanel.AnchorLeft = 0.5f; _buildPanel.AnchorTop = 1; _buildPanel.AnchorRight = 0.5f; _buildPanel.AnchorBottom = 1;
        _buildPanel.OffsetLeft = -contextWidth / 2; _buildPanel.OffsetTop = bottomTop;
        _buildPanel.OffsetRight = contextWidth / 2; _buildPanel.OffsetBottom = -12;
        _contextContent = new VBoxContainer();
        _contextContent.AddThemeConstantOverride("separation", 5);
        _buildPanel.AddChild(_contextContent);
        root.AddChild(_buildPanel);
        BuildConstructionMenu();

        _selectionPanel = NewHudPanel(contextWidth, bottomHeight);
        _selectionPanel.AnchorLeft = 0.5f; _selectionPanel.AnchorTop = 1; _selectionPanel.AnchorRight = 0.5f; _selectionPanel.AnchorBottom = 1;
        _selectionPanel.OffsetLeft = -contextWidth / 2; _selectionPanel.OffsetTop = bottomTop;
        _selectionPanel.OffsetRight = contextWidth / 2; _selectionPanel.OffsetBottom = -12;
        var selectionContent = new VBoxContainer();
        _selectionPanel.AddChild(selectionContent);
        _selectionLabel = AddLabel(selectionContent, "Nothing selected", 13, new Color("463b2b"));
        _selectionLabel.MaxLinesVisible = 1;
        _selectionLabel.ClipText = true;
        _selectionLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        var selectionScroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
        };
        selectionContent.AddChild(selectionScroll);
        _selectionActions = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        selectionScroll.AddChild(_selectionActions);
        root.AddChild(_selectionPanel);
        _selectionPanel.Visible = false;

        var settlers = NewHudPanel(sidePanelWidth, bottomHeight);
        settlers.AnchorLeft = 1; settlers.AnchorTop = 1; settlers.AnchorRight = 1; settlers.AnchorBottom = 1;
        settlers.OffsetLeft = -12 - sidePanelWidth; settlers.OffsetTop = bottomTop;
        settlers.OffsetRight = -12; settlers.OffsetBottom = -12;
        var settlerContent = new VBoxContainer();
        settlers.AddChild(settlerContent);
        AddLabel(settlerContent, "Settlers", 15, new Color("704b35"));
        _settlerLabel = AddLabel(settlerContent, "", 12, new Color("463b2b"));
        root.AddChild(settlers);
        SetNotice("Settlement ready.");
    }

    private void BuildConstructionMenu()
    {
        if (_contextContent is null) return;
        foreach (var child in _contextContent.GetChildren()) child.QueueFree();
        var categories = new HBoxContainer();
        categories.AddThemeConstantOverride("separation", 4);
        _contextContent.AddChild(categories);
        var categoryKeys = new[] { "Q", "W", "E", "R", "T", "Y", "U", "I", "O" };
        var categoryIcons = new[] { (10, 1), (0, 0), (2, 0), (5, 0), (10, 0), (2, 1), (3, 1), (6, 1), (9, 1) };
        for (var index = 0; index < BuildCategories.Length; index++)
        {
            var categoryIndex = index;
            var button = new Button
            {
                CustomMinimumSize = new Vector2(36, 36),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
                FocusMode = Control.FocusModeEnum.None,
                TooltipText = $"{BuildCategories[index].Name} ({categoryKeys[index]})",
            };
            button.AddThemeStyleboxOverride("normal", ButtonStyle(
                index == _buildCategory ? new Color("e3a92b") : new Color("fff8ea"),
                index == _buildCategory ? new Color("b07e14") : new Color("d9be86")));
            button.AddThemeStyleboxOverride("hover", ButtonStyle(
                index == _buildCategory ? new Color("e3a92b") : new Color("fbeecf"),
                new Color("b48a4e")));
            button.Pressed += () => SelectBuildCategory(categoryIndex);
            categories.AddChild(button);

            var (iconColumn, iconRow) = categoryIcons[index];
            var icon = CreateHudIcon(iconColumn, iconRow, new Vector2(24, 24));
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
            icon.MouseFilter = Control.MouseFilterEnum.Ignore;
            button.AddChild(icon);

            var keycap = new PanelContainer
            {
                MouseFilter = Control.MouseFilterEnum.Ignore,
                CustomMinimumSize = new Vector2(15, 15),
            };
            keycap.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
            keycap.OffsetLeft = -16;
            keycap.OffsetTop = -16;
            keycap.OffsetRight = -1;
            keycap.OffsetBottom = -1;
            keycap.AddThemeStyleboxOverride("panel", KeycapStyle());
            var keyLabel = AddLabel(keycap, categoryKeys[index], 9, new Color("463b2b"));
            keyLabel.HorizontalAlignment = HorizontalAlignment.Center;
            keyLabel.VerticalAlignment = VerticalAlignment.Center;
            button.AddChild(keycap);
        }
        var categoryTitle = AddLabel(categories, BuildCategories[_buildCategory].Name, 18, new Color("463b2b"));
        categoryTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        categoryTitle.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        categoryTitle.HorizontalAlignment = HorizontalAlignment.Right;

        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 6);
        choices.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _contextContent.AddChild(choices);
        var listed = BuildCategories[_buildCategory].Buildings
            .Where(kind => BuildingDefinitions.All.ContainsKey(kind)).Take(7).ToArray();
        var viewportWidth = GetViewport().GetVisibleRect().Size.X;
        var sideWidth = Math.Clamp((viewportWidth - 712f) / 2f, 180f, 290f);
        var panelWidth = Math.Clamp(viewportWidth - 2 * sideWidth - 52f, 500f, 1000f);
        var cardWidth = Math.Clamp((panelWidth - 56f) / 7f, 68f, 128f);
        for (var index = 0; index < listed.Length; index++)
        {
            var kind = listed[index];
            var definition = BuildingDefinitions.All[kind];
            var key = new[] { "A", "S", "D", "F", "G", "H", "J" }[index];
            var card = new PanelContainer { CustomMinimumSize = new Vector2(cardWidth, 112) };
            var cardStyle = new StyleBoxFlat
            {
                BgColor = new Color("fff8e8"),
                BorderColor = new Color("c8bda5"),
                ContentMarginLeft = 6,
                ContentMarginRight = 6,
                ContentMarginTop = 5,
                ContentMarginBottom = 5,
            };
            cardStyle.SetBorderWidthAll(1);
            cardStyle.SetCornerRadiusAll(9);
            card.AddThemeStyleboxOverride("panel", cardStyle);

            var button = new Button
            {
                Text = "",
                CustomMinimumSize = new Vector2(cardWidth - 12f, 100),
                Flat = true,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            };
            button.Pressed += () => ArmBuildingPlacement(kind);
            button.AddThemeStyleboxOverride("normal", ButtonStyle(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0)));
            button.AddThemeStyleboxOverride("hover", ButtonStyle(new Color("fff3b0", 0.55f), new Color("b78d34")));
            card.AddChild(button);

            var content = new VBoxContainer();
            content.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            content.MouseFilter = Control.MouseFilterEnum.Ignore;
            content.AddThemeConstantOverride("separation", 2);
            button.AddChild(content);
            var top = new HBoxContainer();
            top.MouseFilter = Control.MouseFilterEnum.Ignore;
            content.AddChild(top);
            var illustration = AddBuildingIllustration(kind);
            illustration.CustomMinimumSize = new Vector2(Math.Min(60, cardWidth - 36), 48);
            illustration.Scale = new Vector2(illustration.CustomMinimumSize.X / 74f, 1);
            illustration.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            top.AddChild(illustration);
            var keycap = AddLabel(top, key, 12, new Color("463b2b"));
            keycap.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            keycap.HorizontalAlignment = HorizontalAlignment.Right;
            keycap.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            keycap.AddThemeStyleboxOverride("normal", KeycapStyle());
            var name = AddLabel(content, definition.DisplayName, 12, new Color("463b2b"));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.ClipText = true;
            name.CustomMinimumSize = new Vector2(0, 20);
            name.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

            var costs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            costs.MouseFilter = Control.MouseFilterEnum.Ignore;
            costs.AddThemeConstantOverride("separation", 5);
            content.AddChild(costs);
            foreach (var pair in definition.ConstructionCosts.OrderBy(pair => pair.Key).Take(3))
            {
                var costItem = new HBoxContainer();
                costItem.MouseFilter = Control.MouseFilterEnum.Ignore;
                costItem.AddThemeConstantOverride("separation", 2);
                costItem.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
                costItem.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                costItem.AddChild(AddResourceShape(pair.Key));
                var costLabel = AddLabel(costItem, pair.Value.ToString(), 11, new Color("704b35"));
                costLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
                costLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                costLabel.VerticalAlignment = VerticalAlignment.Center;
                costLabel.CustomMinimumSize = new Vector2(0, 24);
                costs.AddChild(costItem);
            }
            button.TooltipText = $"{definition.DisplayName}\n" +
                string.Join(", ", definition.ConstructionCosts.Select(pair => $"{pair.Value} {pair.Key}")) +
                $"\nFootprint {definition.FootprintWidth} by {definition.FootprintHeight}";
            choices.AddChild(card);
        }
        var footer = new HBoxContainer();
        _contextContent.AddChild(footer);
        AddLabel(footer, "Green site is valid. Red site is blocked or outside your land.", 11,
            new Color("655744")).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var close = AddButton(footer, "Close", () => { _buildMenuOpen = false; if (_buildPanel is not null) _buildPanel.Visible = false; }, 0);
        close.CustomMinimumSize = new Vector2(72, 28);
        close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
    }

    private void SelectBuildCategory(int index)
    {
        _buildCategory = index;
        BuildConstructionMenu();
    }

    private void ShowConstructionMenu()
    {
        _selected.Clear();
        RefreshSelection();
        _buildMenuOpen = true;
        if (_selectionPanel is not null) _selectionPanel.Visible = false;
        if (_buildPanel is not null) _buildPanel.Visible = true;
        BuildConstructionMenu();
    }

    private void OpenManagementWindow(bool military)
    {
        if (_simulation is null) return;
        _draggingCamera = false;
        _managementOverlay?.QueueFree();
        _managementTab = 0;
        _managementRefreshTick = -1;
        var overlay = new ColorRect
        {
            Name = "ManagementWindow",
            Color = new Color(0, 0, 0, 0.36f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen!.AddChild(overlay);
        _managementOverlay = overlay;
        var viewportSize = GetViewport().GetVisibleRect().Size;
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        center.OffsetTop = -viewportSize.Y * 0.0375f;
        center.OffsetBottom = -viewportSize.Y * 0.0375f;
        overlay.AddChild(center);
        var windowWidth = Math.Clamp(viewportSize.X * 0.73f, 700f, 1400f);
        var windowHeight = Math.Clamp(viewportSize.Y * 0.72f, 420f, 620f);
        var panel = NewHudPanel(windowWidth, windowHeight);
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        panel.AddChild(content);
        var header = new HBoxContainer();
        content.AddChild(header);
        var ribbon = new CenterContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        header.AddChild(ribbon);
        var ribbonPanel = new PanelContainer { CustomMinimumSize = new Vector2(260, 48) };
        var ribbonStyle = new StyleBoxFlat { BgColor = new Color("b84e3d"), BorderColor = new Color("8f3f32") };
        ribbonStyle.SetBorderWidthAll(1);
        ribbonStyle.SetCornerRadiusAll(4);
        ribbonPanel.AddThemeStyleboxOverride("panel", ribbonStyle);
        ribbon.AddChild(ribbonPanel);
        _managementTitle = AddLabel(ribbonPanel, military ? "Military" : "Economy", 24, new Color("fff3ce"));
        _managementTitle.HorizontalAlignment = HorizontalAlignment.Center;
        _managementTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var close = AddFixedButton(header, "X", CloseManagementWindow, 38);
        close.CustomMinimumSize = new Vector2(38, 38);
        close.AddThemeFontSizeOverride("font_size", 18);

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 3);
        content.AddChild(tabs);
        var tabNames = military
            ? new[] { "Forces", "Buildings" }
            : new[] { "Goods", "Chains", "Distribution", "Tools", "Workers", "Storage" };
        for (var index = 0; index < tabNames.Length; index++)
        {
            var tabIndex = index;
            var button = AddButton(tabs, tabNames[index], () =>
            {
                _managementTab = tabIndex;
                _managementGoodsSignature = null;
                for (var i = 0; i < tabs.GetChildCount(); i++)
                    StyleManagementTab(tabs.GetChild<Button>(i), i == tabIndex);
                RefreshManagementBody(military);
            }, 0);
            button.CustomMinimumSize = new Vector2(0, 38);
            button.AddThemeFontSizeOverride("font_size", 12);
            StyleManagementTab(button, index == _managementTab);
        }

        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddChild(scroll);
        var body = new VBoxContainer();
        body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        body.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(body);
        _managementBody = body;
        var footer = AddLabel(content, "Match time follows simulation ticks. Unsupported controls are not shown.", 10,
            new Color("655744"));
        footer.HorizontalAlignment = HorizontalAlignment.Right;
        RefreshManagementBody(military);
    }

    private static void StyleManagementTab(Button button, bool active)
    {
        button.AddThemeStyleboxOverride("normal", active
            ? ButtonStyle(new Color("c85b53"), new Color("9f4a40"))
            : ButtonStyle(new Color("f1dfb9"), new Color("c9b58a")));
        button.AddThemeColorOverride("font_color", active ? Colors.White : new Color("704b35"));
    }

    private void CloseManagementWindow()
    {
        _managementOverlay?.QueueFree();
        _managementOverlay = null;
        _managementBody = null;
        _managementTitle = null;
        _managementGoodsSignature = null;
    }

    private void RefreshManagementBody(bool military)
    {
        if (_managementBody is null || _simulation is null) return;
        var owned = _simulation.Entities.Values.Where(entity => entity.OwnerPlayerId == LocalPlayerId)
            .OrderBy(entity => entity.Id).ToArray();
        if (military)
        {
            if (_managementTab == 0)
            {
                var forces = owned.Where(entity => UnitDefinitions.All.ContainsKey(entity.Kind)).ToArray();
                BuildMilitaryForces(forces);
            }
            else
            {
                var buildings = owned.Where(entity => entity.Kind is EntityKind.Barracks or EntityKind.SmallTower or
                    EntityKind.LargeTower or EntityKind.Castle or EntityKind.LookoutTower or EntityKind.MedicalBuilding).ToArray();
                BuildMilitaryBuildings(buildings);
            }
            return;
        }

        var goods = GetLocalGoods(owned);
        switch (_managementTab)
        {
            case 0:
                var signature = string.Join("|", goods.OrderBy(pair => pair.Key)
                    .Select(pair => $"{pair.Key}:{pair.Value}"));
                if (_managementGoodsSignature == signature) break;
                _managementGoodsSignature = signature;
                BuildGoodsGrid(goods);
                break;
            case 1:
                BuildChains(owned);
                break;
            case 2:
                BuildDistribution(owned, goods);
                break;
            case 3:
                BuildTools(goods);
                break;
            case 4:
                BuildWorkers(owned);
                break;
            default:
                BuildStorage(owned);
                break;
        }
    }

    private Dictionary<ResourceType, int> GetLocalGoods(IEnumerable<Entity> owned)
    {
        var goods = new Dictionary<ResourceType, int>();
        foreach (var entity in owned.OrderBy(entity => entity.Id))
        foreach (var pair in entity.Inventory.Amounts.OrderBy(pair => pair.Key))
            goods[pair.Key] = goods.GetValueOrDefault(pair.Key) + pair.Value;
        if (_simulation?.Players.TryGetValue(LocalPlayerId, out var player) == true)
            foreach (var pair in player.Inventory.Amounts.OrderBy(pair => pair.Key))
                goods[pair.Key] = goods.GetValueOrDefault(pair.Key) + pair.Value;
        return goods;
    }

    private static string FormatGoods(IEnumerable<KeyValuePair<ResourceType, int>> goods)
    {
        var entries = goods.Where(pair => pair.Value != 0).OrderBy(pair => pair.Key)
            .Select(pair => $"{pair.Key}: {pair.Value}").ToArray();
        return entries.Length == 0 ? "No stored goods." : string.Join("\n", entries);
    }

    private static string DisplayEntityName(Entity entity)
    {
        var kind = entity.Kind == EntityKind.ConstructionSite ? entity.ConstructionKind : entity.Kind;
        return kind is { } building && BuildingDefinitions.All.TryGetValue(building, out var definition)
            ? definition.DisplayName
            : kind?.ToString() ?? entity.Kind.ToString();
    }

    public override void _Process(double delta)
    {
        if (_simulation is null) return;
        if (!_paused && _simulation.State == MatchState.Running)
        {
            _accumulator += delta;
            while (_accumulator >= GameSimulation.FixedDeltaSeconds)
            {
                CapturePreviousPositions();
                _simulation.AdvanceTick();
                _accumulator -= GameSimulation.FixedDeltaSeconds;
            }
        }
        SyncVisuals((float)Math.Clamp(_accumulator / GameSimulation.FixedDeltaSeconds, 0, 1));
        SyncTerritoryPosts();
        UpdatePlacementPreview();
        UpdateCommandMarkers((float)delta);
        HandleCamera(delta);
        UpdateHud();
        if (_simulation.State == MatchState.Finished && _pauseOverlay is null) ShowResults();
    }

    public override void _Input(InputEvent @event)
    {
        if (_simulation is null) return;
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
        {
            if (_managementOverlay is not null) { CloseManagementWindow(); GetViewport().SetInputAsHandled(); return; }
            if (_settingsOverlay is not null) { _settingsOverlay.QueueFree(); _settingsOverlay = null; }
            else if (_placingBuilding) HandleEscapePlacement();
            else TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is InputEventKey hotkey && hotkey.Pressed && !hotkey.Echo &&
            !_paused && _settingsOverlay is null && _managementOverlay is null)
        {
            if (_placingBuilding && hotkey.Keycode == Key.R)
            {
                if (_placementPreview is not null)
                    _placementPreview.RotateY(MathF.PI / 2f);
                SetNotice("Building preview rotated.");
                GetViewport().SetInputAsHandled();
                return;
            }
            var controlGroup = hotkey.Keycode switch
            {
                Key.Key1 => 1, Key.Key2 => 2, Key.Key3 => 3, Key.Key4 => 4, Key.Key5 => 5,
                Key.Key6 => 6, Key.Key7 => 7, Key.Key8 => 8, Key.Key9 => 9, _ => 0,
            };
            if (controlGroup > 0)
            {
                if (hotkey.CtrlPressed)
                {
                    _controlGroups[controlGroup] = _selected.Where(_simulation.Entities.ContainsKey).ToList();
                    SetNotice($"Control group {controlGroup} assigned.");
                    RefreshSelection();
                }
                else if (_controlGroups.TryGetValue(controlGroup, out var group))
                {
                    _selected.Clear();
                    _selected.AddRange(group.Where(id => _simulation.Entities.ContainsKey(id)).Distinct());
                    RefreshSelection();
                }
                GetViewport().SetInputAsHandled();
                return;
            }
            if (_managementOverlay is null && _buildMenuOpen && _selected.Count == 0)
            {
                var category = hotkey.Keycode switch
                {
                    Key.Q => 0, Key.W => 1, Key.E => 2, Key.R => 3, Key.T => 4,
                    Key.Y => 5, Key.U => 6, Key.I => 7, Key.O => 8, _ => -1,
                };
                if (category >= 0)
                {
                    SelectBuildCategory(category);
                    GetViewport().SetInputAsHandled();
                    return;
                }

                var buildingIndex = hotkey.Keycode switch
                {
                    Key.A => 0, Key.S => 1, Key.D => 2, Key.F => 3,
                    Key.G => 4, Key.H => 5, Key.J => 6, _ => -1,
                };
                var choices = BuildCategories[_buildCategory].Buildings.Where(BuildingDefinitions.All.ContainsKey).Take(7).ToArray();
                if (buildingIndex >= 0 && buildingIndex < choices.Length)
                {
                    ArmBuildingPlacement(choices[buildingIndex]);
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
            switch (hotkey.Keycode)
            {
                case Key.F1:
                    OpenManagementWindow(false);
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.F2:
                    OpenManagementWindow(true);
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Enter:
                    SetNotice("Team chat is not available in this offline match.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.M when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && UnitDefinitions.All.ContainsKey(unit.Kind)):
                    SetNotice("Move armed; right-click a destination.");
                    _attackMoveArmed = false;
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.A when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && UnitDefinitions.All.ContainsKey(unit.Kind)):
                    _attackMoveArmed = true;
                    SetNotice("Attack-move armed; right-click a destination.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.S when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && UnitDefinitions.All.ContainsKey(unit.Kind)):
                    StopSelected();
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.H when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && UnitDefinitions.All.ContainsKey(unit.Kind)):
                    SetNotice("Hold stance is not implemented.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.P when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && UnitDefinitions.All.ContainsKey(unit.Kind)):
                    SetNotice("Patrol is not implemented.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.F when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && UnitDefinitions.All.ContainsKey(unit.Kind)):
                    SetNotice("Follow is not implemented.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Q when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && unit.Kind == EntityKind.Priest):
                case Key.W when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && unit.Kind == EntityKind.Priest):
                case Key.E when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && unit.Kind == EntityKind.Priest):
                case Key.R when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && unit.Kind == EntityKind.Priest):
                case Key.T when _selected.Any(id => _simulation.Entities.TryGetValue(id, out var unit) && unit.Kind == EntityKind.Priest):
                    SetNotice("Priest prayers are shown in the reference but no prayer command is implemented.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.P:
                {
                    var selectedBuilding = _selected.Select(id => _simulation.Entities.GetValueOrDefault(id))
                        .FirstOrDefault(entity => entity is not null && BuildingDefinitions.All.ContainsKey(entity.Kind));
                    if (selectedBuilding is not null)
                    {
                        Submit(new SetBuildingEnabledCommand(LocalPlayerId, selectedBuilding.Id, !selectedBuilding.IsEnabled));
                        GetViewport().SetInputAsHandled();
                        return;
                    }
                    break;
                }
                case Key.Delete:
                {
                    var ownedSite = _selected.Select(id => _simulation.Entities.GetValueOrDefault(id))
                        .FirstOrDefault(entity => entity is not null && entity.OwnerPlayerId == LocalPlayerId &&
                                                  entity.Kind == EntityKind.ConstructionSite);
                    if (ownedSite is not null)
                    {
                        Submit(new CancelConstructionCommand(LocalPlayerId, ownedSite.Id));
                        GetViewport().SetInputAsHandled();
                        return;
                    }
                    var ownedBuilding = _selected.Select(id => _simulation.Entities.GetValueOrDefault(id))
                        .FirstOrDefault(entity => entity is not null && entity.OwnerPlayerId == LocalPlayerId &&
                                                  BuildingDefinitions.All.ContainsKey(entity.Kind));
                    if (ownedBuilding is not null)
                    {
                        Submit(new DemolishBuildingCommand(LocalPlayerId, ownedBuilding.Id));
                        GetViewport().SetInputAsHandled();
                        return;
                    }
                    SetNotice("Select an owned building or construction site before using Delete.");
                    GetViewport().SetInputAsHandled();
                    return;
                }
                case Key.F:
                    FocusSelection();
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Home:
                    CenterCameraOnMapCell(36);
                    GetViewport().SetInputAsHandled();
                    return;
            }
        }

        if (@event is InputEventMouseMotion motion)
        {
            if (_managementOverlay is not null)
            {
                _draggingCamera = false;
                return;
            }
            if (_draggingCamera && _camera is not null)
            {
                var scale = _camera.Size / Math.Max(1f, GetViewport().GetVisibleRect().Size.Y);
                _camera.Position -= new Vector3(motion.Relative.X * scale, 0,
                    motion.Relative.Y * scale * 1.65f);
                ClampCamera();
            }
            if (_selecting && _selectionRect is not null)
            {
                var end = motion.Position;
                _selectionRect.Position = new Vector2(Math.Min(_selectionStart.X, end.X), Math.Min(_selectionStart.Y, end.Y));
                _selectionRect.Size = new Vector2(Math.Abs(end.X - _selectionStart.X), Math.Abs(end.Y - _selectionStart.Y));
            }
            return;
        }

        if (@event is not InputEventMouseButton mouse || _paused || _settingsOverlay is not null ||
            _managementOverlay is not null) return;
        if (mouse.ButtonIndex == MouseButton.Middle)
        {
            _draggingCamera = mouse.Pressed;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && mouse.Pressed)
        {
            if (_camera is not null)
            {
                _camera.Size = Math.Clamp(_camera.Size * (mouse.ButtonIndex == MouseButton.WheelUp ? 0.88f : 1.14f),
                    16f, 104f);
                ClampCamera();
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (mouse.ButtonIndex == MouseButton.Right && mouse.Pressed)
        {
            if (OverHud(mouse.Position) || !TryGetMapPosition(mouse.Position, out var destination)) return;
            if (_selected.Count > 0)
            {
                var target = FindEntityAt(destination);
                var enemy = target is not null && target.OwnerPlayerId != LocalPlayerId && target.OwnerPlayerId != 0;
                var attackMove = _attackMoveArmed || Input.IsKeyPressed(Key.Shift);
                var accepted = enemy
                    ? _simulation.SubmitCommand(new AttackTargetCommand(LocalPlayerId, _selected.ToArray(), target!.Id))
                    : attackMove
                        ? _simulation.SubmitCommand(new AttackMoveCommand(LocalPlayerId, _selected.ToArray(), destination))
                        : _simulation.SubmitCommand(new MoveUnitsCommand(LocalPlayerId, _selected.ToArray(), destination));
                SetNotice(accepted ? (enemy ? "Attack order submitted." :
                    attackMove ? "Attack-move order submitted." : "Movement order submitted.") : "Order rejected.");
                if (accepted)
                {
                    AddCommandMarker(enemy ? target!.Position : destination, enemy);
                    _attackMoveArmed = false;
                }
            }
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Left) return;
        if (mouse.Pressed)
        {
            if (OverHud(mouse.Position) || !TryGetMapPosition(mouse.Position, out var point)) return;
            if (Input.IsKeyPressed(Key.Alt))
            {
                AddCommandMarker(point, false);
                SetNotice($"Ping placed at {point.X:0}, {point.Y:0}.");
                GetViewport().SetInputAsHandled();
                return;
            }
            if (_placingBuilding)
            {
                var anchor = new Vec2(Math.Floor(point.X), Math.Floor(point.Y));
                var placed = _simulation.SubmitCommand(new PlaceBuildingCommand(LocalPlayerId, _buildingToPlace, anchor));
                if (placed)
                {
                    SetNotice($"{BuildingDefinitions.All[_buildingToPlace].DisplayName} site placed. Select it to assign a builder.");
                    _placingBuilding = false;
                    ClearPlacementPreview();
                }
                else
                    SetNotice("Invalid site. Move to a green footprint; placement mode stays active.");
                return;
            }
            _selectionStart = mouse.Position;
            _selecting = true;
            _selectionRect = new ColorRect
            {
                Color = new Color(0.9f, 0.78f, 0.35f, 0.22f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = mouse.Position,
                Size = Vector2.Zero,
            };
            _screen?.AddChild(_selectionRect);
            return;
        }
        if (!_selecting) return;
        _selecting = false;
        _selectionRect?.QueueFree();
        _selectionRect = null;
        var dragRect = new Rect2(_selectionStart, mouse.Position - _selectionStart).Abs();
        if (dragRect.Size.Length() > 7)
        {
            if (!Input.IsKeyPressed(Key.Shift)) _selected.Clear();
            foreach (var entity in _simulation.Entities.Values.Where(entity => entity.OwnerPlayerId == LocalPlayerId)
                         .OrderBy(entity => entity.Id))
            {
                var center = GetVisualCenter(entity);
                var screenPoint = _camera?.UnprojectPosition(new Vector3((float)center.X, 0.8f,
                    (float)center.Y)) ?? new Vector2(-1, -1);
                if (dragRect.HasPoint(screenPoint) && !_selected.Contains(entity.Id)) _selected.Add(entity.Id);
            }
        }
        else
        {
            var picked = TryGetMapPosition(mouse.Position, out var point) ? FindEntityAt(point) : null;
            if (!Input.IsKeyPressed(Key.Shift)) _selected.Clear();
            if (picked is not null && picked.OwnerPlayerId == LocalPlayerId && !_selected.Contains(picked.Id))
                _selected.Add(picked.Id);
        }
        RefreshSelection();
    }

    private void HandleCamera(double delta)
    {
        if (_camera is null || _paused || _managementOverlay is not null) return;
        var direction = Vector2.Zero;
        var letterKeysAvailable = _buildPanel?.Visible != true && _selected.Count == 0;
        if ((letterKeysAvailable && Input.IsKeyPressed(Key.A)) || Input.IsKeyPressed(Key.Left)) direction.X -= 1;
        if ((letterKeysAvailable && Input.IsKeyPressed(Key.D)) || Input.IsKeyPressed(Key.Right)) direction.X += 1;
        if ((letterKeysAvailable && Input.IsKeyPressed(Key.W)) || Input.IsKeyPressed(Key.Up)) direction.Y -= 1;
        if ((letterKeysAvailable && Input.IsKeyPressed(Key.S)) || Input.IsKeyPressed(Key.Down)) direction.Y += 1;
        var viewportSize = GetViewport().GetVisibleRect().Size;
        var mouse = GetViewport().GetMousePosition();
        if (mouse.X >= 0 && mouse.X < viewportSize.X && mouse.Y >= 0 && mouse.Y < viewportSize.Y)
        {
            if (mouse.X <= 8) direction.X -= 1;
            else if (mouse.X >= viewportSize.X - 8) direction.X += 1;
            if (mouse.Y <= 8) direction.Y -= 1;
            else if (mouse.Y >= viewportSize.Y - 8) direction.Y += 1;
        }
        if (direction != Vector2.Zero)
        {
            var speed = 26f * Math.Max(0.65f, _camera.Size / 52f);
            _camera.Position += new Vector3(direction.X, 0, direction.Y).Normalized() * (float)(speed * delta);
            ClampCamera();
        }
        if (Input.IsActionJustPressed("ui_page_up")) { _camera.Size = Math.Max(16, _camera.Size * 0.9f); ClampCamera(); }
        if (Input.IsActionJustPressed("ui_page_down")) { _camera.Size = Math.Min(104, _camera.Size * 1.1f); ClampCamera(); }
    }

    private void ClampCamera()
    {
        if (_simulation is null || _camera is null) return;
        var centerX = Math.Clamp(_camera.Position.X, 0, _simulation.Width);
        var focusZ = _camera.Position.Z - CameraBackOffset;
        focusZ = Math.Clamp(focusZ, 0, _simulation.Height);
        _camera.Position = new Vector3(centerX, _camera.Position.Y, focusZ + CameraBackOffset);
        _camera.LookAt(new Vector3(centerX, 0, focusZ), Vector3.Up);
    }

    private void FocusSelection()
    {
        if (_simulation is null || _camera is null || _selected.Count == 0) return;
        var units = _selected.Where(id => _simulation.Entities.ContainsKey(id))
            .Select(id => _simulation.Entities[id]).ToArray();
        if (units.Length == 0) return;
        var centerX = units.Average(entity => GetVisualCenter(entity).X);
        var centerZ = units.Average(entity => GetVisualCenter(entity).Y);
        _camera.Position = new Vector3((float)centerX, _camera.Position.Y,
            (float)centerZ + CameraBackOffset);
        ClampCamera();
    }

    private bool TryGetMapPosition(Vector2 screenPosition, out Vec2 point)
    {
        point = Vec2.Zero;
        if (_camera is null || _simulation is null) return false;
        var origin = _camera.ProjectRayOrigin(screenPosition);
        var direction = _camera.ProjectRayNormal(screenPosition);
        if (Math.Abs(direction.Y) < 0.001f) return false;
        var distance = -origin.Y / direction.Y;
        if (distance < 0) return false;
        var world = origin + direction * distance;
        point = new Vec2(Math.Clamp(world.X, 0, _simulation.Width - 1), Math.Clamp(world.Z, 0, _simulation.Height - 1));
        return true;
    }

    private Entity? FindEntityAt(Vec2 point) => _simulation?.Entities.Values
        .Where(entity => entity.OwnerPlayerId != 0)
        .OrderBy(entity => GetVisualCenter(entity).LengthSquaredTo(point))
        .FirstOrDefault(entity =>
        {
            var kind = entity.Kind == EntityKind.ConstructionSite
                ? entity.ConstructionKind
                : entity.Kind;
            if (kind is { } buildingKind && BuildingDefinitions.All.TryGetValue(buildingKind, out var definition))
                return point.X >= entity.Position.X && point.X < entity.Position.X + definition.FootprintWidth &&
                       point.Y >= entity.Position.Y && point.Y < entity.Position.Y + definition.FootprintHeight;
            return entity.Position.LengthSquaredTo(point) <= 9;
        });

    private static Vec2 GetVisualCenter(Entity entity)
    {
        var kind = entity.Kind == EntityKind.ConstructionSite ? entity.ConstructionKind : entity.Kind;
        if (kind is { } buildingKind && BuildingDefinitions.All.TryGetValue(buildingKind, out var definition))
            return new Vec2(entity.Position.X + definition.FootprintWidth * 0.5,
                entity.Position.Y + definition.FootprintHeight * 0.5);
        return entity.Position;
    }

    private bool OverHud(Vector2 point) => _screen is not null &&
        _screen.GetChildren().OfType<Control>().Any(control =>
            control.Visible && control.MouseFilter != Control.MouseFilterEnum.Ignore &&
            control.GetGlobalRect().HasPoint(point));

    private void CapturePreviousPositions()
    {
        if (_simulation is null) return;
        _previousPositions.Clear();
        foreach (var entity in _simulation.Entities.Values.OrderBy(entity => entity.Id))
            _previousPositions[entity.Id] = entity.Position;
    }

    private void SyncVisuals(float interpolation)
    {
        if (_simulation is null || _world is null) return;
        var alive = new HashSet<int>();
        foreach (var entity in _simulation.Entities.Values.OrderBy(entity => entity.Id))
        {
            alive.Add(entity.Id);
            if (!_visuals.TryGetValue(entity.Id, out var visual))
            {
                visual = CreateVisual(entity);
                _visuals[entity.Id] = visual;
                _world.AddChild(visual.Root);
            }
            var previous = _previousPositions.GetValueOrDefault(entity.Id, entity.Position);
            var x = previous.X + (entity.Position.X - previous.X) * interpolation;
            var z = previous.Y + (entity.Position.Y - previous.Y) * interpolation;
            visual.Root.Position = new Vector3((float)x + visual.CenterOffset.X, 0,
                (float)z + visual.CenterOffset.Z);
            visual.SelectionRing.Visible = _selected.Contains(entity.Id);
            var damagedOrSelected = entity.Health < entity.MaxHealth || _selected.Contains(entity.Id);
            visual.HealthBack.Visible = damagedOrSelected;
            visual.HealthFill.Visible = damagedOrSelected;
            var healthRatio = entity.MaxHealth <= 0 ? 0 : Math.Clamp((float)entity.Health / entity.MaxHealth, 0, 1);
            visual.HealthFill.Scale = new Vector3(healthRatio, 1, 1);
            visual.HealthFill.Position = new Vector3(-0.45f * (1 - healthRatio), visual.HealthBack.Position.Y, 0);
            var cargo = entity.Inventory.Amounts.Values.Sum();
            visual.Cargo.Visible = entity.Kind == EntityKind.Carrier && cargo > 0;
            visual.Cargo.Scale = new Vector3(1, Math.Clamp(cargo / 8f, 0.6f, 1.4f), 1);
        }
        foreach (var removed in _visuals.Keys.Where(id => !alive.Contains(id)).ToArray())
        {
            _visuals[removed].Root.QueueFree();
            _visuals.Remove(removed);
            _previousPositions.Remove(removed);
        }
    }

    private void SyncTerritoryPosts()
    {
        if (_simulation is null || _world is null || _territoryVisualTick == _simulation.Tick) return;
        _territoryVisualTick = _simulation.Tick;
        var cellCount = _simulation.Width * _simulation.Height;
        if (_territoryOwnership.Length != cellCount)
            _territoryOwnership = new int[cellCount];
        var changed = !_hasTerritorySnapshot;
        for (var z = 0; z < _simulation.Height; z++)
        for (var x = 0; x < _simulation.Width; x++)
        {
            var index = z * _simulation.Width + x;
            var owner = _simulation.GetTerritory(x, z);
            changed |= _territoryOwnership[index] != owner;
            _territoryOwnership[index] = owner;
        }
        if (!changed) return;
        _hasTerritorySnapshot = true;

        var borders = new List<(Vector3 Position, int FirstOwner, int SecondOwner)>();
        for (var z = 0; z < _simulation.Height; z++)
        for (var x = 0; x < _simulation.Width; x++)
        {
            var owner = _territoryOwnership[z * _simulation.Width + x];
            if (x + 1 < _simulation.Width && owner != _territoryOwnership[z * _simulation.Width + x + 1] &&
                ((x + z) % 3 == 0 || z % 4 == 0))
                AddBoundaryPost(owner, _territoryOwnership[z * _simulation.Width + x + 1], new Vector3(x + 1, 0, z + 0.5f));
            if (z + 1 < _simulation.Height && owner != _territoryOwnership[(z + 1) * _simulation.Width + x] &&
                ((x + z) % 3 == 0 || x % 4 == 0))
                AddBoundaryPost(owner, _territoryOwnership[(z + 1) * _simulation.Width + x], new Vector3(x + 0.5f, 0, z + 1));
            if (owner > 0 && x == 0 && (z % 3 == 0 ||
                z > 0 && _territoryOwnership[(z - 1) * _simulation.Width] != owner ||
                z + 1 < _simulation.Height && _territoryOwnership[(z + 1) * _simulation.Width] != owner))
                AddBoundaryPost(owner, 0, new Vector3(0.18f, 0, z + 0.5f));
            if (owner > 0 && x == _simulation.Width - 1 && (z % 3 == 0 ||
                z > 0 && _territoryOwnership[(z - 1) * _simulation.Width + x] != owner ||
                z + 1 < _simulation.Height && _territoryOwnership[(z + 1) * _simulation.Width + x] != owner))
                AddBoundaryPost(owner, 0, new Vector3(_simulation.Width - 0.18f, 0, z + 0.5f));
            if (owner > 0 && z == 0 && (x % 3 == 0 ||
                x > 0 && _territoryOwnership[x - 1] != owner ||
                x + 1 < _simulation.Width && _territoryOwnership[x + 1] != owner))
                AddBoundaryPost(owner, 0, new Vector3(x + 0.5f, 0, 0.18f));
            if (owner > 0 && z == _simulation.Height - 1 && (x % 3 == 0 ||
                x > 0 && _territoryOwnership[z * _simulation.Width + x - 1] != owner ||
                x + 1 < _simulation.Width && _territoryOwnership[z * _simulation.Width + x + 1] != owner))
                AddBoundaryPost(owner, 0, new Vector3(x + 0.5f, 0, _simulation.Height - 0.18f));
        }

        _territoryPosts?.QueueFree();
        _territoryPosts = new Node3D { Name = "TerritoryBoundaryPosts" };
        foreach (var (position, firstOwner, secondOwner) in borders)
        {
            var contested = firstOwner > 0 && secondOwner > 0;
            var flagCount = contested ? 2 : 1;
            var post = new Node3D { Position = position };
            var footing = new MeshInstance3D
            {
                Position = new Vector3(0, 0.08f, 0),
                Mesh = new CylinderMesh { TopRadius = 0.19f, BottomRadius = 0.22f, Height = 0.16f, RadialSegments = 7 },
            };
            footing.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("ad956c"), Roughness = 1 });
            post.AddChild(footing);
            var pole = new MeshInstance3D
            {
                Position = new Vector3(0, 0.72f, 0),
                Mesh = new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.075f, Height = 1.2f, RadialSegments = 6 },
            };
            pole.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("795638"), Roughness = 1 });
            post.AddChild(pole);
            for (var flagIndex = 0; flagIndex < flagCount; flagIndex++)
            {
                var owner = contested
                    ? (flagIndex == 0 ? firstOwner : secondOwner)
                    : firstOwner > 0 ? firstOwner : secondOwner;
                var color = TeamColor(owner);
                var pennant = new MeshInstance3D
                {
                    Position = new Vector3(contested ? 0.08f + flagIndex * 0.27f : 0.2f, 1.12f, 0),
                    Mesh = new BoxMesh
                    {
                        Size = contested ? new Vector3(0.24f, 0.2f, 0.055f) : new Vector3(0.4f, 0.27f, 0.055f),
                    },
                };
                pennant.SetSurfaceOverrideMaterial(0, new StandardMaterial3D
                {
                    AlbedoColor = color,
                    Emission = color * 0.12f,
                    Roughness = 0.8f,
                });
                post.AddChild(pennant);
            }
            _territoryPosts.AddChild(post);
        }
        _world.AddChild(_territoryPosts);

        void AddBoundaryPost(int firstOwner, int secondOwner, Vector3 position)
        {
            if (firstOwner != secondOwner && (firstOwner > 0 || secondOwner > 0))
                borders.Add((position, firstOwner, secondOwner));
        }
    }

    private static Color TeamColor(int ownerId) =>
        ownerId == LocalPlayerId ? new Color("4c91c5") : new Color("d76560");

    private VisualParts CreateVisual(Entity entity)
    {
        var root = new Node3D { Name = $"{entity.Kind}-{entity.Id}" };
        var unit = UnitDefinitions.All.ContainsKey(entity.Kind);
        var building = BuildingDefinitions.All.ContainsKey(entity.Kind) || entity.Kind == EntityKind.ConstructionSite;
        var constructionSite = entity.Kind == EntityKind.ConstructionSite;
        var buildingKind = constructionSite ? entity.ConstructionKind ?? EntityKind.Residence : entity.Kind;
        var definition = BuildingDefinitions.All.GetValueOrDefault(buildingKind);
        var footprintWidth = building ? definition?.FootprintWidth ?? 3 : 1;
        var footprintHeight = building ? definition?.FootprintHeight ?? 3 : 1;
        var isTower = buildingKind is EntityKind.GuardTower or EntityKind.SmallTower or EntityKind.LargeTower or
            EntityKind.LookoutTower;
        var isFortress = buildingKind is EntityKind.Headquarters or EntityKind.Castle;
        var isTallBuilding = isTower || isFortress;
        var centerOffset = building
            ? new Vector3(footprintWidth * 0.5f, 0, footprintHeight * 0.5f)
            : Vector3.Zero;
        var bodyHeight = constructionSite ? 0.2f
            : isFortress ? 2.45f
            : isTower ? 1.95f
            : 1.5f;
        var isTree = entity.Kind == EntityKind.Tree;
        var isStone = entity.Kind == EntityKind.StoneDeposit;
        var isSiegeEngine = entity.Kind == EntityKind.Catapult;
        var body = new MeshInstance3D
        {
            Mesh = unit
                ? isSiegeEngine
                    ? new BoxMesh { Size = new Vector3(0.95f, 0.48f, 0.62f) }
                    : new CapsuleMesh { Radius = 0.31f, Height = 1.25f, RadialSegments = 8, Rings = 4 }
                : building
                    ? isTower
                        ? new CylinderMesh
                        {
                            TopRadius = Math.Min(footprintWidth, footprintHeight) * 0.31f,
                            BottomRadius = Math.Min(footprintWidth, footprintHeight) * 0.4f,
                            Height = bodyHeight,
                            RadialSegments = 8,
                        }
                        : new BoxMesh { Size = new Vector3(footprintWidth * 0.78f, bodyHeight, footprintHeight * 0.78f) }
                    : isTree
                        ? new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.22f, Height = 1.35f, RadialSegments = 6 }
                        : new SphereMesh { Radius = isStone ? 0.68f : 0.42f, RadialSegments = 7, Rings = 4 },
            Position = new Vector3(0, unit ? isSiegeEngine ? 0.42f : 0.72f : building ? bodyHeight * 0.5f : 0.68f, 0),
        };
        var color = unit || building
            ? constructionSite ? new Color("c7a978") : unit ? TeamColor(entity.OwnerPlayerId) : new Color("d9c49b")
            : isTree ? new Color("79563d")
            : isStone ? new Color("a7a99d")
            : new Color("dfbd72");
        body.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = color, Roughness = 0.9f });
        root.AddChild(body);
        if (unit && !isSiegeEngine)
        {
            var head = new MeshInstance3D
            {
                Position = new Vector3(0, 1.45f, 0),
                Mesh = new SphereMesh { Radius = 0.23f, Height = 0.4f, RadialSegments = 8, Rings = 4 },
            };
            head.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("f1d2a4"), Roughness = 0.9f });
            root.AddChild(head);
            var cap = new MeshInstance3D
            {
                Position = new Vector3(0, 1.63f, 0),
                Mesh = new SphereMesh { Radius = 0.25f, Height = 0.2f, RadialSegments = 7, Rings = 3 },
            };
            cap.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = TeamColor(entity.OwnerPlayerId), Roughness = 0.9f });
            root.AddChild(cap);
        }
        if (entity.Kind is EntityKind.Swordsman or EntityKind.Captain)
        {
            var shield = new MeshInstance3D
            {
                Position = new Vector3(-0.4f, 0.82f, 0.08f),
                RotationDegrees = new Vector3(90, 0, 0),
                Mesh = new CylinderMesh { TopRadius = 0.28f, BottomRadius = 0.28f, Height = 0.12f, RadialSegments = 6 },
            };
            shield.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("b7834e"), Roughness = 1 });
            root.AddChild(shield);
            var blade = new MeshInstance3D
            {
                Position = new Vector3(0.38f, 1.02f, 0.1f),
                RotationDegrees = new Vector3(0, 0, -18),
                Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.72f, 0.08f) },
            };
            blade.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("d9d9c7"), Metallic = 0.25f });
            root.AddChild(blade);
        }
        else if (entity.Kind == EntityKind.Archer)
        {
            var bow = new MeshInstance3D
            {
                Position = new Vector3(0.38f, 1.0f, 0.08f),
                RotationDegrees = new Vector3(90, 0, 0),
                Mesh = new TorusMesh { InnerRadius = 0.13f, OuterRadius = 0.19f, RingSegments = 6, Rings = 10 },
            };
            bow.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("805b3d"), Roughness = 1 });
            root.AddChild(bow);
        }
        else if (isSiegeEngine)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var wheel = new MeshInstance3D
                {
                    Position = new Vector3(side * 0.38f, 0.28f, 0.24f),
                    RotationDegrees = new Vector3(90, 0, 0),
                    Mesh = new CylinderMesh { TopRadius = 0.28f, BottomRadius = 0.28f, Height = 0.12f, RadialSegments = 8 },
                };
                wheel.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("805b3d"), Roughness = 1 });
                root.AddChild(wheel);
            }
            var arm = new MeshInstance3D
            {
                Position = new Vector3(0, 0.9f, -0.02f),
                RotationDegrees = new Vector3(0, 0, -28),
                Mesh = new BoxMesh { Size = new Vector3(0.12f, 1.0f, 0.12f) },
            };
            arm.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("a98254"), Roughness = 1 });
            root.AddChild(arm);
            var stone = new MeshInstance3D
            {
                Position = new Vector3(0, 1.22f, -0.07f),
                Mesh = new SphereMesh { Radius = 0.24f, RadialSegments = 6, Rings = 3 },
            };
            stone.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("a7a99d"), Roughness = 1 });
            root.AddChild(stone);
        }
        if (isTree)
        {
            foreach (var (position, radius, canopyColor) in new[]
            {
                (new Vector3(0, 1.55f, 0), 0.78f, "629b58"),
                (new Vector3(-0.2f, 2.0f, 0.05f), 0.58f, "79ad61"),
                (new Vector3(0.22f, 1.88f, -0.12f), 0.52f, "548b4e"),
            })
            {
                var canopy = new MeshInstance3D
                {
                    Position = position,
                    Mesh = new SphereMesh { Radius = radius, RadialSegments = 7, Rings = 4 },
                };
                canopy.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color(canopyColor), Roughness = 1 });
                root.AddChild(canopy);
            }
        }
        if (isStone)
        {
            foreach (var (position, radius) in new[]
            {
                (new Vector3(-0.48f, 0.3f, 0.35f), 0.36f),
                (new Vector3(0.45f, 0.24f, -0.3f), 0.3f),
            })
            {
                var chip = new MeshInstance3D
                {
                    Position = position,
                    RotationDegrees = new Vector3(8, 24, -12),
                    Mesh = new SphereMesh { Radius = radius, Height = radius * 1.6f, RadialSegments = 6, Rings = 3 },
                };
                chip.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("c1c0b3"), Roughness = 1 });
                root.AddChild(chip);
            }
        }
        if (building && !constructionSite)
        {
            var roofColor = buildingKind switch
            {
                EntityKind.Residence or EntityKind.SmallResidence or EntityKind.MediumResidence or EntityKind.LargeResidence =>
                    new Color("b66a45"),
                EntityKind.Woodcutter or EntityKind.Forester or EntityKind.GrainFarm or EntityKind.LivestockFarm =>
                    new Color("718d4f"),
                EntityKind.Sawmill or EntityKind.Stonecutter or EntityKind.StoneMine or EntityKind.IronMine or
                    EntityKind.CoalMine or EntityKind.GoldMine => new Color("687d8b"),
                EntityKind.Barracks or EntityKind.GuardTower or EntityKind.SmallTower or EntityKind.LargeTower or
                    EntityKind.Castle => new Color("984e47"),
                _ => new Color("b68a50"),
            };
            var roof = new MeshInstance3D
            {
                Position = new Vector3(0, bodyHeight + 0.36f, 0),
                Mesh = new CylinderMesh
                {
                    TopRadius = 0.05f,
                    BottomRadius = isTower ? 0.9f : 1.45f,
                    Height = isTower ? 0.68f : 0.75f,
                    RadialSegments = 6,
                },
                Scale = isTower ? Vector3.One : new Vector3(footprintWidth / 3f, 1, footprintHeight / 3f),
            };
            roof.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = roofColor });
            root.AddChild(roof);
            AddBuildingSilhouette(root, buildingKind, footprintWidth, footprintHeight, bodyHeight, isTower, isFortress);
            var front = footprintHeight * 0.39f;
            var door = new MeshInstance3D
            {
                Position = new Vector3(0, 0.33f, front),
                Mesh = new BoxMesh { Size = new Vector3(0.32f, 0.62f, 0.08f) },
            };
            door.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("805b3d"), Roughness = 1 });
            root.AddChild(door);
            foreach (var side in new[] { -1f, 1f })
            {
                var window = new MeshInstance3D
                {
                    Position = new Vector3(side * footprintWidth * 0.2f, 0.98f, front + 0.005f),
                    Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.22f, 0.045f) },
                };
                window.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("8fc2c0"), Roughness = 0.7f });
                root.AddChild(window);
            }
            AddTeamPennant(root, entity.OwnerPlayerId, new Vector3(0, bodyHeight + (isTower ? 1.15f : 1.0f), 0));
        }
        else if (constructionSite)
        {
            foreach (var angle in new[] { -0.5f, 0.5f })
            {
                var timber = new MeshInstance3D
                {
                    Position = new Vector3(0, 0.28f, 0),
                    RotationDegrees = new Vector3(0, angle * 90f, 0),
                    Mesh = new BoxMesh { Size = new Vector3(footprintWidth * 0.72f, 0.09f, 0.12f) },
                };
                timber.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("a77b4e"), Roughness = 1 });
                root.AddChild(timber);
            }
        }
        var ring = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.52f, OuterRadius = 0.62f },
            Position = new Vector3(0, 0.1f, 0),
            Scale = building ? new Vector3(footprintWidth * 0.72f, 1, footprintHeight * 0.72f) : Vector3.One,
            Visible = false,
        };
        ring.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("f5d875"), Emission = new Color("8f6e2b") });
        root.AddChild(ring);
        var healthBarPosition = new Vector3(0, building ? bodyHeight + 1.45f : 2.45f, 0);
        var healthBack = CreateBarMesh(new Color("2c201b"), healthBarPosition);
        var healthFill = CreateBarMesh(entity.OwnerPlayerId == LocalPlayerId ? new Color("79d16f") : new Color("df6258"),
            healthBarPosition);
        root.AddChild(healthBack);
        root.AddChild(healthFill);
        var cargo = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.55f, 0.55f, 0.55f) },
            Position = new Vector3(0.38f, 1.35f, 0.25f),
            Visible = false,
        };
        cargo.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("a96f3e") });
        root.AddChild(cargo);
        return new VisualParts(root, body, ring, healthBack, healthFill, cargo, centerOffset);
    }

    private static void AddTeamPennant(Node3D root, int ownerId, Vector3 position)
    {
        if (ownerId <= 0) return;
        var color = TeamColor(ownerId);
        var pole = new MeshInstance3D
        {
            Position = position + new Vector3(0, 0.24f, 0),
            Mesh = new CylinderMesh { TopRadius = 0.025f, BottomRadius = 0.04f, Height = 0.48f, RadialSegments = 5 },
        };
        pole.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("795638"), Roughness = 1 });
        root.AddChild(pole);
        var flag = new MeshInstance3D
        {
            Position = position + new Vector3(0.12f, 0.38f, 0),
            Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.16f, 0.035f) },
        };
        flag.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = color, Emission = color * 0.1f });
        root.AddChild(flag);
    }

    private static void AddBuildingSilhouette(
        Node3D root, EntityKind kind, int width, int depth, float bodyHeight, bool tower, bool fortress)
    {
        if (tower)
        {
            for (var cornerX = -1; cornerX <= 1; cornerX += 2)
            for (var cornerZ = -1; cornerZ <= 1; cornerZ += 2)
            {
                var merlon = new MeshInstance3D
                {
                    Position = new Vector3(cornerX * 0.31f, bodyHeight + 0.12f, cornerZ * 0.31f),
                    Mesh = new BoxMesh { Size = new Vector3(0.2f, 0.24f, 0.2f) },
                };
                merlon.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("d9c49b"), Roughness = 1 });
                root.AddChild(merlon);
            }
        }

        if (fortress)
        {
            for (var cornerX = -1; cornerX <= 1; cornerX += 2)
            for (var cornerZ = -1; cornerZ <= 1; cornerZ += 2)
            {
                var x = cornerX * width * 0.29f;
                var z = cornerZ * depth * 0.29f;
                var turret = new MeshInstance3D
                {
                    Position = new Vector3(x, 1.8f, z),
                    Mesh = new CylinderMesh { TopRadius = 0.25f, BottomRadius = 0.32f, Height = 2.0f, RadialSegments = 7 },
                };
                turret.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("d9c49b"), Roughness = 1 });
                root.AddChild(turret);
                var cap = new MeshInstance3D
                {
                    Position = new Vector3(x, 2.9f, z),
                    Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.4f, Height = 0.55f, RadialSegments = 6 },
                };
                cap.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("984e47"), Roughness = 1 });
                root.AddChild(cap);
            }
            return;
        }

        if (kind == EntityKind.Mill)
        {
            var sailPosition = new Vector3(0, bodyHeight + 1.35f, depth * 0.34f);
            foreach (var rotation in new[] { -45f, 45f })
            {
                var sail = new MeshInstance3D
                {
                    Position = sailPosition,
                    RotationDegrees = new Vector3(0, 0, rotation),
                    Mesh = new BoxMesh { Size = new Vector3(0.14f, 1.35f, 0.12f) },
                };
                sail.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("e4d1a2"), Roughness = 1 });
                root.AddChild(sail);
            }
            return;
        }

        if (kind == EntityKind.Storage)
        {
            for (var side = -1; side <= 1; side += 2)
            {
                var silo = new MeshInstance3D
                {
                    Position = new Vector3(side * 0.56f, 0.78f, -depth * 0.27f),
                    Mesh = new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.4f, Height = 1.55f, RadialSegments = 8 },
                };
                silo.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("bba579"), Roughness = 1 });
                root.AddChild(silo);
            }
            return;
        }

        if (kind is EntityKind.GrainFarm or EntityKind.LivestockFarm)
        {
            var fieldColor = new Color(kind == EntityKind.GrainFarm ? "d9ae55" : "83a866");
            for (var row = 0; row < 3; row++)
            for (var column = -1; column <= 1; column++)
            {
                var crop = new MeshInstance3D
                {
                    Position = new Vector3(column * 0.3f, 0.26f, depth * 0.5f + row * 0.2f),
                    Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.075f, Height = 0.52f, RadialSegments = 5 },
                };
                crop.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = fieldColor, Roughness = 1 });
                root.AddChild(crop);
            }
            return;
        }

        if (kind is EntityKind.Sawmill or EntityKind.Woodcutter)
        {
            for (var row = 0; row < 3; row++)
            {
                var log = new MeshInstance3D
                {
                    Position = new Vector3(0, 0.22f + row * 0.15f, depth * 0.43f),
                    RotationDegrees = new Vector3(0, 0, 90),
                    Mesh = new CylinderMesh { TopRadius = 0.13f, BottomRadius = 0.13f, Height = width * 0.55f, RadialSegments = 7 },
                };
                log.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("a4774d"), Roughness = 1 });
                root.AddChild(log);
            }
            return;
        }

        if (kind is EntityKind.StoneMine or EntityKind.IronMine or EntityKind.CoalMine or EntityKind.GoldMine or
            EntityKind.IronSmelter or EntityKind.GoldSmelter or EntityKind.ToolSmith or EntityKind.WeaponSmith)
        {
            var chimney = new MeshInstance3D
            {
                Position = new Vector3(width * 0.27f, bodyHeight + 0.35f, -depth * 0.25f),
                Mesh = new CylinderMesh { TopRadius = 0.2f, BottomRadius = 0.28f, Height = 1.0f, RadialSegments = 7 },
            };
            chimney.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("795c4c"), Roughness = 1 });
            root.AddChild(chimney);
        }
    }

    private static MeshInstance3D CreateBarMesh(Color color, Vector3 position)
    {
        var bar = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.9f, 0.08f, 0.08f) },
            Position = position,
        };
        bar.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded });
        return bar;
    }

    private void AddCommandMarker(Vec2 position, bool attack)
    {
        if (_world is null) return;
        var marker = new Node3D
        {
            Name = attack ? "AttackMarker" : "MoveMarker",
            Position = new Vector3((float)position.X, 0.12f, (float)position.Y),
        };
        var color = attack ? new Color("ec6153") : new Color("f4d36d");
        var ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.7f, OuterRadius = 0.82f } };
        ring.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = color, Emission = color });
        marker.AddChild(ring);
        var pin = new MeshInstance3D
        {
            Position = new Vector3(0, 0.65f, 0),
            Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.04f, Height = 1.2f },
        };
        pin.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = color, Emission = color });
        marker.AddChild(pin);
        _world.AddChild(marker);
        _commandMarkers.Add((marker, 2.2f));
    }

    private void UpdateCommandMarkers(float delta)
    {
        for (var index = _commandMarkers.Count - 1; index >= 0; index--)
        {
            var (node, remaining) = _commandMarkers[index];
            remaining -= delta;
            if (remaining <= 0)
            {
                node.QueueFree();
                _commandMarkers.RemoveAt(index);
            }
            else
                _commandMarkers[index] = (node, remaining);
        }
    }

    private void ArmBuildingPlacement(EntityKind kind)
    {
        _buildingToPlace = kind;
        _placingBuilding = true;
        CreatePlacementPreview(kind);
        SetNotice($"Placing {BuildingDefinitions.All[kind].DisplayName}: green is valid, red is invalid. Esc cancels.");
    }

    private void CreatePlacementPreview(EntityKind kind)
    {
        ClearPlacementPreview();
        if (_world is null) return;
        var definition = BuildingDefinitions.All[kind];
        var width = definition.FootprintWidth;
        var height = definition.FootprintHeight;
        _placementPreview = new Node3D { Name = "BuildingPlacementPreview" };
        _placementPreviewFootprint = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(width, 0.08f, height) },
            Position = new Vector3(width * 0.5f, 0.05f, height * 0.5f),
        };
        _placementPreviewBody = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(width * 0.78f, 0.3f, height * 0.78f) },
            Position = new Vector3(width * 0.5f, 0.24f, height * 0.5f),
        };
        _placementPreviewMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color("dc625b", 0.54f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        _placementPreviewBody.SetSurfaceOverrideMaterial(0, _placementPreviewMaterial);
        _placementPreviewFootprint.SetSurfaceOverrideMaterial(0, _placementPreviewMaterial);
        _placementPreview.AddChild(_placementPreviewFootprint);
        _placementPreview.AddChild(_placementPreviewBody);
        _world.AddChild(_placementPreview);
    }

    private void UpdatePlacementPreview()
    {
        if (!_placingBuilding || _placementPreview is null || _placementPreviewMaterial is null || _simulation is null)
            return;
        if (!TryGetMapPosition(GetViewport().GetMousePosition(), out var point))
        {
            _placementPreview.Visible = false;
            return;
        }

        var anchor = new Vec2(Math.Floor(point.X), Math.Floor(point.Y));
        _placementPreview.Position = new Vector3((float)anchor.X, 0, (float)anchor.Y);
        _placementPreview.Visible = true;
        var anchorChanged = !_placementPreviewAnchor.HasValue ||
                            _placementPreviewAnchor.Value.X != anchor.X ||
                            _placementPreviewAnchor.Value.Y != anchor.Y;
        if (!anchorChanged && _placementPreviewValidationTick == _simulation.Tick) return;
        _placementPreviewAnchor = anchor;
        _placementPreviewValidationTick = _simulation.Tick;
        var valid = _simulation.IsValidBuildingPosition(_buildingToPlace, LocalPlayerId, anchor);
        if (_placementPreviewIsValid != valid)
        {
            _placementPreviewMaterial.AlbedoColor = valid
                ? new Color("58bd78", 0.5f)
                : new Color("dc625b", 0.54f);
            _placementPreviewIsValid = valid;
        }
    }

    private void ClearPlacementPreview()
    {
        _placementPreview?.QueueFree();
        _placementPreview = null;
        _placementPreviewBody = null;
        _placementPreviewFootprint = null;
        _placementPreviewMaterial = null;
        _placementPreviewAnchor = null;
        _placementPreviewValidationTick = -1;
        _placementPreviewIsValid = null;
    }

    private void StopSelected()
    {
        if (_selected.Count == 0 || _simulation is null) return;
        SetNotice(_simulation.SubmitCommand(new StopUnitsCommand(LocalPlayerId, _selected.ToArray()))
            ? "Stop order submitted." : "Stop order rejected.");
    }

    private void RefreshSelection()
    {
        if (_selectionLabel is null || _selectionActions is null) return;
        _selectionUpdates.Clear();
        foreach (var child in _selectionActions.GetChildren())
        {
            _selectionActions.RemoveChild(child);
            child.QueueFree();
        }
        var entities = _selected.Where(id => _simulation!.Entities.ContainsKey(id)).Select(id => _simulation!.Entities[id]).ToArray();
        _selectionLabel.Text = entities.Length == 0 ? "Nothing selected" : DescribeSelectionGroup(entities);
        if (_selectionPanel is not null) _selectionPanel.Visible = entities.Length > 0;
        if (_buildPanel is not null) _buildPanel.Visible = entities.Length == 0 && _buildMenuOpen;
        if (entities.Length == 0)
        {
            _selectionPickerPage = 0;
            _selectionUnitPage = 0;
            return;
        }
        if (entities.Length > 1 && entities.Any(entity => !UnitDefinitions.All.ContainsKey(entity.Kind)))
        {
            _selectionPickerPage = Math.Clamp(_selectionPickerPage, 0, (entities.Length - 1) / SelectionPageSize);
            AddSelectionPageControls(_selectionActions, entities.Length, _selectionPickerPage, page =>
            {
                _selectionPickerPage = page;
                RefreshSelection();
            });
            var picker = new HBoxContainer();
            _selectionActions.AddChild(picker);
            foreach (var entity in entities.Skip(_selectionPickerPage * SelectionPageSize).Take(SelectionPageSize))
            {
                var selectedEntity = entity;
                AddActionButton(picker, DisplayEntityName(entity), () =>
                {
                    _selected.Clear();
                    _selected.Add(selectedEntity.Id);
                    RefreshSelection();
                });
            }
        }
        var first = entities[0];
        var army = entities.Where(entity => UnitDefinitions.All.ContainsKey(entity.Kind)).ToArray();
        if (army.Length > 0)
        {
            BuildArmySelectionPanel(entities, army);
            UpdateSelectionDetails();
            return;
        }

        var site = entities.FirstOrDefault(entity => entity.OwnerPlayerId == LocalPlayerId &&
                     entity.Kind == EntityKind.ConstructionSite);
        if (site is not null)
        {
            BuildConstructionSelectionPanel(site);
            UpdateSelectionDetails();
            return;
        }

        var selectedBuilding = entities.FirstOrDefault(entity => entity.OwnerPlayerId == LocalPlayerId &&
                     BuildingDefinitions.All.TryGetValue(entity.Kind, out _));
        if (selectedBuilding is not null)
        {
            BuildProductionBuildingSelectionPanel(selectedBuilding);
        }
        else
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            _selectionActions.AddChild(row);
            var portrait = new PanelContainer { CustomMinimumSize = new Vector2(92, 0) };
            var portraitStyle = new StyleBoxFlat { BgColor = new Color("f2ddb1"), BorderColor = new Color("b48a4e") };
            portraitStyle.SetBorderWidthAll(1);
            portraitStyle.SetCornerRadiusAll(12);
            portrait.AddThemeStyleboxOverride("panel", portraitStyle);
            row.AddChild(portrait);
            var text = new VBoxContainer();
            row.AddChild(text);
            AddLabel(text, DisplayEntityName(first), 18, new Color("704b35"));
            AddLabel(text, $"{first.Health}/{first.MaxHealth} HP", 13, new Color("463b2b"));
            AddSelectionHealthBar(text, first);
            var actions = new HBoxContainer();
            _selectionActions.AddChild(actions);
            AddActionButton(actions, "Construction menu", ShowConstructionMenu);
        }
        UpdateSelectionDetails();
    }

    private void BuildProductionBuildingSelectionPanel(Entity building)
    {
        if (!BuildingDefinitions.All.TryGetValue(building.Kind, out var definition)) return;
        var root = new HBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        _selectionActions.AddChild(root);

        var portrait = new PanelContainer { CustomMinimumSize = new Vector2(92, 0) };
        var portraitStyle = new StyleBoxFlat { BgColor = new Color("f2ddb1"), BorderColor = new Color("b48a4e") };
        portraitStyle.SetBorderWidthAll(1);
        portraitStyle.SetCornerRadiusAll(12);
        portrait.AddThemeStyleboxOverride("panel", portraitStyle);
        var portraitContent = new VBoxContainer();
        portrait.AddChild(portraitContent);
        portraitContent.AddChild(AddBuildingIllustration(building.Kind));
        AddLabel(portraitContent, definition.DisplayName, 16, new Color("704b35"));
        var workers = AddLabel(portraitContent, "", 11, new Color("463b2b"));
        _selectionUpdates.Add(() => workers.Text = $"{building.AssignedWorkerIds.Count}/{definition.WorkerRequirement} workers");
        root.AddChild(portrait);

        var recipeColumn = new VBoxContainer();
        recipeColumn.CustomMinimumSize = new Vector2(195, 0);
        recipeColumn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        root.AddChild(recipeColumn);
        AddLabel(recipeColumn, "Production", 13, new Color("704b35"));
        if (definition.Recipes.Count > 0)
        {
            var recipe = definition.Recipes[0];
            var recipeRow = new HBoxContainer();
            recipeRow.AddThemeConstantOverride("separation", 5);
            recipeColumn.AddChild(recipeRow);
            AddLabel(recipeRow, "Needs", 11, new Color("704b35"));
            foreach (var input in recipe.Inputs.OrderBy(pair => pair.Key))
            {
                var card = new VBoxContainer();
                card.CustomMinimumSize = new Vector2(34, 40);
                card.AddChild(AddResourceShape(input.Key));
                var amount = AddLabel(card, "", 11);
                _selectionUpdates.Add(() =>
                {
                    var available = building.Inventory.GetAvailable(input.Key);
                    amount.Text = $"{available}/{input.Value}";
                    amount.AddThemeColorOverride("font_color", available >= input.Value ? new Color("463b2b") : new Color("c85b53"));
                });
                recipeRow.AddChild(card);
            }
            AddLabel(recipeRow, "→", 18, new Color("704b35"));
            AddLabel(recipeRow, "Makes", 11, new Color("704b35"));
            foreach (var output in recipe.Outputs.OrderBy(pair => pair.Key))
            {
                var card = new VBoxContainer();
                card.CustomMinimumSize = new Vector2(34, 40);
                card.AddChild(AddResourceShape(output.Key));
                AddLabel(card, output.Value.ToString(), 11, new Color("463b2b"));
                recipeRow.AddChild(card);
            }
            AddSelectionProgress(recipeColumn, "Production", () => building.ProductionProgress);
            var problemLabel = AddLabel(recipeColumn, "", 12);
            _selectionUpdates.Add(() =>
            {
                var problem = !building.IsEnabled ? "Paused" : building.CurrentTask switch
                {
                    "MissingWorkers" => "Waiting for workers",
                    "MissingResources" => "Waiting for resources",
                    "Operational" => "Operating",
                    _ => "Ready",
                };
                problemLabel.Text = problem;
                problemLabel.AddThemeColorOverride("font_color",
                    problem == "Operating" || problem == "Ready" ? new Color("68733a") : new Color("c85b53"));
            });
        }
        else
        {
            AddLabel(recipeColumn, "No production recipe", 12, new Color("704b35"));
            var health = AddLabel(recipeColumn, "", 12, new Color("463b2b"));
            _selectionUpdates.Add(() => health.Text = $"{building.Health}/{building.MaxHealth} HP");
            AddSelectionHealthBar(recipeColumn, building);
        }

        var right = new VBoxContainer();
        right.CustomMinimumSize = new Vector2(175, 0);
        root.AddChild(right);
        if (definition.Recipes.Count > 0)
        {
            var priorityLabel = AddLabel(right, "", 11, new Color("704b35"));
            _selectionUpdates.Add(() => priorityLabel.Text = $"Priority {building.ProductionPriority}");
            var priority = new HBoxContainer();
            right.AddChild(priority);
            AddActionButton(priority, "Low", () => Submit(new SetProductionPriorityCommand(LocalPlayerId, building.Id, 50)));
            AddActionButton(priority, "Mid", () => Submit(new SetProductionPriorityCommand(LocalPlayerId, building.Id, 100)));
            AddActionButton(priority, "High", () => Submit(new SetProductionPriorityCommand(LocalPlayerId, building.Id, 200)));
            AddActionButton(priority, "+10", () => Submit(new SetProductionPriorityCommand(LocalPlayerId, building.Id, Math.Min(1000, building.ProductionPriority + 10))));
        }
        if (building.Kind == EntityKind.Barracks)
        {
            AddActionButton(right, "Recruit swordsman", () => Submit(new RecruitUnitCommand(LocalPlayerId, building.Id, EntityKind.Swordsman)));
            AddActionButton(right, "Recruit archer", () => Submit(new RecruitUnitCommand(LocalPlayerId, building.Id, EntityKind.Archer)));
        }
        if (definition.Recipes.Count > 0)
        {
            var pause = AddActionButton(right, "", () =>
                Submit(new SetBuildingEnabledCommand(LocalPlayerId, building.Id, !building.IsEnabled)));
            _selectionUpdates.Add(() => pause.Text = building.IsEnabled ? "Pause [P]" : "Resume [P]");
        }
        if (definition.WorkerRequirement > 0)
            AddActionButton(right, "Assign available worker", () =>
            {
                var worker = _simulation!.Entities.Values.OrderBy(entity => entity.Id).FirstOrDefault(entity =>
                    entity.OwnerPlayerId == LocalPlayerId && entity.Profession == Profession.FreeSettler && entity.AssignedWorkerId is null);
                if (worker is null)
                {
                    SetNotice("No free settler available to assign.");
                    return;
                }
                Submit(new SetWorkforceAssignmentCommand(LocalPlayerId, building.Id, worker.Id));
            });
        AddActionButton(right, "Demolish [Del]", () =>
            Submit(new DemolishBuildingCommand(LocalPlayerId, building.Id)));
        AddActionButton(right, "Construction menu", ShowConstructionMenu);
    }

    private void BuildConstructionSelectionPanel(Entity site)
    {
        var root = new HBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        _selectionActions.AddChild(root);

        var portrait = new PanelContainer { CustomMinimumSize = new Vector2(92, 0) };
        var portraitStyle = new StyleBoxFlat { BgColor = new Color("f2ddb1"), BorderColor = new Color("b48a4e") };
        portraitStyle.SetBorderWidthAll(1);
        portraitStyle.SetCornerRadiusAll(12);
        portrait.AddThemeStyleboxOverride("panel", portraitStyle);
        var portraitContent = new VBoxContainer();
        portrait.AddChild(portraitContent);
        var kind = site.ConstructionKind ?? EntityKind.Residence;
        portraitContent.AddChild(AddBuildingIllustration(kind));
        AddLabel(portraitContent, BuildingDefinitions.All.TryGetValue(kind, out var definition) ? definition.DisplayName : "Construction", 16, new Color("704b35"));
        AddLabel(portraitContent, "Building", 12, new Color("463b2b"));
        root.AddChild(portrait);

        var middle = new VBoxContainer { CustomMinimumSize = new Vector2(195, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        root.AddChild(middle);
        AddSelectionProgress(middle, "Progress", () => site.ConstructionProgress);
        AddLabel(middle, "Materials", 12, new Color("704b35"));
        var materials = new HBoxContainer();
        middle.AddChild(materials);
        foreach (var cost in (definition?.ConstructionCosts ?? site.ConstructionRemaining).OrderBy(pair => pair.Key))
        {
            var card = new VBoxContainer { CustomMinimumSize = new Vector2(48, 48) };
            card.AddChild(AddResourceShape(cost.Key));
            var amount = AddLabel(card, "", 12);
            _selectionUpdates.Add(() =>
            {
                var remaining = site.ConstructionRemaining.GetValueOrDefault(cost.Key);
                amount.Text = $"{cost.Value - remaining}/{cost.Value}";
                amount.AddThemeColorOverride("font_color", remaining > 0 ? new Color("c85b53") : new Color("463b2b"));
            });
            AddLabel(card, "delivered", 9, new Color("704b35"));
            materials.AddChild(card);
        }
        int BuilderCount() => site.AssignedWorkerIds.Count(workerId =>
            _simulation!.Entities.TryGetValue(workerId, out var worker) && worker.Profession == Profession.Builder);
        var builderLabel = AddLabel(middle, "", 12, new Color("463b2b"));
        _selectionUpdates.Add(() => builderLabel.Text = $"{BuilderCount()} builders assigned");

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(175, 0) };
        root.AddChild(right);
        var priorityLabel = AddLabel(right, "", 11, new Color("704b35"));
        _selectionUpdates.Add(() => priorityLabel.Text = $"Priority {site.ConstructionPriority}");
        var priority = new HBoxContainer();
        right.AddChild(priority);
        AddActionButton(priority, "Low", () => Submit(new SetConstructionPriorityCommand(LocalPlayerId, site.Id, 50)));
        AddActionButton(priority, "Mid", () => Submit(new SetConstructionPriorityCommand(LocalPlayerId, site.Id, 100)));
        AddActionButton(priority, "High", () => Submit(new SetConstructionPriorityCommand(LocalPlayerId, site.Id, 200)));
        AddActionButton(priority, "+10", () => Submit(new SetConstructionPriorityCommand(LocalPlayerId, site.Id, Math.Min(1000, site.ConstructionPriority + 10))));
        var builderButton = AddActionButton(right, "", () =>
        {
            if (BuilderCount() > 0)
                Submit(new SetWorkforceAssignmentCommand(LocalPlayerId, site.Id, null));
            else
                AssignBuilder(site.Id);
        });
        _selectionUpdates.Add(() => builderButton.Text = BuilderCount() > 0 ? "Release builder" : "Assign builder");
        AddActionButton(right, "Cancel [Del]", () =>
            Submit(new CancelConstructionCommand(LocalPlayerId, site.Id)));
        AddActionButton(right, "Construction menu", ShowConstructionMenu);
    }

    private void BuildArmySelectionPanel(Entity[] entities, Entity[] army)
    {
        _selectionUnitPage = Math.Clamp(_selectionUnitPage, 0, (army.Length - 1) / SelectionPageSize);
        var groupScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 30),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _selectionActions.AddChild(groupScroll);
        var groups = new HBoxContainer();
        groupScroll.AddChild(groups);
        var selectedIds = _selected.ToHashSet();
        foreach (var pair in _controlGroups.OrderBy(pair => pair.Key))
        {
            var count = pair.Value.Count(id => _simulation!.Entities.ContainsKey(id));
            if (count > 0)
            {
                var button = AddActionButton(groups, $"{pair.Key}  {count}", () =>
                {
                    _selected.Clear();
                    _selected.AddRange(pair.Value.Where(id => _simulation!.Entities.ContainsKey(id)).Distinct());
                    RefreshSelection();
                });
                button.CustomMinimumSize = new Vector2(48, 27);
                _selectionUpdates.Add(() =>
                {
                    var liveCount = pair.Value.Count(id => _simulation!.Entities.ContainsKey(id));
                    button.Text = $"{pair.Key}  {liveCount}";
                    button.Disabled = liveCount == 0;
                });
                if (pair.Value.Any(selectedIds.Contains)) button.Modulate = new Color("e7c66a");
            }
        }
        groupScroll.Visible = groups.GetChildCount() > 0;

        var root = new HBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        _selectionActions.AddChild(root);
        var unitColumn = new VBoxContainer();
        unitColumn.CustomMinimumSize = new Vector2(150, 0);
        unitColumn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        root.AddChild(unitColumn);
        AddLabel(unitColumn, army.Length == 1 ? DisplayEntityName(army[0]) : $"{army.Length} units", 13, new Color("704b35"));
        AddSelectionPageControls(unitColumn, army.Length, _selectionUnitPage, page =>
        {
            _selectionUnitPage = page;
            RefreshSelection();
        });
        if (army.Length == 1)
        {
            var unit = army[0];
            var info = AddLabel(unitColumn, "", 11, new Color("463b2b"));
            _selectionUpdates.Add(() =>
            {
                var order = unit.AttackTargetId is not null ? "Attacking" : unit.MoveTarget is not null ? "Moving" : unit.CurrentTask ?? "Idle";
                info.Text = $"{unit.Health}/{unit.MaxHealth} HP\nDamage {UnitDefinitions.All[unit.Kind].AttackDamage}\n{order}";
            });
            AddSelectionHealthBar(unitColumn, unit);
        }
        var tileScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(0, 64),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        unitColumn.AddChild(tileScroll);
        var tiles = new HBoxContainer();
        tiles.AddThemeConstantOverride("separation", 4);
        tileScroll.AddChild(tiles);
        foreach (var unit in army.Skip(_selectionUnitPage * SelectionPageSize).Take(SelectionPageSize))
        {
            var tile = new Button
            {
                Text = "",
                CustomMinimumSize = new Vector2(60, 55),
                TooltipText = DisplayEntityName(unit),
            };
            tile.Pressed += () =>
            {
                _selected.Clear();
                _selected.Add(unit.Id);
                RefreshSelection();
                FocusSelection();
            };
            tile.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("fff8ea"), new Color("b48a4e")));
            var tileContent = new VBoxContainer();
            tileContent.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            tileContent.MouseFilter = Control.MouseFilterEnum.Ignore;
            tile.AddChild(tileContent);
            var unitName = AddLabel(tileContent, DisplayEntityName(unit), 9, new Color("704b35"));
            unitName.ClipText = true;
            unitName.AutowrapMode = TextServer.AutowrapMode.Off;
            AddSelectionHealthBar(tileContent, unit, 40);
            var health = AddLabel(tileContent, "", 9, new Color("463b2b"));
            _selectionUpdates.Add(() => health.Text = $"{unit.Health}/{unit.MaxHealth}");
            tiles.AddChild(tile);
        }

        var orders = new VBoxContainer { CustomMinimumSize = new Vector2(150, 0), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        root.AddChild(orders);
        AddLabel(orders, "Orders", 12, new Color("704b35"));
        var orderGrid = new GridContainer { Columns = 3 };
        orders.AddChild(orderGrid);
        AddActionButton(orderGrid, "Move [M]", () =>
        {
            _attackMoveArmed = false;
            SetNotice("Move armed; right-click a destination.");
        });
        AddActionButton(orderGrid, "Attack [A]", () =>
        {
            _attackMoveArmed = true;
            SetNotice("Attack-move armed; right-click a destination.");
        });
        AddActionButton(orderGrid, "Stop [S]", StopSelected);
        AddActionButton(orderGrid, "Hold [H]", () => {}).Disabled = true;
        AddActionButton(orderGrid, "Patrol [P]", () => {}).Disabled = true;
        AddActionButton(orderGrid, "Follow [F]", () => {}).Disabled = true;
        AddActionButton(orders, "Focus [F]", FocusSelection);
        AddActionButton(orders, "Construction menu", ShowConstructionMenu);
        AddLabel(orders, "Shift + right-click: attack-move", 10, new Color("704b35")).AutowrapMode = TextServer.AutowrapMode.WordSmart;

        var stanceScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(125, 100),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
        };
        root.AddChild(stanceScroll);
        var stance = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        stanceScroll.AddChild(stance);
        AddLabel(stance, "Stance / Formation", 12, new Color("704b35"));
        AddActionButton(stance, "Stance unavailable", () => {}).Disabled = true;
        AddActionButton(stance, "Formation unavailable", () => {}).Disabled = true;
        if (army.Any(unit => unit.Kind == EntityKind.Priest))
        {
            AddLabel(stance, "Prayers unavailable", 12, new Color("c85b53"));
            foreach (var prayer in new[] { "Heal [Q]", "Blessing [W]", "Transmute [E]", "Growth [R]", "Courage [T]" })
                AddActionButton(stance, $"{prayer} — unavailable", () => {}).Disabled = true;
        }
    }

    private static void AddSelectionPageControls(Container parent, int count, int page, Action<int> selectPage)
    {
        if (count <= SelectionPageSize) return;
        var start = page * SelectionPageSize;
        var shown = Math.Min(SelectionPageSize, count - start);
        var row = new HBoxContainer();
        parent.AddChild(row);
        var previous = AddActionButton(row, "<", () => selectPage(page - 1));
        previous.CustomMinimumSize = new Vector2(28, 27);
        previous.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        previous.Disabled = page == 0;
        var label = AddLabel(row, $"{count - shown} hidden", 10, new Color("704b35"));
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        label.ClipText = true;
        label.TooltipText = $"Showing {start + 1}–{start + shown} of {count}";
        var next = AddActionButton(row, ">", () => selectPage(page + 1));
        next.CustomMinimumSize = new Vector2(28, 27);
        next.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        next.Disabled = start + shown == count;
    }

    private void AddSelectionProgress(Container parent, string label, Func<double> fraction)
    {
        var row = new HBoxContainer();
        parent.AddChild(row);
        AddLabel(row, label, 11, new Color("704b35"));
        var bar = AddSelectionBar(row, 60, 10);
        var value = AddLabel(row, "", 11, new Color("463b2b"));
        _selectionUpdates.Add(() =>
        {
            var current = Math.Clamp(fraction(), 0, 1);
            bar.Value = current * 100;
            value.Text = $"{current:P0}";
        });
    }

    private void AddSelectionHealthBar(Container parent, Entity entity, int width = 60)
    {
        var bar = AddSelectionBar(parent, width, 8);
        var fill = new StyleBoxFlat();
        fill.SetCornerRadiusAll(3);
        bar.AddThemeStyleboxOverride("fill", fill);
        _selectionUpdates.Add(() =>
        {
            var fraction = entity.MaxHealth > 0 ? (float)entity.Health / entity.MaxHealth : 0f;
            bar.Value = Math.Clamp(fraction, 0f, 1f) * 100;
            fill.BgColor = fraction > 0.5f ? new Color("68733a") : fraction > 0.25f ? new Color("d2a45d") : new Color("c85b53");
        });
    }

    private static ProgressBar AddSelectionBar(Container parent, int width, int height)
    {
        var track = new ProgressBar
        {
            CustomMinimumSize = new Vector2(width, height),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            ShowPercentage = false,
        };
        var trackStyle = new StyleBoxFlat { BgColor = new Color("ded0b1") };
        trackStyle.SetCornerRadiusAll(4);
        track.AddThemeStyleboxOverride("background", trackStyle);
        var fill = new StyleBoxFlat { BgColor = new Color("8e7b42") };
        fill.SetCornerRadiusAll(3);
        track.AddThemeStyleboxOverride("fill", fill);
        parent.AddChild(track);
        return track;
    }

    private void UpdateSelectionDetails()
    {
        foreach (var update in _selectionUpdates) update();
    }

    private void Submit(IGameCommand command)
    {
        if (_simulation is null) return;
        var accepted = _simulation.SubmitCommand(command);
        var rejection = "Command rejected by simulation.";
        if (command is SetBuildingEnabledCommand pauseCommand)
        {
            rejection = "Pause command rejected by simulation.";
            if (_simulation.Entities.TryGetValue(pauseCommand.BuildingId, out var building) &&
                BuildingDefinitions.All.TryGetValue(building.Kind, out var definition) &&
                definition.Recipes.Count == 0)
                rejection = "Pause command rejected: this building has no production recipe.";
        }
        SetNotice(accepted ? "Command submitted." : rejection);
        RefreshSelection();
    }

    private static Button AddActionButton(Container parent, string text, Action action)
    {
        var button = AddButton(parent, text, action);
        button.CustomMinimumSize = new Vector2(0, 27);
        button.ClipText = true;
        button.TooltipText = text;
        button.AddThemeFontSizeOverride("font_size", 11);
        return button;
    }

    private void UpdateHud()
    {
        if (_simulation is null) return;
        if (_lastHudTick == _simulation.Tick) return;
        _lastHudTick = _simulation.Tick;
        var removedSelection = _selected.RemoveAll(id => !_simulation.Entities.ContainsKey(id)) > 0;
        if (removedSelection) RefreshSelection();
        var player = _simulation.Players.GetValueOrDefault(LocalPlayerId);
        var hq = _simulation.Entities.Values.FirstOrDefault(entity =>
            entity.OwnerPlayerId == LocalPlayerId && entity.Kind == EntityKind.Headquarters);
        if (_resourceLabel is not null)
        {
            var goods = GetLocalGoods(_simulation.Entities.Values.Where(entity => entity.OwnerPlayerId == LocalPlayerId));
            var primaryTypes = new[] { ResourceType.Logs, ResourceType.Planks, ResourceType.Stone,
                ResourceType.Grain, ResourceType.Flour, ResourceType.Bread, ResourceType.Fish,
                ResourceType.Meat, ResourceType.Coal, ResourceType.IronOre, ResourceType.IronBars,
                ResourceType.Tools };
            var maxGoods = GetViewport().GetVisibleRect().Size.X >= 1500 ? 12 : 7;
            var topGoods = primaryTypes.Take(maxGoods)
                .Select(type => (Type: type, Amount: goods.GetValueOrDefault(type))).ToArray();
            var signature = string.Join("|", topGoods.Select(pair => $"{pair.Type}:{pair.Amount}"));
            if (signature != _topGoodsSignature && _topGoods is not null)
            {
                _topGoodsSignature = signature;
                foreach (var child in _topGoods.GetChildren()) child.QueueFree();
                foreach (var pair in topGoods)
                    AddTopGood(_topGoods, pair.Type, pair.Amount);
            }
            _resourceLabel.Text = hq is null ? "No HQ" : "Settlement";
        }
        if (_matchLabel is not null)
        {
            var elapsed = TimeSpan.FromSeconds(_simulation.Tick * GameSimulation.FixedDeltaSeconds);
            _matchLabel.Text = $"{elapsed:mm\\:ss}   {player?.PopulationCount ?? 0} people   {player?.FreePopulationCount ?? 0} free";
        }
        if (_settlerLabel is not null)
            _settlerLabel.Text = $"Population  {player?.PopulationCount ?? 0}\nFree settlers  {player?.FreePopulationCount ?? 0}\n" +
                $"Builders  {player?.ProfessionPopulation.GetValueOrDefault(Profession.Builder) ?? 0}\n" +
                $"Carriers  {player?.ProfessionPopulation.GetValueOrDefault(Profession.Carrier) ?? 0}\n" +
                $"Workers  {Math.Max(0, (player?.PopulationCount ?? 0) - (player?.FreePopulationCount ?? 0))}";
        if (_selected.Count > 0 && _selectionLabel is not null)
        {
            var selected = _selected.Where(_simulation.Entities.ContainsKey).Select(id => _simulation.Entities[id])
                .OrderBy(entity => entity.Id);
            _selectionLabel.Text = DescribeSelectionGroup(selected.ToArray());
            UpdateSelectionDetails();
        }
        if (_managementOverlay is not null && (_managementRefreshTick < 0 || _simulation.Tick - _managementRefreshTick >= 4))
        {
            _managementRefreshTick = _simulation.Tick;
            RefreshManagementBody(_managementTitle?.Text == "Military");
        }
        if (_minimap is null || (_lastMinimapTick == _simulation.Tick && _simulation.Tick != 0)) return;
        if (_simulation.Tick % 4 != 0 && _lastMinimapTick >= 0) return;
        _lastMinimapTick = _simulation.Tick;
        foreach (var (index, cell) in _miniCells.Select((button, index) => (index, button)))
        {
            var x0 = index % 8 * _simulation.Width / 8;
            var y0 = index / 8 * _simulation.Height / 8;
            var x1 = (index % 8 + 1) * _simulation.Width / 8;
            var y1 = (index / 8 + 1) * _simulation.Height / 8;
            var entities = _simulation.Entities.Values.Where(entity => entity.Position.X >= x0 && entity.Position.X < x1 &&
                entity.Position.Y >= y0 && entity.Position.Y < y1).ToArray();
            var localTerritory = 0;
            var enemyTerritory = 0;
            for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
            {
                var owner = _simulation.GetTerritory(x, y);
                if (owner == LocalPlayerId) localTerritory++;
                else if (owner > 0) enemyTerritory++;
            }
            var color = entities.Any(entity => entity.OwnerPlayerId == LocalPlayerId) ||
                        (localTerritory > 0 && localTerritory >= enemyTerritory) ? TeamColor(LocalPlayerId) :
                entities.Any(entity => entity.OwnerPlayerId > 0) || enemyTerritory > 0 ? new Color("c65f58") :
                entities.Any(entity => entity.Kind == EntityKind.StoneDeposit) ? new Color("aaa99a") :
                entities.Any(entity => entity.Kind == EntityKind.Tree) ? new Color("719b5d") :
                _simulation.IsTerrainBlocked((x0 + x1) / 2, (y0 + y1) / 2) ? new Color("8c9084") :
                new Color("87aa6a");
            cell.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = color });
        }
    }

    private void CenterCameraOnMapCell(int index)
    {
        if (_simulation is null || _camera is null) return;
        var centerX = (index % 8 + 0.5f) * _simulation.Width / 8f;
        var centerZ = (index / 8 + 0.5f) * _simulation.Height / 8f;
        _camera.Position = new Vector3(centerX, _camera.Position.Y, centerZ + CameraBackOffset);
        ClampCamera();
    }

    private void TogglePause()
    {
        if (_simulation is null || _simulation.State == MatchState.Finished) return;
        if (_pauseOverlay is not null) { _pauseOverlay.QueueFree(); _pauseOverlay = null; _paused = false; return; }
        _paused = true;
        _pauseOverlay = BuildOverlay("PAUSED", [
            ("RESUME", TogglePause),
            ("SETTINGS", ShowSettings),
            ("HOTKEYS", () => SetNotice("DD-007: Q-O categories, A-J buildings, 1-9 control groups, F1/F2 Economy/Military, Enter chat, Esc menu.")),
            ("SURRENDER", () => SetNotice("Surrender is unavailable: no authoritative surrender command exists.")),
            ("LEAVE GAME", ShowMainMenu),
        ]);
    }

    private void ShowResults()
    {
        _paused = true;
        var winner = _simulation?.Result?.WinningTeamId;
        _pauseOverlay = BuildOverlay(winner is null ? "MATCH DRAW" : (winner == LocalPlayerId ? "VICTORY" : "DEFEAT"), [
            ("PLAY AGAIN", () => { if (_simulation is not null) StartMatch(_simulation.Result?.Replay() ?? _simulation); }),
            ("LOBBY", () => SetNotice("Lobby return is unavailable without a multiplayer session.")),
            ("MAIN MENU", ShowMainMenu),
        ]);
    }

    private Control BuildOverlay(string title, (string Text, Action Action)[] actions)
    {
        var overlay = new ColorRect { Color = new Color(0, 0, 0, 0.68f) };
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen!.AddChild(overlay);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        overlay.AddChild(center);
        var panel = NewHudPanel(430, 470);
        center.AddChild(panel);
        var content = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        content.AddThemeConstantOverride("separation", 12);
        panel.AddChild(content);
        var titleRibbon = new PanelContainer { CustomMinimumSize = new Vector2(300, 48) };
        var ribbonStyle = new StyleBoxFlat { BgColor = new Color("b84e3d"), BorderColor = new Color("8f3f32") };
        ribbonStyle.SetBorderWidthAll(1);
        ribbonStyle.SetCornerRadiusAll(4);
        titleRibbon.AddThemeStyleboxOverride("panel", ribbonStyle);
        content.AddChild(titleRibbon);
        var titleLabel = AddLabel(titleRibbon, title, 26, new Color("fff3ce"));
        titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        foreach (var (text, action) in actions) AddButton(content, text, action);
        return overlay;
    }

    private void ShowSettings() => ShowDesignedSettings();

    private void HandleEscapePlacement()
    {
        _placingBuilding = false;
        ClearPlacementPreview();
        SetNotice("Placement cancelled.");
    }

    private void RebuildNoticeCards()
    {
        if (_noticeCards is null) return;
        foreach (var child in _noticeCards.GetChildren()) child.QueueFree();
        foreach (var message in _noticeHistory.Reverse())
        {
            var card = new PanelContainer { CustomMinimumSize = new Vector2(0, 54) };
            var alert = message.Contains("attack", StringComparison.OrdinalIgnoreCase) ||
                         message.Contains("needs", StringComparison.OrdinalIgnoreCase) ||
                         message.Contains("invalid", StringComparison.OrdinalIgnoreCase);
            var style = new StyleBoxFlat
            {
                BgColor = new Color("fffaf0"),
                BorderColor = alert ? new Color("c85b53") : new Color("c8bda5"),
                ContentMarginLeft = 8,
                ContentMarginRight = 8,
                ContentMarginTop = 5,
                ContentMarginBottom = 5,
            };
            style.SetBorderWidthAll(alert ? 2 : 1);
            style.SetCornerRadiusAll(7);
            card.AddThemeStyleboxOverride("panel", style);
            var label = AddLabel(card, message, 12, new Color("463b2b"));
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.VerticalAlignment = VerticalAlignment.Center;
            _noticeCards.AddChild(card);
        }
    }

    private void SetNotice(string message)
    {
        var elapsed = _simulation is null ? "" : $"[{TimeSpan.FromSeconds(_simulation.Tick * GameSimulation.FixedDeltaSeconds):mm\\:ss}] ";
        _noticeHistory.Enqueue(elapsed + message);
        while (_noticeHistory.Count > 4) _noticeHistory.Dequeue();
        RebuildNoticeCards();
    }

    private Control NewScreen()
    {
        _screen = new Control { Name = "Screen" };
        _screen.Theme = CreateUiTheme();
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_screen);
        return _screen;
    }

    private static Theme CreateUiTheme()
    {
        var theme = new Theme
        {
            DefaultFont = ResourceLoader.Load<FontFile>("res://client/assets/fonts/Nunito.ttf"),
            DefaultFontSize = 14,
        };
        _titleFont ??= ResourceLoader.Load<FontFile>("res://client/assets/fonts/Fraunces.ttf");
        return theme;
    }

    private void ClearScreen()
    {
        _screen?.QueueFree();
        _pauseOverlay = null;
        _settingsOverlay = null;
        _managementOverlay = null;
        _managementBody = null;
        _managementTitle = null;
        _resourceLabel = null;
        _matchLabel = null;
        _selectionLabel = null;
        _settlerLabel = null;
        _noticeLabel = null;
        _noticeCards = null;
        _topGoods = null;
        _topGoodsSignature = "";
        _selectionActions = null;
        _selectionUpdates.Clear();
        _contextContent = null;
        _buildPanel = null;
        _selectionPanel = null;
        _minimap = null;
        _miniCells.Clear();
        _placementPreview = null;
        _placementPreviewBody = null;
        _placementPreviewFootprint = null;
        _placementPreviewMaterial = null;
        _placementPreviewAnchor = null;
        _placementPreviewValidationTick = -1;
        _placementPreviewIsValid = null;
        if (_world is not null) { _world.QueueFree(); _world = null; }
        _camera = null;
        _screen = null;
    }

    private static PanelContainer NewPanel(float width, float height)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, height) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.12f, 0.16f, 0.13f, 0.96f),
            BorderColor = new Color("c3a675"),
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(10);
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    private static PanelContainer NewHudPanel(float width, float height)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, height) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("f6e7c8", 0.98f),
            BorderColor = new Color("b48a4e"),
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
        };
        style.SetBorderWidthAll(3);
        style.SetCornerRadiusAll(18);
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    private static Label AddLabel(Container parent, string text, int size = 14, Color? color = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        if (size >= 15 && _titleFont is not null) label.AddThemeFontOverride("font", _titleFont);
        if (color.HasValue) label.AddThemeColorOverride("font_color", color.Value);
        parent.AddChild(label);
        return label;
    }

    private static void AddTopGood(Container parent, ResourceType type, int amount)
    {
        var item = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, TooltipText = type.ToString() };
        item.AddThemeConstantOverride("separation", 3);
        item.CustomMinimumSize = new Vector2(42, 34);
        item.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        item.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        item.AddChild(AddResourceShape(type));
        var count = AddLabel(item, amount.ToString(), 14, amount == 0 ? new Color("c85b53") : new Color("463b2b"));
        count.AddThemeFontSizeOverride("font_size", 15);
        count.AutowrapMode = TextServer.AutowrapMode.Off;
        count.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        count.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        parent.AddChild(item);
    }

    private static Control AddResourceShape(ResourceType type)
    {
        var index = type switch
        {
            ResourceType.Logs => (0, 0), ResourceType.Planks => (1, 0), ResourceType.Stone => (2, 0),
            ResourceType.Grain => (3, 0), ResourceType.Flour => (4, 0), ResourceType.Bread => (5, 0),
            ResourceType.Fish => (6, 0), ResourceType.Meat or ResourceType.Livestock => (7, 0),
            ResourceType.Water => (8, 0), ResourceType.Coal => (9, 0), ResourceType.IronOre => (10, 0),
            ResourceType.GoldOre => (11, 0), ResourceType.IronBars => (0, 1), ResourceType.GoldBars => (1, 1),
            ResourceType.Swords or ResourceType.MilitaryEquipment => (3, 1), ResourceType.Bows => (4, 1),
            ResourceType.Wine => (5, 1), ResourceType.Mana => (6, 1),
            _ => (2, 1),
        };
        return CreateHudIcon(index.Item1, index.Item2, new Vector2(24, 24));
    }

    private static TextureRect CreateHudIcon(int column, int row, Vector2 size)
    {
        var atlas = ResourceLoader.Load<Texture2D>("res://client/assets/ui/icons.png")
            ?? throw new InvalidOperationException("HUD icon atlas could not be loaded.");
        return new TextureRect
        {
            Texture = new AtlasTexture { Atlas = atlas, Region = new Rect2(column * 64, row * 64, 64, 64) },
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    private static Control AddBuildingIllustration(EntityKind kind)
    {
        var illustration = new Control { CustomMinimumSize = new Vector2(74, 48), MouseFilter = Control.MouseFilterEnum.Ignore };
        var house = CreateHudIcon(10, 1, new Vector2(48, 48));
        house.Size = new Vector2(48, 48);
        house.Position = new Vector2(8, 0);
        illustration.AddChild(house);
        if (BuildingDefinitions.All.TryGetValue(kind, out var definition) && definition.Recipes.Count > 0)
        {
            var recipe = definition.Recipes[0];
            if (recipe.Outputs.Count > 0)
                illustration.AddChild(CreateSmallProduct(recipe.Outputs.Keys.First()));
        }
        return illustration;
    }

    private static Control CreateSmallProduct(ResourceType type)
    {
        var product = AddResourceShape(type);
        product.Position = new Vector2(48, 25);
        product.Size = new Vector2(20, 20);
        return product;
    }

    private static StyleBoxFlat KeycapStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color("f7efd8"),
            BorderColor = new Color("9f9278"),
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(5);
        style.ContentMarginLeft = 5;
        style.ContentMarginRight = 5;
        style.ContentMarginTop = 1;
        style.ContentMarginBottom = 1;
        return style;
    }

    private static Button AddButton(Container parent, string text, Action action, int width = 0)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(width, 36), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeColorOverride("font_color", new Color("3b2a1e"));
        button.AddThemeColorOverride("font_hover_color", new Color("3b2a1e"));
        button.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("fff8ea"), new Color("d9be86")));
        button.AddThemeStyleboxOverride("hover", ButtonStyle(new Color("fbeecf"), new Color("b48a4e")));
        button.AddThemeStyleboxOverride("pressed", ButtonStyle(new Color("e6cfa0"), new Color("b48a4e")));
        button.AddThemeStyleboxOverride("focus", ButtonStyle(new Color(0, 0, 0, 0), new Color("f0d99e")));
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }

    private static Button AddFixedButton(Container parent, string text, Action action, int width)
    {
        var button = AddButton(parent, text, action, width);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        button.CustomMinimumSize = new Vector2(width, 34);
        button.AddThemeFontSizeOverride("font_size", 12);
        return button;
    }

    private static StyleBoxFlat ButtonStyle(Color background, Color border)
    {
        var style = new StyleBoxFlat { BgColor = background, BorderColor = border };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(7);
        style.ContentMarginLeft = 10;
        style.ContentMarginRight = 10;
        style.ContentMarginTop = 5;
        style.ContentMarginBottom = 5;
        return style;
    }
}
