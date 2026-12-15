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
	var play := find_button(scene, "QUICK PLAY")
	if not check(play != null, "Quick play button missing"):
		return
	play.pressed.emit()
	for i in range(5):
		await process_frame

	var economy := find_button(scene, "Economy", true)
	if not check(economy != null and economy.size.y <= 80, "Top bar exceeds 80px"):
		return
	var camera: Camera3D = scene.get_node("World/RTSCamera")
	var minimap_cell := find_button(scene, "", true)
	if not check(minimap_cell != null, "Minimap cell missing"):
		return
	var previous_camera := camera.position
	minimap_cell.pressed.emit()
	if not check(camera.position != previous_camera, "Minimap did not move the camera"):
		return
	for category in ["Housing", "Wood", "Stone", "Food", "Mining", "Crafts", "Military", "Temple", "Logistics"]:
		if not check(find_button(scene, category) != null, "Missing category: " + category):
			return

	press_key(KEY_4)
	await process_frame
	await process_frame
	var last_choice := find_button(scene, "Slaughterhouse")
	if not check(find_button(scene, "Grain Farm") != null and last_choice != null, "Food category hotkey failed"):
		return
	var build_panel: Control = last_choice.get_parent().get_parent().get_parent()
	var map_label := find_label(scene, "Map")
	var settlers_label := find_label(scene, "Settlers")
	if not check(map_label != null and settlers_label != null, "Side panels missing"):
		return
	var map_panel: Control = map_label.get_parent().get_parent()
	var settlers_panel: Control = settlers_label.get_parent().get_parent()
	if not check(map_panel.get_global_rect().end.x <= build_panel.get_global_rect().position.x and
			build_panel.get_global_rect().end.x <= settlers_panel.get_global_rect().position.x and
			last_choice.get_global_rect().end.x <= build_panel.get_global_rect().end.x,
			"Construction menu overlaps a side panel"):
		return
	press_key(KEY_U)
	await process_frame
	if not check(find_label(scene, "Slaughterhouse") != null, "Building hotkey did not arm placement"):
		return

	economy.pressed.emit()
	await process_frame
	var notice := find_label(scene, "Placing Slaughterhouse")
	if not check(notice != null, "Placement notice missing"):
		return
	var previous_notice := notice.text
	press_key(KEY_G)
	if not check(notice.text == previous_notice, "Gameplay hotkey leaked through economy window"):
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

	var military := find_button(scene, "Military", true)
	if not check(military != null, "Military window button missing"):
		return
	military.pressed.emit()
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
	print("HUD smoke passed at ", root.size)
	quit(0)
