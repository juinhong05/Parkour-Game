extends "res://scripts/game.gd"

# Studio sessions must never read or overwrite a player's records.
func load_save() -> void:
	pass

func save() -> void:
	pass

# The test scene is not part of the published game.
func _ready() -> void:
	super()
	for mode in ["self_test", "capture", "benchmark", "record_run"]:
		if "--" + mode.replace("_", "-") in OS.get_cmdline_user_args():
			call_deferred(mode)
			return
	call_deferred("self_test")

func has_mouse_capture() -> bool:
	# The headless display has no system pointer. Windowed runs use real capture.
	return state == PLAYING if DisplayServer.get_name() == "headless" else super()

func check_mouse_look() -> void:
	# Route motion through the real viewport with the full HUD in front.
	var event := InputEventMouseMotion.new()
	event.position = get_viewport().get_visible_rect().get_center()
	event.relative = Vector2(50, -25)
	event.screen_relative = event.relative
	var before: Vector3 = -player.camera.global_basis.z
	get_viewport().push_input(event, true)
	var after: Vector3 = -player.camera.global_basis.z
	assert(after.x > before.x and after.y > before.y, "Moving right/up must turn the view right/up through the HUD")
	pause_menu()
	get_viewport().push_input(event, true)
	assert(after.is_equal_approx(-player.camera.global_basis.z), "Paused mouse motion must not rotate the camera")
	resume()
	event.relative = -event.relative
	event.screen_relative = event.relative
	get_viewport().push_input(event, true)
	assert(before.is_equal_approx(-player.camera.global_basis.z), "Mouse look must work after Resume")
	settings.invert_y = true
	get_viewport().push_input(event, true)
	assert(player.pitch > 0.0, "Inverted vertical motion must reverse pitch")
	settings.invert_y = false
	player.reset_at(course.spawn)
	print("Mouse look passed: HUD, pause, resume, invert Y; display: ", DisplayServer.get_name())

func self_test() -> void:
	await get_tree().physics_frame
	start_level(0)
	await get_tree().process_frame
	check_mouse_look()
	var was_muted := AudioServer.is_bus_mute(0)
	on_focus_lost()
	on_focus_lost()
	assert(state == PAUSED and AudioServer.is_bus_mute(0))
	on_focus_returned()
	assert(state == PAUSED and AudioServer.is_bus_mute(0))
	resume()
	assert(state == PLAYING and AudioServer.is_bus_mute(0) == was_muted)
	assert(time_text(59.999) == "01:00.00")
	pause_menu()
	ui.settings_menu()
	var escape := InputEventAction.new()
	escape.action = "pause"
	escape.pressed = true
	_unhandled_input(escape)
	assert(state == PAUSED and ui.screen == "BREAK" and ui.menu.visible)
	main_menu()
	var migrated := Catalog.restore_records([41.5, 62.0, 85.25])
	assert(migrated.size() == Catalog.LEVELS.size() and migrated.slice(0, 3) == [41.5, 62.0, 85.25])
	assert(migrated[3] == -1.0 and migrated[5] == -1.0)
	ui.level_menu()
	var choices := ui.menu_list.get_children().filter(func(child): return child is Button)
	assert(choices.size() == Catalog.LEVELS.size() + 1)
	choices[Catalog.LEVELS.size() - 1].pressed.emit()
	assert(level == Catalog.LEVELS.size() - 1 and state == PLAYING)
	for i in range(Catalog.LEVELS.size()):
		var old_course: Node = course
		start_level(i)
		assert(not is_instance_valid(old_course))
		assert(lives == 3 and player.global_position == course.spawn)
		assert(course.get_parent() == self)
		assert(get_children().filter(func(child): return child.get_script() == Course).size() == 1)
		assert(course.route.size() == int(Catalog.LEVELS[i].count))
		validate_route()
		await physics_frames(40)
		assert(player.is_on_floor() and fall_ready)
		validate_landings()
		pause_menu()
		var time_before := elapsed
		await get_tree().process_frame
		assert(elapsed == time_before)
		resume()
		fall()
		assert(lives == 2)
		fall()
		assert(lives == 2, "Duplicate fall must be ignored")
		await physics_frames(40)
		fall()
		assert(lives == 1)
		await physics_frames(40)
		fall()
		assert(lives == 0 and state == OUT_OF_LIVES)
		_unhandled_input(escape)
		resume()
		assert(state == OUT_OF_LIVES)
		start_level(i)
		assert(lives == 3)
		await physics_frames(40)
		assert(lives == 3, "Restart must not lose a life on its first physics ticks")
		player.velocity = Vector3(4, -8, 2)
		player.reset_at(course.spawn)
		assert(player.velocity == Vector3.ZERO and not player.traversing)
		var forward: Vector3 = Vector3.FORWARD.rotated(Vector3.UP, course.route.back().heading)
		assert(not course.inside_finish(course.finish - forward * 1.5))
		player.reset_at(course.finish + Vector3.UP * 0.2)
		await physics_frames(18)
		assert(state == COMPLETED and best[i] > 0)
		var next: Button
		for child in ui.menu_list.get_children():
			if child is Button and child.text == "Next level":
				next = child
		if i < Catalog.LEVELS.size() - 1:
			assert(next != null)
			next.pressed.emit()
			assert(level == i + 1 and lives == 3 and player.position == course.spawn)
		else:
			assert(next == null and state == COMPLETED)
	# Skip an earlier deck and land on a rotated checkpoint. Both policies
	# must report the right progress and facing after a fall.
	start_level(3)
	respawn_policy = 1
	var sector_index: int = course.sectors[6]
	var point: Vector3 = course.checkpoints[sector_index]
	player.reset_at(point)
	await physics_frames(36)
	assert(checkpoint_progress == 7 and route_progress == 7)
	fall()
	assert(player.position == point and is_equal_approx(player.rotation.y, course.route[6].heading))
	await physics_frames(36)
	respawn_policy = 0
	fall()
	assert(player.position == course.spawn and route_progress == 0)
	start_level(0)
	await physics_frames(40)
	Input.action_press("crouch")
	await physics_frames(20)
	assert(is_equal_approx(player.capsule.height, player.CROUCH_HEIGHT))
	assert(absf(player.position.y) < 0.05, "Crouching must keep feet planted")
	var ceiling: Node3D = course.box(Vector3(0, 1.4, 3), Vector3(2, 0.3, 2), Color.WHITE)
	Input.action_release("crouch")
	await physics_frames(20)
	assert(player.capsule.height < 1.2, "Cannot stand under a ceiling")
	ceiling.free()
	await physics_frames(20)
	assert(is_equal_approx(player.capsule.height, player.HEIGHT))
	Input.action_press("jump")
	await physics_frames(5)
	Input.action_release("jump")
	assert(player.position.y > 0.2 and not player.is_on_floor())
	await physics_frames(20)
	Input.action_press("jump")
	await physics_frames(3)
	Input.action_release("jump")
	assert(player.velocity.y < 0, "Airborne jump must not reset vertical speed")
	await physics_frames(50)
	assert(player.is_on_floor())
	player.position.y = -9
	await physics_frames(4)
	assert(lives == 2 and player.position.distance_to(course.spawn) < 0.2)
	start_level(0)
	player.reset_at(Vector3(0, 0.1, -7))
	await physics_frames(30)
	Input.action_press("forward")
	await physics_frames(30)
	Input.action_release("forward")
	assert(player.position.z > -8.7, "Vault obstacle must block walking")
	assert(not player.candidate.is_empty(), "Valid obstacle must offer traversal")
	Input.action_press("jump")
	await physics_frames(2)
	Input.action_release("jump")
	await physics_frames(45)
	assert(player.position.z < -9.5 and not player.traversing, "Vault must reach its safe landing")
	var mover: Node3D = course.movers[0].node
	player.reset_at(mover.position + Vector3.UP * 0.3)
	await physics_frames(40)
	var relative_start: Vector3 = player.position - mover.position
	await physics_frames(40)
	assert((player.position - mover.position).distance_to(relative_start) < 0.2, "Moving platform must carry the runner")
	start_level(0)
	await physics_frames(40)
	player.traversing = true
	player.velocity = Vector3(6, -12, 4)
	complete()
	var next_button: Button
	for child in ui.menu_list.get_children():
		if child is Button and child.text == "Next level":
			next_button = child
	assert(next_button != null)
	next_button.pressed.emit()
	assert(level == 1 and lives == 3 and state == PLAYING)
	assert(player.position == course.spawn and player.velocity == Vector3.ZERO and not player.traversing)
	await physics_frames(40)
	assert(lives == 3)
	print("PASS: six isolated courses; old save migration; complete campaign progression; route dimensions; duplicate falls; three-life restart; modal pause; real Next Level button; immediate spawn; traversal cancellation; crouch/ceiling; jump/landing; physical fall; solid obstacle; vault; moving-platform transport")
	await get_tree().process_frame
	await get_tree().process_frame
	get_tree().quit()

func physics_frames(count: int) -> void:
	for i in range(count):
		await get_tree().physics_frame

# Press ordinary gameplay actions for a continuous, reproducible native capture.
func record_run() -> void:
	start_level(0)
	var target := 0
	Input.action_press("forward")
	Input.action_press("sprint")
	for tick in range(1000):
		await get_tree().physics_frame
		if state != PLAYING:
			break
		Input.action_release("jump")
		player.pitch = -0.12
		player.head.rotation.x = player.pitch
		var aim: Vector3 = course.route[target].position
		if target % 7 == 4 or target % 4 == 0:
			aim.x -= 2.58
		var delta_z: float = player.position.z - aim.z
		if delta_z < -0.8:
			target = mini(target + 1, course.route.size() - 1)
		var direction: Vector3 = aim - player.position
		if delta_z > 0.3:
			player.rotation.y = lerp_angle(player.rotation.y, atan2(-direction.x, -direction.z), 0.1)
		if player.is_on_floor() and ((delta_z > 4.8 and delta_z < 5.6) or not player.candidate.is_empty()):
			Input.action_press("jump")
		if player.position.z > 2.5 and tick > 80:
			target = 0
		Input.action_release("crouch")
		if target == 2 and delta_z < 2.1:
			Input.action_press("crouch")
	Input.action_release("forward")
	Input.action_release("sprint")
	Input.action_release("jump")
	Input.action_release("crouch")
	await end_capture()

func end_capture() -> void:
	# Give the mixer time to retire playback before Movie Maker shuts down.
	state = PAUSED
	sound.audio.stop()
	if sound.music:
		sound.music.stop()
	for i in range(8):
		await get_tree().process_frame
	get_tree().quit()

func validate_route() -> void:
	var previous: Dictionary = {}
	var turns := 0
	for deck in course.route:
		assert(deck.width >= 3.6 and deck.depth >= 5.0)
		if deck.turn:
			turns += 1
		if not previous.is_empty():
			var difference: Vector3 = deck.position - previous.position
			assert(absf(difference.y) <= 0.36)
			var direction := Vector3(difference.x, 0, difference.z).normalized()
			var a := deck_extent(previous, direction)
			var b := deck_extent(deck, direction)
			# Worst-case moving-deck offset plus capsule margins stays below sprint range.
			var gap := Vector2(difference.x, difference.z).length() - a - b
			if deck.moving or previous.moving:
				gap += 0.8
			assert(gap + 0.64 < 5.4, "A route gap exceeds the conservative sprint-jump envelope")
		previous = deck
	if level >= 3:
		assert(turns >= 4, "New districts must contain left/right turning junctions")

func deck_extent(deck: Dictionary, direction: Vector3) -> float:
	var local := direction.rotated(Vector3.UP, -float(deck.heading))
	var x_extent := float(deck.width) * 0.5 / maxf(absf(local.x), 0.0001)
	var z_extent := float(deck.depth) * 0.5 / maxf(absf(local.z), 0.0001)
	return minf(x_extent, z_extent)

func validate_landings() -> void:
	for deck in course.route:
		if deck.moving:
			continue
		var landing: Vector3 = deck.position + Vector3(0, 0.25, 1.6).rotated(Vector3.UP, deck.heading)
		var support: Dictionary = player.ray(landing + Vector3.UP, landing - Vector3.UP)
		assert(not support.is_empty() and support.normal.y > 0.8, "Landing is missing a solid floor")
		assert(player.clear_at(landing), "Landing capsule is blocked")

func capture() -> void:
	var selected := 0
	for argument in OS.get_cmdline_user_args():
		if argument.begins_with("--level="):
			selected = clampi(argument.trim_prefix("--level=").to_int() - 1, 0, Catalog.LEVELS.size() - 1)
	if "--standard" in OS.get_cmdline_user_args():
		get_tree().root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
		get_tree().root.content_scale_size = Vector2i(960, 720)
	elif "--wide" in OS.get_cmdline_user_args() or "--hd" in OS.get_cmdline_user_args():
		get_tree().root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
		get_tree().root.content_scale_size = Vector2i(2560, 1080) if "--wide" in OS.get_cmdline_user_args() else Vector2i(1920, 1080)
	if "--results" in OS.get_cmdline_user_args():
		start_level(selected)
		elapsed = 42.36
		complete()
	elif "--gameplay" in OS.get_cmdline_user_args():
		start_level(selected)
		player.pitch = -0.12
		player.head.rotation.x = -0.12
	elif "--overview" in OS.get_cmdline_user_args():
		load_level(selected)
		state = MENU
		ui.hide()
		player.global_position = Vector3(22, 24, 17)
		player.camera.look_at(Vector3(0, 0, -42))
	elif "--levels" in OS.get_cmdline_user_args():
		ui.level_menu()
	elif "--settings" in OS.get_cmdline_user_args():
		ui.settings_menu()
	elif "--skin" in OS.get_cmdline_user_args():
		ui.skin_menu()
	for i in range(30):
		await get_tree().process_frame
	var filename := "gameplay" if "--gameplay" in OS.get_cmdline_user_args() else ("settings" if "--settings" in OS.get_cmdline_user_args() else ("skin" if "--skin" in OS.get_cmdline_user_args() else "menu"))
	if "--gameplay" in OS.get_cmdline_user_args() or "--overview" in OS.get_cmdline_user_args():
		filename = ("overview" if "--overview" in OS.get_cmdline_user_args() else "gameplay") + "-level-%02d" % (selected + 1)
	elif "--levels" in OS.get_cmdline_user_args():
		filename = "level-selection"
	if "--results" in OS.get_cmdline_user_args():
		filename = "results"
	var screenshot := get_viewport().get_texture().get_image()
	var directory := ProjectSettings.globalize_path("res://../Docs/Godot")
	DirAccess.make_dir_recursive_absolute(directory)
	screenshot.save_png(directory.path_join("%s-%dx%d.png" % [filename, screenshot.get_width(), screenshot.get_height()]))
	await end_capture()

func benchmark() -> void:
	start_level(0)
	for i in range(120):
		await get_tree().process_frame
	var process_time := 0.0
	var physics_time := 0.0
	var draw_calls := 0.0
	var start := Time.get_ticks_usec()
	for i in range(360):
		await get_tree().process_frame
		process_time += Performance.get_monitor(Performance.TIME_PROCESS)
		physics_time += Performance.get_monitor(Performance.TIME_PHYSICS_PROCESS)
		draw_calls += Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)
	print("BENCHMARK CPU: ", OS.get_processor_name())
	print("BENCHMARK GPU: ", RenderingServer.get_video_adapter_name())
	print("BENCHMARK viewport: ", get_viewport().get_visible_rect().size)
	print("BENCHMARK average frame ms: %.3f; process CPU ms: %.3f; physics CPU ms: %.3f; draw calls: %.1f" % [(Time.get_ticks_usec() - start) / 360000.0, process_time * 1000 / 360, physics_time * 1000 / 360, draw_calls / 360])
	get_tree().quit()
