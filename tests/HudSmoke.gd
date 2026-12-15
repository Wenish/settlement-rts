extends SceneTree


func _initialize() -> void:
	call_deferred("run_smoke")


func find_button(node: Node, text: String, exact := false) -> Button:
	if node is Button and node.is_visible_in_tree():
		if (exact and node.text == text) or (not exact and text.to_lower() in node.text.to_lower()):
			return node
	for child in node.get_children():
		var found := find_button(child, text, exact)
		if found != null:
			return found
	return null


func find_label(node: Node, text: String) -> Label:
	if node is Label and node.is_visible_in_tree() and text in node.text:
		return node
	for child in node.get_children():
		var found := find_label(child, text)
		if found != null:
			return found
	return null


func find_category(node: Node, name: String) -> Button:
	if node is Button and node.is_visible_in_tree() and node.tooltip_text.begins_with(name + " ("):
		return node
	for child in node.get_children():
		var found := find_category(child, name)
		if found != null:
			return found
	return null


func find_spinbox(node: Node) -> SpinBox:
	if node is SpinBox and node.is_visible_in_tree():
		return node
	for child in node.get_children():
		var found := find_spinbox(child)
		if found != null:
			return found
	return null


func press_key(keycode: Key, ctrl := false) -> void:
	var event := InputEventKey.new()
	event.keycode = keycode
	event.pressed = true
	event.ctrl_pressed = ctrl
	root.push_input(event)


func click_at(position: Vector2) -> void:
	var motion := InputEventMouseMotion.new()
	motion.position = position
	motion.global_position = position
	root.push_input(motion)
	for pressed in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_LEFT
		event.position = position
		event.global_position = position
		event.pressed = pressed
		root.push_input(event)


func click(control: Control) -> void:
	click_at(control.get_global_rect().get_center())


func check(condition: bool, message: String) -> bool:
	if not condition:
		push_error(message)
		quit(1)
	return condition


func srgb_component(value: float) -> float:
	return value / 12.92 if value <= 0.04045 else pow((value + 0.055) / 1.055, 2.4)


func contrast_ratio(a: Color, b: Color) -> float:
	var light_a := 0.2126 * srgb_component(a.r) + 0.7152 * srgb_component(a.g) + 0.0722 * srgb_component(a.b)
	var light_b := 0.2126 * srgb_component(b.r) + 0.7152 * srgb_component(b.g) + 0.0722 * srgb_component(b.b)
	return (max(light_a, light_b) + 0.05) / (min(light_a, light_b) + 0.05)


func run_smoke() -> void:
	var args := OS.get_cmdline_user_args()
	root.size = Vector2i(int(args[0]), int(args[1])) if args.size() == 2 else Vector2i(1152, 648)
	var packed: PackedScene = load("res://client/scenes/Main.tscn")
	var scene: Node = packed.instantiate()
	root.add_child(scene)
	await process_frame
	var singleplayer := find_button(scene, "Singleplayer", true)
	if not check(singleplayer != null, "Singleplayer button missing"):
		return
	click(singleplayer)
	await process_frame
	if not check(find_button(scene, "Start Game", true) != null and find_label(scene, "Seed") != null,
			"Skirmish setup is unavailable"):
		return
	var seed_label := find_label(scene, "Seed")
	if not check(contrast_ratio(seed_label.get_theme_color("font_color"), Color("f6e7c8")) >= 4.5,
			"Skirmish labels are unreadable on parchment"):
		return
	var preview := scene.find_child("MenuDesign_MapPreview", true, false) as TextureRect
	var seed_input := find_spinbox(scene)
	if not check(preview != null and preview.texture != null and seed_input != null,
			"Generated map preview missing"):
		return
	var original_seed := seed_input.value
	var original_map := preview.texture.get_image().get_data()
	seed_input.value = original_seed + 1
	if not check(preview.texture.get_image().get_data() != original_map,
			"Map preview did not update for the selected seed"):
		return
	seed_input.value = original_seed
	var back := find_button(scene, "Back", true)
	if not check(back != null, "Skirmish back button missing"):
		return
	click(back)
	await process_frame
	var multiplayer := find_button(scene, "Multiplayer", true)
	if not check(multiplayer != null, "Multiplayer entry missing"):
		return
	click(multiplayer)
	await process_frame
	var join_code := find_button(scene, "Join by Code", true)
	var browse := find_button(scene, "Browse Lobbies", true)
	if not check(join_code != null and join_code.disabled and browse != null,
			"Unavailable multiplayer operations are not identified"):
		return
	click(browse)
	await process_frame
	var browser_back := find_button(scene, "Back", true)
	if not check(browser_back != null, "Lobby browser did not open"):
		return
	click(browser_back)
	await process_frame
	back = find_button(scene, "Back", true)
	if not check(back != null, "Multiplayer back button missing"):
		return
	click(back)
	await process_frame
	var play := find_button(scene, "Play", true)
	if not check(play != null, "Quick play button missing"):
		return
	click(play)
	for i in range(5):
		await process_frame

	var economy := find_button(scene, "Economy F1", true)
	if not check(economy != null and economy.size.y <= 80, "Top bar exceeds 80px"):
		return
	var top_goods: Control = economy.get_parent().get_child(1)
	var expected_goods := 12 if root.size.x >= 1500 else 7
	if not check(top_goods.get_child_count() == expected_goods, "Top resource counters missing"):
		return
	for good in top_goods.get_children():
		var count: Label = good.get_child(1)
		if not check(count.size.x > 1 and count.size.y > 1 and count.get_line_count() == 1,
				"Resource count is invisible or wraps"):
			return
	var camera: Camera3D = scene.get_node("World/RTSCamera")
	click_at(camera.unproject_position(Vector3(6, 0, 6)))
	await process_frame
	var headquarters := find_label(scene, "Headquarters")
	if not check(headquarters != null, "Clicking the headquarters did not show selection"):
		return
	var selection_panel: Control = headquarters.get_parent().get_parent()
	var selected_action := find_button(scene, "Demolish [Del]", true)
	var settlers_panel: Control = find_label(scene, "Settlers").get_parent().get_parent()
	if not check(selected_action != null and
			selection_panel.get_global_rect().end.x <= settlers_panel.get_global_rect().position.x and
			selected_action.get_global_rect().end.x <= selection_panel.get_global_rect().end.x and
			selected_action.get_global_rect().end.y <= selection_panel.get_global_rect().end.y,
			"Selected-building controls overflow their panel"):
		return
	if not check(find_button(scene, "Pause [P]", true) == null,
			"Headquarters incorrectly offers production pause"):
		return
	if not check(find_button(selection_panel, "Low", true) == null,
			"Headquarters incorrectly offers production priority"):
		return
	press_key(KEY_1, true)
	var build := find_button(scene, "Build", true)
	if not check(build != null, "Build menu button missing"):
		return
	click(build)
	await process_frame
	if not check(find_category(scene, "Housing") != null, "Build button did not clear the selection"):
		return
	press_key(KEY_1)
	await process_frame
	if not check(find_label(scene, "Headquarters") != null, "Control group did not restore the selection"):
		return
	click(build)
	await process_frame
	var map_label := find_label(scene, "Map")
	if not check(map_label != null, "Map panel missing"):
		return
	var map_panel: Control = map_label.get_parent().get_parent()
	var minimap_cell := find_button(map_panel, "", true)
	if not check(minimap_cell != null, "Minimap cell missing"):
		return
	var minimap_grid: Control = minimap_cell.get_parent()
	if not check(minimap_grid.size.x >= map_panel.size.x * 0.8 and
			minimap_grid.size.y >= map_panel.size.y * 0.7, "Minimap does not fill its panel"):
		return
	var previous_camera := camera.position
	click(minimap_cell)
	if not check(camera.position != previous_camera, "Minimap did not move the camera"):
		return
	for category in ["Housing", "Wood", "Stone", "Food", "Mining", "Crafts", "Military", "Temple", "Logistics"]:
		if not check(find_category(scene, category) != null, "Missing category: " + category):
			return

	click(find_category(scene, "Food"))
	await process_frame
	if not check(find_label(scene, "Grain Farm") != null, "Clicking the food category failed"):
		return
	press_key(KEY_Q)
	await process_frame
	if not check(find_label(scene, "Small Residence") != null, "Housing category hotkey failed"):
		return
	press_key(KEY_R)
	await process_frame
	await process_frame
	var last_choice := find_label(scene, "Slaughterhouse")
	if not check(find_label(scene, "Grain Farm") != null and last_choice != null, "Food category hotkey failed"):
		return
	var food_category := find_category(scene, "Food")
	var settlers_label := find_label(scene, "Settlers")
	if not check(food_category != null and settlers_label != null, "HUD panels missing"):
		return
	var build_panel: Control = food_category.get_parent().get_parent().get_parent()
	settlers_panel = settlers_label.get_parent().get_parent()
	if not check(map_panel.get_global_rect().end.x <= build_panel.get_global_rect().position.x and
			build_panel.get_global_rect().end.x <= settlers_panel.get_global_rect().position.x and
			last_choice.get_global_rect().end.x <= build_panel.get_global_rect().end.x and
			last_choice.size.y > 1,
			"Construction menu overlaps a side panel"):
		return
	press_key(KEY_J)
	await process_frame
	if not check(find_label(scene, "Slaughterhouse") != null, "Building hotkey did not arm placement"):
		return

	click(economy)
	await process_frame
	var notice := find_label(scene, "Placing Slaughterhouse")
	if not check(notice != null, "Placement notice missing"):
		return
	var previous_notice := notice.text
	press_key(KEY_G)
	if not check(notice.text == previous_notice, "Gameplay hotkey leaked through economy window"):
		return
	if not check(find_label(scene, "Fish") != null and find_label(scene, "Coal") != null,
			"Economy omitted zero-stock featured goods"):
		return
	var bread := find_label(scene, "Bread")
	if not check(bread != null, "Economy featured rows missing"):
		return
	var bread_card: Control = bread.get_parent().get_parent()
	var economy_scroll: Control = bread_card.get_parent().get_parent().get_parent().get_parent()
	if bread_card.get_global_rect().end.y > economy_scroll.get_global_rect().end.y + 1:
		print("Economy geometry: card=", bread_card.get_global_rect(), " scroll=", economy_scroll.get_global_rect())
	if not check(bread_card.get_global_rect().end.y <= economy_scroll.get_global_rect().end.y + 1,
			"Economy featured rows are clipped"):
		return
	var goods_tab := find_button(scene, "Goods", true)
	var chains_tab := find_button(scene, "Chains", true)
	var inactive_color: Color = (chains_tab.get_theme_stylebox("normal") as StyleBoxFlat).bg_color
	click(chains_tab)
	await process_frame
	if not check((chains_tab.get_theme_stylebox("normal") as StyleBoxFlat).bg_color != inactive_color and
			(goods_tab.get_theme_stylebox("normal") as StyleBoxFlat).bg_color == inactive_color,
			"Economy tab selection is not updated"):
		return
	for tab in ["Goods", "Chains", "Distribution", "Tools", "Workers", "Storage"]:
		var button := find_button(scene, tab, true)
		if not check(button != null, "Missing economy tab: " + tab):
			return
		button.pressed.emit()
		await process_frame
		match tab:
			"Chains":
				var chain_filter := find_button(scene, "Bread", true)
				if not check(chain_filter != null and chain_filter.disabled,
						"Unavailable chain filtering is not disabled"):
					return
			"Distribution":
				if not check(find_label(scene, "Manual routing is unavailable") != null,
						"Distribution availability is missing"):
					return
			"Tools":
				var make_next := find_button(scene, "Make next")
				if not check(find_label(scene, "Axe") != null and make_next != null and make_next.disabled,
						"Tools view or unavailable controls are missing"):
					return
			"Workers":
				if not check(find_label(scene, "Workforce") != null, "Workforce view missing"):
					return
			"Storage":
				if not check(find_label(scene, "Headquarters") != null, "Live headquarters storage missing"):
					return
	press_key(KEY_ESCAPE)
	await process_frame
	if not check(find_button(scene, "Goods", true) == null, "Escape did not close economy"):
		return
	press_key(KEY_F1)
	await process_frame
	if not check(find_button(scene, "Goods", true) != null, "F1 did not open economy"):
		return
	press_key(KEY_ESCAPE)
	await process_frame

	var military := find_button(scene, "Military F2", true)
	if not check(military != null, "Military window button missing"):
		return
	click(military)
	await process_frame
	if not check(find_button(scene, "Forces", true) != null and find_button(scene, "Buildings", true) != null,
			"Missing military tabs"):
		return
	press_key(KEY_ESCAPE)
	await process_frame
	if not check(find_button(scene, "Forces", true) == null, "Escape did not close military"):
		return
	press_key(KEY_ESCAPE)
	await process_frame
	if not check(find_label(scene, "Placement cancelled.") != null, "Placement cancellation notice missing"):
		return

	press_key(KEY_Q)
	await process_frame
	press_key(KEY_A)
	await process_frame
	var site_position := Vector2(-1, -1)
	for x in range(1, 15):
		for y in range(1, 15):
			var point := camera.unproject_position(Vector3(x + 0.25, 0, y + 0.25))
			if not Rect2(Vector2.ZERO, Vector2(root.size)).has_point(point):
				continue
			click_at(point)
			await process_frame
			if find_label(scene, "site placed") != null:
				site_position = Vector2(x, y)
				break
		if site_position.x >= 0:
			break
	if not check(site_position.x >= 0, "Could not place a residence with mouse input"):
		return
	click_at(camera.unproject_position(Vector3(site_position.x + 1, 0, site_position.y + 1)))
	await process_frame
	var cancel_site := find_button(scene, "Cancel [Del]", true)
	if not check(cancel_site != null and find_button(scene, "Assign builder", true) != null,
			"Construction-site commands are missing"):
		return
	var site_selection := cancel_site.get_parent().get_parent().get_parent().get_parent().get_parent() as Control
	if not check(site_selection.get_global_rect().end.x <= settlers_panel.get_global_rect().position.x and
			cancel_site.get_global_rect().end.y <= site_selection.get_global_rect().end.y,
			"Construction-site controls overflow their panel"):
		return
	click(cancel_site)
	await process_frame
	if not check(find_button(scene, "Cancel [Del]", true) == null,
			"Construction cancellation did not update selection"):
		return

	var match_label := find_label(scene, "people")
	if not check(match_label != null, "Match information missing"):
		return
	var previous_time := match_label.text
	await create_timer(1.2).timeout
	if not check(match_label.text != previous_time, "Match information did not update"):
		return
	press_key(KEY_ESCAPE)
	await process_frame
	var settings := find_button(scene, "SETTINGS", true)
	if not check(settings != null, "Pause settings button missing"):
		return
	var paused_time := match_label.text
	await create_timer(1.1).timeout
	if not check(match_label.text == paused_time, "Match time advanced while paused"):
		return
	click(settings)
	await process_frame
	var settings_overlay := scene.find_child("MenuDesign_LiveSettingsOverlay", true, false)
	if not check(settings_overlay != null, "Live settings overlay missing"):
		return
	var close_settings := find_button(settings_overlay, "Close", true)
	if not check(close_settings != null, "Settings close button missing"):
		return
	click(close_settings)
	await process_frame
	var resume := find_button(scene, "RESUME", true)
	if not check(resume != null, "Closing settings did not return to pause"):
		return
	click(resume)
	await process_frame
	if not check(find_button(scene, "RESUME", true) == null, "Resume did not close pause"):
		return
	press_key(KEY_ESCAPE)
	await process_frame
	var leave := find_button(scene, "LEAVE GAME", true)
	if not check(leave != null, "Leave game button missing"):
		return
	click(leave)
	await process_frame
	var menu_settings := find_button(scene, "Settings", true)
	if not check(menu_settings != null, "Leaving the match did not open the main menu"):
		return
	click(menu_settings)
	await process_frame
	if not check(scene.find_child("MenuDesign_LiveSettingsOverlay", true, false) == null and
			find_button(scene, "Back", true) != null, "Menu settings still belongs to the previous match"):
		return
	var resolution_label := find_label(scene, "Resolution")
	if not check(resolution_label != null and
			contrast_ratio(resolution_label.get_theme_color("font_color"), Color("f6e7c8")) >= 4.5,
			"Settings labels are unreadable on parchment"):
		return
	back = find_button(scene, "Back", true)
	click(back)
	await process_frame
	singleplayer = find_button(scene, "Singleplayer", true)
	if not check(singleplayer != null, "Cannot return to singleplayer setup"):
		return
	click(singleplayer)
	await process_frame
	var start := find_button(scene, "Start Game", true)
	if not check(start != null, "Singleplayer start button missing"):
		return
	click(start)
	for i in range(5):
		await process_frame
	var second_camera := scene.get_node_or_null("World/RTSCamera")
	var second_construction := find_category(scene, "Housing")
	if second_camera == null or second_construction == null:
		print("Second-match diagnostics: children=", scene.get_children(), " start=",
				start.get_global_rect() if is_instance_valid(start) else "freed",
				" construction=", second_construction)
	if not check(second_camera != null and second_construction != null, "Starting a second match failed"):
		return
	print("HUD smoke passed at ", root.size)
	quit(0)
