using Godot;
using SettlementRTS.Simulation;
using System;
using System.Collections.Generic;

public partial class Main
{
    private const float MenuDesign_Ink = 0.23f;

    public void ShowDesignedMainMenu()
    {
        ClearScreen();
        _simulation = null;
        var root = NewScreen();
        MenuDesign_AddLandscape(root);

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var logoShadow = new Label
        {
            Text = "Settlement",
            HorizontalAlignment = HorizontalAlignment.Left,
            Position = new Vector2(125 * scale, 115 * scale),
            Modulate = new Color(0.35f, 0.23f, 0.13f, 0.55f),
        };
        logoShadow.AddThemeFontSizeOverride("font_size", (int)(112 * scale));
        if (_titleFont is not null) logoShadow.AddThemeFontOverride("font", _titleFont);
        root.AddChild(logoShadow);
        var logo = new Label
        {
            Text = "Settlement",
            HorizontalAlignment = HorizontalAlignment.Left,
            Position = new Vector2(120 * scale, 110 * scale),
        };
        logo.AddThemeFontSizeOverride("font_size", (int)(112 * scale));
        logo.AddThemeColorOverride("font_color", new Color("fff8ea"));
        logo.AddThemeColorOverride("font_outline_color", new Color("5a3a22"));
        logo.AddThemeConstantOverride("outline_size", (int)(6 * scale));
        if (_titleFont is not null) logo.AddThemeFontOverride("font", _titleFont);
        root.AddChild(logo);

        var menu = new VBoxContainer
        {
            Position = new Vector2(120 * scale, 380 * scale),
        };
        menu.AddThemeConstantOverride("separation", (int)(16 * scale));
        menu.CustomMinimumSize = new Vector2(460 * scale, 0);
        root.AddChild(menu);

        MenuDesign_AddButton(menu, "Play", 460 * scale, 76 * scale, true,
            () => StartMatch(MatchFactory.CreateHumanVsAi(_seed, _mapSize, _mapSize)));
        MenuDesign_AddButton(menu, "Singleplayer", 460 * scale, 76 * scale, false, ShowDesignedSkirmishSetup);
        MenuDesign_AddButton(menu, "Multiplayer", 460 * scale, 76 * scale, false,
            ShowDesignedMultiplayerHub);
        MenuDesign_AddButton(menu, "Settings", 460 * scale, 76 * scale, false, ShowDesignedSettings);
        MenuDesign_AddButton(menu, "Credits", 460 * scale, 76 * scale, false,
            () => MenuDesign_ShowCredits(root));
        MenuDesign_AddButton(menu, "Exit", 460 * scale, 76 * scale, false,
            () => MenuDesign_ShowExitDialog(root));

        var version = new Label
        {
            Text = "v0.1",
            Position = new Vector2(viewport.X - 70 * scale, viewport.Y - 36 * scale),
        };
        version.AddThemeFontSizeOverride("font_size", (int)(15 * scale));
        version.AddThemeColorOverride("font_color", new Color("fff8ea"));
        root.AddChild(version);
    }

    public void ShowDesignedMultiplayerHub()
    {
        ClearScreen();
        var root = NewScreen();
        MenuDesign_AddLandscape(root);
        MenuDesign_AddBackButton(root, ShowDesignedMainMenu);
        MenuDesign_DimBackground(root);

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);

        var left = MenuDesign_AddPanel(root, 460 * scale, 350 * scale);
        left.Position = new Vector2(250 * scale, 280 * scale);
        MenuDesign_AddRibbon(left, "Multiplayer");
        var leftContent = new VBoxContainer
        {
            Position = new Vector2(40 * scale, 90 * scale),
            CustomMinimumSize = new Vector2(380 * scale, 220 * scale),
        };
        leftContent.AddThemeConstantOverride("separation", (int)(18 * scale));
        left.AddChild(leftContent);

        var create = MenuDesign_CreateButton("Create Lobby", true);
        create.CustomMinimumSize = new Vector2(380 * scale, 64 * scale);
        create.Pressed += ShowDesignedCreateLobby;
        leftContent.AddChild(create);
        var browse = MenuDesign_CreateButton("Browse Lobbies", false);
        browse.CustomMinimumSize = new Vector2(380 * scale, 64 * scale);
        browse.Pressed += ShowDesignedLobbyBrowser;
        leftContent.AddChild(browse);
        var joinCode = MenuDesign_CreateButton("Join by Code", false);
        joinCode.CustomMinimumSize = new Vector2(380 * scale, 64 * scale);
        joinCode.Disabled = true;
        leftContent.AddChild(joinCode);

        var right = MenuDesign_AddPanel(root, 520 * scale, 470 * scale);
        right.Position = new Vector2(viewport.X - 520 * scale - 250 * scale, 250 * scale);
        MenuDesign_AddRibbon(right, "Friends");
        var friendsContent = new VBoxContainer
        {
            Position = new Vector2(40 * scale, 90 * scale),
            CustomMinimumSize = new Vector2(440 * scale, 330 * scale),
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        right.AddChild(friendsContent);
        var empty = new Label
        {
            Text = "Steam unavailable\nNo friends or lobby status",
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(440 * scale, 120 * scale),
        };
        empty.AddThemeColorOverride("font_color", new Color("6b5442"));
        friendsContent.AddChild(empty);
        var offline = MenuDesign_CreateButton("Friends unavailable", false);
        offline.CustomMinimumSize = new Vector2(440 * scale, 64 * scale);
        offline.Disabled = true;
        friendsContent.AddChild(offline);
    }

    public void ShowDesignedLobbyBrowser()
    {
        ClearScreen();
        var root = NewScreen();
        MenuDesign_AddLandscape(root);
        MenuDesign_AddBackButton(root, ShowDesignedMultiplayerHub);
        MenuDesign_DimBackground(root);

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var panel = MenuDesign_AddPanel(root, viewport.X * 0.895f, viewport.Y * 0.778f);
        panel.Position = new Vector2(viewport.X * 0.0525f, viewport.Y * 0.122f);
        MenuDesign_AddRibbon(panel, "Lobbies");

        var content = new VBoxContainer
        {
            Position = new Vector2(36 * scale, 70 * scale),
            CustomMinimumSize = new Vector2(viewport.X * 0.895f - 72 * scale, viewport.Y * 0.778f - 110 * scale),
        };
        content.AddThemeConstantOverride("separation", (int)(18 * scale));
        panel.AddChild(content);

        var toolbar = new HBoxContainer();
        toolbar.AddThemeConstantOverride("separation", (int)(12 * scale));
        content.AddChild(toolbar);
        var search = new LineEdit
        {
            PlaceholderText = "Lobby search unavailable",
            Editable = false,
            CustomMinimumSize = new Vector2(650 * scale, 52 * scale),
        };
        toolbar.AddChild(search);
        var refresh = MenuDesign_CreateButton("Refresh", false);
        refresh.CustomMinimumSize = new Vector2(180 * scale, 52 * scale);
        refresh.Disabled = true;
        toolbar.AddChild(refresh);

        var headers = new Label
        {
            Text = "Lobby                         Host                         Map                         Players                         Action",
            CustomMinimumSize = new Vector2(viewport.X * 0.78f, 36 * scale),
        };
        content.AddChild(headers);
        var emptyRow = new PanelContainer
        {
            CustomMinimumSize = new Vector2(viewport.X * 0.78f, 76 * scale),
        };
        var emptyStyle = new StyleBoxFlat
        {
            BgColor = new Color("eadfc8"),
            BorderColor = new Color("d9be86"),
        };
        emptyStyle.SetBorderWidthAll(2);
        emptyStyle.SetCornerRadiusAll(14);
        emptyRow.AddThemeStyleboxOverride("panel", emptyStyle);
        var emptyLabel = new Label
        {
            Text = "Lobby backend unavailable",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        emptyRow.AddChild(emptyLabel);
        content.AddChild(emptyRow);
    }

    public void ShowDesignedLobbyUnavailable()
    {
        ClearScreen();
        var root = NewScreen();
        MenuDesign_AddLandscape(root);
        MenuDesign_AddBackButton(root, ShowDesignedMultiplayerHub);
        MenuDesign_DimBackground(root);

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var panel = MenuDesign_AddPanel(root, viewport.X * 0.895f, viewport.Y * 0.778f);
        panel.Position = new Vector2(viewport.X * 0.0525f, viewport.Y * 0.122f);
        MenuDesign_AddRibbon(panel, "Lobby unavailable");

        var content = new HBoxContainer
        {
            Position = new Vector2(36 * scale, 70 * scale),
            CustomMinimumSize = new Vector2(viewport.X * 0.895f - 72 * scale, viewport.Y * 0.778f - 110 * scale),
        };
        content.AddThemeConstantOverride("separation", (int)(36 * scale));
        panel.AddChild(content);

        var players = new VBoxContainer();
        players.CustomMinimumSize = new Vector2(viewport.X * 0.56f, 0);
        content.AddChild(players);
        MenuDesign_AddSectionTitle(players, "Players");
        for (var slot = 1; slot <= 6; slot++)
        {
            var row = new PanelContainer
            {
                CustomMinimumSize = new Vector2(0, 68 * scale),
            };
            var rowStyle = new StyleBoxFlat
            {
                BgColor = new Color("eadfc8"),
                BorderColor = new Color("d9be86"),
            };
            rowStyle.SetBorderWidthAll(2);
            rowStyle.SetCornerRadiusAll(14);
            row.AddThemeStyleboxOverride("panel", rowStyle);
            var rowContent = new HBoxContainer();
            rowContent.AddThemeConstantOverride("separation", (int)(12 * scale));
            rowContent.AddChild(new Label { Text = slot.ToString(), CustomMinimumSize = new Vector2(30 * scale, 44 * scale) });
            rowContent.AddChild(new Label
            {
                Text = "No lobby connection",
                CustomMinimumSize = new Vector2(240 * scale, 44 * scale),
                VerticalAlignment = VerticalAlignment.Center,
            });
            row.AddChild(rowContent);
            players.AddChild(row);
        }

        var right = new VBoxContainer();
        right.CustomMinimumSize = new Vector2(viewport.X * 0.25f, 0);
        content.AddChild(right);
        MenuDesign_AddSectionTitle(right, "Map");
        MenuDesign_AddMapCard(right, "Unavailable", 0);
        var start = MenuDesign_CreateButton("Start", true);
        start.CustomMinimumSize = new Vector2(250 * scale, 64 * scale);
        start.Disabled = true;
        right.AddChild(start);
        var ready = MenuDesign_CreateButton("Ready", false);
        ready.CustomMinimumSize = new Vector2(250 * scale, 64 * scale);
        ready.Disabled = true;
        right.AddChild(ready);
    }

    public void ShowDesignedCreateLobby()
    {
        ClearScreen();
        var root = NewScreen();
        MenuDesign_AddLandscape(root);

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var overlay = new ColorRect
        {
            Color = new Color(0.16f, 0.11f, 0.07f, 0.55f),
            Name = "MenuDesign_CreateLobbyOverlay",
        };
        overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(overlay);

        var panel = MenuDesign_AddPanel(overlay, 720 * scale, 560 * scale);
        panel.Position = new Vector2((viewport.X - 720 * scale) * 0.5f, (viewport.Y - 560 * scale) * 0.5f);
        MenuDesign_AddRibbon(panel, "New Lobby");
        var content = new VBoxContainer
        {
            Position = new Vector2(50 * scale, 82 * scale),
            CustomMinimumSize = new Vector2(620 * scale, 420 * scale),
        };
        content.AddThemeConstantOverride("separation", (int)(14 * scale));
        panel.AddChild(content);

        var name = new LineEdit
        {
            Text = "Lobby unavailable",
            Editable = false,
            CustomMinimumSize = new Vector2(620 * scale, 52 * scale),
        };
        content.AddChild(name);

        var visibility = new HBoxContainer();
        visibility.AddThemeConstantOverride("separation", (int)(12 * scale));
        var publicTab = MenuDesign_CreateButton("Public", true);
        publicTab.CustomMinimumSize = new Vector2(300 * scale, 52 * scale);
        publicTab.Disabled = true;
        visibility.AddChild(publicTab);
        var friendsTab = MenuDesign_CreateButton("Friends only", false);
        friendsTab.CustomMinimumSize = new Vector2(300 * scale, 52 * scale);
        friendsTab.Disabled = true;
        visibility.AddChild(friendsTab);
        content.AddChild(visibility);

        var players = new OptionButton();
        players.AddItem("Players unavailable");
        players.Selected = 0;
        players.Disabled = true;
        players.CustomMinimumSize = new Vector2(620 * scale, 52 * scale);
        content.AddChild(players);

        var password = new LineEdit
        {
            PlaceholderText = "Password unavailable",
            Editable = false,
            CustomMinimumSize = new Vector2(620 * scale, 52 * scale),
        };
        content.AddChild(password);

        var unavailable = new Label
        {
            Text = "Lobby service is not connected",
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(620 * scale, 44 * scale),
        };
        unavailable.AddThemeColorOverride("font_color", new Color("9e3b28"));
        content.AddChild(unavailable);

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", (int)(20 * scale));
        var cancel = MenuDesign_CreateButton("Cancel", false);
        cancel.CustomMinimumSize = new Vector2(300 * scale, 64 * scale);
        cancel.Pressed += ShowDesignedMultiplayerHub;
        buttons.AddChild(cancel);
        var create = MenuDesign_CreateButton("Create", true);
        create.CustomMinimumSize = new Vector2(300 * scale, 64 * scale);
        create.Disabled = true;
        buttons.AddChild(create);
        content.AddChild(buttons);
    }

    public void ShowDesignedSkirmishSetup()
    {
        ClearScreen();
        var root = NewScreen();
        MenuDesign_AddLandscape(root);
        MenuDesign_AddBackButton(root, ShowDesignedMainMenu);
        MenuDesign_DimBackground(root);

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var panel = MenuDesign_AddPanel(root, viewport.X * 0.895f, viewport.Y * 0.778f);
        panel.Position = new Vector2(viewport.X * 0.0525f, viewport.Y * 0.122f);
        MenuDesign_AddRibbon(panel, "Skirmish");

        var columns = new HBoxContainer
        {
            Position = new Vector2(36 * scale, 56 * scale),
            CustomMinimumSize = new Vector2(viewport.X * 0.895f - 72 * scale, 0),
        };
        columns.AddThemeConstantOverride("separation", (int)(36 * scale));
        panel.AddChild(columns);

        var players = new VBoxContainer();
        players.CustomMinimumSize = new Vector2(viewport.X * 0.56f, 0);
        columns.AddChild(players);
        MenuDesign_AddSectionTitle(players, "Players");

        var mode = new OptionButton();
        mode.AddItem("Player vs Medium AI");
        mode.AddItem("Local human vs human");
        mode.AddItem("AI vs AI");
        mode.Selected = 0;
        mode.AddThemeFontSizeOverride("font_size", (int)(18 * scale));
        mode.CustomMinimumSize = new Vector2(300 * scale, 52 * scale);
        players.AddChild(mode);

        var seed = new SpinBox
        {
            MinValue = 0,
            MaxValue = int.MaxValue,
            Value = _seed,
            Step = 1,
            CustomMinimumSize = new Vector2(300 * scale, 52 * scale),
        };
        seed.ValueChanged += value => _seed = (int)value;
        var seedRow = new HBoxContainer();
        seedRow.AddThemeConstantOverride("separation", (int)(12 * scale));
        seedRow.AddChild(new Label
        {
            Text = "Seed",
            CustomMinimumSize = new Vector2(80 * scale, 52 * scale),
            VerticalAlignment = VerticalAlignment.Center,
        });
        seedRow.AddChild(seed);
        players.AddChild(seedRow);

        var slotNames = new Label[6];
        var slotTypes = new Label[6];
        for (var slot = 1; slot <= 6; slot++)
        {
            var row = new PanelContainer();
            row.CustomMinimumSize = new Vector2(0, 68 * scale);
            var rowStyle = new StyleBoxFlat
            {
                BgColor = slot <= 3 ? new Color("fff8ea") : new Color("eadfc8"),
                BorderColor = new Color("d4b47a"),
            };
            rowStyle.SetBorderWidthAll((int)(2 * scale));
            rowStyle.SetCornerRadiusAll((int)(14 * scale));
            row.AddThemeStyleboxOverride("panel", rowStyle);
            var rowContent = new HBoxContainer();
            rowContent.AddThemeConstantOverride("separation", (int)(10 * scale));
            row.AddChild(rowContent);
            players.AddChild(row);

            var number = new Label { Text = slot.ToString(), VerticalAlignment = VerticalAlignment.Center };
            number.CustomMinimumSize = new Vector2(30 * scale, 0);
            rowContent.AddChild(number);
            var shield = new ColorRect
            {
                Color = slot == 1 ? new Color("3d7fe0") : slot == 2 ? new Color("d64545") :
                        slot == 3 ? new Color("4caf50") : new Color("a8957d"),
                CustomMinimumSize = new Vector2(32 * scale, 42 * scale),
            };
            rowContent.AddChild(shield);
            slotNames[slot - 1] = new Label
            {
                Text = slot <= 2 ? $"Player {slot}" : "Unavailable",
                CustomMinimumSize = new Vector2(130 * scale, 0),
            };
            rowContent.AddChild(slotNames[slot - 1]);

            slotTypes[slot - 1] = new Label
            {
                Text = slot <= 2 ? "Human" : "Closed",
                CustomMinimumSize = new Vector2(120 * scale, 44 * scale),
                VerticalAlignment = VerticalAlignment.Center,
            };
            rowContent.AddChild(slotTypes[slot - 1]);
        }

        void ApplyDesignedMode(int selectedMode)
        {
            slotNames[0].Text = "Player 1";
            slotNames[1].Text = "Player 2";
            slotTypes[0].Text = selectedMode == 2 ? "AI" : "Human";
            slotTypes[1].Text = selectedMode switch
            {
                1 => "Human",
                2 => "AI",
                _ => "AI",
            };
            for (var slot = 3; slot <= 6; slot++)
            {
                slotNames[slot - 1].Text = "Unavailable";
                slotTypes[slot - 1].Text = "Closed";
            }
        }
        ApplyDesignedMode(mode.Selected);
        mode.ItemSelected += index => ApplyDesignedMode((int)index);

        var mapColumn = new VBoxContainer();
        mapColumn.CustomMinimumSize = new Vector2(viewport.X * 0.30f, 0);
        columns.AddChild(mapColumn);
        MenuDesign_AddSectionTitle(mapColumn, "Map");
        var mapPreview = MenuDesign_AddMapCard(mapColumn, "Generated map", 2);

        void UpdateMapPreview()
        {
            var preview = MatchFactory.CreateHumanVsAi(_seed, _mapSize, _mapSize);
            mapPreview.Texture = MenuDesign_CreateMapPreview(preview);
        }
        seed.ValueChanged += _ => UpdateMapPreview();

        var mapSize = new OptionButton();
        mapSize.AddItem("64 x 64");
        mapSize.AddItem("96 x 96");
        mapSize.Selected = _mapSize == 64 ? 0 : 1;
        mapSize.ItemSelected += index =>
        {
            _mapSize = index == 0 ? 64 : 96;
            UpdateMapPreview();
        };
        MenuDesign_AddDropdownRow(mapColumn, "Map size", mapSize);
        UpdateMapPreview();

        var victoryLabel = new Label
        {
            Text = "Victory: Conquest (available)",
            CustomMinimumSize = new Vector2(420 * scale, 52 * scale),
            VerticalAlignment = VerticalAlignment.Center,
        };
        mapColumn.AddChild(victoryLabel);

        var start = MenuDesign_CreateButton("Start Game", true);
        start.CustomMinimumSize = new Vector2(250 * scale, 64 * scale);
        start.Position = new Vector2(viewport.X * 0.895f - 286 * scale, viewport.Y * 0.778f - 100 * scale);
        start.Pressed += () =>
        {
            var simulation = mode.Selected switch
            {
                1 => MatchFactory.CreateHumanVsHuman(_seed, _mapSize, _mapSize),
                2 => MatchFactory.CreateAiVsAi(_seed, _mapSize, _mapSize),
                _ => MatchFactory.CreateHumanVsAi(_seed, _mapSize, _mapSize),
            };
            StartMatch(simulation);
        };
        panel.AddChild(start);
    }

    public void ShowDesignedSettings()
    {
        if (_simulation is not null && _settingsOverlay is not null) return;

        Control root;
        bool liveMatch = _simulation is not null;
        ColorRect? overlay = null;
        bool pausedBeforeSettings = _paused;

        if (liveMatch)
        {
            if (_screen is null) return;
            root = _screen;
            overlay = new ColorRect
            {
                Color = new Color(0.16f, 0.11f, 0.07f, 0.55f),
                Name = "MenuDesign_LiveSettingsOverlay",
            };
            overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            root.AddChild(overlay);
            _settingsOverlay = overlay;
            _paused = true;
        }
        else
        {
            ClearScreen();
            root = NewScreen();
            MenuDesign_AddLandscape(root);
            MenuDesign_DimBackground(root);
        }

        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var panelRoot = liveMatch ? (Control)overlay! : root;
        var panel = MenuDesign_AddPanel(panelRoot, 1100 * scale, 780 * scale);
        panel.Position = new Vector2((viewport.X - 1100 * scale) * 0.5f, (viewport.Y - 780 * scale) * 0.5f);
        MenuDesign_AddRibbon(panel, "Settings");

        if (!liveMatch)
        {
            var back = MenuDesign_CreateButton("Back", false);
            back.CustomMinimumSize = new Vector2(150 * scale, 56 * scale);
            back.Position = new Vector2(48 * scale, 48 * scale);
            back.Pressed += () => ShowDesignedMainMenu();
            root.AddChild(back);
        }

        var content = new VBoxContainer
        {
            Position = new Vector2(50 * scale, 86 * scale),
            CustomMinimumSize = new Vector2(1000 * scale, 620 * scale),
        };
        content.AddThemeConstantOverride("separation", (int)(16 * scale));
        panel.AddChild(content);

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", (int)(12 * scale));
        content.AddChild(tabs);
        foreach (var tabName in new[] { "Graphics", "Audio", "Controls", "Game" })
        {
            var tab = MenuDesign_CreateButton(tabName, tabName == "Graphics");
            tab.CustomMinimumSize = new Vector2(238 * scale, 52 * scale);
            tab.Disabled = tabName != "Graphics";
            tabs.AddChild(tab);
        }

        var resolution = new OptionButton();
        resolution.AddItem("1920 x 1080");
        resolution.AddItem("1280 x 720");
        resolution.AddItem("1152 x 648");
        var currentSize = DisplayServer.WindowGetSize();
        resolution.Selected = currentSize.X >= 1900 && currentSize.Y >= 1000 ? 0
            : currentSize.X <= 1152 && currentSize.Y <= 648 ? 2 : 1;
        MenuDesign_AddSettingsRow(content, "Resolution", resolution);

        var window = new OptionButton();
        window.AddItem("Windowed");
        window.AddItem("Fullscreen");
        window.Selected = _fullscreen ? 1 : 0;
        MenuDesign_AddSettingsRow(content, "Window", window);

        var quality = new OptionButton();
        quality.AddItem("Low");
        quality.AddItem("Medium");
        quality.AddItem("High");
        quality.Selected = 2;
        quality.Disabled = true;
        MenuDesign_AddSettingsRow(content, "Quality", quality);

        var vsyncRow = new HBoxContainer();
        vsyncRow.CustomMinimumSize = new Vector2(1000 * scale, 48 * scale);
        vsyncRow.AddChild(new Label { Text = "VSync", CustomMinimumSize = new Vector2(400 * scale, 48 * scale) });
        var vsync = new CheckButton { ButtonPressed = true };
        vsyncRow.AddChild(vsync);
        content.AddChild(vsyncRow);

        var uiScaleRow = new HBoxContainer();
        uiScaleRow.CustomMinimumSize = new Vector2(1000 * scale, 48 * scale);
        uiScaleRow.AddChild(new Label { Text = "UI scale", CustomMinimumSize = new Vector2(400 * scale, 48 * scale) });
        var uiScale = new HSlider { MinValue = 75, MaxValue = 125, Value = 100, CustomMinimumSize = new Vector2(360 * scale, 36 * scale) };
        var uiScaleValue = new Label { Text = "100%", CustomMinimumSize = new Vector2(100 * scale, 48 * scale) };
        uiScale.ValueChanged += value => uiScaleValue.Text = $"{(int)value}%";
        uiScale.Editable = false;
        uiScaleRow.AddChild(uiScale);
        uiScaleRow.AddChild(uiScaleValue);
        content.AddChild(uiScaleRow);

        var unavailable = new Label
        {
            Text = "Quality and UI scale unavailable",
            CustomMinimumSize = new Vector2(1000 * scale, 32 * scale),
        };
        unavailable.AddThemeColorOverride("font_color", new Color("6b5442"));
        content.AddChild(unavailable);

        var buttons = new HBoxContainer
        {
            CustomMinimumSize = new Vector2(1000 * scale, 64 * scale),
        };
        buttons.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        content.AddChild(buttons);

        var reset = MenuDesign_CreateButton("Reset", false);
        reset.CustomMinimumSize = new Vector2(200 * scale, 64 * scale);
        reset.Pressed += () =>
        {
            resolution.Selected = 1;
            window.Selected = 0;
            vsync.ButtonPressed = true;
            uiScale.Value = 100;
        };
        buttons.AddChild(reset);
        var spacer = new Control { CustomMinimumSize = new Vector2(400 * scale, 64 * scale) };
        buttons.AddChild(spacer);
        var apply = MenuDesign_CreateButton("Apply", true);
        apply.CustomMinimumSize = new Vector2(200 * scale, 64 * scale);
        apply.Pressed += () =>
        {
            var selectedResolution = resolution.Selected switch
            {
                0 => new Vector2I(1920, 1080),
                2 => new Vector2I(1152, 648),
                _ => new Vector2I(1280, 720),
            };
            if (window.Selected == 1)
            {
                _fullscreen = true;
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
            }
            else
            {
                _fullscreen = false;
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetSize(selectedResolution);
            }
            ProjectSettings.SetSetting("display/window/vsync/vsync_mode",
                vsync.ButtonPressed ? 1 : 0);

            if (liveMatch)
            {
                overlay?.QueueFree();
                _settingsOverlay = null;
                _paused = pausedBeforeSettings;
            }
        };
        buttons.AddChild(apply);

        var close = MenuDesign_CreateButton("Close", false);
        close.CustomMinimumSize = new Vector2(150 * scale, 64 * scale);
        close.Pressed += () =>
        {
            if (liveMatch)
            {
                overlay?.QueueFree();
                _settingsOverlay = null;
                _paused = pausedBeforeSettings;
            }
            else
            {
                ShowDesignedMainMenu();
            }
        };
        buttons.AddChild(close);
    }

    private static float MenuDesign_ClampScale(Vector2 size)
    {
        var scale = MathF.Min(size.X / 1920f, size.Y / 1080f);
        return Math.Clamp(scale, 0.60f, 1f);
    }

    private static void MenuDesign_AddLandscape(Control root)
    {
        var landscape = new MenuDesign_LandscapeCanvas
        {
            Name = "MenuDesign_Landscape",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        landscape.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(landscape);
    }

    private static void MenuDesign_DimBackground(Control root)
    {
        root.AddChild(new ColorRect
        {
            Color = new Color(0.16f, 0.11f, 0.07f, 0.28f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        }.WithMenuDesignAnchors());
    }

    private static Control MenuDesign_AddPanel(Control root, float width, float height)
    {
        var panel = new Control
        {
            CustomMinimumSize = new Vector2(width, height),
            Size = new Vector2(width, height),
        };
        var scale = MenuDesign_ClampScale(root.GetViewportRect().Size);
        var theme = new Theme();
        theme.SetColor("font_color", "Label", new Color("463b2b"));
        theme.SetFontSize("font_size", "Label", (int)(18 * scale));
        theme.SetColor("font_color", "OptionButton", new Color("463b2b"));
        theme.SetColor("font_hover_color", "OptionButton", new Color("463b2b"));
        theme.SetColor("font_pressed_color", "OptionButton", new Color("463b2b"));
        theme.SetColor("font_disabled_color", "OptionButton", new Color("897d69"));
        theme.SetColor("font_color", "LineEdit", new Color("463b2b"));
        theme.SetColor("font_uneditable_color", "LineEdit", new Color("897d69"));
        theme.SetColor("font_placeholder_color", "LineEdit", new Color("897d69"));
        var inputStyle = new StyleBoxFlat
        {
            BgColor = new Color("fff8ea"),
            BorderColor = new Color("d4b47a"),
            ContentMarginLeft = 8 * scale,
            ContentMarginRight = 8 * scale,
        };
        inputStyle.SetBorderWidthAll(Math.Max(1, (int)(2 * scale)));
        inputStyle.SetCornerRadiusAll((int)(7 * scale));
        theme.SetStylebox("normal", "OptionButton", inputStyle);
        theme.SetStylebox("hover", "OptionButton", inputStyle);
        theme.SetStylebox("pressed", "OptionButton", inputStyle);
        theme.SetStylebox("normal", "LineEdit", inputStyle);
        theme.SetStylebox("focus", "LineEdit", inputStyle);
        panel.Theme = theme;
        var style = new StyleBoxFlat
        {
            BgColor = new Color("f6e7c8"),
            BorderColor = new Color("b48a4e"),
            BorderWidthTop = (int)(4 * scale),
            BorderWidthBottom = (int)(4 * scale),
            BorderWidthLeft = (int)(4 * scale),
            BorderWidthRight = (int)(4 * scale),
            ShadowColor = new Color(0.16f, 0.11f, 0.07f, 0.35f),
            ShadowSize = (int)(18 * scale),
            ShadowOffset = new Vector2(0, 10 * scale),
            ContentMarginLeft = 10 * scale,
            ContentMarginRight = 10 * scale,
            ContentMarginTop = 10 * scale,
            ContentMarginBottom = 10 * scale,
        };
        style.SetCornerRadiusAll((int)(22 * scale));
        var background = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        background.AddThemeStyleboxOverride("panel", style);
        panel.AddChild(background);

        var innerStyle = new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0),
            BorderColor = new Color("d9be86"),
            BorderWidthTop = (int)(2 * scale),
            BorderWidthBottom = (int)(2 * scale),
            BorderWidthLeft = (int)(2 * scale),
            BorderWidthRight = (int)(2 * scale),
        };
        innerStyle.SetCornerRadiusAll((int)(14 * scale));
        var innerFrame = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        innerFrame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        innerFrame.OffsetLeft = 10 * scale;
        innerFrame.OffsetTop = 10 * scale;
        innerFrame.OffsetRight = -10 * scale;
        innerFrame.OffsetBottom = -10 * scale;
        innerFrame.AddThemeStyleboxOverride("panel", innerStyle);
        panel.AddChild(innerFrame);

        root.AddChild(panel);
        return panel;
    }

    private static void MenuDesign_AddRibbon(Control panel, string title)
    {
        var scale = MenuDesign_ClampScale(panel.GetViewportRect().Size);
        var width = 360 * scale;
        var height = 64 * scale;
        var tails = new MenuDesign_RibbonCanvas
        {
            Position = new Vector2(panel.CustomMinimumSize.X * 0.5f - width * 0.5f, -28 * scale),
            CustomMinimumSize = new Vector2(width, height),
            Size = new Vector2(width, height),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(tails);
        var ribbon = new PanelContainer
        {
            Position = new Vector2(panel.CustomMinimumSize.X * 0.5f - 150 * scale, -28 * scale),
            CustomMinimumSize = new Vector2(300 * scale, 52 * scale),
            Size = new Vector2(300 * scale, 52 * scale),
        };
        var style = new StyleBoxFlat { BgColor = new Color("c8553d") };
        style.SetCornerRadiusAll((int)(3 * scale));
        ribbon.AddThemeStyleboxOverride("panel", style);
        var label = new Label
        {
            Text = title,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride("font_size", (int)(32 * scale));
        label.AddThemeColorOverride("font_color", new Color("fff8ea"));
        if (_titleFont is not null) label.AddThemeFontOverride("font", _titleFont);
        ribbon.AddChild(label);
        panel.AddChild(ribbon);
    }

    private static void MenuDesign_AddBackButton(Control root, Action action)
    {
        var button = MenuDesign_CreateButton("Back", false);
        var scale = MenuDesign_ClampScale(root.GetViewportRect().Size);
        button.CustomMinimumSize = new Vector2(150 * scale, 56 * scale);
        button.Size = button.CustomMinimumSize;
        button.Position = new Vector2(60 * scale, 48 * scale);
        var ghost = new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0),
            BorderColor = new Color(1, 0.97f, 0.9f, 0.70f),
            BorderWidthTop = (int)(2 * scale),
            BorderWidthBottom = (int)(2 * scale),
            BorderWidthLeft = (int)(2 * scale),
            BorderWidthRight = (int)(2 * scale),
        };
        ghost.SetCornerRadiusAll((int)(16 * scale));
        button.AddThemeStyleboxOverride("normal", ghost);
        button.AddThemeStyleboxOverride("hover", ghost);
        button.AddThemeStyleboxOverride("pressed", ghost);
        button.AddThemeColorOverride("font_color", new Color("fff8ea"));
        button.AddThemeFontSizeOverride("font_size", (int)(22 * scale));
        button.Pressed += action;
        root.AddChild(button);
    }

    private static void MenuDesign_AddButton(Container container, string text, float width, float height, bool primary, Action action)
    {
        var button = MenuDesign_CreateButton(text, primary);
        button.CustomMinimumSize = new Vector2(width, height);
        button.Pressed += action;
        container.AddChild(button);
    }

    private static Button MenuDesign_CreateButton(string text, bool primary)
    {
        var scale = MenuDesign_GetActiveScale();
        var button = new Button
        {
            Text = text,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        var normal = new StyleBoxFlat
        {
            BgColor = primary ? new Color("c8553d") : new Color("fff8ea"),
            BorderColor = primary ? new Color("9e3b28") : new Color("d9be86"),
            BorderWidthBottom = (int)(6 * scale),
            BorderWidthLeft = (int)(2 * scale),
            BorderWidthRight = (int)(2 * scale),
            BorderWidthTop = (int)(2 * scale),
        };
        normal.SetCornerRadiusAll((int)(16 * scale));
        button.AddThemeStyleboxOverride("normal", normal);
        var disabled = new StyleBoxFlat
        {
            BgColor = new Color("d8cdb8"),
            BorderColor = new Color("bfb29b"),
            BorderWidthBottom = (int)(6 * scale),
        };
        disabled.SetCornerRadiusAll((int)(16 * scale));
        button.AddThemeStyleboxOverride("disabled", disabled);
        button.AddThemeColorOverride("font_color", primary ? new Color("fff8ea") : new Color("3b2a1e"));
        button.AddThemeColorOverride("font_disabled_color", new Color("9c8e7c"));
        button.AddThemeFontSizeOverride("font_size", (int)(26 * scale));
        button.AddThemeConstantOverride("outline_size", 1);
        return button;
    }

    private static void MenuDesign_AddSectionTitle(Container container, string title)
    {
        var scale = MenuDesign_GetActiveScale();
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", (int)(26 * scale));
        label.AddThemeColorOverride("font_color", new Color("3b2a1e"));
        if (_titleFont is not null) label.AddThemeFontOverride("font", _titleFont);
        container.AddChild(label);
    }

    private static TextureRect MenuDesign_AddMapCard(Container container, string name, int players)
    {
        var scale = MenuDesign_GetActiveScale();
        var card = new PanelContainer { CustomMinimumSize = new Vector2(420 * scale, 280 * scale) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("fff8ea"),
            BorderColor = new Color("d9be86"),
        };
        style.SetBorderWidthAll((int)(2 * scale));
        style.SetCornerRadiusAll((int)(18 * scale));
        card.AddThemeStyleboxOverride("panel", style);
        var content = new VBoxContainer();
        card.AddChild(content);

        var map = new PanelContainer { CustomMinimumSize = new Vector2(390 * scale, 190 * scale) };
        var mapStyle = new StyleBoxFlat { BgColor = new Color("8cc063") };
        mapStyle.SetCornerRadiusAll((int)(16 * scale));
        map.AddThemeStyleboxOverride("panel", mapStyle);
        var preview = new TextureRect
        {
            Name = "MenuDesign_MapPreview",
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        map.AddChild(preview);
        content.AddChild(map);
        content.AddChild(new Label { Text = name });
        content.AddChild(new Label { Text = $"{players} players" });
        container.AddChild(card);
        return preview;
    }

    private static ImageTexture MenuDesign_CreateMapPreview(GameSimulation simulation)
    {
        var image = Image.CreateEmpty(simulation.Width, simulation.Height, false, Image.Format.Rgba8);
        var ground = new Color("8cc063");
        var obstacle = new Color("6b7957");
        for (var y = 0; y < simulation.Height; y++)
        for (var x = 0; x < simulation.Width; x++)
            image.SetPixel(x, y, simulation.IsTerrainBlocked(x, y) ? obstacle : ground);
        foreach (var entity in simulation.Entities.Values)
        {
            if (entity.Kind != EntityKind.Headquarters) continue;
            var color = entity.OwnerPlayerId == 1 ? new Color("3d7fe0") : new Color("d64545");
            var centerX = (int)entity.Position.X + 2;
            var centerY = (int)entity.Position.Y + 2;
            for (var y = Math.Max(0, centerY - 1); y <= Math.Min(simulation.Height - 1, centerY + 1); y++)
            for (var x = Math.Max(0, centerX - 1); x <= Math.Min(simulation.Width - 1, centerX + 1); x++)
                image.SetPixel(x, y, color);
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static void MenuDesign_AddDropdownRow(Container container, string labelText, OptionButton dropdown)
    {
        var scale = MenuDesign_GetActiveScale();
        container.AddChild(new Label { Text = labelText });
        dropdown.CustomMinimumSize = new Vector2(420 * scale, 52 * scale);
        var dropdownStyle = new StyleBoxFlat
        {
            BgColor = new Color("fff8ea"),
            BorderColor = new Color("d4b47a"),
        };
        dropdownStyle.SetBorderWidthAll((int)(2 * scale));
        dropdown.AddThemeStyleboxOverride("normal", dropdownStyle);
        container.AddChild(dropdown);
    }

    private static void MenuDesign_AddSettingsRow(Container container, string labelText, OptionButton dropdown)
    {
        var scale = MenuDesign_GetActiveScale();
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(1000 * scale, 52 * scale) };
        row.AddChild(new Label
        {
            Text = labelText,
            CustomMinimumSize = new Vector2(400 * scale, 52 * scale),
            VerticalAlignment = VerticalAlignment.Center,
        });
        dropdown.CustomMinimumSize = new Vector2(320 * scale, 52 * scale);
        row.AddChild(dropdown);
        container.AddChild(row);
    }

    private static float MenuDesign_GetActiveScale()
    {
        if (Engine.GetMainLoop() is SceneTree tree)
            return MenuDesign_ClampScale(tree.Root.GetVisibleRect().Size);
        return 1f;
    }

    private static void MenuDesign_ShowUnavailable(Control root, string title, string detail)
    {
        var overlay = new ColorRect { Color = new Color(0.16f, 0.11f, 0.07f, 0.55f) }.WithMenuDesignAnchors();
        root.AddChild(overlay);
        var scale = MenuDesign_ClampScale(root.GetViewportRect().Size);
        var panel = MenuDesign_AddPanel(root, 720 * scale, 320 * scale);
        panel.Position = new Vector2((root.GetViewportRect().Size.X - 720 * scale) * 0.5f,
            (root.GetViewportRect().Size.Y - 320 * scale) * 0.5f);
        MenuDesign_AddRibbon(panel, title);
        var content = new VBoxContainer
        {
            Position = new Vector2(60 * scale, 80 * scale),
            CustomMinimumSize = new Vector2(600 * scale, 180 * scale),
        };
        content.AddChild(new Label
        {
            Text = detail,
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(600 * scale, 60 * scale),
        });
        var close = MenuDesign_CreateButton("Back", false);
        close.CustomMinimumSize = new Vector2(200 * scale, 64 * scale);
        close.Pressed += () => overlay.QueueFree();
        content.AddChild(close);
        panel.AddChild(content);
    }

    private void MenuDesign_ShowCredits(Control root)
    {
        MenuDesign_DimBackground(root);
        var viewport = root.GetViewportRect().Size;
        var scale = MenuDesign_ClampScale(viewport);
        var panel = MenuDesign_AddPanel(root, 900 * scale, 500 * scale);
        panel.Position = new Vector2((viewport.X - 900 * scale) * 0.5f,
            (viewport.Y - 500 * scale) * 0.5f);
        MenuDesign_AddRibbon(panel, "Credits");
        var content = new VBoxContainer
        {
            Position = new Vector2(100 * scale, 76 * scale),
            CustomMinimumSize = new Vector2(700 * scale, 330 * scale),
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        content.AddThemeConstantOverride("separation", (int)(14 * scale));
        foreach (var (role, name) in new[]
        {
            ("Game Design", "Wenish"),
            ("Programming", "Wenish"),
            ("Thanks to", "Our playtesters"),
        })
        {
            var credit = new VBoxContainer();
            credit.AddThemeConstantOverride("separation", (int)(2 * scale));
            var roleLabel = new Label
            {
                Text = role,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            roleLabel.AddThemeFontSizeOverride("font_size", (int)(18 * scale));
            roleLabel.AddThemeColorOverride("font_color", new Color("c8553d"));
            credit.AddChild(roleLabel);
            var nameLabel = new Label
            {
                Text = name,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            nameLabel.AddThemeFontSizeOverride("font_size", (int)(30 * scale));
            if (_titleFont is not null) nameLabel.AddThemeFontOverride("font", _titleFont);
            credit.AddChild(nameLabel);
            content.AddChild(credit);
        }
        var back = MenuDesign_CreateButton("Back", false);
        back.CustomMinimumSize = new Vector2(150 * scale, 56 * scale);
        back.Pressed += () => ShowDesignedMainMenu();
        content.AddChild(back);
        panel.AddChild(content);
    }

    private static void MenuDesign_ShowExitDialog(Control root)
    {
        var overlay = new ColorRect { Color = new Color(0.16f, 0.11f, 0.07f, 0.55f) }.WithMenuDesignAnchors();
        root.AddChild(overlay);
        var scale = MenuDesign_ClampScale(root.GetViewportRect().Size);
        var panel = MenuDesign_AddPanel(root, 640 * scale, 300 * scale);
        panel.Position = new Vector2((root.GetViewportRect().Size.X - 640 * scale) * 0.5f,
            (root.GetViewportRect().Size.Y - 300 * scale) * 0.5f);
        MenuDesign_AddRibbon(panel, "Leave?");
        var content = new HBoxContainer
        {
            Position = new Vector2(70 * scale, 190 * scale),
        };
        content.AddThemeConstantOverride("separation", (int)(20 * scale));
        var stay = MenuDesign_CreateButton("Stay", false);
        stay.CustomMinimumSize = new Vector2(220 * scale, 64 * scale);
        stay.Pressed += () => { panel.QueueFree(); overlay.QueueFree(); };
        content.AddChild(stay);
        var exit = MenuDesign_CreateButton("Exit", true);
        exit.CustomMinimumSize = new Vector2(220 * scale, 64 * scale);
        exit.Pressed += () => root.GetTree().Quit();
        content.AddChild(exit);
        panel.AddChild(content);
        panel.AddChild(new Label
        {
            Text = "Your settlers will miss you.",
            Position = new Vector2(60 * scale, 110 * scale),
            CustomMinimumSize = new Vector2(520 * scale, 40 * scale),
            HorizontalAlignment = HorizontalAlignment.Center,
        });
    }
}

internal sealed partial class MenuDesign_LandscapeCanvas : Control
{
    public override void _Draw()
    {
        var sx = Size.X / 1920f;
        var sy = Size.Y / 1080f;
        Vector2 P(float x, float y) => new(x * sx, y * sy);
        const int skyBands = 144;
        var topSky = new Color("7ec4ec");
        var middleSky = new Color("d8f0fa");
        var lowSky = new Color("fff1d2");
        for (var band = 0; band < skyBands; band++)
        {
            var top = band / (float)skyBands;
            var bottom = (band + 1) / (float)skyBands;
            Color SkyAt(float t) => t < 0.48f
                ? topSky.Lerp(middleSky, t / 0.48f)
                : middleSky.Lerp(lowSky, (t - 0.48f) / 0.52f);
            DrawRect(new Rect2(0, top * Size.Y, Size.X, (bottom - top) * Size.Y + 1),
                SkyAt((top + bottom) * 0.5f));
        }

        DrawCircle(P(1572, 180), 76 * MathF.Min(sx, sy), new Color("ffe28a"));

        MenuDesign_DrawCloud(P(820, 80), 1.05f * sx, sy);
        MenuDesign_DrawCloud(P(1040, 205), 0.75f * sx, sy);
        MenuDesign_DrawLandform(new Color("8cc063"),
            new Vector2(0, 690), new Vector2(330, 605), new Vector2(700, 655),
            new Vector2(980, 745), new Vector2(1260, 600), new Vector2(1580, 548),
            new Vector2(1920, 575));
        MenuDesign_DrawLandform(new Color("7da85a"),
            new Vector2(0, 825), new Vector2(310, 750), new Vector2(690, 765),
            new Vector2(1050, 900), new Vector2(1420, 820), new Vector2(1750, 735),
            new Vector2(1920, 742));
        MenuDesign_DrawLandform(new Color("719f4f"),
            new Vector2(0, 830), new Vector2(400, 770), new Vector2(780, 815),
            new Vector2(1120, 910), new Vector2(1510, 850), new Vector2(1920, 790));
        MenuDesign_DrawLandform(new Color("5e9a43"),
            new Vector2(950, 1080), new Vector2(1250, 980), new Vector2(1510, 855),
            new Vector2(1740, 820), new Vector2(1920, 830));

        MenuDesign_DrawTemple(P(1332, 468), sx, sy);

        MenuDesign_DrawHouse(P(762, 834), sx, sy);
        MenuDesign_DrawHouse(P(875, 880), sx, sy);
        MenuDesign_DrawHouse(P(1000, 832), sx, sy);
        MenuDesign_DrawHouse(P(1530, 880), sx, sy);

        MenuDesign_DrawTree(P(102, 842), sx, sy, 34);
        MenuDesign_DrawTree(P(192, 855), sx, sy, 28);
        MenuDesign_DrawTree(P(710, 836), sx, sy, 26);
        MenuDesign_DrawTree(P(1135, 818), sx, sy, 36);
        MenuDesign_DrawTree(P(1206, 842), sx, sy, 26);
        MenuDesign_DrawTree(P(1716, 830), sx, sy, 34);
        MenuDesign_DrawTree(P(1812, 860), sx, sy, 28);
        MenuDesign_DrawTree(P(1880, 836), sx, sy, 38);
    }

    private void MenuDesign_DrawCloud(Vector2 center, float sx, float sy)
    {
        var scale = MathF.Min(sx, sy);
        DrawCircle(center + new Vector2(-42 * sx, 4 * sy), 28 * scale, new Color("fff8ea"));
        DrawCircle(center + new Vector2(-12 * sx, -10 * sy), 38 * scale, new Color("fff8ea"));
        DrawCircle(center + new Vector2(28 * sx, 4 * sy), 31 * scale, new Color("fff8ea"));
        DrawRect(new Rect2(center.X - 70 * sx, center.Y - 4 * sy, 140 * sx, 30 * sy), new Color("fff8ea"));
    }

    private void MenuDesign_DrawLandform(Color color, params Vector2[] anchors)
    {
        var curve = new List<Vector2>();
        for (var segment = 0; segment < anchors.Length - 1; segment++)
        {
            var p0 = P(anchors[Math.Max(0, segment - 1)].X, anchors[Math.Max(0, segment - 1)].Y);
            var p1 = P(anchors[segment].X, anchors[segment].Y);
            var p2 = P(anchors[segment + 1].X, anchors[segment + 1].Y);
            var p3 = P(anchors[Math.Min(anchors.Length - 1, segment + 2)].X,
                anchors[Math.Min(anchors.Length - 1, segment + 2)].Y);
            for (var step = 0; step < 16; step++)
            {
                var t = step / 16f;
                var t2 = t * t;
                var t3 = t2 * t;
                curve.Add((p1 * 2f + (-p0 + p2) * t
                    + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * t2
                    + (-p0 + p1 * 3f - p2 * 3f + p3) * t3) * 0.5f);
            }
        }
        curve.Add(P(anchors[^1].X, anchors[^1].Y));
        curve.Add(P(anchors[^1].X, 1080));
        curve.Add(P(anchors[0].X, 1080));
        DrawColoredPolygon(curve.ToArray(), color);
    }

    private void MenuDesign_DrawTemple(Vector2 topLeft, float sx, float sy)
    {
        var roof = new[]
        {
            P(topLeft.X - 35 * sx, topLeft.Y + 65 * sy),
            P(topLeft.X + 80 * sx, topLeft.Y + 65 * sy),
            P(topLeft.X + 22 * sx, topLeft.Y),
        };
        DrawPolygon(roof, new[] { new Color("c8553d") });
        DrawRect(R(topLeft.X - 18 * sx, topLeft.Y + 65 * sy, 160 * sx, 14 * sy), new Color("fff8ea"));
        for (var i = 0; i < 5; i++)
        {
            DrawRect(R(topLeft.X - 4 * sx + i * 34 * sx, topLeft.Y + 78 * sy, 14 * sx, 48 * sy), new Color("fff8ea"));
        }
        DrawRect(R(topLeft.X - 18 * sx, topLeft.Y + 126 * sy, 178 * sx, 12 * sy), new Color("fff8ea"));
    }

    private void MenuDesign_DrawHouse(Vector2 topLeft, float sx, float sy)
    {
        DrawRect(R(topLeft.X + 8 * sx, topLeft.Y + 28 * sy, 62 * sx, 42 * sy), new Color("fff8ea"));
        DrawRect(R(topLeft.X + 33 * sx, topLeft.Y + 48 * sy, 12 * sx, 22 * sy), new Color("6b5442"));
        var roof = new[]
        {
            P(topLeft.X - 2 * sx, topLeft.Y + 30 * sy),
            P(topLeft.X + 78 * sx, topLeft.Y + 30 * sy),
            P(topLeft.X + 38 * sx, topLeft.Y),
        };
        DrawPolygon(roof, new[] { new Color("c8553d") });
    }

    private void MenuDesign_DrawTree(Vector2 bottom, float sx, float sy, float radius)
    {
        var scale = MathF.Min(sx, sy);
        DrawRect(R(bottom.X - 5 * sx, bottom.Y - 34 * sy, 10 * sx, 34 * sy), new Color("8a4f32"));
        DrawCircle(P(bottom.X, bottom.Y - 48 * sy), radius * scale, new Color("5e9a43"));
        DrawCircle(P(bottom.X - 12 * sx, bottom.Y - 55 * sy), radius * 0.58f * scale, new Color("719f4f"));
    }

    private Vector2 P(float x, float y) => new(x * Size.X / 1920f, y * Size.Y / 1080f);
    private Rect2 R(float x, float y, float w, float h) =>
        new(P(x, y), new Vector2(w * Size.X / 1920f, h * Size.Y / 1080f));
}

internal sealed partial class MenuDesign_RibbonCanvas : Control
{
    public override void _Draw()
    {
        var sx = Size.X / 360f;
        var sy = Size.Y / 64f;
        Vector2 P(float x, float y) => new(x * sx, y * sy);
        var tail = new Color("9e3b28");
        var fold = new Color("7a2c1c");
        DrawColoredPolygon(new[]
        {
            P(0, 8), P(52, 8), P(52, 56), P(0, 56), P(20, 32),
        }, tail);
        DrawColoredPolygon(new[]
        {
            P(308, 8), P(360, 8), P(340, 32), P(360, 56), P(308, 56),
        }, tail);
        DrawColoredPolygon(new[]
        {
            P(30, 8), P(56, 8), P(56, 40), P(30, 56), P(44, 32),
        }, fold);
        DrawColoredPolygon(new[]
        {
            P(304, 8), P(330, 8), P(330, 56), P(316, 32), P(330, 40),
        }, fold);
    }
}

internal static class MenuDesignControlExtensions
{
    public static T WithMenuDesignAnchors<T>(this T control) where T : Control
    {
        control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return control;
    }

    public static T WithMenuDesignRound<T>(this T control, Color color) where T : Control
    {
        var style = new StyleBoxFlat { BgColor = color };
        style.SetCornerRadiusAll(18);
        control.AddThemeStyleboxOverride("panel", style);
        return control;
    }
}
