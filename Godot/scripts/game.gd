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
const Interface = preload("res://scripts/interface.gd")
const Soundtrack = preload("res://scripts/soundtrack.gd")
var ui := Interface.new()
var sound := Soundtrack.new()
var checkpoint_heading := 0.0
var checkpoint_progress := 0
var sky_material := ProceduralSkyMaterial.new()
var sun := DirectionalLight3D.new()
var environment := Environment.new()
var reached: Dictionary = {}
var best: Array = Catalog.restore_records([])
var settings := {"sensitivity": 1.2, "fov": 78.0, "head_bob": true, "shake": true, "invert_y": false, "reduced_motion": false, "volume": 0.6, "music": 0.35, "skin": 0, "fullscreen": false, "quality": 1}
var route_progress := 0
var focus_muted := false
var prior_mute := false
var web_qa := false
var qa_frames := 0
var qa_start := 0

func _ready() -> void:
	if OS.has_feature("web"):
		web_qa = str(JavaScriptBridge.get_interface("window").location.search) == "?qa"
	get_window().focus_exited.connect(on_focus_lost)
	get_window().focus_entered.connect(on_focus_returned)
	configure_inputs()
	load_save()
	make_environment()
	player = Runner.new()
	player.game = self
	add_child(player)
	add_child(ui)
	ui.setup(self)
	add_child(sound)
	sound.setup(settings)
	apply_quality()
	if not OS.has_feature("web") and DisplayServer.get_name() != "headless":
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN if settings.fullscreen else DisplayServer.WINDOW_MODE_WINDOWED)
	main_menu()

func apply_quality() -> void:
	var quality := clampi(int(settings.quality), 0, 2)
	get_viewport().scaling_3d_scale = [0.65, 0.80 if OS.has_feature("web") else 1.0, 1.0][quality]
	get_viewport().msaa_3d = Viewport.MSAA_2X if quality == 2 or (quality == 1 and not OS.has_feature("web")) else Viewport.MSAA_DISABLED
	sun.shadow_enabled = quality > 0
	sun.directional_shadow_max_distance = 65 if quality == 1 else 100

func set_state(next: int) -> void:
	state = next
	var running := state == PLAYING
	ui.menu.visible = not running
	ui.race.visible = running
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED if running else Input.MOUSE_MODE_VISIBLE
	player.jump_buffer = 0.0
	if running or (state == MENU and get_window().has_focus()):
		restore_audio()

func has_mouse_capture() -> bool:
	return Input.mouse_mode == Input.MOUSE_MODE_CAPTURED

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
	var sky := Sky.new()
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
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_color = Color("fff0d4")
	sun.light_energy = 0.65
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 100
	add_child(sun)

func main_menu() -> void:
	set_state(MENU)
	ui.home()

func preview_course(index: int) -> void:
	if not course or index != level:
		load_level(index)
	player.reset_at(Vector3(7, 8, 9))
	player.camera.fov = 58
	player.camera.look_at(Vector3(-6, 1.5, -19))
	for mesh in player.hands + player.legs:
		mesh.hide()

func pause_menu() -> void:
	set_state(PAUSED)
	ui.page("Paused", "BREAK", "%s    /    %s" % [Catalog.LEVELS[level].name, time_text(elapsed)])
	ui.button("Resume", resume, true)
	ui.button("Restart level", start_level.bind(level))
	ui.button("Settings", ui.settings_menu)
	ui.button("Main menu", main_menu)

func resume() -> void:
	if state == PAUSED:
		set_state(PLAYING)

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
	var palette: Array = [
		["378cc4", "e0f4fa", "ffeed5"], ["617fa7", "ffdbb3", "ffd7a2"],
		["5069a6", "fad2cd", "ffccba"], ["399ba8", "d4eee3", "fff1cd"],
		["63588a", "f7b78a", "ffa868"], ["1d3463", "8fb3d3", "a6d6ff"]
	][index]
	sky_material.sky_top_color = Color(palette[0])
	sky_material.sky_horizon_color = Color(palette[1])
	environment.fog_light_color = Color(palette[1]).darkened(0.15)
	sun.light_color = Color(palette[2])
	sun.light_energy = 0.46
	checkpoint_heading = 0
	checkpoint_progress = 0
	player.reset_at(course.spawn)
	respawn_point = course.spawn
	player.foot_material.albedo_color = [Color("174e59"), Color("bc704c"), Color("79709c")][int(settings.skin)]
	reached.clear()

func start_level(index: int) -> void:
	route_progress = 0
	load_level(index)
	for mesh in player.hands + player.legs:
		mesh.show()
	lives = 3
	fall_ready = false
	elapsed = 0
	timer_started = false
	set_state(PLAYING)
	if index == 0:
		ui.notify("WASD   Move     Shift   Sprint     Space   Jump / Vault     Ctrl   Slide     Esc   Pause", 6.0)
	else:
		ui.notify(Catalog.LEVELS[level].district)

func fall() -> void:
	if state != PLAYING or not fall_ready:
		return
	fall_ready = false
	lives -= 1
	tone(65, 0.25)
	var checkpoint := respawn_policy == 1 and checkpoint_progress > 0
	player.reset_at(respawn_point if checkpoint else course.spawn)
	player.rotation.y = checkpoint_heading if checkpoint else 0.0
	route_progress = checkpoint_progress if checkpoint else 0
	if lives <= 0:
		set_state(OUT_OF_LIVES)
		ui.page("Out of lives", "RUN OVER", "%s    /    %s" % [Catalog.LEVELS[level].name, time_text(elapsed)])
		ui.button("Restart", start_level.bind(level), true)
		ui.button("Main menu", main_menu)
	else:
		ui.notify(("Checkpoint" if checkpoint else "Back to start") + ("    /    1 life left" if lives == 1 else "    /    2 lives left"))

func complete() -> void:
	if state != PLAYING:
		return
	set_state(COMPLETED)
	var record: bool = elapsed > 0 and (best[level] < 0 or elapsed < best[level])
	if record:
		best[level] = elapsed
		save()
	var last := level == Catalog.LEVELS.size() - 1
	ui.page("Congratulations!", "CAMPAIGN COMPLETE" if last else "FINISH", "Level %02d    /    %s" % [level + 1, Catalog.LEVELS[level].name])
	ui.menu_list.add_child(ui.label(time_text(elapsed), 54, ui.LIME, true))
	ui.menu_list.add_child(ui.label("New personal best" if record else "Best    " + time_text(best[level]), 20))
	if not last:
		ui.button("Next level", start_level.bind(level + 1), true)
	ui.button("Restart", start_level.bind(level), last)
	ui.button("Main menu", main_menu)
	tone(880, 0.5)
	dust(course.finish + Vector3.UP)

func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("pause"):
		if state == PLAYING:
			pause_menu()
		elif ui.screen in ["OPTIONS", "KIT", "LEVELS"] and state in [MENU, PAUSED]:
			ui.back()
		elif state == PAUSED:
			resume()

func _process(_delta: float) -> void:
	sound.set_running(state == PLAYING)
	if web_qa and state == PLAYING:
		if qa_frames == 0:
			qa_start = Time.get_ticks_msec()
		qa_frames += 1
		var interval := Time.get_ticks_msec() - qa_start
		if interval >= 3000:
			print("PLAYING FPS: %.1f" % (qa_frames * 1000.0 / interval))
			qa_frames = 0

func _physics_process(delta: float) -> void:
	if state != PLAYING:
		return
	world_time += delta
	course.tick(world_time)
	if not timer_started:
		timer_started = player.position.distance_to(course.spawn) > 1.0
	if timer_started:
		elapsed += delta
	if not player.is_on_floor() or player.reset_pending or player.traversing:
		return
	var landed: int = course.roof_at(player.position)
	if landed >= 0:
		route_progress = maxi(route_progress, landed + 1)
		if course.sectors.has(landed) and not reached.has(landed) and landed + 1 > checkpoint_progress:
			reached[landed] = true
			checkpoint_progress = landed + 1
			checkpoint_heading = course.route[landed].heading
			var sector: int = course.sectors[landed]
			respawn_point = course.checkpoints[sector]
			ui.notify("Sector %02d cleared    /    %s" % [sector + 1, time_text(elapsed)])
			tone(660, 0.18)
			dust(player.position)
	if course.inside_finish(player.position):
		complete()

func time_text(value: float) -> String:
	if value < 0:
		return "--:--.--"
	var ticks := roundi(value * 100)
	return "%02d:%02d.%02d" % [ticks / 6000, (ticks / 100) % 60, ticks % 100]

func save() -> void:
	var file := ConfigFile.new()
	file.set_value("game", "best", best)
	for key in settings:
		file.set_value("settings", key, settings[key])
	file.save("user://fantastic_parkour.cfg")

func load_save() -> void:
	var file := ConfigFile.new()
	if file.load("user://fantastic_parkour.cfg") != OK:
		return
	var stored: Variant = file.get_value("game", "best", [])
	best = Catalog.restore_records(stored if stored is Array else [])
	for key in settings:
		settings[key] = file.get_value("settings", key, settings[key])
	settings.skin = clampi(int(settings.skin), 0, 2)
	settings.quality = clampi(int(settings.quality), 0, 2)

func tone(frequency: float, duration: float, volume := 0.25) -> void:
	sound.tone(frequency, duration, volume)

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
