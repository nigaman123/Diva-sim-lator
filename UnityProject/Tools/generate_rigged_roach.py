#!/usr/bin/env python3
"""Generate an original, mobile-friendly rigged Diva cockroach character and animation takes.

Run with:
  blender --background --factory-startup --python generate_rigged_roach.py -- --output /path/DivaRoach.fbx
The mesh is built from original procedural geometry; no third-party game assets are used.
"""
import bpy
import math
import os
import sys
from mathutils import Vector

def arg_value(name, default):
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for i, value in enumerate(argv[:-1]):
        if value == name:
            return argv[i + 1]
    return default

OUTPUT = os.path.abspath(arg_value("--output", "DivaRoach.fbx"))
os.makedirs(os.path.dirname(OUTPUT), exist_ok=True)

# Clean the scene deterministically.
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.armatures, bpy.data.actions):
    for block in list(datablocks):
        if block.users == 0:
            datablocks.remove(block)

def make_material(name, color, roughness=0.42, metallic=0.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Coat Weight" in bsdf.inputs:
            bsdf.inputs["Coat Weight"].default_value = 0.28 if "Shell" in name else 0.08
    return mat

M_SHELL = make_material("Mat_Shell", (0.30, 0.105, 0.035), 0.27, 0.18)
M_UNDER = make_material("Mat_Underbody", (0.105, 0.038, 0.018), 0.48, 0.05)
M_CLOTH = make_material("Mat_Cloth", (0.94, 0.91, 0.82), 0.72, 0.0)
M_ACCENT = make_material("Mat_Accent", (0.92, 0.10, 0.34), 0.36, 0.14)
M_GOLD = make_material("Mat_Gold", (0.92, 0.59, 0.13), 0.24, 0.58)
M_EYE = make_material("Mat_EyeWhite", (0.97, 0.98, 0.95), 0.18, 0.0)
M_PUPIL = make_material("Mat_Pupil", (0.012, 0.009, 0.014), 0.11, 0.05)
M_LEG = make_material("Mat_Leg", (0.075, 0.033, 0.018), 0.38, 0.12)
M_RADIO = make_material("Mat_Radio", (0.025, 0.035, 0.045), 0.3, 0.28)
M_SCREEN = make_material("Mat_Screen", (0.09, 0.54, 0.34), 0.22, 0.0)

# The model faces Blender -Y. FBX export maps that to Unity +Z.
bone_defs = {
    "Root": ((0, 0, 0.02), (0, 0, 0.48), None),
    "Body": ((0, 0, 0.42), (0, 0, 0.91), "Root"),
    "Abdomen": ((0, 0.12, 0.67), (0, 0.58, 0.72), "Body"),
    "Head": ((0, -0.14, 0.88), (0, -0.45, 1.05), "Body"),
    "Wing.L": ((-0.10, 0.10, 0.82), (-0.28, 0.52, 0.82), "Abdomen"),
    "Wing.R": ((0.10, 0.10, 0.82), (0.28, 0.52, 0.82), "Abdomen"),
    "Antenna.L": ((-0.12, -0.47, 1.12), (-0.28, -0.56, 1.57), "Head"),
    "Antenna.R": ((0.12, -0.47, 1.12), (0.28, -0.56, 1.57), "Head"),
}
leg_meta = []
for side, side_name in ((-1, "L"), (1, "R")):
    for pair, pair_name in enumerate(("F", "M", "B")):
        y = (-0.20, 0.12, 0.43)[pair]
        hip = (side * 0.245, y, 0.68 if pair == 0 else 0.62)
        elbow = (side * (0.45 if pair == 0 else 0.48), y + (-0.13 if pair == 0 else 0.04), 0.38)
        foot = (side * (0.66 if pair == 0 else 0.72), y + (-0.28 if pair == 0 else 0.18), 0.105)
        upper_name = "LegUpper." + side_name + "." + pair_name
        lower_name = "LegLower." + side_name + "." + pair_name
        bone_defs[upper_name] = (hip, elbow, "Body")
        bone_defs[lower_name] = (elbow, foot, upper_name)
        leg_meta.append((side, pair, side_name, pair_name, upper_name, lower_name, hip, elbow, foot))

# Build a real armature and named deform bones.
arm_data = bpy.data.armatures.new("DivaRoach_Skeleton")
arm = bpy.data.objects.new("DivaRoach_Rig", arm_data)
bpy.context.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
arm.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
edit_bones = {}
for name, (head, tail, parent_name) in bone_defs.items():
    bone = arm_data.edit_bones.new(name)
    bone.head = head
    bone.tail = tail
    edit_bones[name] = bone
for name, (_, _, parent_name) in bone_defs.items():
    if parent_name:
        edit_bones[name].parent = edit_bones[parent_name]
        edit_bones[name].use_connect = False
bpy.ops.object.mode_set(mode="OBJECT")
arm.show_in_front = True
arm.display_type = "WIRE"

def bind_to_bone(obj, bone_name, material):
    if material:
        obj.data.materials.append(material)
    group = obj.vertex_groups.new(name=bone_name)
    if obj.data.vertices:
        group.add([v.index for v in obj.data.vertices], 1.0, "REPLACE")
    modifier = obj.modifiers.new("Diva skeletal deformation", "ARMATURE")
    modifier.object = arm
    modifier.use_vertex_groups = True
    obj.parent = arm
    obj["deform_bone"] = bone_name
    return obj

def add_sphere(name, location, scale, material, bone, segments=24, rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    return bind_to_bone(obj, bone, material)

def add_cube(name, location, scale, material, bone, bevel=0.04):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Soft rounded edges", "BEVEL")
        mod.width = bevel
        mod.segments = 3
        obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
    return bind_to_bone(obj, bone, material)

def add_rod(name, start, end, radius, material, bone, vertices=12):
    a, b = Vector(start), Vector(end)
    direction = b - a
    if direction.length < 0.0001:
        return None
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=direction.length, location=(a + b) * 0.5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(direction.normalized())
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    bevel = obj.modifiers.new("Rounded segment", "BEVEL")
    bevel.width = min(radius * 0.42, direction.length * 0.12)
    bevel.segments = 2
    obj.modifiers.new("Segment normals", "WEIGHTED_NORMAL")
    return bind_to_bone(obj, bone, material)

# Segmented glossy shell, thorax, and abdomen.
add_sphere("Abdomen main shell", (0, 0.27, 0.68), (0.39, 0.60, 0.31), M_SHELL, "Abdomen", 32, 20)
add_sphere("Thorax underside", (0, -0.04, 0.72), (0.34, 0.39, 0.29), M_UNDER, "Body")
add_sphere("Pronotum shield", (0, -0.20, 0.99), (0.37, 0.31, 0.13), M_GOLD, "Head", 28, 16)
add_sphere("Head capsule", (0, -0.43, 0.94), (0.30, 0.27, 0.27), M_SHELL, "Head", 32, 20)
add_sphere("Lower face plate", (0, -0.53, 0.76), (0.19, 0.15, 0.105), M_UNDER, "Head")
# Twin wing covers and sculpted seams.
for side, side_name, wing_bone in ((-1, "Left", "Wing.L"), (1, "Right", "Wing.R")):
    add_sphere(side_name + " sculpted wing cover", (side * 0.155, 0.23, 0.86), (0.205, 0.52, 0.175), M_SHELL, wing_bone, 32, 20)
    add_rod(side_name + " wing seam", (side * 0.08, -0.03, 1.005), (side * 0.10, 0.52, 0.99), 0.012, M_GOLD, wing_bone, 8)
    for spot in range(4):
        add_sphere(side_name + " shell fleck " + str(spot), (side * (0.23 + 0.025 * (spot % 2)), 0.05 + spot * 0.13, 0.995), (0.022, 0.035, 0.012), M_GOLD, wing_bone, 12, 8)
# Abdomen plates and small side ridges.
for segment in range(4):
    y = 0.32 + segment * 0.12
    z = 0.54 - segment * 0.012
    add_rod("Abdomen plate edge " + str(segment), (-0.31, y, z), (0.31, y, z), 0.018, M_GOLD, "Abdomen", 10)
# Large expressive eyes with glossy pupils and catchlights.
for side, side_name in ((-1, "Left"), (1, "Right")):
    add_sphere(side_name + " eye socket", (side * 0.205, -0.61, 1.015), (0.17, 0.105, 0.19), M_UNDER, "Head")
    add_sphere(side_name + " eye white", (side * 0.205, -0.675, 1.025), (0.145, 0.085, 0.16), M_EYE, "Head")
    add_sphere(side_name + " pupil", (side * 0.205, -0.746, 1.015), (0.071, 0.045, 0.095), M_PUPIL, "Head")
    add_sphere(side_name + " eye glint", (side * 0.178, -0.782, 1.07), (0.026, 0.018, 0.03), M_EYE, "Head", 12, 8)
    add_rod(side_name + " brow", (side * 0.09, -0.66, 1.205), (side * 0.30, -0.62, 1.18), 0.025, M_UNDER, "Head", 10)
# Tiny mandibles and a clean white sleeveless top, with pink fashion accents.
for side in (-1, 1):
    add_sphere("Mandible", (side * 0.075, -0.62, 0.79), (0.075, 0.08, 0.075), M_GOLD, "Head", 16, 10)
add_sphere("White sleeveless top front", (0, -0.21, 0.79), (0.255, 0.12, 0.24), M_CLOTH, "Body")
add_sphere("White sleeveless top back", (0, 0.12, 0.79), (0.255, 0.12, 0.24), M_CLOTH, "Body")
add_rod("Top left shoulder strap", (-0.19, -0.20, 0.91), (-0.15, -0.12, 1.08), 0.035, M_CLOTH, "Body", 10)
add_rod("Top right shoulder strap", (0.19, -0.20, 0.91), (0.15, -0.12, 1.08), 0.035, M_CLOTH, "Body", 10)
add_cube("Diva pink headband", (0, -0.47, 1.205), (0.52, 0.095, 0.12), M_ACCENT, "Head", 0.045)
add_sphere("Diva bandana knot", (0.29, -0.41, 1.18), (0.10, 0.12, 0.12), M_ACCENT, "Head")
add_sphere("Diva forehead jewel", (0, -0.715, 1.205), (0.055, 0.028, 0.055), M_GOLD, "Head", 16, 10)
add_sphere("Diva left cheek jewel", (-0.30, -0.55, 0.90), (0.045, 0.035, 0.045), M_ACCENT, "Head", 12, 8)
add_sphere("Diva right cheek jewel", (0.30, -0.55, 0.90), (0.045, 0.035, 0.045), M_ACCENT, "Head", 12, 8)
add_rod("Tank top lower hem", (-0.22, -0.31, 0.60), (0.22, -0.31, 0.60), 0.012, M_GOLD, "Body", 8)
add_sphere("Gold chest pendant", (0, -0.31, 0.61), (0.07, 0.045, 0.085), M_GOLD, "Body", 16, 10)

# Six articulated legs: separate upper/lower bones and joints, with small pointed feet.
for side, pair, side_name, pair_name, upper_name, lower_name, hip, elbow, foot in leg_meta:
    add_rod("Leg upper " + side_name + pair_name, hip, elbow, 0.052, M_LEG, upper_name)
    add_sphere("Leg knee " + side_name + pair_name, elbow, (0.075, 0.075, 0.075), M_GOLD, lower_name, 16, 10)
    add_rod("Leg lower " + side_name + pair_name, elbow, foot, 0.038, M_LEG, lower_name)
    claw_end = (foot[0] + side * 0.11, foot[1] - 0.05, foot[2] - 0.015)
    add_rod("Leg pointed claw " + side_name + pair_name, foot, claw_end, 0.023, M_GOLD, lower_name, 8)
# Jointed antennae.
for side, side_name, bone in ((-1, "Left", "Antenna.L"), (1, "Right", "Antenna.R")):
    base = (side * 0.12, -0.58, 1.14)
    middle = (side * 0.22, -0.72, 1.48)
    tip = (side * 0.34, -0.84, 1.62)
    add_rod(side_name + " antenna base", base, middle, 0.024, M_LEG, bone, 10)
    add_rod(side_name + " antenna tip", middle, tip, 0.014, M_GOLD, bone, 8)
    add_sphere(side_name + " antenna tip bead", tip, (0.026, 0.026, 0.026), M_ACCENT, bone, 12, 8)
# Handheld radio is attached to the right front limb and follows the skeleton.
add_cube("Handheld radio body", (0.52, -0.40, 0.34), (0.14, 0.09, 0.22), M_RADIO, "LegLower.R.F", 0.025)
add_cube("Radio green display", (0.52, -0.495, 0.37), (0.085, 0.012, 0.07), M_SCREEN, "LegLower.R.F", 0.01)
add_rod("Radio antenna", (0.57, -0.40, 0.45), (0.60, -0.40, 0.60), 0.009, M_GOLD, "LegLower.R.F", 8)

# Actions are authored on the real armature and exported as separate named animation takes.
arm.animation_data_create()
def reset_pose():
    for pb in arm.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)

def key_everything(frame):
    for pb in arm.pose.bones:
        pb.keyframe_insert(data_path="location", frame=frame, group=pb.name)
        pb.keyframe_insert(data_path="rotation_euler", frame=frame, group=pb.name)
        pb.keyframe_insert(data_path="scale", frame=frame, group=pb.name)

def animate(name, frames, pose_fn):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action
    for frame in frames:
        reset_pose()
        pose_fn(frame)
        key_everything(frame)
    for fc in action.fcurves:
        for point in fc.keyframe_points:
            point.interpolation = "BEZIER"
    return action

def idle_pose(frame):
    phase = (frame - 1) / 30.0 * math.tau
    arm.pose.bones["Body"].rotation_euler[0] = math.sin(phase) * 0.025
    arm.pose.bones["Head"].rotation_euler[0] = math.sin(phase + 0.6) * 0.035
    arm.pose.bones["Antenna.L"].rotation_euler[1] = math.sin(phase) * 0.09
    arm.pose.bones["Antenna.R"].rotation_euler[1] = -math.sin(phase + 0.7) * 0.09
    arm.pose.bones["Wing.L"].rotation_euler[1] = math.sin(phase + 0.4) * 0.018
    arm.pose.bones["Wing.R"].rotation_euler[1] = -math.sin(phase + 0.9) * 0.018
    arm.pose.bones["Abdomen"].rotation_euler[0] = math.sin(phase + 0.25) * 0.012
    for _, _, side_name, pair_name, upper_name, lower_name, *_ in leg_meta:
        arm.pose.bones[upper_name].rotation_euler[0] = math.sin(phase + (0 if side_name == "L" else 1.2)) * 0.018
        arm.pose.bones[lower_name].rotation_euler[0] = 0.015

def gait_pose(frame, running=False):
    period = 16.0 if running else 24.0
    phase = (frame - 1) / period * math.tau
    amplitude = 0.72 if running else 0.43
    for side, pair, side_name, pair_name, upper_name, lower_name, *_ in leg_meta:
        tripod = 0.0 if ((pair + (0 if side_name == "L" else 1)) % 2 == 0) else math.pi
        swing = math.sin(phase + tripod)
        arm.pose.bones[upper_name].rotation_euler[0] = swing * amplitude
        arm.pose.bones[lower_name].rotation_euler[0] = max(0.0, -swing) * (0.52 if running else 0.32)
    arm.pose.bones["Body"].rotation_euler[0] = 0.05 if running else 0.025
    arm.pose.bones["Body"].location[2] = abs(math.sin(phase * 2.0)) * (0.045 if running else 0.018)
    arm.pose.bones["Head"].rotation_euler[0] = -0.035 if running else -0.015
    arm.pose.bones["Antenna.L"].rotation_euler[1] = math.sin(phase) * 0.18
    arm.pose.bones["Antenna.R"].rotation_euler[1] = -math.sin(phase + 0.5) * 0.18

def ride_pose(frame):
    phase = (frame - 1) / 24.0 * math.tau
    arm.pose.bones["Body"].rotation_euler[0] = -0.17
    arm.pose.bones["Head"].rotation_euler[0] = 0.10
    arm.pose.bones["LegUpper.L.F"].rotation_euler[0] = -0.55
    arm.pose.bones["LegUpper.R.F"].rotation_euler[0] = -0.55
    arm.pose.bones["LegLower.L.F"].rotation_euler[0] = 0.35
    arm.pose.bones["LegLower.R.F"].rotation_euler[0] = 0.35
    arm.pose.bones["Antenna.L"].rotation_euler[1] = math.sin(phase) * 0.05
    arm.pose.bones["Antenna.R"].rotation_euler[1] = -math.sin(phase) * 0.05

def fall_pose(frame):
    progress = min(1.0, max(0.0, (frame - 1) / 10.0))
    arm.pose.bones["Root"].rotation_euler[1] = progress * 1.22
    arm.pose.bones["Root"].location[2] = -progress * 0.22
    arm.pose.bones["Body"].rotation_euler[0] = -0.24 * progress
    arm.pose.bones["Head"].rotation_euler[0] = 0.48 * progress
    for _, _, _, _, upper_name, lower_name, *_ in leg_meta:
        arm.pose.bones[upper_name].rotation_euler[0] = 0.55 * progress
        arm.pose.bones[lower_name].rotation_euler[0] = -0.65 * progress
    arm.pose.bones["Antenna.L"].rotation_euler[1] = 0.28 * progress
    arm.pose.bones["Antenna.R"].rotation_euler[1] = -0.32 * progress

def getup_pose(frame):
    progress = min(1.0, max(0.0, (frame - 1) / 24.0))
    remain = 1.0 - progress
    arm.pose.bones["Root"].rotation_euler[1] = remain * 1.22
    arm.pose.bones["Root"].location[2] = -remain * 0.22
    arm.pose.bones["Body"].rotation_euler[0] = -0.24 * remain
    arm.pose.bones["Head"].rotation_euler[0] = 0.48 * remain
    for _, _, _, _, upper_name, lower_name, *_ in leg_meta:
        arm.pose.bones[upper_name].rotation_euler[0] = 0.55 * remain
        arm.pose.bones[lower_name].rotation_euler[0] = -0.65 * remain

animate("Idle", [1, 16, 31], idle_pose)
animate("Walk", [1, 7, 13, 19, 25], lambda f: gait_pose(f, False))
animate("Run", [1, 5, 9, 13, 17], lambda f: gait_pose(f, True))
animate("Ride", [1, 8, 16, 24], ride_pose)
animate("Fall", [1, 6, 12, 18], fall_pose)
animate("GetUp", [1, 7, 13, 19, 25], getup_pose)

# Leave a useful neutral rig pose and export all named actions as independent FBX takes.
bpy.context.scene.frame_set(1)
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
for obj in bpy.context.scene.objects:
    if obj.type == "MESH":
        obj.select_set(True)
bpy.context.view_layer.objects.active = arm

bpy.ops.export_scene.fbx(
    filepath=OUTPUT,
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    global_scale=1.0,
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    use_space_transform=True,
    bake_space_transform=False,
    add_leaf_bones=False,
    use_armature_deform_only=True,
    mesh_smooth_type="FACE",
    use_mesh_modifiers=True,
    path_mode="AUTO",
    embed_textures=False,
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
)
if not os.path.isfile(OUTPUT) or os.path.getsize(OUTPUT) < 50000:
    raise RuntimeError("FBX export is missing or unexpectedly small: " + OUTPUT)
print("DIVA_RIG_EXPORT_OK")
print("output=" + OUTPUT)
print("bytes=" + str(os.path.getsize(OUTPUT)))
print("bones=" + str(len(bone_defs)))
print("mesh_parts=" + str(sum(1 for ob in bpy.data.objects if ob.type == "MESH")))
print("actions=Idle,Walk,Run,Ride,Fall,GetUp")
print("visual_revision=2")
