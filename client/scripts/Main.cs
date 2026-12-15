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
    private GameSimulation? _simulation;
    private Node3D? _world;
    private Camera3D? _camera;
    private Control? _screen;
    private readonly Dictionary<int, VisualParts> _visuals = new();
    private readonly Dictionary<int, Vec2> _previousPositions = new();
    private readonly List<int> _selected = new();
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
    private Label? _matchLabel;
    private Label? _selectionLabel;
    private Label? _noticeLabel;
    private Label? _settlerLabel;
    private VBoxContainer? _selectionActions;
    private VBoxContainer? _contextContent;
    private PanelContainer? _buildPanel;
    private PanelContainer? _selectionPanel;
    private Control? _managementOverlay;
    private Label? _managementBody;
    private Label? _managementTitle;
    private int _managementTab;
    private int _managementRefreshTick = -1;
    private bool _buildMenuOpen = true;
    private readonly Queue<string> _noticeHistory = new();
    private GridContainer? _minimap;
    private Control? _pauseOverlay;
    private Control? _settingsOverlay;
    private bool _fullscreen;
    private bool _attackMoveArmed;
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

    private void ShowMainMenu()
    {
        ClearScreen();
        _simulation = null;
        var root = NewScreen();
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        var panel = NewPanel(460, 540);
        center.AddChild(panel);
        var content = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        content.AddThemeConstantOverride("separation", 12);
        panel.AddChild(content);
        AddLabel(content, "SETTLEMENT RTS", 32, new Color("e8c98d"));
        AddLabel(content, "Build an economy. Command your army.", 16);
        AddButton(content, "QUICK PLAY", () => StartMatch(MatchFactory.CreateHumanVsAi(_seed, _mapSize, _mapSize)));
        AddButton(content, "SKIRMISH SETUP", ShowSkirmishSetup);
        AddButton(content, "SETTINGS", ShowSettings);
        AddButton(content, "NETWORK INTEGRATION STATUS", () =>
            SetNotice("Development TCP transport is available at the transport boundary; game-session UI wiring is pending."));
        AddButton(content, "STEAM LOBBIES — NATIVE RUNTIME REQUIRED", () =>
            SetNotice("Steam lobby boundary is scaffolded (App ID 480); native Steam multiplayer is not implemented or verified."));
        AddButton(content, "QUIT", () => GetTree().Quit());
        var footer = AddLabel(content, "Offline skirmish is ready to play", 13, new Color("aab6ab"));
        footer.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private void ShowSkirmishSetup()
    {
        ClearScreen();
        var root = NewScreen();
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);
        var panel = NewPanel(520, 530);
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        panel.AddChild(content);
        AddLabel(content, "SKIRMISH CONFIGURATION", 26, new Color("e8c98d"));
        AddLabel(content, "Map size");
        var mapOptions = new OptionButton();
        mapOptions.AddItem("64 × 64");
        mapOptions.AddItem("96 × 96");
        mapOptions.Selected = _mapSize == 64 ? 0 : 1;
        mapOptions.ItemSelected += index => _mapSize = index == 0 ? 64 : 96;
        content.AddChild(mapOptions);
        AddLabel(content, "Match type");
        var mode = new OptionButton();
        mode.AddItem("Player vs Medium AI");
        mode.AddItem("Local human vs human");
        mode.AddItem("AI vs AI — watch");
        content.AddChild(mode);
        AddLabel(content, "Seed (integer)");
        var seed = new SpinBox { MinValue = 0, MaxValue = int.MaxValue, Value = _seed, Step = 1 };
        seed.ValueChanged += value => _seed = (int)value;
        content.AddChild(seed);
        AddLabel(content, "AI difficulty: Medium (available)");
        AddButton(content, "START SKIRMISH", () =>
        {
            var simulation = mode.Selected switch
            {
                1 => MatchFactory.CreateHumanVsHuman(_seed, _mapSize, _mapSize),
                2 => MatchFactory.CreateAiVsAi(_seed, _mapSize, _mapSize),
                _ => MatchFactory.CreateHumanVsAi(_seed, _mapSize, _mapSize),
            };
            StartMatch(simulation);
        });
        AddButton(content, "BACK", ShowMainMenu);
    }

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
                entity.IsEnabled ? "Production enabled" : "Production paused",
                $"Task: {entity.CurrentTask ?? "Idle"}",
            };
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
        var sidePanelWidth = Math.Clamp((viewportSize.X - 712f) / 2f, 180f, 240f);
        var contextWidth = Math.Min(660f, Math.Max(500f, viewportSize.X - 2 * sidePanelWidth - 52f));

        var top = NewHudPanel(0, 70);
        top.AnchorLeft = 0; top.AnchorTop = 0; top.AnchorRight = 1; top.AnchorBottom = 0;
        top.OffsetLeft = 12; top.OffsetRight = -12; top.OffsetTop = 10; top.OffsetBottom = 80;
        var topRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        topRow.AddThemeConstantOverride("separation", 8);
        top.AddChild(topRow);
        _resourceLabel = AddLabel(topRow, "", 13, new Color("463b2b"));
        _resourceLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _resourceLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _resourceLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _resourceLabel.ClipText = true;
        _resourceLabel.TooltipText = "Settlement-wide goods totals. Economy lists every good.";
        _matchLabel = AddLabel(topRow, "", 14, new Color("463b2b"));
        _matchLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _matchLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _matchLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _matchLabel.ClipText = true;
        AddFixedButton(topRow, "Economy", () => OpenManagementWindow(false), 82);
        AddFixedButton(topRow, "Military", () => OpenManagementWindow(true), 82);
        AddFixedButton(topRow, "Build", ShowConstructionMenu, 58);
        AddFixedButton(topRow, "Chat", () => SetNotice("Team chat is not available in this offline match."), 58);
        AddFixedButton(topRow, "Menu", TogglePause, 58);
        root.AddChild(top);

        var notice = NewHudPanel(340, 82);
        notice.AnchorLeft = 1; notice.AnchorTop = 0; notice.AnchorRight = 1; notice.AnchorBottom = 0;
        notice.OffsetLeft = -352; notice.OffsetTop = 90; notice.OffsetRight = -12; notice.OffsetBottom = 172;
        var noticeContent = new VBoxContainer();
        notice.AddChild(noticeContent);
        AddLabel(noticeContent, "Recent", 13, new Color("704b35"));
        _noticeLabel = AddLabel(noticeContent, "", 13, new Color("463b2b"));
        _noticeLabel.AutowrapMode = TextServer.AutowrapMode.Word;
        root.AddChild(notice);

        var mapPanel = NewHudPanel(sidePanelWidth, 160);
        mapPanel.AnchorLeft = 0; mapPanel.AnchorTop = 1; mapPanel.AnchorRight = 0; mapPanel.AnchorBottom = 1;
        mapPanel.OffsetLeft = 12; mapPanel.OffsetTop = -172; mapPanel.OffsetRight = 12 + sidePanelWidth; mapPanel.OffsetBottom = -12;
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
            var cell = new Button { Text = "", CustomMinimumSize = new Vector2(22, 12), FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            var index = i;
            cell.Pressed += () => CenterCameraOnMapCell(index);
            _minimap.AddChild(cell);
            _miniCells.Add(cell);
        }

        _buildPanel = NewHudPanel(contextWidth, 232);
        _buildPanel.AnchorLeft = 0.5f; _buildPanel.AnchorTop = 1; _buildPanel.AnchorRight = 0.5f; _buildPanel.AnchorBottom = 1;
        _buildPanel.OffsetLeft = -contextWidth / 2; _buildPanel.OffsetTop = -244;
        _buildPanel.OffsetRight = contextWidth / 2; _buildPanel.OffsetBottom = -12;
        _contextContent = new VBoxContainer();
        _contextContent.AddThemeConstantOverride("separation", 5);
        _buildPanel.AddChild(_contextContent);
        root.AddChild(_buildPanel);
        BuildConstructionMenu();

        _selectionPanel = NewHudPanel(contextWidth, 232);
        _selectionPanel.AnchorLeft = 0.5f; _selectionPanel.AnchorTop = 1; _selectionPanel.AnchorRight = 0.5f; _selectionPanel.AnchorBottom = 1;
        _selectionPanel.OffsetLeft = -contextWidth / 2; _selectionPanel.OffsetTop = -244;
        _selectionPanel.OffsetRight = contextWidth / 2; _selectionPanel.OffsetBottom = -12;
        var selectionContent = new VBoxContainer();
        _selectionPanel.AddChild(selectionContent);
        _selectionLabel = AddLabel(selectionContent, "Nothing selected", 13, new Color("463b2b"));
        _selectionLabel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _selectionActions = new VBoxContainer();
        selectionContent.AddChild(_selectionActions);
        root.AddChild(_selectionPanel);
        _selectionPanel.Visible = false;

        var settlers = NewHudPanel(sidePanelWidth, 148);
        settlers.AnchorLeft = 1; settlers.AnchorTop = 1; settlers.AnchorRight = 1; settlers.AnchorBottom = 1;
        settlers.OffsetLeft = -12 - sidePanelWidth; settlers.OffsetTop = -160;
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
        AddLabel(_contextContent, "Construction", 17, new Color("704b35"));
        AddLabel(_contextContent, "Choose a trade, then a building. Q W E R T Y U place from the list.", 11,
            new Color("655744"));
        var categories = new HBoxContainer();
        categories.AddThemeConstantOverride("separation", 3);
        _contextContent.AddChild(categories);
        for (var index = 0; index < BuildCategories.Length; index++)
        {
            var categoryIndex = index;
            var button = AddButton(categories, $"{index + 1} {BuildCategories[index].Name}",
                () => SelectBuildCategory(categoryIndex), 0);
            button.ClipText = true;
            button.TooltipText = BuildCategories[index].Name;
            button.CustomMinimumSize = new Vector2(0, 30);
            button.AddThemeFontSizeOverride("font_size", 11);
        }

        var choices = new HBoxContainer();
        choices.AddThemeConstantOverride("separation", 5);
        _contextContent.AddChild(choices);
        var listed = BuildCategories[_buildCategory].Buildings
            .Where(kind => BuildingDefinitions.All.ContainsKey(kind)).Take(7).ToArray();
        for (var index = 0; index < listed.Length; index++)
        {
            var kind = listed[index];
            var definition = BuildingDefinitions.All[kind];
            var key = new[] { "Q", "W", "E", "R", "T", "Y", "U" }[index];
            var cost = string.Join(", ", definition.ConstructionCosts.OrderBy(pair => pair.Key)
                .Select(pair => $"{pair.Value} {pair.Key}"));
            var label = $"{key}  {definition.DisplayName}\n{cost}";
            var button = AddButton(choices, label, () => ArmBuildingPlacement(kind), 0);
            button.ClipText = true;
            button.CustomMinimumSize = new Vector2(0, 56);
            button.AddThemeFontSizeOverride("font_size", 10);
            button.TooltipText = $"{definition.DisplayName}\n{cost}\n{definition.FootprintWidth} by {definition.FootprintHeight}";
        }
        var footer = new HBoxContainer();
        _contextContent.AddChild(footer);
        AddLabel(footer, "Green site is valid. Red site is blocked or outside your land.", 11,
            new Color("655744")).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        AddButton(footer, "Close", () => { _buildMenuOpen = false; if (_buildPanel is not null) _buildPanel.Visible = false; }, 0)
            .CustomMinimumSize = new Vector2(72, 28);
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
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        overlay.AddChild(center);
        var panel = NewHudPanel(700, 500);
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        panel.AddChild(content);
        var header = new HBoxContainer();
        content.AddChild(header);
        _managementTitle = AddLabel(header, military ? "Military" : "Economy", 22, new Color("704b35"));
        _managementTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        AddButton(header, "Close", CloseManagementWindow, 90);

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
                RefreshManagementBody(military);
            }, 0);
            button.AddThemeFontSizeOverride("font_size", 11);
        }

        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddChild(scroll);
        _managementBody = AddLabel(scroll, "", 13, new Color("463b2b"));
        _managementBody.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _managementBody.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var footer = AddLabel(content, "Match time follows simulation ticks. Unsupported controls are not shown.", 10,
            new Color("655744"));
        footer.HorizontalAlignment = HorizontalAlignment.Right;
        RefreshManagementBody(military);
    }

    private void CloseManagementWindow()
    {
        _managementOverlay?.QueueFree();
        _managementOverlay = null;
        _managementBody = null;
        _managementTitle = null;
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
                var lines = new List<string>
                {
                    $"Units in the field: {forces.Length}",
                    $"Swordsmen: {forces.Count(entity => entity.Kind == EntityKind.Swordsman)}",
                    $"Archers: {forces.Count(entity => entity.Kind == EntityKind.Archer)}",
                    $"Other specialists: {forces.Count(entity => entity.Kind is not EntityKind.Swordsman and not EntityKind.Archer)}",
                    "",
                    "Select units and right-click the map to move. G arms attack-move; X stops the selection."
                };
                _managementBody.Text = string.Join("\n", lines);
            }
            else
            {
                var buildings = owned.Where(entity => entity.Kind is EntityKind.Barracks or EntityKind.SmallTower or
                    EntityKind.LargeTower or EntityKind.Castle or EntityKind.LookoutTower or EntityKind.MedicalBuilding).ToArray();
                _managementBody.Text = $"Military buildings: {buildings.Length}\n" +
                    string.Join("\n", buildings.Select(entity => $"{DisplayEntityName(entity)}  {entity.Health}/{entity.MaxHealth} HP")) +
                    "\n\nRecruitment is available from a selected Barracks. Tactics beyond movement and attack-move are not implemented.";
            }
            return;
        }

        var goods = GetLocalGoods(owned);
        switch (_managementTab)
        {
            case 0:
                _managementBody.Text = "Goods held across your settlement\n\n" + FormatGoods(goods);
                break;
            case 1:
                _managementBody.Text = string.Join("\n", owned.Where(entity =>
                        BuildingDefinitions.All.TryGetValue(entity.Kind, out var def) && def.Recipes.Count > 0)
                    .Select(entity =>
                    {
                        var def = BuildingDefinitions.All[entity.Kind];
                        var recipe = def.Recipes[0];
                        var output = string.Join(", ", recipe.Outputs.Select(pair => $"{pair.Value} {pair.Key}"));
                        var inputs = recipe.Inputs.Count == 0 ? "No inputs" :
                            string.Join(", ", recipe.Inputs.Select(pair => $"{pair.Value} {pair.Key}"));
                        return $"{def.DisplayName}: {inputs} to {output} ({entity.ProductionProgress:P0})";
                    }));
                break;
            case 2:
                _managementBody.Text = "Resource distribution settings are not implemented.\n" +
                    "Transport jobs are created automatically by the simulation; no manual routing control is available.";
                break;
            case 3:
                _managementBody.Text = "Tools and equipment in the settlement\n\n" +
                    FormatGoods(goods.Where(pair => pair.Key is ResourceType.Axe or ResourceType.Pickaxe or ResourceType.Scythe or
                        ResourceType.FishingRod or ResourceType.Hammer or ResourceType.Shovel or ResourceType.Tools or
                        ResourceType.Swords or ResourceType.Bows or ResourceType.MilitaryEquipment)
                        .ToDictionary(pair => pair.Key, pair => pair.Value));
                break;
            case 4:
                var player = _simulation.Players.GetValueOrDefault(LocalPlayerId);
                var workers = owned.Where(entity => UnitDefinitions.All.ContainsKey(entity.Kind))
                    .GroupBy(entity => entity.Profession).OrderBy(group => group.Key)
                    .Select(group => $"{group.Key}: {group.Count()}");
                _managementBody.Text = $"Population: {player?.PopulationCount ?? 0}\nFree settlers: {player?.FreePopulationCount ?? 0}\n\n" +
                    string.Join("\n", workers) +
                    "\n\nAssign workers from a selected workplace. Automatic workforce balancing is not available.";
                break;
            default:
                _managementBody.Text = "Storage inventories\n\n" + string.Join("\n", owned.Where(entity =>
                        entity.Kind == EntityKind.Storage || entity.Kind == EntityKind.Headquarters)
                    .Select(entity => $"{DisplayEntityName(entity)} #{entity.Id}: {FormatGoods(entity.Inventory.Amounts)}")) +
                    "\n\nStorage configuration controls are not implemented.";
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
            if (_managementOverlay is null && _buildMenuOpen && _selected.Count == 0)
            {
                var category = hotkey.Keycode switch
                {
                    Key.Key1 => 0, Key.Key2 => 1, Key.Key3 => 2, Key.Key4 => 3, Key.Key5 => 4,
                    Key.Key6 => 5, Key.Key7 => 6, Key.Key8 => 7, Key.Key9 => 8, _ => -1,
                };
                if (category >= 0)
                {
                    SelectBuildCategory(category);
                    GetViewport().SetInputAsHandled();
                    return;
                }

                var buildingIndex = hotkey.Keycode switch
                {
                    Key.Q => 0, Key.W => 1, Key.E => 2, Key.R => 3,
                    Key.T => 4, Key.Y => 5, Key.U => 6, _ => -1,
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
                case Key.G:
                    _attackMoveArmed = !_attackMoveArmed;
                    SetNotice(_attackMoveArmed ? "Attack-move armed; right-click a destination." : "Attack-move cancelled.");
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.X:
                    StopSelected();
                    GetViewport().SetInputAsHandled();
                    return;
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
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) direction.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) direction.X += 1;
        if ((_buildPanel?.Visible != true && Input.IsKeyPressed(Key.W)) || Input.IsKeyPressed(Key.Up)) direction.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) direction.Y += 1;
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
            control.Visible && control.GetGlobalRect().HasPoint(point));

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
        foreach (var child in _selectionActions.GetChildren()) child.QueueFree();
        var entities = _selected.Where(id => _simulation!.Entities.ContainsKey(id)).Select(id => _simulation!.Entities[id]).ToArray();
        _selectionLabel.Text = entities.Length == 0 ? "Nothing selected" : DescribeSelectionGroup(entities);
        if (_selectionPanel is not null) _selectionPanel.Visible = entities.Length > 0;
        if (_buildPanel is not null) _buildPanel.Visible = entities.Length == 0 && _buildMenuOpen;
        if (entities.Length == 0) return;
        var heading = new HBoxContainer();
        _selectionActions.AddChild(heading);
        AddActionButton(heading, "Construction menu", ShowConstructionMenu);
        var actionGrid = new GridContainer { Columns = 3 };
        actionGrid.AddThemeConstantOverride("h_separation", 5);
        actionGrid.AddThemeConstantOverride("v_separation", 3);
        _selectionActions.AddChild(actionGrid);
        var building = entities.FirstOrDefault(entity => entity.OwnerPlayerId == LocalPlayerId && entity.Kind == EntityKind.Barracks);
        if (building is not null)
        {
            AddActionButton(actionGrid, "Recruit swordsman", () => Submit(new RecruitUnitCommand(LocalPlayerId, building.Id, EntityKind.Swordsman)));
            AddActionButton(actionGrid, "Recruit archer", () => Submit(new RecruitUnitCommand(LocalPlayerId, building.Id, EntityKind.Archer)));
        }
        foreach (var selectedBuilding in entities.Where(entity => entity.OwnerPlayerId == LocalPlayerId &&
                     BuildingDefinitions.All.TryGetValue(entity.Kind, out var def) &&
                     (def.WorkerRequirement > 0 || def.Recipes.Count > 0)))
        {
            if (BuildingDefinitions.All[selectedBuilding.Kind].Recipes.Count > 0)
            {
                AddActionButton(actionGrid, $"Production priority {selectedBuilding.ProductionPriority}  +10", () =>
                    Submit(new SetProductionPriorityCommand(LocalPlayerId, selectedBuilding.Id,
                        Math.Min(1000, selectedBuilding.ProductionPriority + 10))));
            }
            AddActionButton(actionGrid, $"Toggle {selectedBuilding.Kind}", () =>
                Submit(new SetBuildingEnabledCommand(LocalPlayerId, selectedBuilding.Id, !selectedBuilding.IsEnabled)));
            if (BuildingDefinitions.All[selectedBuilding.Kind].WorkerRequirement > 0)
                AddActionButton(actionGrid, "Assign available worker", () =>
            {
                var worker = _simulation!.Entities.Values.OrderBy(e => e.Id).FirstOrDefault(e =>
                    e.OwnerPlayerId == LocalPlayerId && e.Profession == Profession.FreeSettler && e.AssignedWorkerId is null);
                Submit(new SetWorkforceAssignmentCommand(LocalPlayerId, selectedBuilding.Id, worker?.Id));
            });
        }
        foreach (var site in entities.Where(entity => entity.OwnerPlayerId == LocalPlayerId &&
                     entity.Kind == EntityKind.ConstructionSite))
        {
            AddActionButton(actionGrid, $"Construction priority {site.ConstructionPriority}  +10", () =>
                Submit(new SetConstructionPriorityCommand(LocalPlayerId, site.Id,
                    Math.Min(1000, site.ConstructionPriority + 10))));
            var hasBuilder = site.AssignedWorkerIds.Any(workerId =>
                _simulation!.Entities.TryGetValue(workerId, out var worker) && worker.Profession == Profession.Builder);
            if (hasBuilder)
                AddActionButton(actionGrid, "Release builder", () =>
                    Submit(new SetWorkforceAssignmentCommand(LocalPlayerId, site.Id, null)));
            else
                AddActionButton(actionGrid, "Assign builder", () => AssignBuilder(site.Id));
        }
        if (entities.Any(entity => UnitDefinitions.All.ContainsKey(entity.Kind)))
        {
            AddActionButton(actionGrid, "Stop [X]", StopSelected);
            AddActionButton(actionGrid, "Focus [F]", FocusSelection);
            AddActionButton(actionGrid, "Attack-move [G]", () =>
            {
                _attackMoveArmed = true;
                SetNotice("Attack-move armed; right-click a destination.");
            });
        }
    }

    private void Submit(IGameCommand command)
    {
        if (_simulation is null) return;
        SetNotice(_simulation.SubmitCommand(command) ? "Command submitted." : "Command rejected by simulation.");
        RefreshSelection();
    }

    private static Button AddActionButton(Container parent, string text, Action action)
    {
        var button = AddButton(parent, text, action);
        button.CustomMinimumSize = new Vector2(0, 27);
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
            var visibleGoods = goods.Where(pair => pair.Value > 0).OrderBy(pair => pair.Key).ToArray();
            var summary = visibleGoods.Take(5).Select(pair => $"{pair.Key} {pair.Value}");
            var omittedTypes = Math.Max(0, visibleGoods.Length - 5);
            _resourceLabel.Text = $"Settlement goods{(hq is null ? "  No HQ" : "")}  {string.Join("  ", summary)}" +
                (omittedTypes > 0 ? $"  +{omittedTypes} in Economy" : "");
        }
        if (_matchLabel is not null)
        {
            var elapsed = TimeSpan.FromSeconds(_simulation.Tick * GameSimulation.FixedDeltaSeconds);
            _matchLabel.Text = $"{elapsed:mm\\:ss}   {player?.PopulationCount ?? 0} people   {player?.FreePopulationCount ?? 0} free   {_simulation.State}";
        }
        if (_settlerLabel is not null)
            _settlerLabel.Text = $"Population  {player?.PopulationCount ?? 0}\nFree settlers  {player?.FreePopulationCount ?? 0}\n" +
                $"Builders  {player?.ProfessionPopulation.GetValueOrDefault(Profession.Builder) ?? 0}\n" +
                $"Carriers  {player?.ProfessionPopulation.GetValueOrDefault(Profession.Carrier) ?? 0}\n" +
                $"Workers  {Math.Max(0, (player?.PopulationCount ?? 0) - (player?.FreePopulationCount ?? 0))}";
        if (_noticeLabel is not null) _noticeLabel.Text = string.Join("\n", _noticeHistory);
        if (_selected.Count > 0 && _selectionLabel is not null)
        {
            var selected = _selected.Where(_simulation.Entities.ContainsKey).Select(id => _simulation.Entities[id])
                .OrderBy(entity => entity.Id);
            _selectionLabel.Text = DescribeSelectionGroup(selected.ToArray());
        }
        if (_managementOverlay is not null && _managementRefreshTick != _simulation.Tick)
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
            ("RETURN TO MAIN MENU", ShowMainMenu),
        ]);
    }

    private void ShowResults()
    {
        _paused = true;
        var winner = _simulation?.Result?.WinningTeamId;
        _pauseOverlay = BuildOverlay(winner is null ? "MATCH DRAW" : $"TEAM {winner} WINS", [
            ("PLAY AGAIN", () => { if (_simulation is not null) StartMatch(_simulation.Result?.Replay() ?? _simulation); }),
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
        var panel = NewPanel(390, 350);
        center.AddChild(panel);
        var content = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        content.AddThemeConstantOverride("separation", 12);
        panel.AddChild(content);
        AddLabel(content, title, 28, new Color("e8c98d"));
        foreach (var (text, action) in actions) AddButton(content, text, action);
        return overlay;
    }

    private void ShowSettings()
    {
        if (_screen is null || _settingsOverlay is not null) return;
        _settingsOverlay = BuildOverlay("SETTINGS", [
            (_fullscreen ? "WINDOWED MODE" : "FULLSCREEN", () =>
            {
                _fullscreen = !_fullscreen;
                DisplayServer.WindowSetMode(_fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
                _settingsOverlay?.QueueFree();
                _settingsOverlay = null;
                if (_simulation is null) ShowSettings();
            }),
            ("CLOSE", () => { _settingsOverlay?.QueueFree(); _settingsOverlay = null; }),
        ]);
    }

    private void HandleEscapePlacement()
    {
        _placingBuilding = false;
        ClearPlacementPreview();
        SetNotice("Placement cancelled.");
    }

    private void SetNotice(string message)
    {
        var elapsed = _simulation is null ? "" : $"[{TimeSpan.FromSeconds(_simulation.Tick * GameSimulation.FixedDeltaSeconds):mm\\:ss}] ";
        _noticeHistory.Enqueue(elapsed + message);
        while (_noticeHistory.Count > 3) _noticeHistory.Dequeue();
        if (_noticeLabel is not null) _noticeLabel.Text = string.Join("\n", _noticeHistory);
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
        _selectionActions = null;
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
            BgColor = new Color("e9d8b8", 0.98f),
            BorderColor = new Color("98764f"),
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
        };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(6);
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

    private static Button AddButton(Container parent, string text, Action action, int width = 0)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(width, 36), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeColorOverride("font_color", new Color("f1e4c4"));
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("3d4f3b"), new Color("9a9d72")));
        button.AddThemeStyleboxOverride("hover", ButtonStyle(new Color("526947"), new Color("d2b778")));
        button.AddThemeStyleboxOverride("pressed", ButtonStyle(new Color("2e402f"), new Color("e4c785")));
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
