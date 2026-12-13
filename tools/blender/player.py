"""Rebuilds the player (Ticket #50): the default Skin's palette, the mesh, its skeleton and the idle, run and fire clips.

Run headless from the repo root:
    blender -b --factory-startup -P tools/blender/player.py -- [--out Assets/Art]

Writes:
    Assets/Art/Characters/Player/Player.fbx                         mesh, skeleton and clips (Idle, Run, Fire)
    Assets/Art/Characters/Player/Skins/Player_Default_Palette.png   the default Skin's palette atlas (8 x 8 swatches)

The skeleton uses Mixamo's bone names and hierarchy (mixamorig:Hips, ...), in Mixamo's T pose, so every Skin shares it and
Mixamo clips can drive it on a Unity Generic rig (docs/art-style.md). The clips here are keyframed by this script.
Each body part is skinned rigidly to one bone (one influence per vertex): chunky parts overlap at the joints, so no joint
tears and no auto-weighting is needed.

A Skin is a colour, mesh or accessory swap on this skeleton. A colour Skin is another palette with the same slots
(SKIN_SLOTS): the mesh's UVs point at slots, never at colours. No .blend is saved: this script is the source.
"""

import math
import os
import struct
import sys
import zlib

import bpy
from mathutils import Matrix, Quaternion, Vector

# --- Palette -------------------------------------------------------------------------------------
# A Skin palette: slot name -> sRGB 0-255. Index = row * 8 + column, row 0 at the bottom of the image (UV v = 0).
# The slot order is the contract every Skin palette keeps; never move a slot, only fill free ones.
GRID = 8
SWATCH_PX = 8
SKIN_SLOTS = [
    # row 0: body
    "skin", "skin_shade", "cheek", "eye", "eye_light", "mouth", "_0_6", "_0_7",
    # row 1: clothes
    "cap", "cap_brim", "shirt", "shirt_trim", "shorts", "sock", "shoe", "sole",
]
DEFAULT_SKIN = {
    "skin": (255, 206, 160),
    "skin_shade": (240, 178, 134),
    "cheek": (255, 150, 150),
    "eye": (52, 40, 66),
    "eye_light": (255, 255, 255),
    "mouth": (186, 70, 84),
    "cap": (238, 64, 72),
    "cap_brim": (196, 40, 58),
    "shirt": (255, 196, 44),
    "shirt_trim": (255, 240, 200),
    "shorts": (56, 128, 232),
    "sock": (255, 250, 240),
    "shoe": (238, 64, 72),
    "sole": (255, 244, 230),
}


def swatch_uv(slot):
    index = SKIN_SLOTS.index(slot)
    column, row = index % GRID, index // GRID
    return ((column + 0.5) / GRID, (row + 0.5) / GRID)


def write_palette_png(path, colours):
    size = GRID * SWATCH_PX
    rows = []
    for y in range(size):  # PNG rows run top to bottom; palette row 0 is the bottom one.
        palette_row = (size - 1 - y) // SWATCH_PX
        line = bytearray([0])  # filter type: none
        for x in range(size):
            index = palette_row * GRID + x // SWATCH_PX
            slot = SKIN_SLOTS[index] if index < len(SKIN_SLOTS) else None
            line += bytes(colours.get(slot, (255, 0, 255)))
        rows.append(bytes(line))

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(b"".join(rows), 9))
    png += chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)


# --- Skeleton (Blender Z up, the player faces -Y, so their left is +X) ---------------------------
# 2 m tall to match PlayerCapsule (feet at 0, capsule line 0.4 to 1.6, radius 0.4).
# (bone, parent, head, tail). Mixamo names; the T pose is Mixamo's rest pose.
P = "mixamorig:"
HIP_Z, SHOULDER_Z = 0.80, 1.22


def _side(x, sign):
    return x * sign


def skeleton():
    bones = [
        ("Hips", None, (0, 0, HIP_Z), (0, 0, 0.92)),
        ("Spine", "Hips", (0, 0, 0.92), (0, 0, 1.02)),
        ("Spine1", "Spine", (0, 0, 1.02), (0, 0, 1.12)),
        ("Spine2", "Spine1", (0, 0, 1.12), (0, 0, 1.24)),
        ("Neck", "Spine2", (0, 0, 1.24), (0, 0, 1.32)),
        ("Head", "Neck", (0, 0, 1.32), (0, 0, 1.80)),
        ("HeadTop_End", "Head", (0, 0, 1.80), (0, 0, 2.02)),
    ]
    for side, sign in (("Left", 1), ("Right", -1)):
        bones += [
            (f"{side}Shoulder", "Spine2", (0.08 * sign, 0, SHOULDER_Z), (0.30 * sign, 0, SHOULDER_Z)),
            (f"{side}Arm", f"{side}Shoulder", (0.30 * sign, 0, SHOULDER_Z), (0.56 * sign, 0, SHOULDER_Z)),
            (f"{side}ForeArm", f"{side}Arm", (0.56 * sign, 0, SHOULDER_Z), (0.78 * sign, 0, SHOULDER_Z)),
            (f"{side}Hand", f"{side}ForeArm", (0.78 * sign, 0, SHOULDER_Z), (0.94 * sign, 0, SHOULDER_Z)),
            (f"{side}UpLeg", "Hips", (0.17 * sign, 0, 0.76), (0.17 * sign, 0, 0.46)),
            (f"{side}Leg", f"{side}UpLeg", (0.17 * sign, 0, 0.46), (0.17 * sign, 0, 0.17)),
            (f"{side}Foot", f"{side}Leg", (0.17 * sign, 0, 0.17), (0.17 * sign, -0.14, 0.06)),
            (f"{side}ToeBase", f"{side}Foot", (0.17 * sign, -0.14, 0.06), (0.17 * sign, -0.28, 0.06)),
        ]
    return bones


def build_armature():
    data = bpy.data.armatures.new("Player_Rig")
    rig = bpy.data.objects.new("Player_Rig", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, parent, head, tail in skeleton():
        bone = data.edit_bones.new(P + name)
        bone.head, bone.tail = Vector(head), Vector(tail)
        bone.roll = 0.0
        if parent:
            bone.parent = data.edit_bones[P + parent]
            bone.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


# --- Mesh: chunky parts, each skinned to one bone --------------------------------------------------
def finish_part(obj, slot, bone, location=(0, 0, 0), rotation=(0, 0, 0), scale=(1, 1, 1)):
    """Bakes the part's transform into its mesh, paints every UV with one slot and skins it to one bone."""
    obj.location = location
    obj.rotation_euler = [math.radians(a) for a in rotation]
    obj.scale = scale
    bpy.context.view_layer.update()
    obj.data.transform(obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    u, v = swatch_uv(slot)
    for loop_uv in mesh.uv_layers.active.data:
        loop_uv.uv = (u, v)
    for poly in mesh.polygons:
        poly.use_smooth = True
    group = obj.vertex_groups.new(name=P + bone)
    group.add([v.index for v in mesh.vertices], 1.0, "REPLACE")
    return obj


def sphere(slot, bone, radius=1.0, segments=16, rings=10, **kw):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius)
    return finish_part(bpy.context.active_object, slot, bone, **kw)


def rounded_box(slot, bone, size, bevel, segments=3, **kw):
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    obj = bpy.context.active_object
    obj.scale = size
    bpy.ops.object.transform_apply(scale=True)
    modifier = obj.modifiers.new("Bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = segments
    modifier.limit_method = "NONE"
    bpy.ops.object.modifier_apply(modifier="Bevel")
    return finish_part(obj, slot, bone, **kw)


def build_body():
    parts = [
        # Torso: a round shirt over round shorts.
        sphere("shorts", "Hips", location=(0, 0, 0.80), scale=(0.33, 0.27, 0.19)),
        sphere("shirt", "Spine1", location=(0, 0, 1.06), scale=(0.35, 0.28, 0.30)),
        sphere("shirt_trim", "Spine2", segments=14, rings=6, location=(0, 0, 1.30), scale=(0.15, 0.13, 0.05)),
        # Head: big and round, with a cap.
        sphere("skin", "Head", radius=0.40, segments=20, rings=14, location=(0, 0, 1.58)),
        sphere("skin", "Head", radius=0.055, segments=10, rings=6, location=(0, -0.40, 1.52)),  # nose
        sphere("mouth", "Head", segments=10, rings=6, location=(0, -0.365, 1.42), scale=(0.07, 0.03, 0.03)),
        sphere("cap", "Head", radius=0.42, segments=20, rings=12, location=(0, 0.01, 1.74), scale=(1, 1, 0.74)),
        sphere("cap_brim", "Head", segments=16, rings=8, location=(0, -0.33, 1.70), rotation=(-8, 0, 0),
               scale=(0.30, 0.22, 0.04)),
        sphere("cap_brim", "Head", radius=0.05, segments=8, rings=6, location=(0, 0.01, 2.05)),  # button
    ]
    for side, sign in (("Left", 1), ("Right", -1)):
        x = lambda v: v * sign  # noqa: E731
        parts += [
            # Face
            sphere("eye", "Head", segments=10, rings=8, location=(x(0.135), -0.355, 1.57), rotation=(0, 0, x(-20)),
                   scale=(0.055, 0.035, 0.085)),
            sphere("eye_light", "Head", radius=0.02, segments=8, rings=6, location=(x(0.12), -0.385, 1.60)),
            sphere("cheek", "Head", segments=10, rings=6, location=(x(0.25), -0.30, 1.47), rotation=(0, 0, x(-38)),
                   scale=(0.07, 0.025, 0.045)),
            sphere("skin", "Head", radius=0.07, segments=10, rings=6, location=(x(0.39), 0, 1.56),
                   scale=(0.6, 1, 1)),  # ear
            # Arms: puffy sleeve, forearm, mitten hand.
            sphere("shirt", f"{side}Arm", segments=12, rings=8, location=(x(0.42), 0, SHOULDER_Z),
                   scale=(0.17, 0.12, 0.12)),
            sphere("skin", f"{side}ForeArm", segments=12, rings=8, location=(x(0.68), 0, SHOULDER_Z),
                   scale=(0.14, 0.075, 0.075)),
            sphere("skin", f"{side}Hand", radius=0.105, segments=12, rings=8, location=(x(0.86), 0, SHOULDER_Z)),
            sphere("skin", f"{side}Hand", radius=0.045, segments=8, rings=6, location=(x(0.82), -0.08, SHOULDER_Z + 0.03)),
            # Legs: short shorts leg, sock, big shoe.
            sphere("shorts", f"{side}UpLeg", segments=12, rings=8, location=(x(0.17), 0, 0.62), scale=(0.13, 0.13, 0.16)),
            sphere("skin", f"{side}Leg", segments=12, rings=8, location=(x(0.17), 0, 0.38), scale=(0.075, 0.075, 0.14)),
            sphere("sock", f"{side}Leg", segments=12, rings=6, location=(x(0.17), 0, 0.22), scale=(0.09, 0.09, 0.06)),
            rounded_box("shoe", f"{side}Foot", (0.24, 0.40, 0.17), 0.08, location=(x(0.17), -0.07, 0.10)),
            rounded_box("sole", f"{side}Foot", (0.25, 0.41, 0.05), 0.02, segments=2, location=(x(0.17), -0.07, 0.025)),
        ]

    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    body = bpy.context.active_object
    body.name = body.data.name = "Player_Body"
    return body


# --- Clips ---------------------------------------------------------------------------------------
# Each pose gives every animated bone an absolute delta rotation in armature space (D), applied over the bone's rest
# orientation, so a pose reads as "the left arm points 75 degrees down and 30 degrees forward" whatever its parents do.
# A pose bone's local rotation is then R_rest^-1 . D_parent^-1 . D . R_rest. Hips also take an offset in metres.
FPS = 30
ARM_DOWN = 75.0  # degrees below the T pose for a relaxed arm


def rx(deg):
    return Quaternion((1, 0, 0), math.radians(deg))


def ry(deg):
    return Quaternion((0, 1, 0), math.radians(deg))


def rz(deg):
    return Quaternion((0, 0, 1), math.radians(deg))


def arm_pose(pose, side, down, swing, bend, spread=0.0):
    """Sets one arm. down: degrees below the T pose (negative raises it); swing: forward (+) or back (-);
    bend: elbow flex forward; spread: degrees the arm opens out to the side."""
    sign = 1 if side == "Left" else -1
    lower = ry(sign * (down - spread))
    pose[f"{side}Arm"] = rx(-swing) @ lower
    pose[f"{side}ForeArm"] = rx(-(swing + bend)) @ lower
    pose[f"{side}Hand"] = pose[f"{side}ForeArm"]


def leg_pose(pose, side, swing, knee, toe=0.0):
    """swing: thigh forward (+) or back (-); knee: shin bend back from the thigh; toe: foot pitch up (+)."""
    pose[f"{side}UpLeg"] = rx(-swing)
    pose[f"{side}Leg"] = rx(-swing + knee)
    pose[f"{side}Foot"] = rx(-swing + knee - toe - knee * 0.6)


def spine_pose(pose, lean, twist=0.0, head=0.0, hips_twist=0.0):
    """lean: torso forward (+); twist: torso turn about the up axis; head: nod down (+), relative to the torso."""
    hips = rz(hips_twist)
    pose["Hips"] = hips
    pose["Spine"] = rz(twist * 0.5) @ rx(lean * 0.4) @ hips
    pose["Spine1"] = rz(twist) @ rx(lean * 0.8) @ hips
    pose["Spine2"] = rz(twist) @ rx(lean) @ hips
    pose["Neck"] = pose["Spine2"]
    pose["Head"] = rx(lean + head) @ rz(twist * 0.5) @ hips


def idle(t):
    """Two seconds of breathing and a small sway."""
    p = 2 * math.pi * t / 2.0
    pose = {}
    spine_pose(pose, lean=1.5 * math.sin(p), head=-2.0 * math.sin(p) + 1.0, twist=2.0 * math.sin(p * 0.5))
    for side, sign in (("Left", 1), ("Right", -1)):
        arm_pose(pose, side, ARM_DOWN - 2.0 * math.sin(p), 3.0 * math.sin(p + sign * 0.5), 12.0)
        leg_pose(pose, side, 0.0, 0.0)
    return pose, Vector((0, 0, -0.012 * (1 - math.cos(p)) / 2))


def run(t):
    """Two steps in 0.6 s: legs and arms swing in opposition, the body leans in and bounces at each passing."""
    p = 2 * math.pi * t / 0.6
    pose = {}
    spine_pose(pose, lean=12.0, head=-8.0, twist=-8.0 * math.sin(p), hips_twist=6.0 * math.sin(p))
    for side, phase in (("Left", 0.0), ("Right", math.pi)):
        s = math.sin(p + phase)
        c = math.cos(p + phase)
        leg_pose(pose, side, swing=38.0 * s, knee=25.0 + 45.0 * max(0.0, -c) + 15.0 * max(0.0, s), toe=10.0 * s)
        arm_pose(pose, side, ARM_DOWN - 10.0, swing=-40.0 * s, bend=70.0, spread=8.0)
    return pose, Vector((0, 0, 0.045 * math.cos(2 * p) - 0.02))


def smooth(edge0, edge1, x):
    x = min(1.0, max(0.0, (x - edge0) / (edge1 - edge0)))
    return x * x * (3 - 2 * x)


def fire(t):
    """0.5 s: a quick squash, the right fist punches straight up to fire the Rope (it flies up from the player), the left
    fist pumps down, a short hold, then back to idle."""
    u = t / 0.5
    up = smooth(0.0, 0.22, u) * (1.0 - smooth(0.55, 1.0, u))
    squash = math.sin(math.pi * smooth(0.0, 0.18, u)) * (1.0 - up)
    pose = {}
    spine_pose(pose, lean=-5.0 * up + 6.0 * squash, head=1.0 - 16.0 * up, twist=6.0 * up)
    # An arm pointing up tilts forward with a negative swing.
    arm_pose(pose, "Right", down=ARM_DOWN + (-66.0 - ARM_DOWN) * up, swing=-14.0 * up, bend=12.0 * (1.0 - up))
    arm_pose(pose, "Left", down=ARM_DOWN + 5.0 * up, swing=22.0 * up, bend=12.0 + 70.0 * up)
    for side in ("Left", "Right"):
        leg_pose(pose, side, 0.0, 14.0 * squash)
    return pose, Vector((0, 0, -0.05 * squash + 0.03 * up))


CLIPS = [("Idle", idle, 2.0), ("Run", run, 0.6), ("Fire", fire, 0.5)]


def bake_clip(rig, name, pose_at, seconds):
    rest = {b.name[len(P):]: b.matrix_local.to_quaternion() for b in rig.data.bones}
    parents = {b.name[len(P):]: (b.parent.name[len(P):] if b.parent else None) for b in rig.data.bones}
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = action
    frames = int(round(seconds * FPS))
    for pose_bone in rig.pose.bones:
        pose_bone.rotation_mode = "QUATERNION"

    def delta(bone, pose):
        while bone is not None and bone not in pose:
            bone = parents[bone]
        return pose[bone] if bone is not None else Quaternion()

    for frame in range(frames + 1):
        # The last frame repeats the first, so looping clips close seamlessly.
        pose, hips_offset = pose_at((frame % frames) / FPS if name != "Fire" else frame / FPS)
        for pose_bone in rig.pose.bones:
            bone = pose_bone.name[len(P):]
            r = rest[bone]
            local = r.inverted() @ delta(parents[bone], pose).inverted() @ delta(bone, pose) @ r
            pose_bone.rotation_quaternion = local
            pose_bone.keyframe_insert("rotation_quaternion", frame=frame)
            if bone == "Hips":
                pose_bone.location = r.inverted() @ hips_offset
                pose_bone.keyframe_insert("location", frame=frame)
    action.frame_range = (0, frames)
    print(f"[player] clip {name}: {frames} frames at {FPS} fps")
    return action


def export(rig, body, path):
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = rig
    os.makedirs(os.path.dirname(path), exist_ok=True)
    # Armature: never bake_space_transform (research #2). Unity's importer bakes the axis conversion instead.
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        use_armature_deform_only=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="STRIP",
        embed_textures=False,
    )
    triangles = sum(len(p.vertices) - 2 for p in body.data.polygons)
    print(f"[player] {os.path.basename(path)}: {triangles} tris, {len(rig.data.bones)} bones")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = argv[argv.index("--out") + 1] if "--out" in argv else os.path.join(os.getcwd(), "Assets", "Art")
    folder = os.path.join(out, "Characters", "Player")

    write_palette_png(os.path.join(folder, "Skins", "Player_Default_Palette.png"), DEFAULT_SKIN)
    print("[player] Player_Default_Palette.png written")

    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    scene = bpy.context.scene
    scene.render.fps = FPS

    rig = build_armature()
    body = build_body()
    body.parent = rig
    modifier = body.modifiers.new("Armature", "ARMATURE")
    modifier.object = rig

    actions = [bake_clip(rig, name, pose_at, seconds) for name, pose_at, seconds in CLIPS]
    # Built facing -Y; Unity's importer (bakeAxisConversion) would map that to -Z. Turned to face +Y, the player faces
    # +Z in Unity, the forward PlayerView turns along. Object level only: the clips stay in the rig's own space.
    rig.rotation_euler = (0.0, 0.0, math.pi)
    rig.animation_data.action = actions[0]
    scene.frame_start, scene.frame_end = 0, int(round(CLIPS[0][2] * FPS))
    export(rig, body, os.path.join(folder, "Player.fbx"))


if __name__ == "__main__":
    main()
