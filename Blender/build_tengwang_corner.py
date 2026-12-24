"""Build a lightweight realistic Tengwang Pavilion night exhibition corner.

Run with Blender 5.0:
  blender.exe --background --python build_tengwang_corner.py -- --fast

All geometry is generated procedurally so the project can be rebuilt and explained.
"""

import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


FAST = "--fast" in sys.argv
SCRIPT_DIR = Path(__file__).resolve().parent
PROJECT_DIR = SCRIPT_DIR.parent
ROOT_DIR = PROJECT_DIR.parent
EVIDENCE_DIR = PROJECT_DIR / "Evidence" / "Blockout"
EXPORT_DIR = SCRIPT_DIR / "Export"
for folder in (SCRIPT_DIR, EVIDENCE_DIR, EXPORT_DIR):
    folder.mkdir(parents=True, exist_ok=True)


def reset_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.lights, bpy.data.cameras):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)


def make_collection(name, parent):
    collection = bpy.data.collections.new(name)
    parent.children.link(collection)
    return collection


def move_to_collection(obj, collection):
    for current in list(obj.users_collection):
        current.objects.unlink(obj)
    collection.objects.link(obj)


def make_material(name, base, roughness=0.5, metallic=0.0, emission=None, emission_strength=0.0):
    material = bpy.data.materials.new(name=name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    nodes.clear()
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    output = nodes.new("ShaderNodeOutputMaterial")
    material.node_tree.links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*base, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission is not None:
        emission_input = bsdf.inputs.get("Emission Color") or bsdf.inputs.get("Emission")
        if emission_input is not None:
            emission_input.default_value = (*emission, 1.0)
        strength_input = bsdf.inputs.get("Emission Strength")
        if strength_input is not None:
            strength_input.default_value = emission_strength
    return material


def set_material(obj, material):
    if obj.data and hasattr(obj.data, "materials"):
        obj.data.materials.append(material)


def apply_bevel(obj, width=0.02, segments=2):
    if width <= 0:
        return
    modifier = obj.modifiers.new(name="SoftEdges", type="BEVEL")
    modifier.width = width
    modifier.segments = segments
    modifier.limit_method = "ANGLE"
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.select_set(False)


def add_box(name, size, location, material, collection, bevel=0.0, rotation=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    set_material(obj, material)
    apply_bevel(obj, bevel) if bevel else None
    move_to_collection(obj, collection)
    if parent:
        obj.parent = parent
    return obj


def add_cylinder(name, radius, depth, location, material, collection, vertices=24, rotation=(0, 0, 0), bevel=0.0, parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    set_material(obj, material)
    apply_bevel(obj, bevel) if bevel else None
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    move_to_collection(obj, collection)
    if parent:
        obj.parent = parent
    return obj


def add_cone(name, vertices, radius1, radius2, depth, location, material, collection, rotation=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius1, radius2=radius2, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    set_material(obj, material)
    move_to_collection(obj, collection)
    if parent:
        obj.parent = parent
    return obj


def add_uv_sphere(name, radius, location, scale, material, collection, segments=24, rings=12, parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=radius, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    set_material(obj, material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    move_to_collection(obj, collection)
    if parent:
        obj.parent = parent
    return obj


def add_torus(name, major_radius, minor_radius, location, material, collection, rotation=(math.radians(90), 0, 0), parent=None):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_radius,
        minor_radius=minor_radius,
        major_segments=40,
        minor_segments=10,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    set_material(obj, material)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    move_to_collection(obj, collection)
    if parent:
        obj.parent = parent
    return obj


def join_objects(objects, name):
    if not objects:
        return None
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name
    return joined


def create_group_root(name, collection, parent, location=(0.0, 0.0, 0.0), display_size=0.25):
    group = bpy.data.objects.new(name, None)
    collection.objects.link(group)
    group.empty_display_type = "PLAIN_AXES"
    group.empty_display_size = display_size
    group.parent = parent
    group.location = location
    bpy.context.view_layer.update()
    return group


def attach_to_group(obj, group):
    """Parent an object while preserving its current world transform."""
    bpy.context.view_layer.update()
    world_matrix = obj.matrix_world.copy()
    obj.parent = group
    obj.matrix_parent_inverse = group.matrix_world.inverted()
    obj.matrix_world = world_matrix
    bpy.context.view_layer.update()


def is_descendant_of(obj, ancestor):
    current = obj.parent
    while current is not None:
        if current == ancestor:
            return True
        current = current.parent
    return False


def batch_static_meshes(excluded_roots):
    """Join static environment meshes that share one material to reduce renderers."""
    by_material = {}
    for obj in list(bpy.context.scene.objects):
        if obj.type != "MESH":
            continue
        if any(is_descendant_of(obj, root_obj) for root_obj in excluded_roots):
            continue
        valid_materials = [mat for mat in obj.data.materials if mat is not None]
        if len(valid_materials) != 1:
            continue
        by_material.setdefault(valid_materials[0].name, []).append(obj)

    joined_results = []
    for material_name, objects in sorted(by_material.items()):
        if len(objects) < 2:
            continue
        objects.sort(key=lambda item: item.name)
        joined = join_objects(objects, "StaticBatch_" + material_name.replace("M_", ""))
        joined["optimization"] = "Static geometry batched by material for lower renderer count"
        joined_results.append((joined.name, len(objects)))
    return joined_results


def point_object_at(obj, target):
    direction = Vector(target) - obj.location
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def add_area_light(name, location, target, energy, color, size, collection):
    data = bpy.data.lights.new(name=name, type="AREA")
    data.energy = energy
    data.color = color
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.location = location
    point_object_at(obj, target)
    return obj


def add_point_light(name, location, energy, color, radius, collection):
    data = bpy.data.lights.new(name=name, type="POINT")
    data.energy = energy
    data.color = color
    data.shadow_soft_size = radius
    obj = bpy.data.objects.new(name, data)
    collection.objects.link(obj)
    obj.location = location
    return obj


def add_lantern(name, location, materials, collection, parent, light_collection, energy=42.0):
    x, y, z = location
    lantern_group = create_group_root(name + "_Group", collection, parent, location=location, display_size=0.18)
    body = add_uv_sphere(name + "_Paper", 0.19, (x, y, z), (1.0, 1.0, 1.35), materials["lantern"], collection, parent=parent)
    cap_top = add_cylinder(name + "_TopCap", 0.095, 0.055, (x, y, z + 0.255), materials["gold"], collection, vertices=20, parent=parent)
    cap_bottom = add_cylinder(name + "_BottomCap", 0.095, 0.055, (x, y, z - 0.255), materials["gold"], collection, vertices=20, parent=parent)
    cord_height = max(0.18, 2.76 - (z + 0.28))
    cord = add_cylinder(name + "_Cord", 0.011, cord_height, (x, y, z + 0.28 + cord_height / 2), materials["dark_wood"], collection, vertices=12, parent=parent)
    tassel = add_cylinder(name + "_Tassel", 0.016, 0.23, (x, y, z - 0.39), materials["red_wood"], collection, vertices=12, parent=parent)
    add_point_light(name + "_Light", (x, y, z), energy, (1.0, 0.24, 0.07), 0.32, light_collection)
    for part in (body, cap_top, cap_bottom, cord, tassel):
        attach_to_group(part, lantern_group)
    return lantern_group


reset_scene()
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1.0
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 16 if FAST else 48
scene.cycles.use_denoising = True
scene.render.resolution_x = 840 if FAST else 1200
scene.render.resolution_y = 630 if FAST else 900
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
try:
    scene.view_settings.look = "AgX - Medium High Contrast"
except Exception:
    pass
scene.view_settings.exposure = -0.25

world = bpy.data.worlds.new("NightWorld") if not bpy.data.worlds else bpy.data.worlds[0]
scene.world = world
world.use_nodes = True
world_nodes = world.node_tree.nodes
world_nodes.clear()
world_bg = world_nodes.new("ShaderNodeBackground")
world_output = world_nodes.new("ShaderNodeOutputWorld")
world.node_tree.links.new(world_bg.outputs["Background"], world_output.inputs["Surface"])
world_bg.inputs["Color"].default_value = (0.006, 0.012, 0.03, 1.0)
world_bg.inputs["Strength"].default_value = 0.12

root_collection = scene.collection
arch_collection = make_collection("01_Architecture", root_collection)
prop_collection = make_collection("02_Props", root_collection)
lantern_collection = make_collection("03_Lanterns", root_collection)
light_collection = make_collection("04_Lighting", root_collection)
camera_collection = make_collection("05_Camera", root_collection)

root = bpy.data.objects.new("TengwangNightCorner", None)
root_collection.objects.link(root)

materials = {
    "stone_floor": make_material("M_StoneFloor", (0.035, 0.045, 0.055), roughness=0.29),
    "stone_base": make_material("M_StoneBase", (0.085, 0.095, 0.105), roughness=0.44),
    "wall": make_material("M_WallPlaster", (0.018, 0.03, 0.038), roughness=0.9),
    "dark_wood": make_material("M_WoodDark", (0.042, 0.014, 0.009), roughness=0.42),
    "red_wood": make_material("M_WoodRed", (0.115, 0.018, 0.012), roughness=0.38),
    "roof": make_material("M_RoofTile", (0.014, 0.042, 0.048), roughness=0.4, metallic=0.14),
    "gold": make_material("M_AntiqueGold", (0.27, 0.145, 0.042), roughness=0.32, metallic=0.78),
    "cream": make_material("M_ScrollPaper", (0.42, 0.30, 0.17), roughness=0.78),
    "rug": make_material("M_RugCrimson", (0.105, 0.009, 0.012), roughness=0.94),
    "night": make_material("M_NightWindow", (0.004, 0.012, 0.035), roughness=0.2, emission=(0.008, 0.03, 0.075), emission_strength=1.15),
    "moon": make_material("M_MoonDisk", (0.72, 0.58, 0.34), roughness=0.65, emission=(1.0, 0.70, 0.34), emission_strength=2.3),
    "lantern": make_material("M_LanternPaper", (0.42, 0.035, 0.012), roughness=0.58, emission=(1.0, 0.105, 0.018), emission_strength=3.4),
}

# One floor slab: tile seams, wear and roughness come from the Unity stone texture.
add_box(
    "Floor_StoneTiles",
    (4.22, 3.75, 0.08),
    (0.0, 0.085, -0.04),
    materials["stone_floor"],
    arch_collection,
    bevel=0.012,
    parent=root,
)

# Enclosure: dark plaster walls with timber wainscoting.
add_box("Wall_Back", (4.3, 0.14, 2.8), (0, 1.93, 1.4), materials["wall"], arch_collection, parent=root)
add_box("Wall_Left", (0.14, 3.85, 2.8), (-2.13, 0.02, 1.4), materials["wall"], arch_collection, parent=root)
add_box("Wall_Right", (0.14, 3.85, 2.8), (2.13, 0.02, 1.4), materials["wall"], arch_collection, parent=root)
add_box("Wainscot_Back", (4.16, 0.075, 0.72), (0, 1.825, 0.36), materials["dark_wood"], arch_collection, bevel=0.018, parent=root)
add_box("Wainscot_Left", (0.075, 3.72, 0.72), (-2.02, 0.02, 0.36), materials["dark_wood"], arch_collection, bevel=0.018, parent=root)
add_box("Wainscot_Right", (0.075, 3.72, 0.72), (2.02, 0.02, 0.36), materials["dark_wood"], arch_collection, bevel=0.018, parent=root)
add_box("Skirting_Back", (4.18, 0.10, 0.10), (0, 1.78, 0.08), materials["red_wood"], arch_collection, bevel=0.01, parent=root)

# Four timber columns and base stones.
for index, (x, y) in enumerate(((-1.97, -1.68), (1.97, -1.68), (-1.97, 1.68), (1.97, 1.68)), start=1):
    add_cylinder(f"Column_{index}", 0.13, 2.65, (x, y, 1.38), materials["red_wood"], arch_collection, vertices=24, bevel=0.01, parent=root)
    add_cylinder(f"ColumnBase_{index}", 0.19, 0.15, (x, y, 0.075), materials["stone_base"], arch_collection, vertices=24, bevel=0.012, parent=root)
    add_cylinder(f"ColumnCapital_{index}", 0.18, 0.12, (x, y, 2.72), materials["gold"], arch_collection, vertices=24, bevel=0.01, parent=root)

# Open timber roof frame so the diorama remains easy to inspect.
add_box("Beam_Back", (4.35, 0.19, 0.19), (0, 1.76, 2.76), materials["red_wood"], arch_collection, bevel=0.025, parent=root)
add_box("Beam_Front", (4.35, 0.19, 0.19), (0, -1.72, 2.76), materials["red_wood"], arch_collection, bevel=0.025, parent=root)
add_box("Beam_Left", (0.19, 3.68, 0.19), (-1.98, 0.02, 2.76), materials["red_wood"], arch_collection, bevel=0.025, parent=root)
add_box("Beam_Right", (0.19, 3.68, 0.19), (1.98, 0.02, 2.76), materials["red_wood"], arch_collection, bevel=0.025, parent=root)
for index, x in enumerate((-1.55, -0.78, 0.0, 0.78, 1.55), start=1):
    add_box(f"Rafter_{index}", (0.10, 3.58, 0.12), (x, 0.02, 2.83), materials["dark_wood"], arch_collection, bevel=0.014, parent=root)

# Rear lattice window and moon disc.
add_box("NightBackdrop", (1.62, 0.025, 1.60), (0, 1.84, 1.63), materials["night"], arch_collection, parent=root)
frame_parts = [
    add_box("WindowFrame_Top", (1.80, 0.11, 0.10), (0, 1.76, 2.47), materials["gold"], arch_collection, bevel=0.015, parent=root),
    add_box("WindowFrame_Bottom", (1.80, 0.11, 0.10), (0, 1.76, 0.79), materials["gold"], arch_collection, bevel=0.015, parent=root),
    add_box("WindowFrame_Left", (0.10, 0.11, 1.58), (-0.85, 1.76, 1.63), materials["gold"], arch_collection, bevel=0.015, parent=root),
    add_box("WindowFrame_Right", (0.10, 0.11, 1.58), (0.85, 1.76, 1.63), materials["gold"], arch_collection, bevel=0.015, parent=root),
]
for index, x in enumerate((-0.56, -0.28, 0.0, 0.28, 0.56), start=1):
    add_box(f"Lattice_V_{index}", (0.045, 0.065, 1.56), (x, 1.735, 1.63), materials["dark_wood"], arch_collection, bevel=0.008, parent=root)
for index, z in enumerate((1.20, 1.48, 1.76, 2.04), start=1):
    # Slightly thinner depth than vertical bars avoids coplanar Z-fighting at crossings.
    add_box(f"Lattice_H_{index}", (1.60, 0.055, 0.045), (0, 1.735, z), materials["dark_wood"], arch_collection, bevel=0.008, parent=root)
add_torus("MoonGate_Ring", 0.33, 0.035, (0, 1.65, 1.63), materials["gold"], arch_collection, parent=root)

bpy.ops.mesh.primitive_circle_add(vertices=48, radius=0.18, fill_type="NGON", location=(0.23, 1.785, 1.96), rotation=(math.radians(90), 0, 0))
moon = bpy.context.object
moon.name = "Moon_Disc"
set_material(moon, materials["moon"])
move_to_collection(moon, prop_collection)
moon.parent = root

# Hanging scrolls on both sides of the lattice window.
for side, x in (("Left", -1.40), ("Right", 1.40)):
    add_box(f"Scroll_{side}_RodTop", (0.60, 0.07, 0.055), (x, 1.80, 2.23), materials["dark_wood"], prop_collection, bevel=0.012, parent=root)
    add_box(f"Scroll_{side}_RodBottom", (0.60, 0.07, 0.055), (x, 1.80, 1.03), materials["dark_wood"], prop_collection, bevel=0.012, parent=root)
    add_box(f"Scroll_{side}_Paper", (0.50, 0.035, 1.16), (x, 1.82, 1.63), materials["cream"], prop_collection, bevel=0.008, parent=root)
    add_box(f"Scroll_{side}_Seal", (0.10, 0.022, 0.10), (x + 0.13, 1.785, 1.27), materials["red_wood"], prop_collection, bevel=0.008, parent=root)

# Woven rug and gold border.
add_box("Rug_Base", (2.55, 1.58, 0.028), (0, 0.28, 0.014), materials["rug"], prop_collection, bevel=0.012, parent=root)
for name, size, loc in (
    ("Rug_BorderFront", (2.44, 0.035, 0.012), (0, -0.47, 0.034)),
    ("Rug_BorderBack", (2.44, 0.035, 0.012), (0, 1.03, 0.034)),
    ("Rug_BorderLeft", (0.035, 1.46, 0.012), (-1.20, 0.28, 0.034)),
    ("Rug_BorderRight", (0.035, 1.46, 0.012), (1.20, 0.28, 0.034)),
):
    add_box(name, size, loc, materials["gold"], prop_collection, bevel=0.005, parent=root)

# Hero display plinth and an original stylized Tengwang Pavilion miniature.
exhibit_group = create_group_root("Exhibit_PavilionAssembly", prop_collection, root, location=(0.0, 0.35, 0.028), display_size=0.38)
plinth_base = add_box("Plinth_Base", (0.95, 0.70, 0.48), (0, 0.35, 0.268), materials["stone_base"], prop_collection, bevel=0.035, parent=root)
plinth_cap = add_box("Plinth_Cap", (0.84, 0.59, 0.055), (0, 0.35, 0.535), materials["gold"], prop_collection, bevel=0.018, parent=root)
attach_to_group(plinth_base, exhibit_group)
attach_to_group(plinth_cap, exhibit_group)

pavilion_z = 0.615
tower_group = create_group_root("Tower_Miniature", prop_collection, exhibit_group, location=(0.0, 0.0, pavilion_z - 0.028), display_size=0.30)
pavilion_base = add_box("Pavilion_Base", (0.58, 0.46, 0.05), (0, 0.35, 0.588), materials["dark_wood"], prop_collection, bevel=0.012, parent=root)
tower_parts = [pavilion_base]
tower_parts.append(add_box("Mini_Tier1_Body", (0.36, 0.36, 0.22), (0, 0.35, pavilion_z + 0.11), materials["red_wood"], prop_collection, bevel=0.015, parent=root))
tower_parts.append(add_cone("Mini_Tier1_Roof", 4, 0.39, 0.03, 0.12, (0, 0.35, pavilion_z + 0.28), materials["roof"], prop_collection, rotation=(0, 0, math.radians(45)), parent=root))
tower_parts.append(add_box("Mini_Tier2_Body", (0.27, 0.27, 0.17), (0, 0.35, pavilion_z + 0.385), materials["red_wood"], prop_collection, bevel=0.012, parent=root))
tower_parts.append(add_cone("Mini_Tier2_Roof", 4, 0.31, 0.025, 0.105, (0, 0.35, pavilion_z + 0.5225), materials["roof"], prop_collection, rotation=(0, 0, math.radians(45)), parent=root))
tower_parts.append(add_box("Mini_Tier3_Body", (0.19, 0.19, 0.13), (0, 0.35, pavilion_z + 0.64), materials["red_wood"], prop_collection, bevel=0.01, parent=root))
tower_parts.append(add_cone("Mini_Tier3_Roof", 4, 0.245, 0.018, 0.10, (0, 0.35, pavilion_z + 0.755), materials["roof"], prop_collection, rotation=(0, 0, math.radians(45)), parent=root))
tower_parts.append(add_cylinder("Mini_FinialBase", 0.027, 0.08, (0, 0.35, pavilion_z + 0.845), materials["gold"], prop_collection, vertices=16, parent=root))
tower_parts.append(add_uv_sphere("Mini_Finial", 0.041, (0, 0.35, pavilion_z + 0.895), (1, 1, 1), materials["gold"], prop_collection, segments=16, rings=8, parent=root))
for part in tower_parts:
    attach_to_group(part, tower_group)

# Warm lanterns, each grouped under its own movable root.
lantern_groups = [
    add_lantern("Lantern_Left", (-1.18, -0.42, 2.15), materials, lantern_collection, root, light_collection, energy=24.0),
    add_lantern("Lantern_Right", (1.18, -0.42, 2.15), materials, lantern_collection, root, light_collection, energy=24.0),
    add_lantern("Lantern_Back", (0.0, 0.92, 2.31), materials, lantern_collection, root, light_collection, energy=17.0),
]

# Batch static environment meshes sharing one material; keep the exhibit and lantern groups editable.
batch_results = batch_static_meshes([exhibit_group] + lantern_groups)
print("STATIC_BATCHES=" + ", ".join(f"{name}:{count}" for name, count in batch_results))

# Cinematic night lighting: warm key, cool fill, gold accent.
add_area_light("Key_Warm", (-2.15, -2.45, 3.05), (0, 0.22, 1.05), 270.0, (1.0, 0.63, 0.39), 2.4, light_collection)
add_area_light("Fill_Cool", (2.45, -1.35, 2.45), (0, 0.25, 1.1), 155.0, (0.22, 0.38, 0.92), 2.1, light_collection)
add_area_light("Accent_Pavilion", (0.0, 0.95, 2.48), (0, 0.35, 1.05), 82.0, (1.0, 0.62, 0.29), 1.15, light_collection)

# Camera.
cam_data = bpy.data.cameras.new("Camera_Main")
cam_data.lens = 38
cam = bpy.data.objects.new("Camera_Main", cam_data)
camera_collection.objects.link(cam)
cam.location = (0.0, -4.85, 1.92)
point_object_at(cam, (0.0, 0.48, 1.24))
scene.camera = cam

# Render preview.
preview_path = EVIDENCE_DIR / "TengwangNight_Corner_preview.png"
scene.render.filepath = str(preview_path)
bpy.ops.wm.save_as_mainfile(filepath=str(SCRIPT_DIR / "TengwangNight_Corner.blend"))

# Export a clean mesh/empty hierarchy for Unity.
bpy.ops.object.select_all(action="DESELECT")
root.select_set(True)
for obj in scene.objects:
    if obj.type in {"MESH", "EMPTY"}:
        obj.select_set(True)
bpy.context.view_layer.objects.active = root
fbx_path = EXPORT_DIR / "TengwangNight_Corner.fbx"
bpy.ops.export_scene.fbx(
    filepath=str(fbx_path),
    use_selection=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    use_mesh_modifiers=True,
    mesh_smooth_type="FACE",
    add_leaf_bones=False,
    bake_anim=False,
)

mesh_objects = [obj for obj in scene.objects if obj.type == "MESH"]
triangles = 0
vertices = 0
for obj in mesh_objects:
    vertices += len(obj.data.vertices)
    triangles += sum(max(1, len(poly.vertices) - 2) for poly in obj.data.polygons)
stats = {
    "project": "Tengwang Pavilion Night VR Exhibition Corner - Blockout v0.3 Hierarchy + Static Batch",
    "blender_version": bpy.app.version_string,
    "mesh_objects": len(mesh_objects),
    "vertices": vertices,
    "triangles_estimate": triangles,
    "static_batches": [{"object": name, "joined_from": count} for name, count in batch_results],
    "tower_structure": [
        {"name": obj.name, "parent": obj.parent.name if obj.parent else None}
        for obj in [tower_group] + tower_parts
    ],
    "lantern_structure": [
        {"name": obj.name, "parent": obj.parent.name if obj.parent else None}
        for group in lantern_groups
        for obj in [group] + list(group.children)
    ],
    "materials": sorted({mat.name for obj in mesh_objects for mat in obj.data.materials if mat}),
    "preview": str(preview_path),
    "blend": str(SCRIPT_DIR / "TengwangNight_Corner.blend"),
    "fbx": str(fbx_path),
}
(EVIDENCE_DIR / "blockout_stats.json").write_text(json.dumps(stats, ensure_ascii=False, indent=2), encoding="utf-8")

print("BLOCKOUT_STATS=" + json.dumps(stats, ensure_ascii=False))
bpy.ops.render.render(write_still=True)
print("RENDER_DONE=" + str(preview_path))
