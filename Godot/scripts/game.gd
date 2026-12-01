extends Node3D

const Runner = preload("res://scripts/runner.gd")
const Course = preload("res://scripts/course.gd")
const Catalog = preload("res://scripts/level_catalog.gd")
enum { MENU, PLAYING, PAUSED, COMPLETED, OUT_OF_LIVES }
@export_enum("Level Start", "Last Checkpoint") var respawn_policy := 0
var state := MENU
var level := 0
var lives := 3
var elapsed := 0.0
var world_time := 0.0
var timer_started := false
var fall_ready := false
var respawn_point := Vector3.ZERO
var player: CharacterBody3D
var course: Node3D
var ui: CanvasLayer
var menu: PanelContainer
var menu_list: VBoxContainer
var hud: Label
var prompt: Label
var notification: Label
var notification_time := 0.0
var reached: Dictionary = {}
var best: Array = Catalog.restore_records([])
var settings := {"sensitivity": 1.2, "fov": 78.0, "head_bob": true, "shake": true, "invert_y": false, "reduced_motion": false, "volume": 0.6, "music": 0.35, "skin": 0, "fullscreen": false}
var audio: AudioStreamPlayer
var music: AudioStreamPlayer
var tone_cache: Dictionary = {}
var route_progress := 0
var focus_muted := false
var prior_mute := false
var web_qa := false
var qa_frames := 0
var qa_start := 0

func _ready() -> void:
	if OS.has_feature("web"):
		web_qa = str(JavaScriptBridge.get_interface("window").location.search) == "?qa"
		get_viewport().scaling_3d_scale = 0.80
		get_viewport().msaa_3d = Viewport.MSAA_DISABLED
	get_window().focus_exited.connect(on_focus_lost)
	get_window().focus_entered.connect(on_focus_returned)
	configure_inputs()
	load_save()
	make_environment()
	player = Runner.new()
	player.game = self
	add_child(player)
	make_ui()
	audio = AudioStreamPlayer.new()
	add_child(audio)
	audio.max_polyphony = 6
	make_music()
	if not "--self-test" in OS.get_cmdline_user_args():
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN if settings.fullscreen else DisplayServer.WINDOW_MODE_WINDOWED)
	load_level(0)
	main_menu()
	if "--self-test" in OS.get_cmdline_user_args():
		call_deferred("self_test")
	if "--capture" in OS.get_cmdline_user_args():
		call_deferred("capture")
	if "--benchmark" in OS.get_cmdline_user_args():
		call_deferred("benchmark")
	if "--record-run" in OS.get_cmdline_user_args():
		call_deferred("record_run")

func on_focus_lost() -> void:
	if not focus_muted:
		prior_mute = AudioServer.is_bus_mute(0)
		focus_muted = true
		AudioServer.set_bus_mute(0, true)
	if state == PLAYING:
		pause_menu()

func on_focus_returned() -> void:
	if focus_muted and state != PAUSED:
		restore_audio()

func restore_audio() -> void:
	if focus_muted:
		AudioServer.set_bus_mute(0, prior_mute)
		focus_muted = false

func configure_inputs() -> void:
	var actions := {"forward": KEY_W, "back": KEY_S, "left": KEY_A, "right": KEY_D, "jump": KEY_SPACE, "sprint": KEY_SHIFT, "crouch": KEY_CTRL, "pause": KEY_ESCAPE}
	for action in actions:
		if not InputMap.has_action(action):
			InputMap.add_action(action)
		var key := InputEventKey.new()
		key.physical_keycode = actions[action]
		InputMap.action_add_event(action, key)

func make_environment() -> void:
	var world := WorldEnvironment.new()
	var environment := Environment.new()
	var sky := Sky.new()
	var sky_material := ProceduralSkyMaterial.new()
	sky_material.sky_top_color = Color("527fa4")
	sky_material.sky_horizon_color = Color("c0dfec")
	sky_material.ground_horizon_color = Color("aac5d2")
	sky_material.ground_bottom_color = Color("7396aa")
	sky.sky_material = sky_material
	environment.background_mode = Environment.BG_SKY
	environment.sky = sky
	environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	environment.ambient_light_color = Color("d7e4ed")
	environment.ambient_light_energy = 0.32
	environment.tonemap_mode = Environment.TONE_MAPPER_ACES
	environment.fog_enabled = true
	environment.fog_light_color = Color("9ab8cc")
	environment.fog_density = 0.0025
	world.environment = environment
	add_child(world)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_color = Color("fff0d4")
	sun.light_energy = 0.65
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 100
	add_child(sun)

func make_ui() -> void:
	ui = CanvasLayer.new()
	add_child(ui)
	var theme := Theme.new()
	theme.default_font_size = 20
	for variant in ["normal", "hover", "pressed", "focus", "disabled"]:
		var style := StyleBoxFlat.new()
		style.bg_color = Color("174550") if variant == "normal" else Color("24776d")
		if variant == "focus":
			style.bg_color = Color(0, 0, 0, 0)
			style.set_border_width_all(2)
			style.border_color = Color("ffcf7b")
		style.set_corner_radius_all(5)
		style.content_margin_left = 18
		style.content_margin_right = 18
		style.content_margin_top = 10
		style.content_margin_bottom = 10
		theme.set_stylebox(variant, "Button", style)
	var root := Control.new()
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	root.theme = theme
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ui.add_child(root)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side in ["left", "right", "top", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 28)
	margin.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(margin)
	var column := VBoxContainer.new()
	column.mouse_filter = Control.MOUSE_FILTER_IGNORE
	margin.add_child(column)
	hud = Label.new()
	hud.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	var strip := StyleBoxFlat.new()
	strip.bg_color = Color("102930ed")
	strip.border_width_left = 4
	strip.border_color = Color("77e2c4")
	strip.content_margin_left = 14
	strip.content_margin_right = 14
	strip.content_margin_top = 6
	strip.content_margin_bottom = 6
	hud.add_theme_stylebox_override("normal", strip)
	hud.add_theme_color_override("font_color", Color("effaf7"))
	hud.add_theme_font_size_override("font_size", 19)
	column.add_child(hud)
	notification = Label.new()
	notification.add_theme_color_override("font_color", Color("174550"))
	notification.add_theme_color_override("font_outline_color", Color("f3fffb"))
	notification.add_theme_constant_override("outline_size", 4)
	column.add_child(notification)
	var spacer := Control.new()
	spacer.size_flags_vertical = Control.SIZE_EXPAND_FILL
	spacer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	column.add_child(spacer)
	prompt = Label.new()
	prompt.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	prompt.add_theme_color_override("font_color", Color("ffdc9c"))
	column.add_child(prompt)
	var center := CenterContainer.new()
	center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	center.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root.add_child(center)
	menu = PanelContainer.new()
	menu.custom_minimum_size.x = 470
	var panel := StyleBoxFlat.new()
	panel.bg_color = Color(0.035, 0.085, 0.11, 0.96)
	panel.set_corner_radius_all(8)
	panel.content_margin_left = 32
	panel.content_margin_right = 32
	panel.content_margin_top = 24
	panel.content_margin_bottom = 24
	menu.add_theme_stylebox_override("panel", panel)
	center.add_child(menu)
	menu_list = VBoxContainer.new()
	menu_list.add_theme_constant_override("separation", 9)
	menu.add_child(menu_list)

func clear_menu(title: String, subtitle: String = "") -> void:
	for child in menu_list.get_children():
		menu_list.remove_child(child)
		child.queue_free()
	menu.show()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var heading := Label.new()
	heading.text = title
	heading.add_theme_font_size_override("font_size", 32)
	heading.add_theme_color_override("font_color", Color("77e2c4"))
	menu_list.add_child(heading)
	if not subtitle.is_empty():
		var description := Label.new()
		description.text = subtitle
		description.add_theme_font_size_override("font_size", 16)
		menu_list.add_child(description)

func button(title: String, action: Callable) -> Button:
	var control := Button.new()
	control.text = title
	control.alignment = HORIZONTAL_ALIGNMENT_LEFT
	control.pressed.connect(func():
		tone(520, 0.06, 0.15)
		action.call())
	menu_list.add_child(control)
	if not menu_list.get_children().any(func(child): return child is Button and child != control):
		focus_button.call_deferred(control)
	return control

func focus_button(control: Button) -> void:
	if is_instance_valid(control) and control.is_inside_tree() and control.is_visible_in_tree():
		control.grab_focus()

func main_menu() -> void:
	if get_window().has_focus():
		restore_audio()
	state = MENU
	player.global_position = Vector3(12, 12, 10)
	player.camera.look_at(Vector3(0, 0, -28))
	for mesh in player.hands + player.legs:
		mesh.hide()
	clear_menu("FANTASTIC PARKOUR", "ROOFTOP SERIES / %d DISTRICTS" % Catalog.LEVELS.size())
	button("Play", func(): start_level(0))
	button("Levels", level_menu)
	button("Skin", skin_menu)
	button("Settings", settings_menu)
	if not OS.has_feature("web"):
		button("Quit", func(): get_tree().quit())

func level_menu() -> void:
	clear_menu("Choose your route")
	for i in range(Catalog.LEVELS.size()):
		var index := i
		var entry: Dictionary = Catalog.LEVELS[i]
		var control := button("%02d  %s / %s\nBest  %s" % [i + 1, entry.name, entry.difficulty, time_text(best[i])], func(): start_level(index))
		control.add_theme_font_size_override("font_size", 18)
	button("Back", main_menu)

func skin_menu() -> void:
	clear_menu("Runner kit")
	var preview := SubViewportContainer.new()
	preview.custom_minimum_size = Vector2(400, 180)
	preview.stretch = true
	menu_list.add_child(preview)
	var viewport := SubViewport.new()
	viewport.size = Vector2i(400, 180)
	viewport.transparent_bg = true
	viewport.own_world_3d = true
	preview.add_child(viewport)
	var preview_camera := Camera3D.new()
	viewport.add_child(preview_camera)
	preview_camera.position = Vector3(1.8, 1.4, 3)
	preview_camera.look_at(Vector3(0, 0.9, 0))
	preview_camera.fov = 35
	var light := DirectionalLight3D.new()
	viewport.add_child(light)
	light.rotation_degrees = Vector3(-35, -30, 0)
	light.light_energy = 1.5
	for piece in [[Vector3(0, 1.1, 0), Vector3(0.48, 0.55, 0.25)], [Vector3(-0.16, 0.45, 0), Vector3(0.2, 0.7, 0.23)], [Vector3(0.16, 0.45, 0), Vector3(0.2, 0.7, 0.23)], [Vector3(-0.34, 1.0, 0), Vector3(0.16, 0.6, 0.2)], [Vector3(0.34, 1.0, 0), Vector3(0.16, 0.6, 0.2)]]:
		var part: MeshInstance3D = player.part(piece[1], player.foot_material)
		viewport.add_child(part)
		part.position = piece[0]
	var head_mesh: MeshInstance3D = player.part(Vector3(0.28, 0.3, 0.28), player.hand_material)
	viewport.add_child(head_mesh)
	head_mesh.position.y = 1.55
	var colors := [Color("174e59"), Color("bc704c"), Color("79709c")]
	for i in range(3):
		var index := i
		var names := ["Jade", "Ember", "Amethyst"]
		var control := button(names[i] + ("  / Selected" if int(settings.skin) == i else ""), func():
			settings.skin = index
			player.foot_material.albedo_color = colors[index]
			save()
			skin_menu())
		control.add_theme_color_override("font_color", colors[i].lightened(0.4))
	button("Back", main_menu)

func settings_menu() -> void:
	clear_menu("Settings")
	for entry in [["Effects volume", "volume", 0.0, 1.0], ["Music volume", "music", 0.0, 1.0], ["Sensitivity", "sensitivity", 0.2, 3.0], ["Field of view", "fov", 60.0, 100.0]]:
		var row := HBoxContainer.new()
		var label := Label.new()
		label.text = entry[0]
		label.custom_minimum_size.x = 170
		row.add_child(label)
		var slider := HSlider.new()
		slider.min_value = entry[2]
		slider.max_value = entry[3]
		slider.step = 0.01
		slider.value = float(settings[entry[1]])
		slider.custom_minimum_size.x = 200
		var key: String = entry[1]
		slider.value_changed.connect(func(value): settings[key] = value; save())
		row.add_child(slider)
		menu_list.add_child(row)
	for entry in [["Invert Y", "invert_y"], ["Head bob", "head_bob"], ["Landing shake", "shake"], ["Reduced motion", "reduced_motion"]]:
		var toggle := CheckButton.new()
		toggle.text = entry[0]
		toggle.button_pressed = settings[entry[1]]
		var key: String = entry[1]
		toggle.toggled.connect(func(value): settings[key] = value; save())
		menu_list.add_child(toggle)
	var display := OptionButton.new()
	display.add_item("Windowed")
	display.add_item("Fullscreen")
	display.select(1 if DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN else 0)
	display.item_selected.connect(func(index):
		settings.fullscreen = index == 1
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN if index == 1 else DisplayServer.WINDOW_MODE_WINDOWED)
		save())
	menu_list.add_child(display)
	button("Back", pause_menu if state == PAUSED else main_menu)

func pause_menu() -> void:
	state = PAUSED
	clear_menu("Take a breath", "Your timer is paused.")
	button("Resume", resume)
	button("Restart level", func(): start_level(level))
	button("Settings", settings_menu)
	button("Main menu", main_menu)

func resume() -> void:
	if state != PAUSED:
		return
	restore_audio()
	state = PLAYING
	menu.hide()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func load_level(index: int) -> void:
	assert(index >= 0 and index < Catalog.LEVELS.size())
	if course:
		remove_child(course)
		course.free()
	level = index
	world_time = 0.0
	course = Course.new()
	add_child(course)
	course.build(index)
	player.reset_at(course.spawn)
	respawn_point = course.spawn
	player.foot_material.albedo_color = [Color("174e59"), Color("bc704c"), Color("79709c")][int(settings.skin)]
	reached.clear()

func start_level(index: int) -> void:
	restore_audio()
	route_progress = 0
	load_level(index)
	for mesh in player.hands + player.legs:
		mesh.show()
	lives = 3
	fall_ready = false
	elapsed = 0
	timer_started = false
	state = PLAYING
	menu.hide()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	notify("LEVEL %d / %s" % [level + 1, Catalog.LEVELS[level].district])
	if index == 0:
		notify("WASD  Move     Shift  Sprint     Space  Jump / Vault     Ctrl  Slide")
		notification_time = 7.0

func fall() -> void:
	if state != PLAYING or not fall_ready:
		return
	fall_ready = false
	lives -= 1
	tone(65, 0.25)
	player.reset_at(respawn_point if respawn_policy == 1 else course.spawn)
	if respawn_policy == 0:
		route_progress = 0
	if lives <= 0:
		state = OUT_OF_LIVES
		clear_menu("Out of lives", "A fresh run starts with three lives.")
		button("Restart", func(): start_level(level))
		button("Main menu", main_menu)
	else:
		notify("Back to the start / %d lives remaining" % lives)

func complete() -> void:
	if state != PLAYING:
		return
	state = COMPLETED
	if best[level] < 0 or elapsed < best[level]:
		best[level] = elapsed
		save()
	clear_menu("Congratulations!", "Campaign complete" if level == Catalog.LEVELS.size() - 1 else "You completed Level %d" % (level + 1))
	var result := Label.new()
	result.text = "Time  %s     Best  %s" % [time_text(elapsed), time_text(best[level])]
	menu_list.add_child(result)
	if level < Catalog.LEVELS.size() - 1:
		button("Next level", func(): start_level(level + 1))
	button("Restart", func(): start_level(level))
	button("Main menu", main_menu)
	tone(880, 0.5)
	dust(course.finish + Vector3.UP)

func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("pause"):
		if state == PLAYING:
			pause_menu()
		elif state == PAUSED:
			resume()

func _process(delta: float) -> void:
	if music:
		music.volume_db = linear_to_db(maxf(0.0001, float(settings.music) * (0.22 if state == PLAYING else 0.12)))
	hud.visible = state == PLAYING or state == PAUSED
	prompt.visible = state == PLAYING
	hud.text = "FANTASTIC PARKOUR     %02d / %02d     %s     LIVES %d/3" % [level + 1, Catalog.LEVELS.size(), time_text(elapsed), lives]
	prompt.text = "SPACE  " + str(player.candidate.action) if not player.candidate.is_empty() and not player.traversing else ""
	notification_time = maxf(0, notification_time - delta)
	notification.visible = notification_time > 0 and state == PLAYING
	if state != PLAYING:
		return
	if player.global_position.distance_to(course.spawn) > 1.0:
		timer_started = true
	if timer_started:
		elapsed += delta
	world_time += delta
	if web_qa:
		if qa_frames == 0:
			qa_start = Time.get_ticks_msec()
		qa_frames += 1
		var interval := Time.get_ticks_msec() - qa_start
		if interval >= 3000:
			print("PLAYING FPS: %.1f" % (qa_frames * 1000.0 / interval))
			qa_frames = 0
	if route_progress < course.route.size() and player.position.distance_to(course.route[route_progress].position) < 4.0:
		route_progress += 1
	hud.text += "     ROOFS  %02d/%02d" % [route_progress, course.route.size()]
	for i in range(course.checkpoints.size()):
		if not reached.has(i) and player.global_position.distance_to(course.checkpoints[i]) < 2.6:
			reached[i] = true
			respawn_point = course.checkpoints[i]
			notify("Sector %02d cleared" % (i + 1))
			tone(660, 0.18)
			dust(player.global_position)
	if player.global_position.distance_to(course.finish) < 2.8 and player.is_on_floor():
		complete()

func _physics_process(_delta: float) -> void:
	if state == PLAYING:
		course.tick(world_time)

func notify(text: String) -> void:
	notification.text = text
	notification_time = 3.0

func time_text(value: float) -> String:
	if value < 0:
		return "--:--.--"
	return "%02d:%05.2f" % [int(value) / 60, fmod(value, 60)]

func save() -> void:
	if "--record-run" in OS.get_cmdline_user_args():
		return
	if "--self-test" in OS.get_cmdline_user_args() or "--capture" in OS.get_cmdline_user_args():
		return
	var file := ConfigFile.new()
	file.set_value("game", "best", best)
	for key in settings:
		file.set_value("settings", key, settings[key])
	file.save("user://fantastic_parkour.cfg")

func load_save() -> void:
	if "--self-test" in OS.get_cmdline_user_args():
		return
	var file := ConfigFile.new()
	if file.load("user://fantastic_parkour.cfg") != OK:
		return
	var stored: Variant = file.get_value("game", "best", [])
	best = Catalog.restore_records(stored if stored is Array else [])
	for key in settings:
		settings[key] = file.get_value("settings", key, settings[key])

func tone(frequency: float, duration: float, volume := 0.25) -> void:
	if not audio or "--self-test" in OS.get_cmdline_user_args():
		return
	var key := "%d:%d" % [int(frequency / 20), int(duration * 100)]
	if not tone_cache.has(key):
		var data := PackedByteArray()
		var count := int(duration * 22050)
		data.resize(count * 2)
		for i in range(count):
			var value := sin(TAU * frequency * i / 22050.0) * exp(-5.0 * i / count) * sin(PI * i / count)
			data.encode_s16(i * 2, int(value * 16000))
		var stream := AudioStreamWAV.new()
		stream.format = AudioStreamWAV.FORMAT_16_BITS
		stream.mix_rate = 22050
		stream.data = data
		tone_cache[key] = stream
	audio.stream = tone_cache[key]
	audio.volume_db = linear_to_db(maxf(0.001, volume * float(settings.volume)))
	audio.play()

func make_music() -> void:
	if "--self-test" in OS.get_cmdline_user_args():
		return
	# Original eight-second electronic loop. No third-party audio assets required.
	var data := PackedByteArray()
	var sample_count := 22050 * 8
	data.resize(sample_count * 2)
	var notes := [130.81, 164.81, 196.0, 220.0, 130.81, 164.81, 246.94, 196.0]
	for i in range(sample_count):
		var t := float(i) / 22050.0
		var beat := fmod(t, 0.5)
		var step := fmod(t, 0.25)
		var note: float = notes[int(t * 4) % notes.size()]
		var bass := sin(TAU * note * t) * exp(-step * 18) * 0.25
		var melody := sin(TAU * note * 2 * t) * exp(-step * 24) * 0.12
		var kick := sin(TAU * (55 * beat + 6 * (1 - exp(-beat * 30)))) * exp(-beat * 25) * 0.4
		var hat := sin(TAU * 7200 * t) * sin(TAU * 11300 * t) * exp(-step * 65) * 0.08
		data.encode_s16(i * 2, int(clampf(bass + melody + kick + hat, -1, 1) * 28000))
	var stream := AudioStreamWAV.new()
	stream.format = AudioStreamWAV.FORMAT_16_BITS
	stream.mix_rate = 22050
	stream.data = data
	stream.loop_mode = AudioStreamWAV.LOOP_FORWARD
	stream.loop_end = sample_count
	music = AudioStreamPlayer.new()
	add_child(music)
	music.stream = stream
	music.volume_db = -30
	music.play()

func _exit_tree() -> void:
	if audio:
		audio.stop()
		audio.stream = null
	if music:
		music.stop()
		music.stream = null
	tone_cache.clear()

func dust(pos: Vector3) -> void:
	var particles := CPUParticles3D.new()
	add_child(particles)
	particles.global_position = pos + Vector3.UP * 0.15
	particles.amount = 14
	particles.lifetime = 0.45
	particles.one_shot = true
	particles.explosiveness = 1
	particles.direction = Vector3.UP
	particles.spread = 70
	particles.initial_velocity_min = 0.6
	particles.initial_velocity_max = 1.5
	particles.gravity = Vector3(0, -2, 0)
	particles.scale_amount_min = 0.02
	particles.scale_amount_max = 0.06
	particles.mesh = SphereMesh.new()
	particles.finished.connect(particles.queue_free)
	particles.emitting = true

func self_test() -> void:
	await get_tree().physics_frame
	start_level(0)
	var was_muted := AudioServer.is_bus_mute(0)
	on_focus_lost()
	on_focus_lost()
	assert(state == PAUSED and AudioServer.is_bus_mute(0))
	on_focus_returned()
	assert(state == PAUSED and AudioServer.is_bus_mute(0))
	resume()
	assert(state == PLAYING and AudioServer.is_bus_mute(0) == was_muted)
	var migrated := Catalog.restore_records([41.5, 62.0, 85.25])
	assert(migrated.size() == Catalog.LEVELS.size() and migrated.slice(0, 3) == [41.5, 62.0, 85.25])
	assert(migrated[3] == -1.0 and migrated[5] == -1.0)
	level_menu()
	var choices := menu_list.get_children().filter(func(child): return child is Button)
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
		resume()
		assert(state == OUT_OF_LIVES)
		start_level(i)
		assert(lives == 3)
		await physics_frames(40)
		assert(lives == 3, "Restart must not lose a life on its first physics ticks")
		player.velocity = Vector3(4, -8, 2)
		player.reset_at(course.spawn)
		assert(player.velocity == Vector3.ZERO and not player.traversing)
		complete()
		var next: Button
		for child in menu_list.get_children():
			if child is Button and child.text == "Next level":
				next = child
		if i < Catalog.LEVELS.size() - 1:
			assert(next != null)
			next.pressed.emit()
			assert(level == i + 1 and lives == 3 and player.position == course.spawn)
		else:
			assert(next == null and state == COMPLETED)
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
	for child in menu_list.get_children():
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
	if "--wide" in OS.get_cmdline_user_args() or "--hd" in OS.get_cmdline_user_args():
		get_tree().root.content_scale_mode = Window.CONTENT_SCALE_MODE_VIEWPORT
		get_tree().root.content_scale_size = Vector2i(2560, 1080) if "--wide" in OS.get_cmdline_user_args() else Vector2i(1920, 1080)
	if "--gameplay" in OS.get_cmdline_user_args():
		start_level(selected)
		player.pitch = -0.12
		player.head.rotation.x = -0.12
	elif "--overview" in OS.get_cmdline_user_args():
		load_level(selected)
		state = MENU
		menu.hide()
		player.global_position = Vector3(22, 24, 17)
		player.camera.look_at(Vector3(0, 0, -42))
	elif "--levels" in OS.get_cmdline_user_args():
		level_menu()
	elif "--settings" in OS.get_cmdline_user_args():
		settings_menu()
	elif "--skin" in OS.get_cmdline_user_args():
		skin_menu()
	for i in range(30):
		await get_tree().process_frame
	var filename := "gameplay" if "--gameplay" in OS.get_cmdline_user_args() else ("settings" if "--settings" in OS.get_cmdline_user_args() else ("skin" if "--skin" in OS.get_cmdline_user_args() else "menu"))
	if "--gameplay" in OS.get_cmdline_user_args() or "--overview" in OS.get_cmdline_user_args():
		filename = ("overview" if "--overview" in OS.get_cmdline_user_args() else "gameplay") + "-level-%02d" % (selected + 1)
	elif "--levels" in OS.get_cmdline_user_args():
		filename = "level-selection"
	var screenshot := get_viewport().get_texture().get_image()
	var directory := ProjectSettings.globalize_path("res://../Docs/Godot")
	DirAccess.make_dir_recursive_absolute(directory)
	screenshot.save_png(directory.path_join("%s-%dx%d.png" % [filename, screenshot.get_width(), screenshot.get_height()]))
	get_tree().quit()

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
