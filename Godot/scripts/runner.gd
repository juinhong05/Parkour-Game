extends CharacterBody3D

const GRAVITY := 25.0
const JUMP_SPEED := 8.8
const HEIGHT := 1.8
const CROUCH_HEIGHT := 1.05
var game: Node
var head: Node3D
var camera: Camera3D
var capsule: CapsuleShape3D
var shape: CollisionShape3D
var hands: Array[MeshInstance3D] = []
var legs: Array[MeshInstance3D] = []
var pitch := 0.0
var coyote := 0.0
var jump_buffer := 0.0
var jump_used := false
var slide_time := 0.0
var slide_speed := 0.0
var bob_time := 0.0
var landing_kick := 0.0
var wall_time := 0.0
var wall_cooldown := 0.0
var wall_normal := Vector3.ZERO
var traversing := false
var traversal_time := 0.0
var traversal_start := Vector3.ZERO
var traversal_target := Vector3.ZERO
var traversal_lift := 0.0
var traversal_velocity := Vector3.ZERO
var candidate: Dictionary = {}
var step_distance := 0.0
var hand_material: StandardMaterial3D
var foot_material: StandardMaterial3D
var clearance_shape := CapsuleShape3D.new()
var clearance_query := PhysicsShapeQueryParameters3D.new()
var reset_pending := false

func _ready() -> void:
	collision_layer = 2
	collision_mask = 1
	floor_snap_length = 0.25
	floor_stop_on_slope = true
	floor_max_angle = deg_to_rad(48)
	platform_floor_layers = 1
	platform_on_leave = CharacterBody3D.PLATFORM_ON_LEAVE_ADD_UPWARD_VELOCITY
	clearance_shape.radius = 0.30
	clearance_query.shape = clearance_shape
	clearance_query.collision_mask = 1
	clearance_query.exclude = [get_rid()]
	capsule = CapsuleShape3D.new()
	capsule.radius = 0.32
	capsule.height = HEIGHT
	shape = CollisionShape3D.new()
	shape.shape = capsule
	shape.position.y = HEIGHT / 2.0
	add_child(shape)
	head = Node3D.new()
	head.position.y = 1.62
	add_child(head)
	camera = Camera3D.new()
	camera.near = 0.06
	head.add_child(camera)
	camera.current = true
	hand_material = StandardMaterial3D.new()
	hand_material.albedo_color = Color("e5ac85")
	foot_material = StandardMaterial3D.new()
	foot_material.albedo_color = Color("174e59")
	for side in [-1.0, 1.0]:
		var hand := part(Vector3(0.085, 0.09, 0.25), foot_material)
		camera.add_child(hand)
		hand.position = Vector3(side * 0.25, -0.29, -0.38)
		hand.rotation.z = side * -0.12
		var palm := part(Vector3(0.09, 0.065, 0.1), hand_material)
		hand.add_child(palm)
		palm.position.z = -0.16
		var glove := part(Vector3(0.095, 0.035, 0.07), foot_material)
		palm.add_child(glove)
		glove.position.y = 0.03
		for finger_index in range(4):
			var finger := part(Vector3(0.017, 0.035, 0.045), hand_material)
			palm.add_child(finger)
			finger.position = Vector3((finger_index - 1.5) * 0.022, -0.01, -0.065)
		var thumb := part(Vector3(0.025, 0.04, 0.055), hand_material)
		palm.add_child(thumb)
		thumb.position = Vector3(-side * 0.052, -0.01, 0)
		hands.append(hand)
		var leg := part(Vector3(0.19, 0.68, 0.23), foot_material)
		add_child(leg)
		leg.position = Vector3(side * 0.17, 0.4, 0.04)
		var shoe := part(Vector3(0.2, 0.12, 0.36), hand_material)
		leg.add_child(shoe)
		shoe.position = Vector3(0, -0.3, -0.065)
		legs.append(leg)

func part(size: Vector3, material: Material) -> MeshInstance3D:
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	mesh.material_override = material
	return mesh

# Read motion before GUI dispatch: the HUD covers the captured cursor's center.
func _input(event: InputEvent) -> void:
	if game.state != game.PLAYING:
		return
	if not game.has_mouse_capture():
		if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
		return
	if event is InputEventMouseMotion:
		var motion: Vector2 = event.screen_relative * float(game.settings.sensitivity) * 0.002
		rotate_y(-motion.x)
		pitch = clampf(pitch + (motion.y if game.settings.invert_y else -motion.y), -1.35, 1.35)
		head.rotation.x = pitch

func reset_at(point: Vector3) -> void:
	global_position = point
	rotation = Vector3.ZERO
	pitch = 0.0
	head.rotation = Vector3.ZERO
	camera.rotation = Vector3.ZERO
	camera.fov = float(game.settings.fov)
	head.position.y = 1.62
	velocity = Vector3.ZERO
	coyote = 0.0
	jump_buffer = 0.0
	jump_used = true
	slide_time = 0.0
	wall_time = 0.0
	wall_cooldown = 0.3
	traversing = false
	candidate.clear()
	capsule.height = HEIGHT
	shape.position.y = HEIGHT / 2.0
	landing_kick = 0.0
	step_distance = 0.0
	wall_normal = Vector3.ZERO
	camera.position = Vector3.ZERO
	bob_time = 0.0
	slide_speed = 0.0
	traversal_velocity = Vector3.ZERO
	traversal_time = 0.0
	# Clear the engine's previous moving-platform contact on the next physics tick.
	reset_pending = true
	reset_physics_interpolation()

func ray(from: Vector3, to: Vector3) -> Dictionary:
	var query := PhysicsRayQueryParameters3D.create(from, to, 1, [get_rid()])
	return get_world_3d().direct_space_state.intersect_ray(query)

func clear_at(feet: Vector3, height: float = HEIGHT) -> bool:
	clearance_shape.height = height
	clearance_query.transform = Transform3D(Basis.IDENTITY, feet + Vector3.UP * (height / 2.0 + 0.035))
	return get_world_3d().direct_space_state.intersect_shape(clearance_query, 1).is_empty()

func route_point(start: Vector3, target: Vector3, lift: float, t: float) -> Vector3:
	var a := Vector3(start.x, lift, start.z)
	var b := Vector3(target.x, lift, target.z)
	if t < 0.3:
		return start.lerp(a, smoothstep(0.0, 0.3, t))
	if t < 0.8:
		return a.lerp(b, smoothstep(0.3, 0.8, t))
	return b.lerp(target, smoothstep(0.8, 1.0, t))

func detect_traversal() -> void:
	candidate.clear()
	if not is_on_floor() or slide_time > 0 or not is_equal_approx(capsule.height, HEIGHT):
		return
	var forward := -global_basis.z
	var front := ray(global_position + Vector3.UP * 0.65, global_position + Vector3.UP * 0.65 + forward * 1.2)
	if front.is_empty() or front.collider is AnimatableBody3D:
		return
	if forward.dot(-front.normal) < 0.55:
		return
	var probe: Vector3 = front.position + forward * 0.5 + Vector3.UP * 2.2
	var top := ray(probe, probe - Vector3.UP * 2.5)
	if top.is_empty() or top.normal.y < 0.8 or top.collider != front.collider:
		return
	var rise: float = top.position.y - global_position.y
	if rise < 0.35 or rise > 2.0:
		return
	var target: Vector3 = top.position + forward * 0.25 + Vector3.UP * 0.05
	var action := "Mantle"
	if rise < 1.1:
		var landing := ray(top.position + forward * 1.15 + Vector3.UP, top.position + forward * 1.15 - Vector3.UP * 2)
		if not landing.is_empty() and landing.normal.y >= 0.8 and not landing.collider is AnimatableBody3D:
			target = landing.position + Vector3.UP * 0.05
			action = "Vault"
	var lift: float = maxf(top.position.y, target.y) + 0.1
	for i in range(1, 19):
		if not clear_at(route_point(global_position, target, lift, i / 18.0)):
			return
	candidate = {"target": target, "lift": lift, "action": action}

func _physics_process(delta: float) -> void:
	if game.state != game.PLAYING:
		return
	if reset_pending:
		var destination := global_position
		platform_on_leave = CharacterBody3D.PLATFORM_ON_LEAVE_DO_NOTHING
		velocity = Vector3.ZERO
		move_and_slide()
		global_position = destination
		velocity = Vector3.ZERO
		platform_on_leave = CharacterBody3D.PLATFORM_ON_LEAVE_ADD_UPWARD_VELOCITY
		reset_pending = false
		return
	if global_position.y < -8:
		game.fall()
		return
	if traversing:
		traversal_time += delta / 0.55
		var target := route_point(traversal_start, traversal_target, traversal_lift, minf(traversal_time, 1.0))
		var collision := move_and_collide(target - global_position)
		if collision or traversal_time >= 1.0:
			traversing = false
			velocity = traversal_velocity * 0.8 if not collision else Vector3.ZERO
		animate(delta, false)
		return
	var grounded := is_on_floor()
	coyote = 0.10 if grounded else maxf(0.0, coyote - delta)
	if grounded:
		game.fall_ready = true
		jump_used = false
		wall_time = 0.0
	jump_buffer = 0.12 if Input.is_action_just_pressed("jump") else maxf(0.0, jump_buffer - delta)
	wall_cooldown = maxf(0.0, wall_cooldown - delta)
	var input := Input.get_vector("left", "right", "forward", "back")
	var direction := (global_basis * Vector3(input.x, 0, input.y)).normalized()
	var crouched := Input.is_action_pressed("crouch")
	if Input.is_action_just_pressed("crouch") and grounded and Vector2(velocity.x, velocity.z).length() > 6:
		slide_time = 0.75
		slide_speed = Vector2(velocity.x, velocity.z).length()
		game.tone(100, 0.18)
	slide_time = maxf(0.0, slide_time - delta)
	if not crouched:
		slide_time = 0.0
	var height := CROUCH_HEIGHT if crouched or slide_time > 0 or not clear_at(global_position) else HEIGHT
	capsule.height = move_toward(capsule.height, height, delta * 5)
	shape.position.y = capsule.height / 2
	var sprinting := Input.is_action_pressed("sprint") and height == HEIGHT and input.length_squared() > 0.01
	var speed := 8.2 if sprinting else 5.2
	if height < HEIGHT:
		speed = 2.8
	var desired := direction * speed
	if slide_time > 0:
		var slide_dir := Vector3(velocity.x, 0, velocity.z).normalized()
		if direction.length() > 0:
			slide_dir = slide_dir.lerp(direction, delta * 1.2).normalized()
		desired = slide_dir * lerpf(5.2, slide_speed, slide_time / 0.75)
	var acceleration := 28.0 if grounded else 7.0
	if not grounded and input == Vector2.ZERO:
		acceleration = 0.0
	var planar := Vector3(velocity.x, 0, velocity.z).move_toward(desired, acceleration * delta)
	velocity.x = planar.x
	velocity.z = planar.z
	velocity.y = maxf(velocity.y - GRAVITY * delta, -40)
	detect_traversal()
	if jump_buffer > 0 and not candidate.is_empty():
		traversing = true
		traversal_time = 0.0
		traversal_start = global_position
		traversal_target = candidate.target
		traversal_lift = candidate.lift
		traversal_velocity = Vector3(velocity.x, 0, velocity.z)
		jump_buffer = 0
		game.tone(350, 0.16)
		return
	wall_normal = Vector3.ZERO
	if not grounded and input.y < -0.2 and Vector2(velocity.x, velocity.z).length() > 3 and wall_cooldown <= 0 and wall_time < 1.2:
		for side in [-1.0, 1.0]:
			var hit := ray(global_position + Vector3.UP, global_position + Vector3.UP + global_basis.x * side * 0.7)
			if not hit.is_empty() and absf(hit.normal.y) < 0.15 and absf(direction.dot(hit.normal)) < 0.45:
				wall_normal = hit.normal
				break
	if wall_normal != Vector3.ZERO:
		wall_time += delta
		velocity.y = maxf(velocity.y, -1.5)
		if jump_buffer > 0:
			velocity += wall_normal * 6
			velocity.y = JUMP_SPEED
			wall_cooldown = 0.4
			jump_buffer = 0
			jump_used = true
			game.tone(420, 0.12)
	elif jump_buffer > 0 and coyote > 0 and not jump_used and height == HEIGHT:
		velocity.y = JUMP_SPEED
		jump_buffer = 0
		coyote = 0
		jump_used = true
		game.tone(240, 0.10)
	var impact := velocity.y
	move_and_slide()
	if not grounded and is_on_floor() and impact < -4:
		landing_kick = minf(absf(impact) * 0.007, 0.12)
		game.tone(75, 0.14)
		game.dust(global_position)
	if is_on_floor() and slide_time <= 0:
		step_distance += Vector2(velocity.x, velocity.z).length() * delta
	if is_on_floor() and step_distance > 2.2 and slide_time <= 0:
		step_distance = 0
		game.tone(randf_range(90, 140), 0.055, 0.12)
	animate(delta, sprinting)

func animate(delta: float, sprinting: bool) -> void:
	var speed := Vector2(velocity.x, velocity.z).length()
	bob_time += delta * speed * 1.8
	var reduced: bool = game.settings.reduced_motion
	var bob := sin(bob_time) * minf(speed / 8.2, 1) * 0.025 if is_on_floor() and game.settings.head_bob and not reduced else 0.0
	landing_kick = move_toward(landing_kick, 0, delta * 0.6)
	head.position.y = lerpf(head.position.y, capsule.height - 0.18, 1 - exp(-18 * delta))
	camera.position.y = bob - (landing_kick if game.settings.shake and not reduced else 0.0)
	camera.fov = lerpf(camera.fov, float(game.settings.fov) + (5.0 if sprinting and not reduced else 0), 1 - exp(-8 * delta))
	var roll := wall_normal.dot(global_basis.x) * 0.08 if not reduced else 0.0
	camera.rotation.z = lerpf(camera.rotation.z, roll, 1 - exp(-10 * delta))
	for i in range(2):
		var side := -1.0 if i == 0 else 1.0
		var swing := sin(bob_time + i * PI) * minf(speed / 8.2, 1) if is_on_floor() else 0.0
		var airborne := 0.0 if is_on_floor() else 0.04
		var pose := Vector3(side * 0.25, -0.29 + swing * 0.025 + (0.12 if traversing else airborne), -0.38 - swing * 0.045)
		var reach := camera.to_global(pose + Vector3(side * 0.06, 0, -0.24))
		var hit := ray(camera.global_position, reach)
		var fraction := 1.0 if hit.is_empty() else clampf(camera.global_position.distance_to(hit.position) / camera.global_position.distance_to(reach) - 0.08, 0.15, 1.0)
		hands[i].position = pose * fraction
		hands[i].scale = Vector3.ONE * fraction
		legs[i].rotation.x = swing * 0.35 + (0.5 if slide_time > 0 else 0.0)
		legs[i].position.y = capsule.height * 0.25
