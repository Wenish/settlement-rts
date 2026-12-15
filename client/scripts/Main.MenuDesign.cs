using Godot;
using SettlementRTS.Simulation;
using System;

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
            Position = new Vector2(108 * scale, 103 * scale),
            Modulate = new Color(0.35f, 0.23f, 0.13f, 0.55f),
        };
        logoShadow.AddThemeFontSizeOverride("font_size", (int)(128 * scale));
        if (_titleFont is not null) logoShadow.AddThemeFontOverride("font", _titleFont);
        root.AddChild(logoShadow);
        var logo = new Label
        {
            Text = "Settlement",
            HorizontalAlignment = HorizontalAlignment.Left,
            Position = new Vector2(100 * scale, 95 * scale),
        };
        logo.AddThemeFontSizeOverride("font_size", (int)(128 * scale));
        logo.AddThemeColorOverride("font_color", new Color("fff8ea"));
        logo.AddThemeColorOverride("font_outline_color", new Color("5a3a22"));
        logo.AddThemeConstantOverride("outline_size", (int)(6 * scale));
        if (_titleFont is not null) logo.AddThemeFontOverride("font", _titleFont);
        root.AddChild(logo);

        var menu = new VBoxContainer
        {
            Position = new Vector2(100 * scale, 316 * scale),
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
        MenuDesign_DimBackground(root);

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
        var mapCard = MenuDesign_AddMapCard(mapColumn, "Generated map", 2);

        var mapSize = new OptionButton();
        mapSize.AddItem("64 x 64");
        mapSize.AddItem("96 x 96");
        mapSize.Selected = _mapSize == 64 ? 0 : 1;
        mapSize.ItemSelected += index => _mapSize = index == 0 ? 64 : 96;
        MenuDesign_AddDropdownRow(mapColumn, "Map size", mapSize);

        var victoryLabel = new Label
        {
            Text = "Victory: Conquest (available)",
            CustomMinimumSize = new Vector2(420 * scale, 52 * scale),
            VerticalAlignment = VerticalAlignment.Center,
        };
        mapColumn.AddChild(victoryLabel);

        var start = MenuDesign_CreateButton("Start Game", true);
        start.CustomMinimumSize = new Vector2(250 * scale, 64 * scale);
        start.AnchorRight = 1;
        start.AnchorTop = 1;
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
        resolution.Selected = 1;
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
        var panel = new Control { CustomMinimumSize = new Vector2(width, height) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("f6e7c8"),
            BorderColor = new Color("b48a4e"),
            BorderWidthTop = 4,
            BorderWidthBottom = 4,
            BorderWidthLeft = 4,
            BorderWidthRight = 4,
            ShadowColor = new Color(0.16f, 0.11f, 0.07f, 0.35f),
            ShadowSize = 18,
            ShadowOffset = new Vector2(0, 10),
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 10,
            ContentMarginBottom = 10,
        };
        style.SetCornerRadiusAll(22);
        var background = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        background.AddThemeStyleboxOverride("panel", style);
        panel.AddChild(background);
        root.AddChild(panel);
        return panel;
    }

    private static void MenuDesign_AddRibbon(Control panel, string title)
    {
        var ribbon = new PanelContainer
        {
            Position = new Vector2(panel.CustomMinimumSize.X * 0.5f - 160, -28),
            CustomMinimumSize = new Vector2(320, 52),
        };
        var style = new StyleBoxFlat { BgColor = new Color("c8553d") };
        style.SetCornerRadiusAll(4);
        ribbon.AddThemeStyleboxOverride("panel", style);
        var label = new Label
        {
            Text = title,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride("font_size", 32);
        label.AddThemeColorOverride("font_color", new Color("fff8ea"));
        if (_titleFont is not null) label.AddThemeFontOverride("font", _titleFont);
        ribbon.AddChild(label);
        panel.AddChild(ribbon);
    }

    private static void MenuDesign_AddBackButton(Control root, Action action)
    {
        var button = MenuDesign_CreateButton("Back", false);
        button.CustomMinimumSize = new Vector2(150, 56);
        button.Position = new Vector2(48, 48);
        button.Modulate = new Color(0.92f, 0.92f, 0.92f);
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
        var button = new Button
        {
            Text = text,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        var normal = new StyleBoxFlat
        {
            BgColor = primary ? new Color("c8553d") : new Color("fff8ea"),
            BorderColor = primary ? new Color("9e3b28") : new Color("d9be86"),
            BorderWidthBottom = 6,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
        };
        normal.SetCornerRadiusAll(16);
        button.AddThemeStyleboxOverride("normal", normal);
        var disabled = new StyleBoxFlat
        {
            BgColor = new Color("d8cdb8"),
            BorderColor = new Color("bfb29b"),
            BorderWidthBottom = 6,
        };
        disabled.SetCornerRadiusAll(16);
        button.AddThemeStyleboxOverride("disabled", disabled);
        button.AddThemeColorOverride("font_color", primary ? new Color("fff8ea") : new Color("3b2a1e"));
        button.AddThemeColorOverride("font_disabled_color", new Color("9c8e7c"));
        button.AddThemeFontSizeOverride("font_size", 26);
        button.AddThemeConstantOverride("outline_size", 1);
        return button;
    }

    private static void MenuDesign_AddSectionTitle(Container container, string title)
    {
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 26);
        label.AddThemeColorOverride("font_color", new Color("3b2a1e"));
        if (_titleFont is not null) label.AddThemeFontOverride("font", _titleFont);
        container.AddChild(label);
    }

    private static PanelContainer MenuDesign_AddMapCard(Container container, string name, int players)
    {
        var card = new PanelContainer { CustomMinimumSize = new Vector2(420, 280) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("fff8ea"),
            BorderColor = new Color("d9be86"),
        };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(18);
        card.AddThemeStyleboxOverride("panel", style);
        var content = new VBoxContainer();
        card.AddChild(content);

        var map = new PanelContainer { CustomMinimumSize = new Vector2(390, 190) };
        var mapStyle = new StyleBoxFlat { BgColor = new Color("8cc063") };
        mapStyle.SetCornerRadiusAll(16);
        map.AddThemeStyleboxOverride("panel", mapStyle);
        content.AddChild(map);
        content.AddChild(new Label { Text = name });
        content.AddChild(new Label { Text = $"{players} players" });
        container.AddChild(card);
        return card;
    }

    private static void MenuDesign_AddDropdownRow(Container container, string labelText, OptionButton dropdown)
    {
        container.AddChild(new Label { Text = labelText });
        dropdown.CustomMinimumSize = new Vector2(420, 52);
        var dropdownStyle = new StyleBoxFlat
        {
            BgColor = new Color("fff8ea"),
            BorderColor = new Color("d4b47a"),
        };
        dropdownStyle.SetBorderWidthAll(2);
        dropdown.AddThemeStyleboxOverride("normal", dropdownStyle);
        container.AddChild(dropdown);
    }

    private static void MenuDesign_AddSettingsRow(Container container, string labelText, OptionButton dropdown)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(1000, 52) };
        row.AddChild(new Label
        {
            Text = labelText,
            CustomMinimumSize = new Vector2(400, 52),
            VerticalAlignment = VerticalAlignment.Center,
        });
        dropdown.CustomMinimumSize = new Vector2(320, 52);
        row.AddChild(dropdown);
        container.AddChild(row);
    }

    private static void MenuDesign_ShowUnavailable(Control root, string title, string detail)
    {
        var overlay = new ColorRect { Color = new Color(0.16f, 0.11f, 0.07f, 0.55f) }.WithMenuDesignAnchors();
        root.AddChild(overlay);
        var panel = MenuDesign_AddPanel(root, 720, 320);
        panel.Position = new Vector2((root.GetViewportRect().Size.X - 720) * 0.5f,
            (root.GetViewportRect().Size.Y - 320) * 0.5f);
        MenuDesign_AddRibbon(panel, title);
        var content = new VBoxContainer
        {
            Position = new Vector2(60, 80),
            CustomMinimumSize = new Vector2(600, 180),
        };
        content.AddChild(new Label
        {
            Text = detail,
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new Vector2(600, 60),
        });
        var close = MenuDesign_CreateButton("Back", false);
        close.CustomMinimumSize = new Vector2(200, 64);
        close.Pressed += () => overlay.QueueFree();
        content.AddChild(close);
        panel.AddChild(content);
    }

    private void MenuDesign_ShowCredits(Control root)
    {
        MenuDesign_DimBackground(root);
        var viewport = root.GetViewportRect().Size;
        var panel = MenuDesign_AddPanel(root, 900, 500);
        panel.Position = new Vector2((viewport.X - 900) * 0.5f, (viewport.Y - 500) * 0.5f);
        MenuDesign_AddRibbon(panel, "Credits");
        var content = new VBoxContainer
        {
            Position = new Vector2(100, 90),
            CustomMinimumSize = new Vector2(700, 320),
            Alignment = BoxContainer.AlignmentMode.Center,
        };
        content.AddChild(new Label { Text = "Game Design\nWenish", HorizontalAlignment = HorizontalAlignment.Center });
        content.AddChild(new Label { Text = "Programming\nWenish", HorizontalAlignment = HorizontalAlignment.Center });
        content.AddChild(new Label { Text = "Thanks to\nOur playtesters", HorizontalAlignment = HorizontalAlignment.Center });
        var back = MenuDesign_CreateButton("Back", false);
        back.CustomMinimumSize = new Vector2(150, 56);
        back.Pressed += () => ShowDesignedMainMenu();
        content.AddChild(back);
        panel.AddChild(content);
    }

    private static void MenuDesign_ShowExitDialog(Control root)
    {
        var overlay = new ColorRect { Color = new Color(0.16f, 0.11f, 0.07f, 0.55f) }.WithMenuDesignAnchors();
        root.AddChild(overlay);
        var panel = MenuDesign_AddPanel(root, 640, 300);
        panel.Position = new Vector2((root.GetViewportRect().Size.X - 640) * 0.5f,
            (root.GetViewportRect().Size.Y - 300) * 0.5f);
        MenuDesign_AddRibbon(panel, "Leave?");
        var content = new HBoxContainer
        {
            Position = new Vector2(70, 190),
        };
        content.AddThemeConstantOverride("separation", 20);
        var stay = MenuDesign_CreateButton("Stay", false);
        stay.CustomMinimumSize = new Vector2(220, 64);
        stay.Pressed += () => { panel.QueueFree(); overlay.QueueFree(); };
        content.AddChild(stay);
        var exit = MenuDesign_CreateButton("Exit", true);
        exit.CustomMinimumSize = new Vector2(220, 64);
        exit.Pressed += () => root.GetTree().Quit();
        content.AddChild(exit);
        panel.AddChild(content);
        panel.AddChild(new Label
        {
            Text = "Your settlers will miss you.",
            Position = new Vector2(60, 110),
            CustomMinimumSize = new Vector2(520, 40),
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
        Rect2 R(float x, float y, float w, float h) => new(P(x, y), new Vector2(w * sx, h * sy));

        DrawRect(R(0, 0, 1920, 1080), new Color("9fd3f0"));
        DrawRect(R(0, 360, 1920, 720), new Color("d8f0fa"));
        DrawRect(R(0, 520, 1920, 560), new Color("fff1d2"));

        DrawCircle(P(1310, 150), 64 * MathF.Min(sx, sy), new Color("f2c230"));

        MenuDesign_DrawCloud(P(820, 80), 1.05f * sx, sy);
        MenuDesign_DrawCloud(P(1040, 205), 0.75f * sx, sy);
        MenuDesign_DrawCloud(P(205, 150), 0.70f * sx, sy);

        MenuDesign_DrawHill(P(330, 760), 980 * sx, 430 * sy, new Color("8cc063"));
        MenuDesign_DrawHill(P(1180, 920), 1020 * sx, 470 * sy, new Color("8cc063"));
        MenuDesign_DrawHill(P(860, 1040), 1180 * sx, 470 * sy, new Color("7da85a"));
        MenuDesign_DrawHill(P(1580, 1160), 1050 * sx, 500 * sy, new Color("5e9a43"));
        MenuDesign_DrawHill(P(540, 1190), 1260 * sx, 390 * sy, new Color("719f4f"));

        MenuDesign_DrawTemple(P(1208, 390), sx, sy);

        MenuDesign_DrawHouse(P(670, 694), sx, sy);
        MenuDesign_DrawHouse(P(730, 739), sx, sy);
        MenuDesign_DrawHouse(P(834, 700), sx, sy);
        MenuDesign_DrawHouse(P(1310, 730), sx, sy);

        MenuDesign_DrawTree(P(72, 640), sx, sy, 34);
        MenuDesign_DrawTree(P(150, 700), sx, sy, 28);
        MenuDesign_DrawTree(P(590, 650), sx, sy, 26);
        MenuDesign_DrawTree(P(940, 625), sx, sy, 36);
        MenuDesign_DrawTree(P(1005, 660), sx, sy, 26);
        MenuDesign_DrawTree(P(1430, 650), sx, sy, 34);
        MenuDesign_DrawTree(P(1510, 690), sx, sy, 28);
        MenuDesign_DrawTree(P(1740, 660), sx, sy, 38);
    }

    private void MenuDesign_DrawCloud(Vector2 center, float sx, float sy)
    {
        var scale = MathF.Min(sx, sy);
        DrawCircle(center + new Vector2(-42 * sx, 4 * sy), 28 * scale, new Color("fff8ea"));
        DrawCircle(center + new Vector2(-12 * sx, -10 * sy), 38 * scale, new Color("fff8ea"));
        DrawCircle(center + new Vector2(28 * sx, 4 * sy), 31 * scale, new Color("fff8ea"));
        DrawRect(new Rect2(center.X - 70 * sx, center.Y - 4 * sy, 140 * sx, 30 * sy), new Color("fff8ea"));
    }

    private void MenuDesign_DrawHill(Vector2 center, float rx, float ry, Color color)
    {
        DrawEllipse(center, rx, ry, color);
        DrawRect(new Rect2(center.X - rx, center.Y, rx * 2f, Size.Y - center.Y), color);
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
