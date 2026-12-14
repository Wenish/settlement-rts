using Godot;
using SettlementRTS.Simulation;
using System.Collections.Generic;

[GlobalClass]
public partial class Main : Node
{
    private GameSimulation _simulation = null!;
    private Node3D _world = null!;
    private Camera3D _camera = null!;
    private readonly Dictionary<int, Node3D> _visuals = new();
    private readonly List<int> _selected = new();
    private double _accumulator;
    private Control _hud = null!;

    public override void _Ready()
    {
        CreateWorld();
        CreateSimulation();
        CreateHud();
    }

    private void CreateWorld()
    {
        _world = new Node3D { Name = "World" };
        AddChild(_world);

        var ground = new StaticBody3D { Name = "Ground" };
        var meshInstance = new MeshInstance3D();
        var mesh = new BoxMesh { Size = new Vector3(64, 0.2f, 64) };
        meshInstance.Mesh = mesh;
        var material = new StandardMaterial3D { AlbedoColor = new Color(0.24f, 0.52f, 0.24f) };
        meshInstance.SetSurfaceOverrideMaterial(0, material);
        ground.AddChild(meshInstance);
        ground.Position = new Vector3(32, -0.1f, 32);
        _world.AddChild(ground);

        _camera = new Camera3D
        {
            Name = "RTSCamera",
            Projection = Camera3D.ProjectionType.Orthogonal,
            Position = new Vector3(32, 32, 32),
            RotationDegrees = new Vector3(-55, 45, 0),
            Current = true,
        };
        _world.AddChild(_camera);

        var sun = new DirectionalLight3D { Position = new Vector3(20, 30, 10), RotationDegrees = new Vector3(-45, 30, 0) };
        _world.AddChild(sun);
    }

    private void CreateSimulation()
    {
        _simulation = new GameSimulation();
        _simulation.AddPlayer(1, "Local Player", true);
        _simulation.AddPlayer(2, "Medium AI", false);
        _simulation.AddEntity(EntityKind.Headquarters, 1, new Vec2(8, 8), 1000);
        _simulation.AddEntity(EntityKind.Headquarters, 2, new Vec2(54, 54), 1000);
        _simulation.AddEntity(EntityKind.Swordsman, 1, new Vec2(12, 12), 100);
        _simulation.AddEntity(EntityKind.Archer, 1, new Vec2(14, 12), 80);
        _simulation.AddEntity(EntityKind.Swordsman, 2, new Vec2(50, 50), 100);
        _simulation.AddEntity(EntityKind.Archer, 2, new Vec2(48, 50), 80);

        for (var i = 0; i < 18; i++)
        {
            _simulation.AddEntity(EntityKind.Tree, 0,
                new Vec2(18 + i % 6 * 2, 18 + i / 6 * 3));
        }
        _simulation.Start();
    }

    private void CreateHud()
    {
        _hud = new Control { Name = "HUD" };
        _hud.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_hud);

        var label = new Label { Name = "Status", Position = new Vector2(16, 16) };
        label.AddThemeFontSizeOverride("font_size", 18);
        _hud.AddChild(label);

        var menu = new HBoxContainer { Position = new Vector2(16, 56) };
        menu.AddChild(MakeButton("Quick Play", () => GetTree().ReloadCurrentScene()));
        menu.AddChild(MakeButton("Move Selected", IssueMoveSelected));
        menu.AddChild(MakeButton("Stop", IssueStop));
        _hud.AddChild(menu);
    }

    private Button MakeButton(string text, Action action)
    {
        var button = new Button { Text = text };
        button.Pressed += action;
        return button;
    }

    public override void _Process(double delta)
    {
        _accumulator += delta;
        while (_accumulator >= GameSimulation.FixedDeltaSeconds)
        {
            _simulation.AdvanceTick();
            _accumulator -= GameSimulation.FixedDeltaSeconds;
        }
        SyncVisuals();
        HandleCamera(delta);
        HandleSelection();
        UpdateHud();
    }

    private void SyncVisuals()
    {
        var alive = new HashSet<int>();
        foreach (var entity in _simulation.Entities.Values)
        {
            alive.Add(entity.Id);
            if (!_visuals.TryGetValue(entity.Id, out var visual))
            {
                visual = CreateVisual(entity);
                _visuals[entity.Id] = visual;
                _world.AddChild(visual);
            }
            visual.Position = new Vector3((float)entity.Position.X, 0.6f, (float)entity.Position.Y);
        }
        foreach (var removed in _visuals.Keys.Except(alive).ToList())
        {
            _visuals[removed].QueueFree();
            _visuals.Remove(removed);
        }
    }

    private Node3D CreateVisual(Entity entity)
    {
        var root = new Node3D { Name = $"{entity.Kind}-{entity.Id}" };
        var meshInstance = new MeshInstance3D();
        meshInstance.Mesh = entity.Kind switch
        {
            EntityKind.Swordsman or EntityKind.Archer or EntityKind.Settler or EntityKind.Carrier or EntityKind.Builder =>
                new CapsuleMesh { Radius = 0.35f, Height = 1.4f },
            EntityKind.Headquarters or EntityKind.Residence or EntityKind.Woodcutter or
            EntityKind.Sawmill or EntityKind.Stonecutter or EntityKind.Barracks or
            EntityKind.Storage or EntityKind.GuardTower =>
                new BoxMesh { Size = new Vector3(3, 2, 3) },
            _ => new BoxMesh { Size = new Vector3(0.8f, 2, 0.8f) },
        };
        var material = new StandardMaterial3D
        {
            AlbedoColor = entity.OwnerPlayerId == 1
                ? new Color(0.2f, 0.45f, 1)
                : entity.OwnerPlayerId == 2
                    ? new Color(0.9f, 0.25f, 0.2f)
                    : new Color(0.25f, 0.65f, 0.25f),
        };
        meshInstance.SetSurfaceOverrideMaterial(0, material);
        root.AddChild(meshInstance);
        return root;
    }

    private void HandleCamera(double delta)
    {
        var direction = Vector2.Zero;
        if (Input.IsActionPressed("ui_left")) direction.X -= 1;
        if (Input.IsActionPressed("ui_right")) direction.X += 1;
        if (Input.IsActionPressed("ui_up")) direction.Y -= 1;
        if (Input.IsActionPressed("ui_down")) direction.Y += 1;
        if (direction != Vector2.Zero)
        {
            var movement = new Vector3(direction.X, 0, direction.Y).Normalized();
            _camera.Position += movement * (float)(18 * delta);
        }
        var zoom = Input.GetLastMouseVelocity().Length() > 0 ? 0 : 0;
        if (Input.IsActionJustPressed("ui_page_up")) _camera.Size *= 0.9f;
        if (Input.IsActionJustPressed("ui_page_down")) _camera.Size *= 1.1f;
    }

    private void HandleSelection()
    {
        if (!Input.IsActionJustPressed("ui_select")) return;
        var mousePosition = GetViewport().GetMousePosition();
        var origin = _camera.ProjectRayOrigin(mousePosition);
        var direction = _camera.ProjectRayNormal(mousePosition);
        var hit = GetViewport().World3D.DirectSpaceState.IntersectRay(
            PhysicsRayQueryParameters3D.Create(origin, origin + direction * 300));
        if (hit.Count == 0) return;
        var position = (Vector3)hit["position"];
        var targetEntity = _simulation.Entities.Values
            .Where(e => e.OwnerPlayerId == 1)
            .OrderBy(e => e.Position.LengthSquaredTo(new Vec2(position.X, position.Z)))
            .FirstOrDefault();
        if (targetEntity != null && targetEntity.Position.LengthSquaredTo(new Vec2(position.X, position.Z)) < 9)
            _selected.Clear();
        if (targetEntity != null && targetEntity.Position.LengthSquaredTo(new Vec2(position.X, position.Z)) < 9)
            _selected.Add(targetEntity.Id);
    }

    private void IssueMoveSelected()
    {
        var origin = GetViewport().GetMousePosition();
        var worldOrigin = _camera.ProjectRayOrigin(origin);
        var direction = _camera.ProjectRayNormal(origin);
        var end = worldOrigin + direction * 300;
        var hit = GetViewport().World3D.DirectSpaceState.IntersectRay(
            PhysicsRayQueryParameters3D.Create(worldOrigin, end));
        if (hit.Count == 0) return;
        var position = (Vector3)hit["position"];
        _simulation.SubmitCommand(new MoveUnitsCommand(
            1, _selected.ToArray(), new Vec2(position.X, position.Z)));
    }

    private void IssueStop()
    {
        _simulation.SubmitCommand(new StopUnitsCommand(1, _selected.ToArray()));
    }

    private void UpdateHud()
    {
        var status = GetNodeOrNull<Label>("HUD/Status");
        if (status == null) return;
        var playerEntities = _simulation.Entities.Values.Count(e => e.OwnerPlayerId == 1);
        status.Text = $"Tick {_simulation.Tick}  Units/Entities {playerEntities}  State {_simulation.State}";
    }
}
