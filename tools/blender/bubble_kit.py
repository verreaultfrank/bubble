"""Rebuilds the rubber Bubble (Ticket #51): its palette atlas, the Bubble mesh and the meshes of its pop and split effects.

Run headless from the repo root:
    blender -b --factory-startup -P tools/blender/bubble_kit.py -- [--out Assets/Art]

Writes:
    Assets/Art/Grass/Bubbles/Bubble_Rubber_Palette.png  the rubber Bubble palette atlas (8 x 8 swatches)
    Assets/Art/Grass/Bubbles/Models/Bubble_Rubber.fbx   the Bubble: a unit-diameter ball, centred on its origin
    Assets/Art/Grass/Bubbles/Models/Vfx_*.fbx           the effect particles: rubber shards, the burst ring, split puffs

The Bubble is the Grass (baseline) Bubble of docs/design/bubbles.md: a glossy rubber ball. Every size uses the same
mesh, scaled to its diameter by the Bubble view, so the ball has its origin at its centre, not on z = 0.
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
from mathutils import Matrix

# --- Palette -------------------------------------------------------------------------------
# sRGB 0-255. Index = row * 8 + column, row 0 at the bottom of the image (UV v = 0).
# Add a colour by filling a free slot; never move one, or every mesh's colours shift.
GRID = 8
SWATCH_PX = 8
PALETTE = {
    # row 0: the ball
    # Magenta: far from the Grass greens, the soil and the sky, and apart from the reds of the player's cap and the
    # mushrooms, so from above a Bubble is never mistaken for the player or a prop.
    "rubber": (232, 50, 150),
    "rubber_stripe": (255, 206, 58),  # the toy-ball stripe round the middle
    "rubber_inside": (150, 26, 100),   # the inside of a shard
    "puff": (255, 250, 240),          # split puffs
    "ring": (255, 236, 214),          # the burst ring
}
NAMES = list(PALETTE.keys())

# The Bubble mesh: segments round, rings pole to pole. 24 x 16 is round at size 4 from the gameplay camera.
BALL_SEGMENTS = 24
BALL_RINGS = 16
# Half the stripe's height, as a share of the ball's radius (faces whose centre is within it are striped).
STRIPE_HALF_HEIGHT = 0.16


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


# --- Mesh helpers ----------------------------------------------------------------------------
def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for mesh in list(bpy.data.meshes):
        bpy.data.meshes.remove(mesh)


def finish(obj, name, colour_of_face, location=(0, 0, 0), rotation=(0, 0, 0), scale=(1, 1, 1)):
    """Bakes the transform into the mesh, paints each face's UVs with the swatch colour_of_face(face) names, smooths it."""
    obj.location = location
    obj.rotation_euler = [math.radians(a) for a in rotation]
    obj.scale = scale
    bpy.context.view_layer.update()
    obj.data.transform(obj.matrix_world)
    obj.matrix_world = Matrix.Identity(4)
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uvs = mesh.uv_layers.active.data
    for poly in mesh.polygons:
        u, v = swatch_uv(colour_of_face(poly))
        for loop_index in poly.loop_indices:
            uvs[loop_index].uv = (u, v)
        poly.use_smooth = True
    obj.name = name
    mesh.name = name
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
    print(f"[bubble_kit] {os.path.basename(path)}: {triangles} tris")


# --- Pieces (Blender Z up = Unity Y up) ------------------------------------------------------
def build_bubble():
    """The rubber ball: unit diameter, centred, with a yellow stripe round its middle (it stays upright in play)."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=BALL_SEGMENTS, ring_count=BALL_RINGS, radius=0.5)
    limit = 0.5 * STRIPE_HALF_HEIGHT

    def colour(poly):
        return "rubber_stripe" if abs(poly.center.z) < limit else "rubber"

    return finish(bpy.context.active_object, "Bubble_Rubber", colour)


def build_shard(name, outside):
    """A chunky curved chip of rubber, about 1 unit across: the outside is the ball's colour, the inside darker."""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.5)

    def colour(poly):
        return outside if poly.center.z > 0 else "rubber_inside"

    return finish(bpy.context.active_object, name, colour, scale=(1.0, 0.8, 0.42))


def build_puff():
    """A split puff: a soft white ball, unit diameter."""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.5)
    return finish(bpy.context.active_object, "Vfx_Puff", lambda poly: "puff")


def build_ring():
    """The burst ring: unit diameter, a thick tube, round the Unity Z axis so a view-aligned particle shows it face on."""
    bpy.ops.mesh.primitive_torus_add(major_segments=24, minor_segments=6, major_radius=0.44, minor_radius=0.06)
    return finish(bpy.context.active_object, "Vfx_Ring", lambda poly: "ring", rotation=(90, 0, 0))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out = argv[argv.index("--out") + 1] if "--out" in argv else os.path.join(os.getcwd(), "Assets", "Art")
    folder = os.path.join(out, "Grass", "Bubbles")

    write_palette_png(os.path.join(folder, "Bubble_Rubber_Palette.png"))
    print("[bubble_kit] Bubble_Rubber_Palette.png written")

    builders = [
        build_bubble,
        lambda: build_shard("Vfx_ShardRed", "rubber"),
        lambda: build_shard("Vfx_ShardStripe", "rubber_stripe"),
        build_puff,
        build_ring,
    ]
    for build in builders:
        clear_scene()
        obj = build()
        export(obj, os.path.join(folder, "Models", obj.name + ".fbx"))


if __name__ == "__main__":
    main()
