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


func press_key(keycode: Key) -> void:
	var event := InputEventKey.new()
	event.keycode = keycode
	event.pressed = true
	root.push_input(event)


func click(control: Control) -> void:
	var position := control.get_global_rect().get_center()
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


func check(condition: bool, message: String) -> bool:
	if not condition:
		push_error(message)
		quit(1)
	return condition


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
	var back := find_button(scene, "Back", true)
	if not check(back != null, "Skirmish back button missing"):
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
	var map_label := find_label(scene, "Map")
	if not check(map_label != null, "Map panel missing"):
		return
	var map_panel: Control = map_label.get_parent().get_parent()
	var minimap_cell := find_button(map_panel, "", true)
	if not check(minimap_cell != null, "Minimap cell missing"):
		return
	var previous_camera := camera.position
	click(minimap_cell)
	if not check(camera.position != previous_camera, "Minimap did not move the camera"):
		return
	for category in ["Housing", "Wood", "Stone", "Food", "Mining", "Crafts", "Military", "Temple", "Logistics"]:
		if not check(find_button(scene, category) != null, "Missing category: " + category):
			return

	press_key(KEY_R)
	await process_frame
	await process_frame
	var last_choice := find_label(scene, "Slaughterhouse")
	if not check(find_label(scene, "Grain Farm") != null and last_choice != null, "Food category hotkey failed"):
		return
	var construction := find_label(scene, "Construction")
	var settlers_label := find_label(scene, "Settlers")
	if not check(construction != null and settlers_label != null, "HUD panels missing"):
		return
	var build_panel: Control = construction.get_parent().get_parent()
	var settlers_panel: Control = settlers_label.get_parent().get_parent()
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
	press_key(KEY_ESCAPE)
	await process_frame
	if not check(find_button(scene, "Goods", true) == null, "Escape did not close economy"):
		return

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
	print("HUD smoke passed at ", root.size)
	quit(0)
