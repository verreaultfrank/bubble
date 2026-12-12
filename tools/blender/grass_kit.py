"""Rebuilds the Grass art kit (Ticket #49): the palette atlas and every kit mesh.

Run headless from the repo root:
    blender -b --factory-startup -P tools/blender/grass_kit.py -- [--out Assets/Art]

Writes:
    Assets/Art/Grass/Grass_Palette.png        the Grass palette atlas (8 x 8 swatches)
    Assets/Art/Grass/Models/Grass_*.fbx       ground, Relief and props
    Assets/Art/Reference/Models/Ref_*.fbx     reference-scene helpers (stand-in player)

Colour comes only from the palette: every vertex UV sits in the centre of one swatch.
Meshes are smooth-shaded so the inverted-hull outline (Bubbling/Toon) does not split at edges.
No .blend is saved: this script is the source.
"""

import math
import os
import struct
import sys
import zlib

import bpy
from mathutils import Matrix, Vector

# --- Palette -------------------------------------------------------------------------------
# sRGB 0-255. Index = row * 8 + column, row 0 at the bottom of the image (UV v = 0).
GRID = 8
SWATCH_PX = 8
PALETTE = {
    # row 0: ground and foliage
    "grass_light": (140, 214, 92),
    "grass_mid": (96, 186, 72),
    "grass_dark": (62, 140, 56),
    "leaf": (78, 176, 84),
    "leaf_dark": (52, 132, 70),
    "stem": (104, 170, 70),
    "trunk": (150, 98, 60),
    "trunk_dark": (112, 70, 46),
    # row 1: blocking Relief (rock)
    "rock_light": (214, 176, 140),
    "rock_mid": (176, 136, 112),
    "rock_dark": (128, 96, 86),
    "rock_cap": (232, 204, 168),
    "_r1_4": (0, 0, 0),
    "_r1_5": (0, 0, 0),
    "_r1_6": (0, 0, 0),
    "_r1_7": (0, 0, 0),
    # row 2: flowers and mushrooms
    "petal_pink": (255, 138, 178),
    "petal_yellow": (255, 214, 64),
    "petal_white": (255, 250, 238),
    "petal_purple": (180, 128, 242),
    "flower_heart": (255, 184, 48),
    "cap_red": (242, 78, 76),
    "cap_spot": (255, 246, 232),
    "mushroom_stem": (250, 232, 200),
    # row 3: reference helpers
    "ref_grey": (200, 200, 212),
    "ref_dark": (90, 90, 110),
}
NAMES = list(PALETTE.keys())


def swatch_uv(name):
    index = NAMES.index(name)
    column, row = index % GRID, index // GRID
    return ((column + 0.5) / GRID, (row + 0.5) / GRID)


def write_palette_png(path):
    size = GRID * SWATCH_PX
    rows = []
    for y in range(size):  # PNG rows run top to bottom; palette row 0 is the bottom one.
        palette_row = (size - 1 - y) // SWATCH_PX
        line = bytearray([0])  # filter type: none
        for x in range(size):
            index = palette_row * GRID + x // SWATCH_PX
            rgb = PALETTE[NAMES[index]] if index < len(NAMES) else (255, 0, 255)
            line += bytes(rgb)
        rows.append(bytes(line))
    raw = b"".join(rows)

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9))
    png += chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)


# --- Mesh helpers --------------------------------------------------------------------------
def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)


def finish_part(obj, colour, location=(0, 0, 0), rotation=(0, 0, 0), scale=(1, 1, 1)):
    """Bakes the part's transform into its mesh and paints every UV with one swatch."""
    obj.location = location
    obj.rotation_euler = [math.radians(a) for a in rotation]
    obj.scale = scale
    bpy.context.view_layer.update()
    obj.data.transform(obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    u, v = swatch_uv(colour)
    for loop_uv in mesh.uv_layers.active.data:
        loop_uv.uv = (u, v)
    for poly in mesh.polygons:
        poly.use_smooth = True
    return obj


def sphere(colour, radius=1.0, segments=16, rings=10, **kw):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius)
    return finish_part(bpy.context.active_object, colour, **kw)


def ico(colour, radius=1.0, subdivisions=3, **kw):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=radius)
    return finish_part(bpy.context.active_object, colour, **kw)


def cylinder(colour, radius, depth, vertices=12, **kw):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth)
    return finish_part(bpy.context.active_object, colour, **kw)


def rounded_box(colour, size, bevel, segments=3, **kw):
    """A box with rounded edges: chunky, and smooth enough for the hull outline."""
    bpy.ops.mesh.primitive_cube_add(size=1.0)
    obj = bpy.context.active_object
    obj.scale = size
    bpy.ops.object.transform_apply(scale=True)
    modifier = obj.modifiers.new("Bevel", "BEVEL")
    modifier.width = bevel
    modifier.segments = segments
    modifier.limit_method = "NONE"
    bpy.ops.object.modifier_apply(modifier="Bevel")
    return finish_part(obj, colour, **kw)


def join(name, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    obj.data.name = name
    bpy.ops.object.shade_smooth()
    return obj


def export(obj, path):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    os.makedirs(os.path.dirname(path), exist_ok=True)
    # Static meshes only: bake_space_transform is safe here (never use it with armatures).
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="STRIP",
        embed_textures=False,
    )
    triangles = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print(f"[grass_kit] {os.path.basename(path)}: {triangles} tris")


# --- Kit pieces (Blender Z up; each piece stands on z = 0) -----------------------------------
def build_reference_planet():
    """A plain grass Planet for the reference scene. Level Planets are baked from Relief data."""
    return join("Grass_ReferencePlanet", [ico("grass_mid", radius=10.0, subdivisions=5)])


def build_relief_hill():
    """Decorative Relief: a soft mound a shade lighter than the ground. Sunk so it grows out of the ground."""
    mound = sphere("grass_light", radius=1.0, segments=28, rings=14, location=(0, 0, -0.35), scale=(2.6, 2.6, 1.25))
    return join("Grass_ReliefHill", [mound])


def build_relief_ridge():
    """Blocking Relief: a chunky rock wall. Rock colours, strata bands and a heavy outline (material)."""
    parts = [
        rounded_box("rock_mid", (2.4, 1.3, 1.9), 0.32, location=(-1.4, 0, 0.75), rotation=(0, 0, 6)),
        rounded_box("rock_light", (2.2, 1.2, 2.3), 0.32, location=(0.6, 0.05, 0.95), rotation=(0, 0, -4)),
        rounded_box("rock_mid", (1.8, 1.15, 1.6), 0.3, location=(2.3, -0.05, 0.6), rotation=(0, 0, 8)),
        rounded_box("rock_cap", (1.5, 0.9, 0.5), 0.2, location=(0.5, 0.05, 2.15), rotation=(0, 0, -4)),
    ]
    return join("Grass_ReliefRidge", parts)


def build_flower(name, petal):
    parts = [cylinder("stem", 0.06, 0.7, vertices=8, location=(0, 0, 0.35))]
    for i in range(5):
        angle = i * 2 * math.pi / 5
        parts.append(sphere(petal, radius=1.0, segments=8, rings=5,
                            location=(math.cos(angle) * 0.2, math.sin(angle) * 0.2, 0.74),
                            rotation=(0, 0, math.degrees(angle)), scale=(0.2, 0.12, 0.06)))
    parts.append(sphere("flower_heart", radius=0.12, segments=10, rings=6, location=(0, 0, 0.78), scale=(1, 1, 0.7)))
    parts.append(sphere("leaf", radius=1.0, segments=10, rings=6, location=(0.14, 0, 0.25),
                        rotation=(0, -30, 0), scale=(0.16, 0.07, 0.03)))
    return join(name, parts)


def build_bush():
    parts = [
        sphere("leaf", radius=0.75, location=(0, 0, 0.5)),
        sphere("leaf", radius=0.55, location=(0.7, 0.15, 0.35)),
        sphere("leaf_dark", radius=0.5, location=(-0.65, -0.1, 0.3)),
        sphere("leaf", radius=0.45, location=(0.1, 0.45, 0.85)),
    ]
    return join("Grass_Bush", parts)


def build_tree():
    parts = [
        cylinder("trunk", 0.22, 1.6, vertices=10, location=(0, 0, 0.8)),
        sphere("leaf", radius=1.05, location=(0, 0, 2.15)),
        sphere("leaf", radius=0.75, location=(0.7, 0.2, 1.8)),
        sphere("leaf_dark", radius=0.7, location=(-0.6, -0.3, 1.75)),
        sphere("leaf", radius=0.6, location=(0.1, -0.2, 2.9)),
    ]
    return join("Grass_Tree", parts)


def build_mushroom():
    parts = [
        cylinder("mushroom_stem", 0.16, 0.55, vertices=12, location=(0, 0, 0.27)),
        sphere("cap_red", radius=0.45, segments=20, rings=10, location=(0, 0, 0.55), scale=(1, 1, 0.62)),
    ]
    for i, (angle, height) in enumerate([(20, 0.18), (140, 0.2), (250, 0.16), (320, 0.08)]):
        a = math.radians(angle)
        r = 0.27 if i < 3 else 0.12
        parts.append(sphere("cap_spot", radius=0.08, segments=10, rings=6,
                            location=(math.cos(a) * r, math.sin(a) * r, 0.62 + height), scale=(1, 1, 0.5)))
    return join("Grass_Mushroom", parts)


def build_reference_player():
    """Stand-in for the player's size (about 1 unit tall) until the real character (#50) exists."""
    body = sphere("ref_grey", radius=1.0, location=(0, 0, 0.42), scale=(0.3, 0.3, 0.42))
    head = sphere("ref_grey", radius=0.24, location=(0, 0, 0.95))
    nose = sphere("ref_dark", radius=0.08, location=(0, -0.24, 0.97))  # faces -Y in Blender, +Z (forward) in Unity
    return join("Ref_Player", [body, head, nose])


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = argv[argv.index("--out") + 1] if "--out" in argv else os.path.join(os.getcwd(), "Assets", "Art")
    grass = os.path.join(out, "Grass")
    reference = os.path.join(out, "Reference")

    write_palette_png(os.path.join(grass, "Grass_Palette.png"))
    print("[grass_kit] Grass_Palette.png written")

    builders = [
        (build_reference_planet, grass),
        (build_relief_hill, grass),
        (build_relief_ridge, grass),
        (lambda: build_flower("Grass_FlowerPink", "petal_pink"), grass),
        (lambda: build_flower("Grass_FlowerYellow", "petal_yellow"), grass),
        (build_bush, grass),
        (build_tree, grass),
        (build_mushroom, grass),
        (build_reference_player, reference),
    ]
    for build, folder in builders:
        clear_scene()
        obj = build()
        export(obj, os.path.join(folder, "Models", obj.name + ".fbx"))


if __name__ == "__main__":
    main()
