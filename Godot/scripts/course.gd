extends Node3D

const Catalog = preload("res://scripts/level_catalog.gd")

var finish := Vector3.ZERO
var spawn := Vector3(0, 0.4, 3)
var movers: Array[Dictionary] = []
var checkpoints: Array[Vector3] = []
var sectors: Dictionary = {}
var accent := Color("55d9bd")
var materials: Dictionary = {}
var route: Array[Dictionary] = []
var definition: Dictionary
var active_heading := 0.0
var active_origin := Vector3.ZERO

func local_box(offset: Vector3, size: Vector3, color: Color, solid := true) -> Node3D:
	var body := box(active_origin + offset.rotated(Vector3.UP, active_heading), size, color, solid)
	body.rotation.y = active_heading
	return body

func material(color: Color, metallic := 0.0) -> StandardMaterial3D:
	var key := "%s:%s" % [color.to_html(), metallic]
	if materials.has(key):
		return materials[key]
	var result := StandardMaterial3D.new()
	result.albedo_color = color
	result.metallic = metallic
	result.roughness = 0.65
	materials[key] = result
	return result

func box(pos: Vector3, size: Vector3, color: Color, solid := true, moving := false) -> Node3D:
	var body: Node3D = AnimatableBody3D.new() if moving else (StaticBody3D.new() if solid else Node3D.new())
	add_child(body)
	body.position = pos
	var mesh := MeshInstance3D.new()
	var shape := BoxMesh.new()
	shape.size = size
	mesh.mesh = shape
	mesh.material_override = material(color, 0.15)
	body.add_child(mesh)
	if solid:
		var collider := CollisionShape3D.new()
		var geometry := BoxShape3D.new()
		geometry.size = size
		collider.shape = geometry
		body.add_child(collider)
	return body

func sign_at(text: String, pos: Vector3, color: Color, scale_size := 0.005) -> Label3D:
	var label := Label3D.new()
	label.text = text
	label.font_size = 56
	label.pixel_size = scale_size
	label.modulate = color
	label.outline_size = 8
	label.position = pos
	add_child(label)
	return label

func build(level: int) -> void:
	definition = Catalog.LEVELS[level]
	accent = Color(definition.accent)
	active_heading = 0
	active_origin = Vector3(0, -0.2, 1)
	make_rooftop(10, 12, false)
	for side in [-1.0, 1.0]:
		rail(Vector3(side * 4.8, 0.2, 0), 9.0)
		planter(Vector3(side * 4.1, 0.2, 4), 1.0)
	# Keep the sightline to the first landing clear.
	for side in [-1.0, 1.0]:
		box(Vector3(side * 3.85, 1.55, -4.6), Vector3(0.95, 3.1, 0.14), Color("142734"))
		box(Vector3(side * 3.85, 3.13, -4.6), Vector3(0.95, 0.08, 0.14), accent, false)
		sign_at("%02d" % (level + 1), Vector3(side * 3.85, 2.55, -4.51), Color.WHITE, 0.009)
		for i in range(3):
			var stripe := box(Vector3(side * 3.85, 1.2 + i * 0.27, -4.51), Vector3(0.68, 0.13, 0.025), accent, false)
			stripe.rotation.z = -side * 0.28
	for i in range(3):
		for side in [-1.0, 1.0]:
			var arrow := box(Vector3(side * 0.32, 0.025, -1.2 - i * 0.8), Vector3(0.78, 0.025, 0.19), accent, false)
			arrow.rotation.y = -side * 0.52
	var previous := Vector3(0, -0.2, -3)
	var heading := 0.0
	for i in range(int(definition.count)):
		var pos := Vector3(sin(float(i) * 0.48) * (3.0 + level * 1.5), floorf(i / 4.0) * 0.35 - 0.2, -9 - i * 7.0)
		var turning := false
		if level >= 3:
			# Broad junctions introduce alternating left/right turns without blind leaps.
			var headings: Array = [[0, -45, 35, -35, 45, 0], [0, 55, 0, -55, 0, 45, 0], [0, -60, 0, 60, 0, -45, 0, 35]][level - 3]
			var next_heading := deg_to_rad(float(headings[mini(i / 4, headings.size() - 1)]))
			turning = absf(next_heading - heading) > 0.1
			heading = next_heading
			pos = (Vector3(0, -0.2, -9) if i == 0 else previous + Vector3(0, 0, -7.0).rotated(Vector3.UP, heading))
			pos.y = floorf(i / 5.0) * 0.3 - 0.2
		var width: float = 6.8 if turning else float(definition.width)
		var depth := 6.8 if turning else 5.0
		var moving := i % 7 == 5 and not turning
		active_origin = pos
		active_heading = heading
		var platform := make_rooftop(width, depth, moving)
		route.append({"position": pos, "heading": heading, "width": width, "depth": depth, "moving": moving, "turn": turning})
		if moving:
			route.back().platform = platform
			movers.append({"node": platform, "origin": pos, "phase": float(i), "axis": Vector3.RIGHT.rotated(Vector3.UP, heading)})
		else:
			make_obstacle(i, width, turning)
		if i % 5 == 3 and not moving and not route[i - 1].moving:
			var midpoint := (previous + pos) / 2
			var beam := box(midpoint, Vector3(maxf(0.85, 1.3 - level * 0.12), 0.35, previous.distance_to(pos)), accent)
			beam.look_at(pos)
		if i % 5 == 1 and not moving:
			sectors[i] = checkpoints.size()
			checkpoints.append(pos + Vector3(0, 0.6, 1.8).rotated(Vector3.UP, heading))
			local_box(Vector3(0, 0.23, 1.8), Vector3(width - 0.2, 0.035, 0.22), Color("7be2ff"), false)
			for side in [-1.0, 1.0]:
				local_box(Vector3(side * (width / 2 + 0.15), 1.3, 1.8), Vector3(0.08, 2.2, 0.08), accent)
		if i % 4 == 1 and not moving:
			sign_at("%02d" % (i + 1), pos + Vector3(-width / 2, 1.3, 0).rotated(Vector3.UP, heading), Color.WHITE, 0.003).rotation.y = heading
		previous = pos
	add_exit_markers()
	active_heading = heading
	finish = previous + Vector3(0, 0.2, -7).rotated(Vector3.UP, heading)
	active_origin = finish - Vector3.UP * 0.2
	make_rooftop(10, 7, false)
	for side in [-1.0, 1.0]:
		local_box(Vector3(side * 3, 2.4, -1), Vector3(0.35, 4.4, 0.35), accent)
	local_box(Vector3(0, 4.4, -1), Vector3(6.4, 0.4, 0.35), accent)
	for x in range(-5, 6):
		for z in range(2):
			local_box(Vector3(x * 0.5, 0.225, -0.5 + z * 0.5), Vector3(0.5, 0.025, 0.5), Color.WHITE if (x + z) % 2 == 0 else Color("28323d"), false)
	sign_at("FINISH", finish + Vector3(0, 3.2, -1).rotated(Vector3.UP, heading), Color.WHITE).rotation.y = heading
	make_district(level)
	batch_static_meshes()

func roof_at(feet: Vector3) -> int:
	for i in range(route.size()):
		var deck: Dictionary = route[i]
		var center: Vector3 = deck.position
		if absf(feet.z - center.z) > 5.5:
			continue
		if deck.moving:
			center = deck.platform.position
		var offset := (feet - center).rotated(Vector3.UP, -deck.heading)
		if offset.y >= 0.1 and offset.y <= 2.05 and absf(offset.x) <= deck.width / 2 and absf(offset.z) <= deck.depth / 2:
			return i
	return -1

func inside_finish(feet: Vector3) -> bool:
	var offset := (feet - finish).rotated(Vector3.UP, -float(route.back().heading))
	return absf(offset.x) < 2.85 and absf(offset.y) < 0.35 and offset.z <= 0.25 and offset.z >= -3.5

func add_exit_markers() -> void:
	for i in range(route.size() - 1):
		var deck: Dictionary = route[i]
		if deck.moving:
			continue
		var direction: Vector3 = (route[i + 1].position - deck.position).normalized()
		active_heading = atan2(-direction.x, -direction.z)
		active_origin = deck.position
		var z := -minf(deck.width, deck.depth) / 2 + 0.65
		local_box(Vector3(0, 0.24, z), Vector3(0.14, 0.035, 0.55), accent, false)
		for side in [-1.0, 1.0]:
			var tip := local_box(Vector3(side * 0.13, 0.24, z - 0.15), Vector3(0.1, 0.035, 0.35), accent, false)
			tip.rotation.y += side * 0.65

func make_rooftop(width: float, depth: float, moving: bool) -> Node3D:
	var platform := box(active_origin, Vector3(width, 0.4, depth), Color(definition.deck), true, moving)
	platform.rotation.y = active_heading
	var first_detail := get_child_count()
	for side in [-1.0, 1.0]:
		local_box(Vector3(side * (width / 2 - 0.1), 0.23, 0), Vector3(0.13, 0.035, depth - 0.2), accent, false)
	for z in [-depth / 2 + 0.25, depth / 2 - 0.25]:
		local_box(Vector3(0, 0.225, z), Vector3(width - 0.4, 0.03, 0.12), Color("e9e8dd"), false)
	for z in range(-int(depth / 2), int(depth / 2) + 1):
		local_box(Vector3(0, 0.211, z), Vector3(width - 0.3, 0.015, 0.025), Color("9aa4a7"), false)
	local_box(Vector3(0, 0.235, depth / 2 - 0.8), Vector3(0.14, 0.03, 0.6), Color.WHITE, false)
	for side in [-1.0, 1.0]:
		var tip := local_box(Vector3(side * 0.13, 0.235, depth / 2 - 0.95), Vector3(0.1, 0.03, 0.35), Color.WHITE, false)
		tip.rotation.y += side * 0.65
	if moving:
		var details := get_children().slice(first_detail)
		for detail in details:
			detail.reparent(platform)
		return platform
	# Roofs sit on real solid structures, extending well below the fall boundary.
	var height := active_origin.y + 20.0
	local_box(Vector3(0, -height / 2 - 0.2, 0), Vector3(width - 0.45, height, depth - 0.45), Color(definition.facade))
	local_box(Vector3(0, -0.45, 0), Vector3(width + 0.15, 0.3, depth + 0.15), Color("c3c6c6"), false)
	for y in range(2, int(height), 3):
		for side in [-1.0, 1.0]:
			local_box(Vector3(side * (width / 2 - 0.22), -y, 0), Vector3(0.025, 1.4, depth - 1.1), Color(definition.glass), false)
	return platform

func rail(offset: Vector3, length: float) -> void:
	for z in [-length / 2, 0.0, length / 2]:
		local_box(offset + Vector3(0, 0.5, z), Vector3(0.08, 1, 0.08), Color("b7c2c6"))
	local_box(offset + Vector3(0, 1, 0), Vector3(0.08, 0.08, length), Color("d5dddf"))

func planter(offset: Vector3, length: float) -> void:
	local_box(offset + Vector3(0, 0.22, 0), Vector3(0.7, 0.44, length), Color("9eaaa4"))
	local_box(offset + Vector3(0, 0.52, 0), Vector3(0.6, 0.3, length - 0.1), Color("45694d"), false)
	for z in [-0.25, 0.25]:
		local_box(offset + Vector3(0, 0.73, z * length), Vector3(0.4, 0.25, 0.3), Color("769759"), false)

func make_obstacle(index: int, width: float, turning: bool) -> void:
	if turning:
		planter(Vector3(width / 2 - 0.5, 0.2, 0), 2.0)
		return
	if index % 7 == 4:
		local_box(Vector3(0, 1, 0), Vector3(width * 0.7, 1.6, 1.5), Color("bca479"))
		local_box(Vector3(0, 1.82, 0), Vector3(width * 0.7, 0.04, 1.5), accent, false)
		for y in [0.65, 1.05, 1.45]:
			local_box(Vector3(0, y, 0.76), Vector3(1.05, 0.08, 0.025), Color("243543"), false)
	elif index % 4 == 0:
		local_box(Vector3(0, 0.7, 0), Vector3(width * 0.6, 1, 0.65), Color("ca755d"))
		local_box(Vector3(0, 1.22, 0), Vector3(width * 0.6, 0.04, 0.65), Color("f2d8aa"), false)
		for x in [-0.24, 0.24]:
			local_box(Vector3(x * width, 0.7, 0.34), Vector3(0.09, 0.98, 0.025), Color("763930"), false)
		for side in [-1, 1]:
			var mark := local_box(Vector3(side * 0.18, 0.75, 0.34), Vector3(0.47, 0.095, 0.025), Color.WHITE, false)
			mark.rotate_object_local(Vector3.BACK, -side * 0.65)
	elif index % 6 == 2:
		local_box(Vector3(0, 1.6, 0), Vector3(width, 0.3, 1.2), Color("aab7c2"))
		local_box(Vector3(0, 1.6, 0.61), Vector3(width, 0.29, 0.02), Color("193041"), false)
		sign_at("SLIDE", active_origin + Vector3(0, 1.6, 0.63).rotated(Vector3.UP, active_heading), Color.WHITE, 0.0035).rotation.y = active_heading
		for side in [-1.0, 1.0]:
			local_box(Vector3(side * (width / 2 - 0.15), 0.9, 0), Vector3(0.3, 1.4, 1.2), Color("aab7c2"))
	elif index % 8 == 6:
		local_box(Vector3(width / 2 - 0.5, 1.8, 0), Vector3(0.35, 3.2, 5), Color("668fa9"))
		for y in [0.9, 2.0]:
			local_box(Vector3(width / 2 - 0.69, y, 0), Vector3(0.025, 0.08, 4.8), accent, false)
	elif index % 9 == 7:
		var ramp := local_box(Vector3(-width * 0.2, 0.55, 0), Vector3(1.5, 0.2, 3.2), Color("83958d"))
		ramp.rotate_object_local(Vector3.RIGHT, deg_to_rad(15))

# City geometry needs neither scene nodes nor physics bodies.
var groups: Dictionary = {}

func scenery(center: Vector3, size: Vector3, color: Color, pitch := 0.0) -> void:
	var surface := material(color, 0.15)
	if not groups.has(surface):
		groups[surface] = []
	groups[surface].append(Transform3D(Basis(Vector3.RIGHT, pitch) * Basis.from_scale(size), center))

func make_district(level: int) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 7100 + level
	var horizon := RandomNumberGenerator.new()
	horizon.seed = 920 + level
	for i in range(34):
		var x := (i - 17) * 9.0 + finish.x
		var z := finish.z - horizon.randf_range(28, 66)
		var height := horizon.randf_range(24, 53)
		var tint := Color(definition.glass).lightened(0.11 * (i % 3))
		scenery(Vector3(x, height * 0.5 - 21, z), Vector3(8, height, 9), tint)
		scenery(Vector3(x, height - 20, z), Vector3(5, 2, 6), tint)
		for floor_id in range(3, int(height), 4):
			scenery(Vector3(x, height - 21 - floor_id, z + 4.51), Vector3(7.8, 0.6, 0.04), Color("7897a5"))
	var length := absf(finish.z) + 45
	scenery(Vector3(0, -21, -length / 2 + 12), Vector3(180, 0.4, length), Color("687479"))
	# A street grid makes the height and scale of the rooftop route legible.
	for x in [-65.0, 0.0, 65.0]:
		scenery(Vector3(x, -20.77, -length / 2 + 12), Vector3(8, 0.03, length), Color("35434b"))
		for z in range(10, int(length), 6):
			scenery(Vector3(x, -20.74, -z), Vector3(0.12, 0.02, 2.5), Color("cdd0bf"))
	for i in range(0, route.size(), 2):
		var center: Vector3 = route[i].position
		for side in [-1.0, 1.0]:
			var height := rng.randf_range(16, 34)
			var location := Vector3(center.x + side * rng.randf_range(16, 23), -20 + height / 2, center.z)
			# Keep the entire approach clear even where the route doubles back laterally.
			for deck in route:
				if absf(deck.position.z - location.z) < 11:
					location.x = side * maxf(side * location.x, side * deck.position.x + 13)
			building(location, Vector3(rng.randf_range(7, 11), height, 9), i + int(side + 1))
			if i % 4 == 0:
				building(location + Vector3(side * 24, 4, -4), Vector3(12, height + 8, 12), i + 1)
	if level == 4:
		# A non-traversable crane landmark stays clear of the playable roof corridor.
		scenery(Vector3(-33, 7, -48), Vector3(1.2, 54, 1.2), accent)
		scenery(Vector3(-28, 33, -48), Vector3(35, 0.8, 1.2), accent)
		scenery(Vector3(-14, 27, -48), Vector3(0.06, 12, 0.06), Color("343c46"))

func building(center: Vector3, size: Vector3, seed_index: int) -> void:
	var facade := Color(definition.facade).darkened(0.08 * (seed_index % 3))
	if seed_index % 4 == 1:
		facade = Color(["a7aca5", "a26755", "7a94a5", "91a783", "9d705b", "678997"][int(definition.style)])
	var glass := Color(definition.glass)
	scenery(center, size, facade)
	var roof := center + Vector3.UP * (size.y / 2)
	scenery(roof, Vector3(size.x + 0.4, 0.3, size.z + 0.4), Color("c2c9cb"))
	for y in range(2, int(size.y) - 1, 3):
		var floor_y := center.y + size.y / 2 - y
		for side in [-1.0, 1.0]:
			scenery(Vector3(center.x, floor_y, center.z + side * (size.z / 2 + 0.015)), Vector3(size.x - 1, 1.5, 0.03), glass)
			scenery(Vector3(center.x + side * (size.x / 2 + 0.015), floor_y, center.z), Vector3(0.03, 1.5, size.z - 1), glass)
			if int(definition.style) >= 4 and (y + seed_index) % 4 == 0:
				scenery(Vector3(center.x + 0.5, floor_y, center.z + side * (size.z / 2 + 0.04)), Vector3(1.55, 1.34, 0.03), Color("ffd994"))
			if int(definition.style) == 1 or int(definition.style) == 3:
				scenery(Vector3(center.x, floor_y - 0.85, center.z + side * (size.z / 2 + 0.3)), Vector3(size.x - 0.6, 0.15, 0.9), Color("bdc3bb"))
	for x in range(-int(size.x / 2) + 1, int(size.x / 2), 2):
		for side in [-1.0, 1.0]:
			scenery(center + Vector3(x, 0, side * (size.z / 2 + 0.05)), Vector3(0.12, size.y - 0.6, 0.1), facade.lightened(0.15))
	for z in range(-int(size.z / 2) + 1, int(size.z / 2), 2):
		for side in [-1.0, 1.0]:
			scenery(center + Vector3(side * (size.x / 2 + 0.05), 0, z), Vector3(0.1, size.y - 0.6, 0.12), facade.lightened(0.15))
	# Rooftop service huts, louvers, solar arrays and gardens vary the silhouette.
	scenery(roof + Vector3(-1, 0.8, 0), Vector3(2.6, 1.6, 2), Color("7d8b91"))
	for z in [-0.6, -0.2, 0.2, 0.6]:
		scenery(roof + Vector3(-1, 1.63, z), Vector3(2.3, 0.03, 0.07), Color("344955"))
	if int(definition.style) == 3:
		scenery(roof + Vector3(2, 0.3, 0), Vector3(2, 0.5, 6), Color("58794d"))
		for z in [-2.0, 0.0, 2.0]:
			scenery(roof + Vector3(2, 1.1, z), Vector3(1.2, 1.2, 1.2), Color("799957"))
	else:
		for z in [-2.0, 0.0, 2.0]:
			scenery(roof + Vector3(2, 0.55, z), Vector3(1.6, 0.08, 1.4), Color("294e6d"), -0.2)
	if seed_index % 3 == 0:
		scenery(roof + Vector3(-1, 3.2, 0), Vector3(0.1, 3, 0.1), Color("b5c6cc"))
	if int(definition.style) == 4:
		for x in [-2.0, 0.0]:
			scenery(roof + Vector3(x, 2.5, -2), Vector3(0.8, 5, 0.8), Color("735e54"))
			scenery(roof + Vector3(x, 4.6, -2), Vector3(0.85, 0.5, 0.85), accent)
	elif int(definition.style) == 5 and seed_index % 2 == 0:
		scenery(roof + Vector3(0, 1.5, 0), Vector3(size.x * 0.65, 3, size.z * 0.65), glass)
		scenery(roof + Vector3(0, 3.1, 0), Vector3(size.x * 0.7, 0.2, size.z * 0.7), accent)
		scenery(roof + Vector3(0, 5, 0), Vector3(0.2, 4, 0.2), Color("b2c6cb"))

func batch_static_meshes() -> void:
	# Repeated static boxes share one GPU draw per material; physics bodies stay intact.
	for body in get_children():
		if body is AnimatableBody3D:
			continue
		for child in body.get_children():
			if not child is MeshInstance3D or not child.mesh is BoxMesh:
				continue
			var surface: Material = child.material_override
			if not groups.has(surface):
				groups[surface] = []
			var transform: Transform3D = global_transform.affine_inverse() * child.global_transform
			groups[surface].append(transform * Transform3D(Basis.from_scale(child.mesh.size), Vector3.ZERO))
			child.free()
		if body.get_child_count() == 0 and body.get_class() == "Node3D":
			body.free()
	for surface in groups:
		var instances := MultiMesh.new()
		instances.transform_format = MultiMesh.TRANSFORM_3D
		var unit := BoxMesh.new()
		unit.size = Vector3.ONE
		instances.mesh = unit
		instances.instance_count = groups[surface].size()
		for i in range(instances.instance_count):
			instances.set_instance_transform(i, groups[surface][i])
		var renderer := MultiMeshInstance3D.new()
		renderer.multimesh = instances
		renderer.material_override = surface
		add_child(renderer)
	groups.clear()

func tick(time: float) -> void:
	for mover in movers:
		mover.node.position = mover.origin + mover.axis * sin(time * 0.85 + mover.phase) * 0.8
