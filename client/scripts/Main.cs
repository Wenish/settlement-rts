using Godot;
using SettlementRTS.Simulation;
using System;
using System.Collections.Generic;
using System.Linq;

[GlobalClass]
public partial class Main : Node
{
    private const int LocalPlayerId = 1;
    private GameSimulation? _simulation;
    private Node3D? _world;
    private Camera3D? _camera;
    private Control? _screen;
    private readonly Dictionary<int, Node3D> _visuals = new();
    private readonly List<int> _selected = new();
    private readonly List<Button> _miniCells = new();
    private double _accumulator;
    private bool _paused;
    private bool _placingBuilding;
    private EntityKind _buildingToPlace;
    private int _seed = 12345;
    private int _mapSize = 64;
    private string _notice = "Ready";
    private Label? _resourceLabel;
    private Label? _matchLabel;
    private Label? _selectionLabel;
    private Label? _noticeLabel;
    private VBoxContainer? _selectionActions;
    private GridContainer? _minimap;
    private Control? _pauseOverlay;
    private Control? _settingsOverlay;
    private bool _fullscreen;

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
        AddButton(content, "DIRECT CONNECT — UNAVAILABLE", () => SetNotice("Direct connectivity is not implemented yet."));
        AddButton(content, "STEAM — UNAVAILABLE", () => SetNotice("Steam integration is not implemented yet."));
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
        _selected.Clear();
        _visuals.Clear();
        _accumulator = 0;
        BuildWorld();
        BuildGameHud();
    }

    private void BuildWorld()
    {
        _world = new Node3D { Name = "World" };
        AddChild(_world);
        var ground = new StaticBody3D { Name = "Ground", Position = new Vector3(_simulation!.Width / 2f, -0.1f, _simulation.Height / 2f) };
        var groundMesh = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(_simulation.Width, 0.2f, _simulation.Height) } };
        groundMesh.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = new Color("52764b") });
        ground.AddChild(groundMesh);
        var collider = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(_simulation.Width, 0.2f, _simulation.Height) } };
        ground.AddChild(collider);
        _world.AddChild(ground);
        _camera = new Camera3D
        {
            Name = "RTSCamera",
            Projection = Camera3D.ProjectionType.Orthogonal,
            Size = 56,
            Position = new Vector3(_simulation.Width / 2f, 42, _simulation.Height / 2f),
            RotationDegrees = new Vector3(-55, 0, 0),
            Current = true,
        };
        _world.AddChild(_camera);
        _world.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, -30, 0) });
    }

    private void BuildGameHud()
    {
        var root = NewScreen();
        var top = NewPanel(0, 58);
        top.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        top.OffsetLeft = 12; top.OffsetRight = -12; top.OffsetTop = 10; top.OffsetBottom = 68;
        var topRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        topRow.AddThemeConstantOverride("separation", 22);
        top.AddChild(topRow);
        _resourceLabel = AddLabel(topRow, "", 15, new Color("ead9b5"));
        _resourceLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _matchLabel = AddLabel(topRow, "", 15);
        _matchLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        AddButton(topRow, "PAUSE  [Esc]", TogglePause, 140);
        root.AddChild(top);

        var left = NewPanel(245, 0);
        left.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide);
        left.OffsetLeft = 12; left.OffsetTop = 84; left.OffsetRight = 257; left.OffsetBottom = -84;
        var leftContent = new VBoxContainer();
        left.AddChild(leftContent);
        AddLabel(leftContent, "CONSTRUCTION", 18, new Color("e8c98d"));
        AddLabel(leftContent, "Choose a building, then click a valid site.", 12);
        foreach (var kind in new[] { EntityKind.Residence, EntityKind.Woodcutter, EntityKind.Sawmill, EntityKind.Stonecutter, EntityKind.Storage, EntityKind.Barracks, EntityKind.GuardTower })
        {
            var display = BuildingDefinitions.All[kind].DisplayName;
            AddButton(leftContent, display, () => ArmBuildingPlacement(kind), 215);
        }
        AddLabel(leftContent, "MILITARY", 17, new Color("e8c98d"));
        AddButton(leftContent, "Move selected — right-click map", () => _notice = "Right-click the map to move selected units.", 215);
        AddButton(leftContent, "Stop selected", StopSelected, 215);
        AddButton(leftContent, "Attack-move", () => _notice = "Right-click a destination to attack-move.", 215);
        root.AddChild(left);

        var right = NewPanel(260, 0);
        right.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.RightWide);
        right.OffsetLeft = -272; right.OffsetTop = 84; right.OffsetRight = -12; right.OffsetBottom = -218;
        var rightContent = new VBoxContainer();
        right.AddChild(rightContent);
        AddLabel(rightContent, "SELECTION", 18, new Color("e8c98d"));
        _selectionLabel = AddLabel(rightContent, "Nothing selected", 14);
        _selectionActions = new VBoxContainer();
        rightContent.AddChild(_selectionActions);
        root.AddChild(right);

        var mapPanel = NewPanel(260, 190);
        mapPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        mapPanel.OffsetLeft = -272; mapPanel.OffsetTop = -206; mapPanel.OffsetRight = -12; mapPanel.OffsetBottom = -12;
        var mapBox = new VBoxContainer();
        mapPanel.AddChild(mapBox);
        AddLabel(mapBox, "MAP OVERVIEW", 14, new Color("e8c98d"));
        _minimap = new GridContainer { Columns = 8, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _minimap.AddThemeConstantOverride("h_separation", 1);
        _minimap.AddThemeConstantOverride("v_separation", 1);
        mapBox.AddChild(_minimap);
        root.AddChild(mapPanel);
        for (var i = 0; i < 64; i++)
        {
            var cell = new Button { Text = "", CustomMinimumSize = new Vector2(26, 15), FocusMode = Control.FocusModeEnum.None };
            var index = i;
            cell.Pressed += () => CenterCameraOnMapCell(index);
            _minimap.AddChild(cell);
            _miniCells.Add(cell);
        }

        var notice = NewPanel(480, 38);
        notice.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        notice.OffsetLeft = 270; notice.OffsetTop = -56; notice.OffsetRight = -270; notice.OffsetBottom = -12;
        _noticeLabel = AddLabel(notice, _notice, 14, new Color("f0dfb8"));
        _noticeLabel.HorizontalAlignment = HorizontalAlignment.Center;
        root.AddChild(notice);
    }

    public override void _Process(double delta)
    {
        if (_simulation is null) return;
        if (!_paused && _simulation.State == MatchState.Running)
        {
            _accumulator += delta;
            while (_accumulator >= GameSimulation.FixedDeltaSeconds)
            {
                _simulation.AdvanceTick();
                _accumulator -= GameSimulation.FixedDeltaSeconds;
            }
        }
        SyncVisuals();
        HandleCamera(delta);
        UpdateHud();
        if (_simulation.State == MatchState.Finished && _pauseOverlay is null) ShowResults();
    }

    public override void _Input(InputEvent @event)
    {
        if (_simulation is null) return;
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
        {
            if (_settingsOverlay is not null) { _settingsOverlay.QueueFree(); _settingsOverlay = null; }
            else if (_placingBuilding) HandleEscapePlacement();
            else TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (@event is not InputEventMouseButton mouse || !mouse.Pressed || _paused || _settingsOverlay is not null) return;
        if (mouse.ButtonIndex == MouseButton.Right && TryGetMapPosition(mouse.Position, out var destination))
        {
            if (_selected.Count > 0)
            {
                var target = FindEntityAt(destination);
                var enemy = target is not null && target.OwnerPlayerId != LocalPlayerId && target.OwnerPlayerId != 0;
                var attackMove = Input.IsKeyPressed(Key.Shift);
                var accepted = enemy
                    ? _simulation.SubmitCommand(new AttackTargetCommand(LocalPlayerId, _selected.ToArray(), target!.Id))
                    : attackMove
                        ? _simulation.SubmitCommand(new AttackMoveCommand(LocalPlayerId, _selected.ToArray(), destination))
                        : _simulation.SubmitCommand(new MoveUnitsCommand(LocalPlayerId, _selected.ToArray(), destination));
                _notice = accepted ? (enemy ? "Attack order submitted." : "Movement order submitted.") : "Order rejected.";
            }
            return;
        }
        if (mouse.ButtonIndex != MouseButton.Left || OverHud(mouse.Position) || !TryGetMapPosition(mouse.Position, out var point)) return;
        if (_placingBuilding)
        {
            var placed = _simulation.SubmitCommand(new PlaceBuildingCommand(LocalPlayerId, _buildingToPlace, point));
            _notice = placed ? $"{BuildingDefinitions.All[_buildingToPlace].DisplayName} site placed." : "Invalid site or insufficient territory.";
            _placingBuilding = false;
            return;
        }
        var picked = FindEntityAt(point);
        if (!Input.IsKeyPressed(Key.Shift)) _selected.Clear();
        if (picked is not null && picked.OwnerPlayerId == LocalPlayerId && !_selected.Contains(picked.Id))
            _selected.Add(picked.Id);
        RefreshSelection();
    }

    private void HandleCamera(double delta)
    {
        if (_camera is null || _paused) return;
        var direction = Vector2.Zero;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) direction.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) direction.X += 1;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) direction.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) direction.Y += 1;
        if (direction != Vector2.Zero)
            _camera.Position += new Vector3(direction.X, 0, direction.Y).Normalized() * (float)(22 * delta);
        if (Input.IsActionJustPressed("ui_page_up")) _camera.Size = Math.Max(18, _camera.Size * 0.9f);
        if (Input.IsActionJustPressed("ui_page_down")) _camera.Size = Math.Min(90, _camera.Size * 1.1f);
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
        .OrderBy(entity => entity.Position.LengthSquaredTo(point))
        .FirstOrDefault(entity => entity.Position.LengthSquaredTo(point) <= 9);

    private bool OverHud(Vector2 point) => point.X < 270 || point.X > GetViewport().GetVisibleRect().Size.X - 270 ||
        point.Y < 76 || point.Y > GetViewport().GetVisibleRect().Size.Y - 220;

    private void SyncVisuals()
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
                _world.AddChild(visual);
            }
            visual.Position = new Vector3((float)entity.Position.X, 0.7f, (float)entity.Position.Y);
        }
        foreach (var removed in _visuals.Keys.Where(id => !alive.Contains(id)).ToArray())
        {
            _visuals[removed].QueueFree();
            _visuals.Remove(removed);
        }
    }

    private Node3D CreateVisual(Entity entity)
    {
        var root = new Node3D { Name = $"{entity.Kind}-{entity.Id}" };
        var mesh = new MeshInstance3D
        {
            Mesh = UnitDefinitions.All.ContainsKey(entity.Kind)
                ? new CapsuleMesh { Radius = 0.32f, Height = 1.25f }
                : BuildingDefinitions.All.ContainsKey(entity.Kind) || entity.Kind == EntityKind.ConstructionSite
                    ? new BoxMesh { Size = new Vector3(3, 1.5f, 3) }
                    : new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.35f, Height = 1.5f },
        };
        var color = entity.OwnerPlayerId == LocalPlayerId ? new Color("477ed0") :
            entity.OwnerPlayerId > 0 ? new Color("c6564e") : new Color("568447");
        if (_selected.Contains(entity.Id)) color = new Color("f3d16f");
        mesh.SetSurfaceOverrideMaterial(0, new StandardMaterial3D { AlbedoColor = color });
        root.AddChild(mesh);
        return root;
    }

    private void ArmBuildingPlacement(EntityKind kind)
    {
        _buildingToPlace = kind;
        _placingBuilding = true;
        _notice = $"Placement mode: {BuildingDefinitions.All[kind].DisplayName}. Left-click map to place; Esc cancels.";
    }

    private void StopSelected()
    {
        if (_selected.Count == 0 || _simulation is null) return;
        _notice = _simulation.SubmitCommand(new StopUnitsCommand(LocalPlayerId, _selected.ToArray()))
            ? "Stop order submitted." : "Stop order rejected.";
    }

    private void RefreshSelection()
    {
        if (_selectionLabel is null || _selectionActions is null) return;
        foreach (var child in _selectionActions.GetChildren()) child.QueueFree();
        var entities = _selected.Where(id => _simulation!.Entities.ContainsKey(id)).Select(id => _simulation!.Entities[id]).ToArray();
        _selectionLabel.Text = entities.Length == 0 ? "Nothing selected" :
            string.Join("\n", entities.Select(entity => $"{entity.Kind} · {entity.Health}/{entity.MaxHealth} HP · {entity.CurrentTask}"));
        if (entities.Length == 0) return;
        var building = entities.FirstOrDefault(entity => entity.OwnerPlayerId == LocalPlayerId && entity.Kind == EntityKind.Barracks);
        if (building is not null)
        {
            AddButton(_selectionActions, "Recruit swordsman", () => Submit(new RecruitUnitCommand(LocalPlayerId, building.Id, EntityKind.Swordsman)));
            AddButton(_selectionActions, "Recruit archer", () => Submit(new RecruitUnitCommand(LocalPlayerId, building.Id, EntityKind.Archer)));
        }
        foreach (var selectedBuilding in entities.Where(entity => entity.OwnerPlayerId == LocalPlayerId &&
                     BuildingDefinitions.All.TryGetValue(entity.Kind, out var def) && def.WorkerRequirement > 0))
        {
            AddButton(_selectionActions, $"Toggle {selectedBuilding.Kind}", () =>
                Submit(new SetBuildingEnabledCommand(LocalPlayerId, selectedBuilding.Id, !selectedBuilding.IsEnabled)));
            AddButton(_selectionActions, "Assign available worker", () =>
            {
                var worker = _simulation!.Entities.Values.OrderBy(e => e.Id).FirstOrDefault(e =>
                    e.OwnerPlayerId == LocalPlayerId && e.Profession == Profession.FreeSettler && e.AssignedWorkerId is null);
                Submit(new SetWorkforceAssignmentCommand(LocalPlayerId, selectedBuilding.Id, worker?.Id));
            });
        }
        if (entities.Any(entity => UnitDefinitions.All.ContainsKey(entity.Kind)))
        {
            AddButton(_selectionActions, "Stop selected units", StopSelected);
            AddButton(_selectionActions, "Attack-move (right-click)", () => _notice = "Shift + right-click a destination to attack-move.");
        }
    }

    private void Submit(IGameCommand command)
    {
        if (_simulation is null) return;
        _notice = _simulation.SubmitCommand(command) ? "Command submitted." : "Command rejected by simulation.";
        RefreshSelection();
    }

    private void UpdateHud()
    {
        if (_simulation is null) return;
        var player = _simulation.Players.GetValueOrDefault(LocalPlayerId);
        var hq = _simulation.Entities.Values.FirstOrDefault(entity =>
            entity.OwnerPlayerId == LocalPlayerId && entity.Kind == EntityKind.Headquarters);
        if (_resourceLabel is not null)
            _resourceLabel.Text = hq is null ? "Settlement lost" :
                string.Join("   ", hq.Inventory.Amounts.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}: {pair.Value}"));
        if (_matchLabel is not null)
            _matchLabel.Text = $"Tick {_simulation.Tick} · {player?.PopulationCount ?? 0} population · {_simulation.State} · Seed {_simulation.Seed}";
        if (_noticeLabel is not null) _noticeLabel.Text = _notice;
        if (_minimap is null) return;
        foreach (var (index, cell) in _miniCells.Select((button, index) => (index, button)))
        {
            var x0 = index % 8 * _simulation.Width / 8;
            var y0 = index / 8 * _simulation.Height / 8;
            var x1 = (index % 8 + 1) * _simulation.Width / 8;
            var y1 = (index / 8 + 1) * _simulation.Height / 8;
            var entities = _simulation.Entities.Values.Where(entity => entity.Position.X >= x0 && entity.Position.X < x1 &&
                entity.Position.Y >= y0 && entity.Position.Y < y1).ToArray();
            var color = entities.Any(entity => entity.OwnerPlayerId == LocalPlayerId) ? new Color("477ed0") :
                entities.Any(entity => entity.OwnerPlayerId > 0) ? new Color("b94e48") :
                entities.Length > 0 ? new Color("64804b") : new Color("313d37");
            cell.AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = color });
        }
    }

    private void CenterCameraOnMapCell(int index)
    {
        if (_simulation is null || _camera is null) return;
        _camera.Position = new Vector3((index % 8 + 0.5f) * _simulation.Width / 8f, _camera.Position.Y,
            (index / 8 + 0.5f) * _simulation.Height / 8f);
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
        _notice = "Placement cancelled.";
    }

    private void SetNotice(string message)
    {
        _notice = message;
        if (_noticeLabel is not null) _noticeLabel.Text = message;
    }

    private Control NewScreen()
    {
        _screen = new Control { Name = "Screen" };
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_screen);
        return _screen;
    }

    private void ClearScreen()
    {
        _screen?.QueueFree();
        _pauseOverlay = null;
        _settingsOverlay = null;
        _resourceLabel = null;
        _matchLabel = null;
        _selectionLabel = null;
        _noticeLabel = null;
        _selectionActions = null;
        _minimap = null;
        _miniCells.Clear();
        if (_world is not null) { _world.QueueFree(); _world = null; }
        _camera = null;
        _screen = null;
    }

    private static PanelContainer NewPanel(float width, float height)
    {
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(width, height) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.12f, 0.1f, 0.94f),
            BorderColor = new Color("8d7954"),
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(5);
        panel.AddThemeStyleboxOverride("panel", style);
        return panel;
    }

    private static Label AddLabel(Container parent, string text, int size = 14, Color? color = null)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        if (color.HasValue) label.AddThemeColorOverride("font_color", color.Value);
        parent.AddChild(label);
        return label;
    }

    private static Button AddButton(Container parent, string text, Action action, int width = 0)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(width, 36), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += action;
        parent.AddChild(button);
        return button;
    }
}
