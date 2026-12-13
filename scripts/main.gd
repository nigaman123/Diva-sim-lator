extends Node3D

const WALK_SPEED := 5.0
const JOYSTICK_RADIUS := 64.0

var player: CharacterBody3D
var camera: Camera3D
var joystick_vector := Vector2.ZERO
var joystick_touch := -1
var joystick_center := Vector2(100, 0)
var joystick_base: Panel
var joystick_knob: Panel
var hint_label: Label

func _ready() -> void:
	_build_world()
	_build_player()
	_build_camera()
	_build_hud()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

func _process(_delta: float) -> void:
	if camera and player:
		var target := player.global_position + Vector3(0, 1.0, 0)
		var desired := player.global_position + Vector3(0, 6.0, 9.0)
		camera.global_position = camera.global_position.lerp(desired, 0.08)
		camera.look_at(target, Vector3.UP)

func _physics_process(_delta: float) -> void:
	if not player:
		return
	var axis := Vector2.ZERO
	if Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
		axis.x -= 1.0
	if Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
		axis.x += 1.0
	if Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
		axis.y -= 1.0
	if Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
		axis.y += 1.0
	if joystick_vector.length() > 0.12:
		axis = joystick_vector
	axis = axis.limit_length(1.0)
	var direction := Vector3(axis.x, 0, axis.y)
	if direction.length() > 0.05:
		player.velocity.x = direction.x * WALK_SPEED
		player.velocity.z = direction.z * WALK_SPEED
		player.rotation.y = lerp_angle(player.rotation.y, atan2(direction.x, direction.z), 0.18)
	else:
		player.velocity.x = move_toward(player.velocity.x, 0.0, WALK_SPEED * 5.0 * _delta)
		player.velocity.z = move_toward(player.velocity.z, 0.0, WALK_SPEED * 5.0 * _delta)
	player.velocity.y -= 20.0 * _delta
	player.move_and_slide()

func _build_world() -> void:
	var world_env := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = Sky.new()
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.72, 0.78, 0.88)
	env.ambient_light_energy = 0.8
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	world_env.environment = env
	add_child(world_env)

	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_energy = 1.15
	sun.shadow_enabled = true
	add_child(sun)

	_build_ground()
	_add_box(self, Vector3(0, -0.08, 0), Vector3(7, 0.08, 72), Color(0.68, 0.57, 0.42))
	_add_box(self, Vector3(0, -0.07, 0), Vector3(72, 0.08, 6), Color(0.68, 0.57, 0.42))

	# Köy meydanı ve çevresindeki küçük evler
	_build_house(Vector3(-12, 0, -10), Color(0.83, 0.69, 0.48), Color(0.55, 0.20, 0.16))
	_build_house(Vector3(12, 0, -12), Color(0.78, 0.76, 0.60), Color(0.35, 0.22, 0.18))
	_build_house(Vector3(-14, 0, 12), Color(0.78, 0.56, 0.42), Color(0.48, 0.18, 0.18))
	_build_house(Vector3(14, 0, 12), Color(0.82, 0.75, 0.58), Color(0.40, 0.28, 0.18))
	_build_house(Vector3(-27, 0, -3), Color(0.76, 0.68, 0.52), Color(0.42, 0.20, 0.16))
	_build_house(Vector3(27, 0, 3), Color(0.82, 0.72, 0.56), Color(0.52, 0.24, 0.18))
	_build_house(Vector3(2, 0, -27), Color(0.82, 0.68, 0.52), Color(0.40, 0.20, 0.16))
	_build_house(Vector3(-2, 0, 27), Color(0.78, 0.72, 0.60), Color(0.48, 0.22, 0.16))

	# Ağaçlar ve çitler
	for p in [Vector3(-22,0,-20), Vector3(22,0,-22), Vector3(-23,0,22), Vector3(23,0,22), Vector3(-35,0,10), Vector3(35,0,-10), Vector3(0,0,-36), Vector3(0,0,36)]:
		_build_tree(p)
	_add_box(self, Vector3(0, 0.08, -3), Vector3(2.0, 0.16, 2.0), Color(0.72, 0.58, 0.34))

func _build_ground() -> void:
	var floor_body := StaticBody3D.new()
	floor_body.position = Vector3(0, -0.35, 0)
	add_child(floor_body)
	var floor_mesh := BoxMesh.new()
	floor_mesh.size = Vector3(90, 0.5, 90)
	_add_mesh(floor_body, floor_mesh, Color(0.32, 0.52, 0.25), Vector3.ZERO)
	var floor_collision := CollisionShape3D.new()
	var floor_shape := BoxShape3D.new()
	floor_shape.size = Vector3(90, 0.5, 90)
	floor_collision.shape = floor_shape
	floor_body.add_child(floor_collision)

func _build_house(pos: Vector3, wall_color: Color, roof_color: Color) -> void:
	var root := StaticBody3D.new()
	root.position = pos
	add_child(root)
	var wall := BoxMesh.new()
	wall.size = Vector3(8, 5, 7)
	_add_mesh(root, wall, wall_color, Vector3(0, 2.5, 0))
	var roof_left := BoxMesh.new()
	roof_left.size = Vector3(4.9, 0.38, 8.2)
	_add_mesh(root, roof_left, roof_color, Vector3(-2.0, 5.45, 0), Vector3.ONE, Vector3(0,0,-0.48))
	var roof_right := BoxMesh.new()
	roof_right.size = Vector3(4.9, 0.38, 8.2)
	_add_mesh(root, roof_right, roof_color, Vector3(2.0, 5.45, 0), Vector3.ONE, Vector3(0,0,0.48))
	var door := BoxMesh.new()
	door.size = Vector3(1.35, 2.7, 0.12)
	_add_mesh(root, door, Color(0.28,0.16,0.10), Vector3(0,1.35,3.57))
	for x in [-2.3, 2.3]:
		var window_mesh := BoxMesh.new()
		window_mesh.size = Vector3(1.35, 1.25, 0.14)
		_add_mesh(root, window_mesh, Color(0.35,0.65,0.76), Vector3(x,3.0,3.58))
		var frame := BoxMesh.new()
		frame.size = Vector3(1.55, 0.12, 0.2)
		_add_mesh(root, frame, Color(0.92,0.86,0.68), Vector3(x,3.0,3.68))
	var collision := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(8,5,7)
	collision.shape = shape
	collision.position = Vector3(0,2.5,0)
	root.add_child(collision)

func _build_tree(pos: Vector3) -> void:
	_add_cylinder(self, pos + Vector3(0,1.4,0), 0.35, 2.8, Color(0.34,0.20,0.10))
	_add_sphere(self, pos + Vector3(0,3.5,0), 1.7, Color(0.20,0.43,0.19))

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Diva"
	player.position = Vector3(0, 0.2, 4)
	add_child(player)
	var collider := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.42
	capsule.height = 1.9
	collider.shape = capsule
	collider.position.y = 0.95
	player.add_child(collider)

	# Özgün, çizgi-film tarzında diva karakter
	_add_capsule(player, Vector3(0,1.28,0), 0.43, 1.0, Color(0.88,0.22,0.52))
	_add_cylinder(player, Vector3(0,0.86,0), 0.48, 0.62, Color(0.72,0.16,0.43))
	_add_capsule(player, Vector3(-0.19,0.34,0), 0.13, 0.58, Color(0.20,0.16,0.23))
	_add_capsule(player, Vector3(0.19,0.34,0), 0.13, 0.58, Color(0.20,0.16,0.23))
	_add_sphere(player, Vector3(0,2.05,0), 0.38, Color(0.94,0.70,0.56))
	_add_sphere(player, Vector3(0,2.26,-0.10), 0.43, Color(0.20,0.09,0.08))
	_add_sphere(player, Vector3(0,1.98,0.28), 0.10, Color(0.20,0.09,0.08))
	_add_capsule(player, Vector3(-0.52,1.28,0), 0.12, 0.68, Color(0.94,0.70,0.56), Vector3(0,0,-0.35))
	_add_capsule(player, Vector3(0.52,1.28,0), 0.12, 0.68, Color(0.94,0.70,0.56), Vector3(0,0,0.35))
	_add_sphere(player, Vector3(0,2.43,0), 0.12, Color(0.96,0.76,0.20))
	_add_sphere(player, Vector3(-0.13,2.08,0.32), 0.045, Color(0.08,0.06,0.08))
	_add_sphere(player, Vector3(0.13,2.08,0.32), 0.045, Color(0.08,0.06,0.08))

func _build_camera() -> void:
	camera = Camera3D.new()
	camera.position = Vector3(0, 6, 9)
	camera.fov = 68
	camera.current = true
	add_child(camera)
	camera.look_at(Vector3(0,1,0), Vector3.UP)

func _build_hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	hint_label = Label.new()
	hint_label.text = "DIVA SIMULATOR   •   Köy meydanı\nPC: WASD / Ok tuşları    Mobil: Sol joystick"
	hint_label.position = Vector2(18, 16)
	hint_label.add_theme_font_size_override("font_size", 20)
	hint_label.add_theme_color_override("font_color", Color(1,1,1))
	hint_label.add_theme_color_override("font_shadow_color", Color(0,0,0,0.8))
	hint_label.add_theme_constant_override("shadow_offset_x", 2)
	hint_label.add_theme_constant_override("shadow_offset_y", 2)
	layer.add_child(hint_label)

	joystick_base = Panel.new()
	joystick_base.position = Vector2(28, get_viewport().get_visible_rect().size.y - 168)
	joystick_base.size = Vector2(136,136)
	var base_style := StyleBoxFlat.new()
	base_style.bg_color = Color(0.08,0.08,0.12,0.42)
	base_style.corner_radius_top_left = 68
	base_style.corner_radius_top_right = 68
	base_style.corner_radius_bottom_left = 68
	base_style.corner_radius_bottom_right = 68
	base_style.border_width_left = 3
	base_style.border_width_top = 3
	base_style.border_width_right = 3
	base_style.border_width_bottom = 3
	base_style.border_color = Color(1,1,1,0.55)
	joystick_base.add_theme_stylebox_override("panel", base_style)
	layer.add_child(joystick_base)

	joystick_knob = Panel.new()
	joystick_knob.position = joystick_base.position + Vector2(43,43)
	joystick_knob.size = Vector2(50,50)
	var knob_style := StyleBoxFlat.new()
	knob_style.bg_color = Color(0.95,0.35,0.66,0.85)
	knob_style.corner_radius_top_left = 25
	knob_style.corner_radius_top_right = 25
	knob_style.corner_radius_bottom_left = 25
	knob_style.corner_radius_bottom_right = 25
	joystick_knob.add_theme_stylebox_override("panel", knob_style)
	layer.add_child(joystick_knob)
	joystick_center = joystick_base.position + joystick_base.size / 2.0

func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		if event.pressed and event.position.distance_to(joystick_center) < 105.0:
			joystick_touch = event.index
			_update_joystick(event.position)
		elif not event.pressed and event.index == joystick_touch:
			joystick_touch = -1
			joystick_vector = Vector2.ZERO
			joystick_knob.position = joystick_center - joystick_knob.size / 2.0
	elif event is InputEventScreenDrag and event.index == joystick_touch:
		_update_joystick(event.position)

func _update_joystick(pos: Vector2) -> void:
	var delta := pos - joystick_center
	joystick_vector = (delta / JOYSTICK_RADIUS).limit_length(1.0)
	joystick_knob.position = joystick_center + joystick_vector * JOYSTICK_RADIUS - joystick_knob.size / 2.0

func _material(color: Color) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.88
	return mat

func _add_mesh(parent: Node3D, mesh: Mesh, color: Color, pos: Vector3, scale: Vector3 = Vector3.ONE, rot: Vector3 = Vector3.ZERO) -> void:
	var item := MeshInstance3D.new()
	item.mesh = mesh
	item.material_override = _material(color)
	item.position = pos
	item.scale = scale
	item.rotation = rot
	parent.add_child(item)

func _add_box(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> void:
	var mesh := BoxMesh.new()
	mesh.size = size
	_add_mesh(parent, mesh, color, pos)

func _add_sphere(parent: Node3D, pos: Vector3, radius: float, color: Color) -> void:
	var mesh := SphereMesh.new()
	mesh.radius = radius
	mesh.height = radius * 2.0
	_add_mesh(parent, mesh, color, pos)

func _add_cylinder(parent: Node3D, pos: Vector3, radius: float, height: float, color: Color) -> void:
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = height
	_add_mesh(parent, mesh, color, pos)

func _add_capsule(parent: Node3D, pos: Vector3, radius: float, height: float, color: Color, rot: Vector3 = Vector3.ZERO) -> void:
	var mesh := CapsuleMesh.new()
	mesh.radius = radius
	mesh.height = height
	_add_mesh(parent, mesh, color, pos, Vector3.ONE, rot)
