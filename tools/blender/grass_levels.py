"""Builds each Grass Level's dressing mesh (Ticket #52): every Grass kit prop of the Level's layout, joined into one mesh.

Run headless from the repo root (Bubbling > Art > Dress Grass Levels runs it for you):
    blender -b --factory-startup -P tools/blender/grass_levels.py -- [--layout tools/blender/grass_levels.json] [--out Assets/Art]

Reads tools/blender/grass_levels.json, which GrassLevelDresser (Assets/Art/Editor/) writes: for each Level, every prop's
kit mesh name and its 4 x 4 matrix (row-major, Unity axes) from the kit mesh into the Planet's unit-diameter space. The
Level scene's Planet scales that space by twice its radius (PlanetView), so the dressing is one renderer on the Planet.

Writes:
    Assets/Art/Grass/Models/Levels/Grass<n>_Dressing.fbx

The props are rebuilt by grass_kit.py's own builders, so a Level's dressing always matches the kit.
"""

import json
import os
import sys

import bpy
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import grass_kit  # noqa: E402  (needs the path above)

BUILDERS = {
    "Grass_FlowerPink": lambda: grass_kit.build_flower("Grass_FlowerPink", "petal_pink"),
    "Grass_FlowerYellow": lambda: grass_kit.build_flower("Grass_FlowerYellow", "petal_yellow"),
    "Grass_Bush": grass_kit.build_bush,
    "Grass_Mushroom": grass_kit.build_mushroom,
    "Grass_Tree": grass_kit.build_tree,
}

# Unity axes from Blender axes, as the FBX export (axis_up Y, axis_forward -Z) and Unity's import give them:
# Unity (x, y, z) = (-x, z, -y) of Blender. Its inverse is its transpose.
BLENDER_TO_UNITY = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
UNITY_TO_BLENDER = BLENDER_TO_UNITY.transposed()


def kit_meshes(names):
    """One Blender mesh per kit prop the layout uses, built once and kept apart from the scene."""
    # grass_kit.clear_scene removes every mesh, so build all props first, then drop their objects and keep the meshes.
    grass_kit.clear_scene()
    meshes = {}
    for name in sorted(names):
        obj = BUILDERS[name]()
        meshes[name] = obj.data
        meshes[name].name = name + "_Kit"
        meshes[name].use_fake_user = True
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    return meshes


def build_level(level, props, meshes):
    """Joins the Level's props into one object, each placed by its matrix taken into Blender axes."""
    for mesh in list(bpy.data.meshes):
        if mesh.users == 0 and not mesh.name.endswith("_Kit"):
            bpy.data.meshes.remove(mesh)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()

    parts = []
    for prop in props:
        m = prop["matrix"]
        unity = Matrix((m[0:4], m[4:8], m[8:12], m[12:16]))
        part = bpy.data.objects.new(prop["mesh"], meshes[prop["mesh"]].copy())
        bpy.context.collection.objects.link(part)
        part.data.transform(UNITY_TO_BLENDER @ unity @ BLENDER_TO_UNITY)
        parts.append(part)

    name = f"Grass{level}_Dressing"
    obj = grass_kit.join(name, parts)
    return obj


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    root = os.getcwd()
    layout_path = argv[argv.index("--layout") + 1] if "--layout" in argv else os.path.join(root, "tools", "blender", "grass_levels.json")
    out = argv[argv.index("--out") + 1] if "--out" in argv else os.path.join(root, "Assets", "Art")

    with open(layout_path, encoding="utf-8") as file:
        layout = json.load(file)

    meshes = kit_meshes({prop["mesh"] for level in layout["levels"] for prop in level["props"]})
    for level in layout["levels"]:
        obj = build_level(level["level"], level["props"], meshes)
        grass_kit.export(obj, os.path.join(out, "Grass", "Models", "Levels", obj.name + ".fbx"))


if __name__ == "__main__":
    main()
