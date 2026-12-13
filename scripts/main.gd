extends Node3D

# Mobile-first village prototype. All controls are touch-only.
const WALK_SPEED := 3.8
const JOYSTICK_RADIUS := 62.0
const CAMERA_DISTANCE := 7.2
const CAMERA_HEIGHT := 4.1

var player: CharacterBody3D
var model_root: Node3D
var camera: Camera3D
var joystick_vector := Vector2.ZERO
var joystick_touch := -1
var joystick_center := Vector2.ZERO
var joystick_base: Panel
var joystick_knob: Panel
var hud_layer: CanvasLayer
var left_arm: Node3D
var right_arm: Node3D
var left_leg: Node3D
var right_leg: Node3D
var walk_clock := 0.0
var materials: Dictionary = {}

func _ready() -> void:
	_build_lighting()
	_build_village()
	_build_player()
	_build_camera()
	_build_mobile_hud()
	_refresh_joystick_layout()
	get_viewport().size_changed.connect(_refresh_joystick_layout)

func _process(delta: float) -> void:
	if not player or not camera:
		return
	var behind := player.global_transform.basis * Vector3(0, CAMERA_HEIGHT, CAMERA_DISTANCE)
	var desired := player.global_position + behind
	camera.global_position = camera.global_position.lerp(desired, 1.0 - exp(-5.0 * delta))
	camera.look_at(player.global_position + Vector3(0, 1.15, 0), Vector3.UP)

func _physics_process(delta: float) -> void:
	if not player:
		return
	var input_axis := joystick_vector
	var forward := -player.global_transform.basis.z
	forward.y = 0.0
	forward = forward.normalized()
	var right := player.global_transform.basis.x
	right.y = 0.0
	right = right.normalized()
	var direction := right * input_axis.x + forward * -input_axis.y
	if direction.length() > 0.12:
		direction = direction.normalized()
		player.velocity.x = direction.x * WALK_SPEED
		player.velocity.z = direction.z * WALK_SPEED
		player.rotation.y = lerp_angle(player.rotation.y, atan2(-direction.x, -direction.z), 1.0 - exp(-10.0 * delta))
		walk_clock += delta * 9.0
		var swing := sin(walk_clock) * 0.48
		left_arm.rotation.x = swing
		right_arm.rotation.x = -swing
		left_leg.rotation.x = -swing * 0.72
		right_leg.rotation.x = swing * 0.72
		model_root.position.y = absf(sin(walk_clock * 2.0)) * 0.035
	else:
		player.velocity.x = move_toward(player.velocity.x, 0.0, WALK_SPEED * 7.0 * delta)
		player.velocity.z = move_toward(player.velocity.z, 0.0, WALK_SPEED * 7.0 * delta)
		left_arm.rotation.x = lerp(left_arm.rotation.x, 0.0, 1.0 - exp(-9.0 * delta))
		right_arm.rotation.x = lerp(right_arm.rotation.x, 0.0, 1.0 - exp(-9.0 * delta))
		left_leg.rotation.x = lerp(left_leg.rotation.x, 0.0, 1.0 - exp(-9.0 * delta))
		right_leg.rotation.x = lerp(right_leg.rotation.x, 0.0, 1.0 - exp(-9.0 * delta))
		model_root.position.y = lerp(model_root.position.y, 0.0, 1.0 - exp(-9.0 * delta))
	player.velocity.y -= 18.0 * delta
	player.move_and_slide()

func _build_lighting() -> void:
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.22, 0.42, 0.67)
	sky_mat.sky_horizon_color = Color(0.72, 0.79, 0.82)
	sky_mat.ground_bottom_color = Color(0.18, 0.22, 0.16)
	sky_mat.ground_horizon_color = Color(0.55, 0.61, 0.52)
	sky_mat.sun_angle_max = 18.0
	sky_mat.energy_multiplier = 0.8
	sky.material = sky_mat
	env.sky = sky
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.73, 0.78, 0.86)
	env.ambient_light_energy = 0.72
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.fog_enabled = true
	env.fog_light_color = Color(0.68, 0.75, 0.78)
	env.fog_density = 0.004
	world.environment = env
	add_child(world)

	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_energy = 1.15
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 55.0
	add_child(sun)

func _build_village() -> void:
	# Broad terrain, asphalt road, sidewalks and a small central square.
	_add_static_box("Terrain", Vector3(0, -0.4, 0), Vector3(120, 0.6, 120), Color("#647d4d"))
	_add_box(self, Vector3(0, -0.075, 0), Vector3(10.0, 0.12, 112), Color("#494b4a"))
	_add_box(self, Vector3(0, -0.07, 0), Vector3(112, 0.12, 8.5), Color("#494b4a"))
	_add_box(self, Vector3(0, 0.0, 0), Vector3(16, 0.08, 16), Color("#b8a58a"))
	_add_box(self, Vector3(-7.0, 0.02, 0), Vector3(2.0, 0.16, 112), Color("#b6ad98"))
	_add_box(self, Vector3(7.0, 0.02, 0), Vector3(2.0, 0.16, 112), Color("#b6ad98"))
	_add_box(self, Vector3(0, 0.02, -7.0), Vector3(112, 0.16, 2.0), Color("#b6ad98"))
	_add_box(self, Vector3(0, 0.02, 7.0), Vector3(112, 0.16, 2.0), Color("#b6ad98"))

	# Road markings and drains.
	for z in range(-48, 49, 8):
		_add_box(self, Vector3(0, 0.005, float(z)), Vector3(0.12, 0.025, 3.1), Color("#d9cda7"))
	for z in range(-48, 49, 12):
		_add_box(self, Vector3(-5.65, 0.11, float(z)), Vector3(0.34, 0.06, 1.6), Color("#777873"))
		_add_box(self, Vector3(5.65, 0.11, float(z)), Vector3(0.34, 0.06, 1.6), Color("#777873"))

	# Houses and shops, arranged as a walkable neighborhood.
	_build_house(Vector3(-16, 0, -16), Color("#c8b69b"), Color("#75463c"), false)
	_build_house(Vector3(16, 0, -17), Color("#d0c2a5"), Color("#8b5140"), false)
	_build_house(Vector3(-17, 0, 16), Color("#bca28b"), Color("#67463c"), false)
	_build_house(Vector3(17, 0, 16), Color("#d5c7aa"), Color("#795047"), false)
	_build_house(Vector3(-34, 0, -17), Color("#c9b89e"), Color("#795044"), false)
	_build_house(Vector3(34, 0, 18), Color("#c5b29a"), Color("#70483e"), false)
	_build_house(Vector3(33, 0, -18), Color("#d0c4a9"), Color("#87513f"), false)
	_build_house(Vector3(-34, 0, 18), Color("#c8b79e"), Color("#805448"), false)
	_build_house(Vector3(0, 0, -35), Color("#cbb99c"), Color("#805044"), true)
	_build_house(Vector3(0, 0, 35), Color("#c6b69d"), Color("#74483c"), true)

	# Village square props.
	_build_well(Vector3(0, 0, 0))
	_build_bench(Vector3(-4.2, 0, 3.0), 0.0)
	_build_bench(Vector3(4.2, 0, -3.0), PI)
	_build_lamp(Vector3(-6.1, 0, -6.0))
	_build_lamp(Vector3(6.1, 0, 6.0))
	_build_lamp(Vector3(-6.1, 0, 6.0))
	_build_lamp(Vector3(6.1, 0, -6.0))

	# Trees, utility poles and fences on the outskirts.
	for p in [Vector3(-25,0,-28), Vector3(25,0,-29), Vector3(-26,0,27), Vector3(26,0,28), Vector3(-44,0,5), Vector3(44,0,-5), Vector3(-10,0,-44), Vector3(11,0,44), Vector3(-43,0,-33), Vector3(43,0,34)]:
		_build_tree(p)
	_build_utility_pole(Vector3(-25, 0, -7))
	_build_utility_pole(Vector3(25, 0, 7))
	_build_fence_line(Vector3(-42, 0, 30), 12, true)
	_build_fence_line(Vector3(42, 0, -30), 12, true)

func _build_house(pos: Vector3, wall_color: Color, roof_color: Color, is_shop: bool) -> void:
	var root := StaticBody3D.new()
	root.position = pos
	add_child(root)
	# Main plastered building with stone foundation.
	_add_box(root, Vector3(0, 2.0, 0), Vector3(9.0, 4.0, 7.4), wall_color)
	_add_box(root, Vector3(0, 0.34, 0), Vector3(9.12, 0.68, 7.52), Color("#827b6b"))
	# Pitched tiled roof, two sloping planes and ridge cap.
	_add_box(root, Vector3(-2.27, 4.38, 0), Vector3(5.15, 0.28, 8.0), roof_color, Vector3(0, 0, -0.47))
	_add_box(root, Vector3(2.27, 4.38, 0), Vector3(5.15, 0.28, 8.0), roof_color, Vector3(0, 0, 0.47))
	_add_box(root, Vector3(0, 5.55, 0), Vector3(0.28, 0.28, 8.15), Color("#5c3d35"))
	# Eaves, corner trims and front door.
	_add_box(root, Vector3(0, 4.05, 3.82), Vector3(9.25, 0.16, 0.22), Color("#e0d2b8"))
	_add_box(root, Vector3(-4.43, 2.0, 3.77), Vector3(0.16, 4.0, 0.16), Color("#e0d2b8"))
	_add_box(root, Vector3(4.43, 2.0, 3.77), Vector3(0.16, 4.0, 0.16), Color("#e0d2b8"))
	_add_box(root, Vector3(0, 1.32, 3.78), Vector3(1.35, 2.55, 0.16), Color("#50372c"))
	_add_box(root, Vector3(0.43, 1.34, 3.89), Vector3(0.06, 0.06, 0.035), Color("#d8b66f"))
	_add_box(root, Vector3(0, 2.68, 3.9), Vector3(1.55, 0.12, 0.22), Color("#e5d6b8"))
	# Front windows with frames, sills and shutters.
	for x in [-2.7, 2.7]:
		_add_box(root, Vector3(x, 2.55, 3.79), Vector3(1.48, 1.35, 0.12), Color("#6c8c91"))
		_add_box(root, Vector3(x, 2.55, 3.89), Vector3(1.62, 0.12, 0.16), Color("#eadcc2"))
		_add_box(root, Vector3(x, 1.86, 3.89), Vector3(1.62, 0.12, 0.16), Color("#eadcc2"))
		_add_box(root, Vector3(x - 0.79, 2.55, 3.91), Vector3(0.12, 1.42, 0.18), Color("#eadcc2"))
		_add_box(root, Vector3(x + 0.79, 2.55, 3.91), Vector3(0.12, 1.42, 0.18), Color("#eadcc2"))
		_add_box(root, Vector3(x - 0.92, 2.55, 3.94), Vector3(0.22, 1.5, 0.18), Color("#8a5545"))
		_add_box(root, Vector3(x + 0.92, 2.55, 3.94), Vector3(0.22, 1.5, 0.18), Color("#8a5545"))
	if is_shop:
		_add_box(root, Vector3(0, 3.55, 3.93), Vector3(4.0, 0.62, 0.22), Color("#365a5b"))
		_add_box(root, Vector3(0, 3.55, 4.07), Vector3(3.75, 0.38, 0.06), Color("#e7d9b9"))
		_add_box(root, Vector3(0, 3.55, 4.12), Vector3(0.04, 0.35, 0.03), Color("#365a5b"))
		# Shop awning.
		_add_box(root, Vector3(0, 3.05, 4.18), Vector3(4.5, 0.18, 1.0), Color("#b94f3d"), Vector3(-0.10, 0, 0))
		_add_box(root, Vector3(0, 2.95, 4.55), Vector3(4.5, 0.18, 0.12), Color("#e8d7b5"))
		_add_box(root, Vector3(-2.1, 2.85, 4.22), Vector3(0.12, 0.55, 0.12), Color("#e8d7b5"))
		_add_box(root, Vector3(2.1, 2.85, 4.22), Vector3(0.12, 0.55, 0.12), Color("#e8d7b5"))
	# One conservative collision shape keeps navigation predictable.
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(9.0, 4.8, 7.4)
	collision.shape = shape
	collision.position = Vector3(0, 2.4, 0)
	root.add_child(collision)

func _build_tree(pos: Vector3) -> void:
	_add_cylinder(self, pos + Vector3(0, 1.15, 0), 0.24, 2.3, Color("#60432d"))
	_add_sphere(self, pos + Vector3(0, 2.8, 0), 1.35, Color("#3d6840"))
	_add_sphere(self, pos + Vector3(-0.65, 2.55, 0.1), 0.86, Color("#4b7846"))
	_add_sphere(self, pos + Vector3(0.62, 2.6, -0.1), 0.9, Color("#527c49"))

func _build_lamp(pos: Vector3) -> void:
	_add_cylinder(self, pos + Vector3(0, 2.1, 0), 0.075, 4.2, Color("#3c4140"))
	_add_cylinder(self, pos + Vector3(0, 4.18, 0), 0.36, 0.42, Color("#343a3a"))
	_add_sphere(self, pos + Vector3(0, 4.0, 0), 0.22, Color("#f3d99a"))

func _build_bench(pos: Vector3, yaw: float) -> void:
	var root := Node3D.new()
	root.position = pos
	root.rotation.y = yaw
	add_child(root)
	_add_box(root, Vector3(0, 0.62, 0), Vector3(2.1, 0.16, 0.58), Color("#916344"))
	_add_box(root, Vector3(0, 1.05, -0.23), Vector3(2.1, 0.86, 0.14), Color("#916344"))
	for x in [-0.78, 0.78]:
		_add_box(root, Vector3(x, 0.3, 0), Vector3(0.13, 0.62, 0.48), Color("#4d5150"))

func _build_well(pos: Vector3) -> void:
	_add_cylinder(self, pos + Vector3(0, 0.55, 0), 1.0, 1.1, Color("#8a8171"))
	_add_cylinder(self, pos + Vector3(0, 1.13, 0), 0.88, 0.12, Color("#c3b59a"))
	_add_box(self, pos + Vector3(0, 2.1, 0), Vector3(2.7, 0.14, 0.14), Color("#6b4933"))
	_add_box(self, pos + Vector3(-1.25, 1.75, 0), Vector3(0.14, 1.1, 0.14), Color("#6b4933"))
	_add_box(self, pos + Vector3(1.25, 1.75, 0), Vector3(0.14, 1.1, 0.14), Color("#6b4933"))
	_add_cylinder(self, pos + Vector3(0, 1.95, 0), 0.07, 1.8, Color("#6b4933"))

func _build_utility_pole(pos: Vector3) -> void:
	_add_cylinder(self, pos + Vector3(0, 3.1, 0), 0.14, 6.2, Color("#72543b"))
	_add_box(self, pos + Vector3(0, 5.55, 0), Vector3(2.4, 0.12, 0.12), Color("#72543b"))
	for x in [-0.9, 0.0, 0.9]:
		_add_sphere(self, pos + Vector3(x, 5.7, 0), 0.11, Color("#4d5050"))

func _build_fence_line(pos: Vector3, length: int, along_x: bool) -> void:
	for i in range(length):
		var offset := float(i) * 1.1
		var p := pos + (Vector3(offset, 0, 0) if along_x else Vector3(0, 0, offset))
		_add_box(self, p + Vector3(0, 0.65, 0), Vector3(0.13, 1.3, 0.13), Color("#866044"))
		if i % 2 == 0:
			_add_box(self, p + Vector3(0, 0.45, 0), Vector3(1.1, 0.10, 0.12) if along_x else Vector3(0.12, 0.10, 1.1), Color("#a27a52"))
			_add_box(self, p + Vector3(0, 1.0, 0), Vector3(1.1, 0.10, 0.12) if along_x else Vector3(0.12, 0.10, 1.1), Color("#a27a52"))

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "DivaPlayer"
	player.position = Vector3(0, 0.15, 4.5)
	add_child(player)
	var collider := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.36
	capsule.height = 1.72
	collider.shape = capsule
	collider.position.y = 0.86
	player.add_child(collider)

	model_root = Node3D.new()
	model_root.name = "DivaModel"
	player.add_child(model_root)

	var skin := Color("#e7b99f")
	var hair := Color("#3b211f")
	var dress := Color("#b93668")
	var trim := Color("#f2d8c0")
	var shoe := Color("#3c2b36")

	# Legs and shoes with articulated hip pivots.
	left_leg = Node3D.new()
	left_leg.position = Vector3(-0.17, 0.78, 0)
	model_root.add_child(left_leg)
	_add_capsule(left_leg, Vector3(0, -0.25, 0), 0.105, 0.62, skin)
	_add_box(left_leg, Vector3(0, -0.58, -0.08), Vector3(0.25, 0.14, 0.42), shoe)
	right_leg = Node3D.new()
	right_leg.position = Vector3(0.17, 0.78, 0)
	model_root.add_child(right_leg)
	_add_capsule(right_leg, Vector3(0, -0.25, 0), 0.105, 0.62, skin)
	_add_box(right_leg, Vector3(0, -0.58, -0.08), Vector3(0.25, 0.14, 0.42), shoe)

	# Torso, fitted jacket and skirt.
	_add_capsule(model_root, Vector3(0, 1.18, 0), 0.27, 0.78, dress)
	_add_box(model_root, Vector3(0, 0.87, 0), Vector3(0.72, 0.38, 0.43), dress)
	_add_box(model_root, Vector3(0, 0.69, 0), Vector3(0.92, 0.24, 0.55), Color("#d34d7b"))
	_add_box(model_root, Vector3(0, 0.55, 0), Vector3(0.98, 0.08, 0.58), trim)
	_add_box(model_root, Vector3(0, 1.43, 0.235), Vector3(0.11, 0.42, 0.035), trim)
	_add_sphere(model_root, Vector3(0, 1.42, 0.27), 0.07, Color("#e7c36f"))

	# Neck and face.
	_add_cylinder(model_root, Vector3(0, 1.67, 0), 0.12, 0.24, skin)
	_add_sphere(model_root, Vector3(0, 1.98, 0), 0.30, skin)
	# Long hair cap and flowing side locks.
	_add_sphere(model_root, Vector3(0, 2.12, -0.045), 0.32, hair)
	_add_capsule(model_root, Vector3(-0.27, 1.89, -0.02), 0.105, 0.68, hair)
	_add_capsule(model_root, Vector3(0.27, 1.89, -0.02), 0.105, 0.68, hair)
	_add_capsule(model_root, Vector3(-0.17, 1.70, -0.02), 0.085, 0.5, hair)
	_add_capsule(model_root, Vector3(0.17, 1.70, -0.02), 0.085, 0.5, hair)
	# Eyes, brows, nose and smile.
	for x in [-0.105, 0.105]:
		_add_sphere(model_root, Vector3(x, 2.01, 0.272), 0.035, Color("#29202a"))
		_add_box(model_root, Vector3(x, 2.09, 0.27), Vector3(0.09, 0.025, 0.025), hair)
	_add_sphere(model_root, Vector3(0, 1.94, 0.30), 0.025, Color("#d79b83"))
	_add_box(model_root, Vector3(0, 1.87, 0.29), Vector3(0.10, 0.018, 0.018), Color("#a94d59"))
	# Earrings, necklace and shoulder bag.
	for x in [-0.29, 0.29]:
		_add_sphere(model_root, Vector3(x, 1.88, 0.04), 0.055, Color("#e7c36f"))
	_add_capsule(model_root, Vector3(0, 1.55, 0.19), 0.025, 0.28, Color("#e7c36f"))
	_add_box(model_root, Vector3(0.39, 1.05, 0.05), Vector3(0.24, 0.34, 0.18), Color("#7650a0"))
	_add_box(model_root, Vector3(0.27, 1.27, 0.06), Vector3(0.035, 0.38, 0.035), Color("#e7c36f"))

	# Arms are separate pivots so a simple walk cycle can animate them.
	left_arm = Node3D.new()
	left_arm.position = Vector3(-0.38, 1.42, 0)
	model_root.add_child(left_arm)
	_add_capsule(left_arm, Vector3(0, -0.27, 0), 0.105, 0.62, dress, Vector3(0, 0, -0.12))
	_add_sphere(left_arm, Vector3(0, -0.59, 0), 0.105, skin)
	right_arm = Node3D.new()
	right_arm.position = Vector3(0.38, 1.42, 0)
	model_root.add_child(right_arm)
	_add_capsule(right_arm, Vector3(0, -0.27, 0), 0.105, 0.62, dress, Vector3(0, 0, 0.12))
	_add_sphere(right_arm, Vector3(0, -0.59, 0), 0.105, skin)

func _build_camera() -> void:
	camera = Camera3D.new()
	camera.current = true
	camera.fov = 70.0
	camera.position = Vector3(0, CAMERA_HEIGHT, CAMERA_DISTANCE)
	add_child(camera)
	camera.look_at(Vector3(0, 1, 0), Vector3.UP)

func _build_mobile_hud() -> void:
	hud_layer = CanvasLayer.new()
	add_child(hud_layer)
	var title := Label.new()
	title.text = "DİVA MAHALLESİ"
	title.position = Vector2(22, 18)
	title.add_theme_font_size_override("font_size", 22)
	title.add_theme_color_override("font_color", Color("#fff4df"))
	title.add_theme_color_override("font_shadow_color", Color("#29231f"))
	title.add_theme_constant_override("shadow_offset_x", 2)
	title.add_theme_constant_override("shadow_offset_y", 2)
	hud_layer.add_child(title)

	joystick_base = Panel.new()
	joystick_base.size = Vector2(136, 136)
	var base_style := StyleBoxFlat.new()
	base_style.bg_color = Color(0.08, 0.09, 0.11, 0.42)
	base_style.border_color = Color(0.94, 0.88, 0.78, 0.78)
	base_style.set_border_width_all(3)
	base_style.set_corner_radius_all(68)
	joystick_base.add_theme_stylebox_override("panel", base_style)
	hud_layer.add_child(joystick_base)

	joystick_knob = Panel.new()
	joystick_knob.size = Vector2(52, 52)
	var knob_style := StyleBoxFlat.new()
	knob_style.bg_color = Color(0.82, 0.34, 0.52, 0.92)
	knob_style.border_color = Color("#f8dfd2")
	knob_style.set_border_width_all(2)
	knob_style.set_corner_radius_all(26)
	joystick_knob.add_theme_stylebox_override("panel", knob_style)
	hud_layer.add_child(joystick_knob)
	_refresh_joystick_layout()

func _refresh_joystick_layout() -> void:
	if not joystick_base or not joystick_knob:
		return
	var view_size := get_viewport().get_visible_rect().size
	joystick_base.position = Vector2(28, view_size.y - 164)
	joystick_center = joystick_base.position + joystick_base.size * 0.5
	joystick_knob.position = joystick_center - joystick_knob.size * 0.5

func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed and joystick_touch == -1 and event.position.distance_to(joystick_center) <= 100.0:
			joystick_touch = event.index
			_update_joystick(event.position)
		elif not event.pressed and event.index == joystick_touch:
			joystick_touch = -1
			joystick_vector = Vector2.ZERO
			joystick_knob.position = joystick_center - joystick_knob.size * 0.5
	elif event is InputEventScreenDrag and event.index == joystick_touch:
		_update_joystick(event.position)

func _update_joystick(position: Vector2) -> void:
	var offset := position - joystick_center
	joystick_vector = (offset / JOYSTICK_RADIUS).limit_length(1.0)
	joystick_knob.position = joystick_center + joystick_vector * JOYSTICK_RADIUS - joystick_knob.size * 0.5

func _material(color: Color) -> StandardMaterial3D:
	var key := color.to_html(true)
	if materials.has(key):
		return materials[key]
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.roughness = 0.88
	materials[key] = material
	return material

func _add_mesh(parent: Node3D, mesh: Mesh, color: Color, pos: Vector3, rot: Vector3 = Vector3.ZERO) -> MeshInstance3D:
	var item := MeshInstance3D.new()
	item.mesh = mesh
	item.material_override = _material(color)
	item.position = pos
	item.rotation = rot
	parent.add_child(item)
	return item

func _add_box(parent: Node3D, pos: Vector3, size: Vector3, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
	var mesh := BoxMesh.new()
	mesh.size = size
	_add_mesh(parent, mesh, color, pos, rot)

func _add_sphere(parent: Node3D, pos: Vector3, radius: float, color: Color) -> void:
	var mesh := SphereMesh.new()
	mesh.radius = radius
	mesh.height = radius * 2.0
	mesh.radial_segments = 16
	mesh.rings = 8
	_add_mesh(parent, mesh, color, pos)

func _add_cylinder(parent: Node3D, pos: Vector3, radius: float, height: float, color: Color) -> void:
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = height
	mesh.radial_segments = 16
	_add_mesh(parent, mesh, color, pos)

func _add_capsule(parent: Node3D, pos: Vector3, radius: float, height: float, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = height
	mesh.radial_segments = 12
	_add_mesh(parent, mesh, color, pos, rot)

func _add_static_box(node_name: String, pos: Vector3, size: Vector3, color: Color) -> void:
	var body := StaticBody3D.new()
	body.name = node_name
	body.position = pos
	add_child(body)
	_add_box(body, Vector3.ZERO, size, color)
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	collision.shape = shape
	body.add_child(collision)
