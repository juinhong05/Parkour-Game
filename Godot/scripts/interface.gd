extends CanvasLayer

const Catalog = preload("res://scripts/level_catalog.gd")
const INK := Color("101d26")
const LIME := Color("c6f950")
const PAPER := Color("f5f9f6")
const MUTED := Color("b0c5ca")
var game: Node
var root := Control.new()
var menu := Control.new()
var menu_list := VBoxContainer.new()
var race := Control.new()
var timer := Label.new()
var course_name := Label.new()
var lives := HBoxContainer.new()
var progress := ProgressBar.new()
var prompt := Label.new()
var notice := Label.new()
var notice_left := 0.0
var district := Label.new()
var screen := ""
var preview_index := -1
var preview_delay := 0.0
var bold := FontVariation.new()

func style(color: Color, x := 18, y := 9) -> StyleBoxFlat:
	var box := StyleBoxFlat.new()
	box.bg_color = color
	box.content_margin_left = x
	box.content_margin_right = x
	box.content_margin_top = y
	box.content_margin_bottom = y
	box.set_corner_radius_all(5)
	return box

func label(value: String, size: int, color := PAPER, heavy := false) -> Label:
	var line := Label.new()
	line.text = value
	line.add_theme_color_override("font_color", color)
	line.add_theme_font_size_override("font_size", size)
	if heavy:
		line.add_theme_font_override("font", bold)
	return line

func setup(owner_game: Node) -> void:
	game = owner_game
	bold.base_font = ThemeDB.fallback_font
	bold.variation_embolden = 0.8
	bold.variation_transform = Transform2D(Vector2(1, 0.12), Vector2.DOWN, Vector2.ZERO)
	var theme := Theme.new()
	theme.default_font_size = 20
	for state in ["normal", "hover", "pressed", "disabled", "focus"]:
		var box := style({"normal": Color("263942"), "hover": Color("38545b"), "pressed": Color("426658"), "disabled": Color("1a292e"), "focus": Color.TRANSPARENT}[state])
		if state == "focus":
			box.border_color = LIME
			box.set_border_width_all(2)
		theme.set_stylebox(state, "Button", box)
	root.theme = theme
	add_child(root)
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	root.mouse_filter = Control.MOUSE_FILTER_IGNORE
	for layer in [race, menu]:
		root.add_child(layer)
		layer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		layer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	menu.draw.connect(draw_shell)
	menu.resized.connect(menu.queue_redraw)
	var align := CenterContainer.new()
	menu.add_child(align)
	align.set_anchors_and_offsets_preset(Control.PRESET_LEFT_WIDE)
	align.offset_left = 52
	align.offset_right = 488
	align.add_child(menu_list)
	menu_list.custom_minimum_size.x = 436
	menu_list.add_theme_constant_override("separation", 9)
	menu.add_child(district)
	district.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
	district.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	district.grow_vertical = Control.GROW_DIRECTION_BEGIN
	district.offset_right = -36
	district.offset_bottom = -34
	district.add_theme_stylebox_override("normal", style(Color("10232bee"), 22, 14))
	district.add_theme_font_size_override("font_size", 19)
	district.add_theme_color_override("font_color", PAPER)
	setup_hud()

func draw_shell() -> void:
	var h := menu.size.y
	menu.draw_rect(Rect2(Vector2.ZERO, menu.size), Color(0.02, 0.05, 0.08, 0.08 if game.state == game.MENU else 0.50))
	var edge := PackedVector2Array([Vector2(0, 0), Vector2(594, 0), Vector2(514, h), Vector2(0, h)])
	menu.draw_colored_polygon(edge, Color("0c1b24fa"))
	menu.draw_line(edge[1], edge[2], LIME, 5, true)
	for i in range(3):
		var p := Vector2(520 + i * 15, 24)
		menu.draw_colored_polygon(PackedVector2Array([p, p + Vector2(9,0), p + Vector2(-2,22), p + Vector2(-11,22)]), LIME)

func setup_hud() -> void:
	race.mouse_behavior_recursive = Control.MOUSE_BEHAVIOR_DISABLED
	var margin := MarginContainer.new()
	race.add_child(margin)
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side in ["top", "left", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 26)
	var column := VBoxContainer.new()
	margin.add_child(column)
	var top := HBoxContainer.new()
	column.add_child(top)
	for item in [course_name, timer, lives]:
		var wrap := PanelContainer.new()
		wrap.add_theme_stylebox_override("panel", style(Color("0c1b24eb"), 18, 9))
		top.add_child(wrap)
		wrap.add_child(item)
		if item != lives:
			var spacer := Control.new()
			spacer.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			top.add_child(spacer)
	course_name.custom_minimum_size.x = 250
	course_name.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	course_name.add_theme_font_size_override("font_size", 18)
	timer.add_theme_font_size_override("font_size", 28)
	timer.add_theme_font_override("font", bold)
	timer.custom_minimum_size.x = 165
	timer.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	lives.custom_minimum_size.x = 250
	lives.alignment = BoxContainer.ALIGNMENT_CENTER
	lives.add_theme_constant_override("separation", 9)
	lives.add_child(label("LIVES   ", 16, MUTED))
	for i in range(3):
		var bar := ColorRect.new()
		bar.custom_minimum_size = Vector2(43, 13)
		bar.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		lives.add_child(bar)
	progress.show_percentage = false
	progress.custom_minimum_size.y = 5
	progress.add_theme_stylebox_override("background", style(Color("0c1b2499"), 0, 0))
	progress.add_theme_stylebox_override("fill", style(LIME, 0, 0))
	column.add_child(progress)
	var space := Control.new()
	space.size_flags_vertical = Control.SIZE_EXPAND_FILL
	column.add_child(space)
	for line in [prompt, notice]:
		line.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		line.add_theme_stylebox_override("normal", style(Color("10232bf5")))
		line.add_theme_color_override("font_color", LIME if line == prompt else PAPER)
		column.add_child(line)
	race.hide()

func page(title: String, key: String, subtitle := "") -> void:
	screen = key
	preview_index = -1
	for child in menu_list.get_children():
		menu_list.remove_child(child)
		child.queue_free()
	menu.show()
	race.hide()
	menu.queue_redraw()
	district.visible = key in ["HOME", "LEVELS"]
	menu_list.add_child(label("ROOFTOP SERIES    /    " + key, 15, LIME, true))
	if key == "HOME":
		var title_block := VBoxContainer.new()
		title_block.add_theme_constant_override("separation", -23)
		title_block.add_child(label("FANTASTIC", 68, PAPER, true))
		title_block.add_child(label("PARKOUR", 78, LIME, true))
		menu_list.add_child(title_block)
	else:
		menu_list.add_child(label(title, 35, PAPER, true))
	if not subtitle.is_empty():
		menu_list.add_child(label(subtitle, 18, MUTED))
	var gap := Control.new()
	gap.custom_minimum_size.y = 8
	menu_list.add_child(gap)

func button(title: String, action: Callable, primary := false) -> Button:
	var control := Button.new()
	control.text = title
	control.alignment = HORIZONTAL_ALIGNMENT_LEFT
	control.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	control.custom_minimum_size.y = 51
	if primary:
		control.add_theme_font_override("font", bold)
		control.add_theme_font_size_override("font_size", 24)
		for key in ["normal", "hover", "pressed", "focus"]:
			var color := {"normal": LIME, "hover": Color("e6ff99"), "pressed": Color("9dd333"), "focus": Color.TRANSPARENT}
			var box := style(color[key])
			if key == "focus":
				box.set_border_width_all(2)
				box.border_color = PAPER
			control.add_theme_stylebox_override(key, box)
			control.add_theme_color_override("font_color" if key == "normal" else "font_" + key + "_color", INK)
	control.pressed.connect(func():
		game.tone(520, 0.06, 0.15)
		action.call())
	menu_list.add_child(control)
	if not menu_list.get_children().any(func(child): return child is Button and child != control):
		focus_when_visible.call_deferred(control)
	return control

func focus_when_visible(control: Button) -> void:
	if is_instance_valid(control) and control.is_visible_in_tree():
		control.grab_focus()

func home() -> void:
	page("", "HOME")
	show_district(0)
	button("Play", game.start_level.bind(0), true)
	button("Levels", level_menu)
	button("Runner kit", skin_menu)
	button("Settings", settings_menu)
	if not OS.has_feature("web"):
		button("Quit", get_tree().quit)

func show_district(index: int) -> void:
	game.preview_course(index)
	var entry: Dictionary = Catalog.LEVELS[index]
	district.text = "%02d  /  %s     %s\n%s roofs     Best   %s" % [index + 1, entry.name, entry.district, entry.count, game.time_text(game.best[index])]

func queue_preview(index: int) -> void:
	preview_index = index
	preview_delay = 0.16

func level_menu() -> void:
	page("Choose your route", "LEVELS")
	for i in range(Catalog.LEVELS.size()):
		var entry: Dictionary = Catalog.LEVELS[i]
		var control := button("%02d    %s    /    %s" % [i + 1, entry.name, entry.difficulty], game.start_level.bind(i))
		control.add_theme_font_size_override("font_size", 18)
		control.mouse_entered.connect(control.grab_focus)
		control.mouse_entered.connect(queue_preview.bind(i))
		control.focus_entered.connect(queue_preview.bind(i))
	button("Back", game.main_menu)

func back() -> void:
	if game.state == game.PAUSED:
		game.pause_menu()
	else:
		game.main_menu()

func notify(value: String, duration := 3.0) -> void:
	notice.text = value
	notice_left = duration

func _process(delta: float) -> void:
	if game.state == game.MENU and screen == "LEVELS" and preview_index >= 0:
		preview_delay -= delta
		if preview_delay <= 0:
			show_district(preview_index)
			preview_index = -1
	if game.state != game.PLAYING:
		return
	notice_left = maxf(0, notice_left - delta)
	notice.visible = notice_left > 0
	timer.text = game.time_text(game.elapsed)
	var entry: Dictionary = Catalog.LEVELS[game.level]
	course_name.text = "%02d   %s    %02d / %02d" % [game.level + 1, entry.name, game.route_progress, entry.count]
	progress.max_value = entry.count
	progress.value = game.route_progress
	for i in range(3):
		lives.get_child(i + 1).color = LIME if i < game.lives else Color("43515a")
	var runner: CharacterBody3D = game.player
	prompt.text = ""
	if runner.wall_normal != Vector3.ZERO:
		prompt.text = "SPACE    Wall jump"
	elif not runner.candidate.is_empty() and not runner.traversing:
		prompt.text = "SPACE    " + runner.candidate.action
	prompt.visible = not prompt.text.is_empty()

func skin_menu() -> void:
	page("Runner kit", "KIT")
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
		var part: MeshInstance3D = game.player.part(piece[1], game.player.foot_material)
		viewport.add_child(part)
		part.position = piece[0]
	var head_mesh: MeshInstance3D = game.player.part(Vector3(0.28, 0.3, 0.28), game.player.hand_material)
	viewport.add_child(head_mesh)
	head_mesh.position.y = 1.55
	var colors := [Color("174e59"), Color("bc704c"), Color("79709c")]
	for i in range(3):
		var index := i
		var names := ["Jade", "Ember", "Amethyst"]
		var control := button(names[i] + ("  / Selected" if int(game.settings.skin) == i else ""), func():
			game.settings.skin = index
			game.player.foot_material.albedo_color = colors[index]
			game.save()
			skin_menu())
		control.add_theme_color_override("font_color", colors[i].lightened(0.4))
	button("Back", game.main_menu)

func settings_menu() -> void:
	page("Settings", "OPTIONS")
	for entry in [["Effects volume", "volume", 0.0, 1.0], ["Music volume", "music", 0.0, 1.0], ["Sensitivity", "sensitivity", 0.2, 3.0], ["Field of view", "fov", 60.0, 100.0]]:
		var row := HBoxContainer.new()
		var caption := Label.new()
		caption.text = entry[0]
		caption.custom_minimum_size.x = 170
		row.add_child(caption)
		var slider := HSlider.new()
		slider.min_value = entry[2]
		slider.max_value = entry[3]
		slider.step = 1.0 if entry[1] == "fov" else 0.01
		slider.value = float(game.settings[entry[1]])
		slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		var key: String = entry[1]
		var readout := label("", 16, LIME)
		readout.custom_minimum_size.x = 58
		readout.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		var refresh := func(value: float):
			readout.text = "%.2f" % value if key == "sensitivity" else ("%d" % roundi(value) if key == "fov" else "%d%%" % roundi(value * 100))
		refresh.call(slider.value)
		slider.value_changed.connect(func(value):
			game.settings[key] = value
			refresh.call(value)
			game.save())
		row.add_child(slider)
		row.add_child(readout)
		menu_list.add_child(row)
	for entry in [["Invert Y", "invert_y"], ["Head bob", "head_bob"], ["Landing shake", "shake"], ["Reduced motion", "reduced_motion"]]:
		var toggle := CheckButton.new()
		toggle.text = entry[0]
		toggle.button_pressed = game.settings[entry[1]]
		var key: String = entry[1]
		toggle.toggled.connect(func(value): game.settings[key] = value; game.save())
		menu_list.add_child(toggle)
	var quality := OptionButton.new()
	for option in ["Graphics: Performance", "Graphics: Balanced", "Graphics: High"]:
		quality.add_item(option)
	quality.select(game.settings.quality)
	quality.item_selected.connect(func(index):
		game.settings.quality = index
		game.apply_quality()
		game.save())
	menu_list.add_child(quality)
	var display := OptionButton.new()
	display.add_item("Windowed")
	display.add_item("Fullscreen")
	display.select(1 if DisplayServer.window_get_mode() == DisplayServer.WINDOW_MODE_FULLSCREEN else 0)
	display.item_selected.connect(func(index):
		game.settings.fullscreen = index == 1
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN if index == 1 else DisplayServer.WINDOW_MODE_WINDOWED)
		game.save())
	if OS.has_feature("web"):
		display.free()
	else:
		menu_list.add_child(display)
	button("Back", back)
