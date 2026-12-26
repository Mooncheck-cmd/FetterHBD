import math
import os

import bpy
from mathutils import Vector


ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "Characters")
FBX_DIR = os.path.join(OUT_DIR, "FBX")
SOURCE_DIR = os.path.join(ROOT, "ArtSource")
os.makedirs(FBX_DIR, exist_ok=True)
os.makedirs(SOURCE_DIR, exist_ok=True)


def srgb_to_linear(v):
    v = int(v, 16)
    v /= 255.0
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def material(name, color, roughness=0.78, metallic=0.0):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = tuple(srgb_to_linear(color[i:i + 2]) for i in (0, 2, 4)) + (1.0,)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    return mat


M = {
    "skin": material("Skin - warm", "E7B494"),
    "skin_light": material("Skin - light", "F1C6A7"),
    "skin_deep": material("Skin - warm tan", "C98E70"),
    "skin_dark": material("Skin - deep", "8F5A47"),
    "hair_wine": material("Hair - auburn", "48232B"),
    "hair_brown": material("Hair - chestnut", "694536"),
    "hair_dark": material("Hair - dark brown", "30252B"),
    "hair_blonde": material("Hair - sandy brown", "A77C55"),
    "green": material("Jacket - forest green", "12613F"),
    "navy": material("Jacket - midnight navy", "172231"),
    "white": material("Jacket - warm white", "E9E8DF"),
    "pink": material("Glasses - rose", "D68992", 0.28),
    "brown": material("Parka - rust brown", "925033"),
    "orange": material("Parka - safety orange", "D77819"),
    "zipper": material("Hardware - charcoal", "242B32", 0.35, 0.15),
    "black": material("Clothes - charcoal", "1D2028"),
    "charcoal": material("Clothes - blue charcoal", "252A36"),
    "trouser": material("Trousers - dark slate", "293443"),
    "shoe": material("Shoes - black", "1B1E26"),
    "eye_white": material("Eyes - ivory", "F4EDE0", 0.3),
    "iris_brown": material("Eyes - hazel", "6E5235", 0.32),
    "iris_green": material("Eyes - olive", "727852", 0.32),
    "iris_blue": material("Eyes - blue", "577A91", 0.32),
    "pupil": material("Eyes - pupil", "1A1718", 0.25),
    "mouth": material("Face - mouth", "754143"),
    "brow": material("Face - brow", "50382F"),
    "stubble": material("Face - stubble", "795949"),
    "tattoo": material("Ink - charcoal", "1B2025", 0.65),
    "glass": material("Glasses - dark frame", "25272D", 0.25, 0.1),
    "hood_inner": material("Hood - lining", "422E2A"),
    "badge_gold": material("Badge - gold", "D3B542", 0.45, 0.15),
}


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.collections,):
        for item in list(datablocks):
            if item.name != "Collection":
                datablocks.remove(item)


def make_armature(name):
    arm_data = bpy.data.armatures.new(name + "_Armature")
    arm = bpy.data.objects.new(name + "_Rig", arm_data)
    bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bones = {}

    def bone(name, head, tail, parent=None, deform=True):
        b = arm_data.edit_bones.new(name)
        b.head = head
        b.tail = tail
        b.use_deform = deform
        if parent:
            b.parent = bones[parent]
            b.use_connect = False
        bones[name] = b

    bone("Root", (0, 0, 0.0), (0, 0, 0.9), deform=False)
    bone("Hips", (0, 0, 0.9), (0, 0, 1.04), "Root")
    bone("Spine", (0, 0, 1.04), (0, 0, 1.20), "Hips")
    bone("Chest", (0, 0, 1.20), (0, 0, 1.39), "Spine")
    bone("Neck", (0, 0, 1.39), (0, 0, 1.49), "Chest")
    bone("Head", (0, 0, 1.49), (0, 0, 1.78), "Neck")
    for side, s in (("Left", 1), ("Right", -1)):
        bone(side + "UpperArm", (s * 0.19, 0, 1.37), (s * 0.32, 0, 1.11), "Chest")
        bone(side + "LowerArm", (s * 0.32, 0, 1.11), (s * 0.37, 0, 0.88), side + "UpperArm")
        bone(side + "Hand", (s * 0.37, 0, 0.88), (s * 0.39, -0.02, 0.79), side + "LowerArm")
        bone(side + "UpperLeg", (s * 0.105, 0, 0.96), (s * 0.11, 0, 0.53), "Hips")
        bone(side + "LowerLeg", (s * 0.11, 0, 0.53), (s * 0.11, 0, 0.13), side + "UpperLeg")
        bone(side + "Foot", (s * 0.11, 0, 0.13), (s * 0.11, -0.15, 0.08), side + "LowerLeg")
    bpy.ops.object.mode_set(mode="OBJECT")
    arm.show_in_front = True
    arm.data.display_type = "OCTAHEDRAL"
    arm.select_set(False)
    return arm


def add_mesh(name, verts, faces, mat, bone_name, collection, smooth=True):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    collection.objects.link(obj)
    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True
    group = obj.vertex_groups.new(name=bone_name)
    if mesh.vertices:
        group.add(list(range(len(mesh.vertices))), 1.0, "REPLACE")
    return obj


def add_ellipsoid(name, center, scale, mat, bone_name, collection, rotation=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=14, radius=1, location=center)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    if rotation is not None:
        obj.rotation_euler = rotation
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if obj.name not in collection.objects:
        for col in list(obj.users_collection):
            col.objects.unlink(obj)
        collection.objects.link(obj)
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    group = obj.vertex_groups.new(name=bone_name)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    return obj


def add_segment(name, a, b, radius, mat, bone_name, collection, radius_y=None):
    a, b = Vector(a), Vector(b)
    direction = b - a
    midpoint = (a + b) * 0.5
    obj = add_ellipsoid(
        name, midpoint,
        (radius, radius_y or radius, direction.length * 0.62 + radius * 0.35),
        mat, bone_name, collection,
        direction.to_track_quat("Z", "Y").to_euler(),
    )
    return obj


def add_cylinder(name, a, b, radius, mat, bone_name, collection, radius2=None, vertices=12):
    a, b = Vector(a), Vector(b)
    direction = b - a
    bpy.ops.mesh.primitive_cone_add(
        vertices=vertices,
        radius1=radius,
        radius2=radius if radius2 is None else radius2,
        depth=direction.length,
        location=(a + b) * 0.5,
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for col in list(obj.users_collection):
        col.objects.unlink(obj)
    collection.objects.link(obj)
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    group = obj.vertex_groups.new(name=bone_name)
    group.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    return obj


def add_glasses_ring(name, cx, cy, cz, rx, rz, thickness, mat, collection):
    verts = []
    faces = []
    steps = 32
    # Two elliptical loops are joined with a shallow bevel for a readable frame.
    for yoff, xoff, zoff in (
        (-thickness, 0, 0), (0, -thickness, -thickness),
        (0, thickness, thickness), (thickness, 0, 0),
    ):
        for i in range(steps):
            angle = 2 * math.pi * i / steps
            x = cx + (rx + xoff) * math.cos(angle)
            z = cz + (rz + zoff) * math.sin(angle)
            verts.append((x, cy + yoff, z))
    for layer in range(4):
        nxt = (layer + 1) % 4
        for i in range(steps):
            ni = (i + 1) % steps
            faces.append((layer * steps + i, layer * steps + ni, nxt * steps + ni, nxt * steps + i))
    return add_mesh(name, verts, faces, mat, "Head", collection, smooth=False)


def add_glasses(name, frame_mat, lens_mat, collection):
    for x in (-0.072, 0.072):
        add_ellipsoid(name + "_Lens", (x, -0.164, 1.624), (0.064, 0.008, 0.046), lens_mat, "Head", collection)
        add_glasses_ring(name + "_Frame", x, -0.18, 1.624, 0.071, 0.052, 0.006, frame_mat, collection)
    add_cylinder(name + "_Bridge", (-0.008, -0.185, 1.63), (0.008, -0.185, 1.63), 0.006, frame_mat, "Head", collection)
    for s in (-1, 1):
        add_cylinder(name + "_Temple", (s * 0.14, -0.17, 1.63), (s * 0.205, -0.02, 1.64), 0.005, frame_mat, "Head", collection, vertices=8)


def add_face(collection, skin_mat, iris_mat, head_center=(0, 0, 1.60), head_scale=(0.15, 0.14, 0.20), monkey=False):
    x0, y0, z0 = head_center
    sx, sy, sz = head_scale
    add_ellipsoid("Face", head_center, head_scale, skin_mat, "Head", collection)
    for s in (-1, 1):
        add_ellipsoid("Ear", (s * sx * 0.98, y0, z0 + 0.005), (0.039, 0.035, 0.065), skin_mat, "Head", collection)
        add_ellipsoid("EarInset", (s * sx * 1.02, y0 - 0.028, z0 + 0.005), (0.018, 0.009, 0.038), M["mouth"], "Head", collection)
    eye_z = z0 + sz * 0.10
    eye_y = y0 - sy * 0.98
    eye_dx = sx * 0.43
    eye_w, eye_h = sx * 0.24, sz * 0.15
    for s in (-1, 1):
        x = s * eye_dx
        add_ellipsoid("EyeWhite", (x, eye_y - 0.006, eye_z), (eye_w, 0.014, eye_h), M["eye_white"], "Head", collection)
        add_ellipsoid("Iris", (x, eye_y - 0.021, eye_z - 0.002), (eye_w * 0.52, 0.010, eye_h * 0.74), iris_mat, "Head", collection)
        add_ellipsoid("Pupil", (x, eye_y - 0.030, eye_z - 0.002), (eye_w * 0.23, 0.007, eye_h * 0.48), M["pupil"], "Head", collection)
        add_ellipsoid("EyeSpark", (x - 0.007, eye_y - 0.037, eye_z + 0.008), (0.005, 0.004, 0.006), M["eye_white"], "Head", collection)
        add_segment("Eyebrow", (x - 0.035, eye_y - 0.014, eye_z + eye_h + 0.022),
                    (x + 0.035, eye_y - 0.014, eye_z + eye_h + 0.018), 0.009, M["brow"], "Head", collection)
    if monkey:
        add_ellipsoid("Muzzle", (0, y0 - sy * 1.02, z0 - 0.042), (sx * 0.78, 0.038, sz * 0.43), M["skin_light"], "Head", collection)
        add_ellipsoid("Nose", (0, y0 - sy * 1.33, z0 - 0.01), (0.034, 0.019, 0.022), M["skin_deep"], "Head", collection)
        add_ellipsoid("Nostril", (-0.014, y0 - sy * 1.43, z0 - 0.013), (0.006, 0.004, 0.004), M["brow"], "Head", collection)
        add_ellipsoid("Nostril", (0.014, y0 - sy * 1.43, z0 - 0.013), (0.006, 0.004, 0.004), M["brow"], "Head", collection)
        add_ellipsoid("Mouth", (0, y0 - sy * 1.32, z0 - 0.075), (0.052, 0.009, 0.008), M["mouth"], "Head", collection)
    else:
        add_ellipsoid("Nose", (0, y0 - sy * 1.03, z0 - 0.035), (sx * 0.14, 0.024, sz * 0.15), skin_mat, "Head", collection)
        add_ellipsoid("Mouth", (0, y0 - sy * 1.01, z0 - sz * 0.38), (sx * 0.27, 0.008, 0.009), M["mouth"], "Head", collection)


def add_hair(collection, mat, style, length=1.38):
    add_ellipsoid("HairCap", (0, 0.005, 1.708), (0.178, 0.155, 0.13), mat, "Head", collection)
    add_ellipsoid("HairBack", (0, 0.105, 1.61), (0.17, 0.09, 0.20 if length < 1.5 else 0.27), mat, "Head", collection)
    if style == "short":
        for x in (-0.13, -0.07, 0.0, 0.07, 0.13):
            add_segment("Fringe", (x * 0.65, -0.13, 1.75), (x, -0.105, 1.66 - abs(x) * 0.18),
                        0.033, mat, "Head", collection, 0.027)
        return
    if style == "middle":
        for s in (-1, 1):
            add_segment("CurtainFringe", (s * 0.018, -0.137, 1.77), (s * 0.105, -0.13, 1.66),
                        0.042, mat, "Head", collection, 0.031)
            add_segment("SideLock", (s * 0.14, -0.04, 1.66), (s * 0.18, -0.035, length),
                        0.052, mat, "Head", collection, 0.048)
            add_segment("BackLock", (s * 0.13, 0.12, 1.60), (s * 0.16, 0.10, length - 0.04),
                        0.06, mat, "Head", collection, 0.052)
        return
    if style == "long":
        for s in (-1, 1):
            add_segment("LongSideLock", (s * 0.13, -0.09, 1.66), (s * 0.18, -0.06, length),
                        0.059, mat, "Head", collection, 0.05)
            add_segment("LongBackLock", (s * 0.12, 0.13, 1.61), (s * 0.15, 0.13, length - 0.04),
                        0.067, mat, "Head", collection, 0.06)
        for x in (-0.08, 0.0, 0.08):
            add_segment("LooseFringe", (x, -0.14, 1.77), (x * 0.8, -0.15, 1.68),
                        0.032, mat, "Head", collection, 0.024)
        return
    # Tousled shoulder-length hair.
    add_ellipsoid("HairTieVolume", (0, 0.19, 1.68), (0.13, 0.13, 0.11), mat, "Head", collection)
    for s in (-1, 1):
        for j in range(2):
            x = s * (0.12 + j * 0.018)
            add_segment("WavyLock", (x, -0.09 + j * 0.025, 1.66), (s * (0.19 + j * 0.014), 0.01, length + j * 0.035),
                        0.052, mat, "Head", collection, 0.046)
        add_segment("SweptFringe", (s * 0.015, -0.138, 1.77), (s * 0.11, -0.136, 1.68),
                    0.038, mat, "Head", collection, 0.027)


def add_standard_body(collection, skin_mat, outfit, trouser_mat=None):
    trouser_mat = trouser_mat or M["trouser"]
    add_ellipsoid("TorsoBase", (0, 0, 1.25), (0.20, 0.115, 0.27), skin_mat, "Chest", collection)
    add_ellipsoid("Neck", (0, 0, 1.435), (0.065, 0.07, 0.095), skin_mat, "Neck", collection)
    add_ellipsoid("PelvisBase", (0, 0, 0.98), (0.19, 0.11, 0.14), trouser_mat, "Hips", collection)
    add_ellipsoid("TrousersWaist", (0, 0, 0.965), (0.192, 0.117, 0.115), trouser_mat, "Hips", collection)
    for s, side in ((1, "Left"), (-1, "Right")):
        add_segment(side + "Thigh", (s * 0.105, 0, 0.91), (s * 0.11, 0, 0.53), 0.105, trouser_mat, side + "UpperLeg", collection, 0.105)
        add_ellipsoid(side + "Knee", (s * 0.11, 0, 0.52), (0.085, 0.095, 0.085), trouser_mat, side + "LowerLeg", collection)
        add_segment(side + "Shin", (s * 0.11, 0, 0.49), (s * 0.11, 0, 0.15), 0.075, trouser_mat, side + "LowerLeg", collection, 0.078)
        add_ellipsoid(side + "Boot", (s * 0.11, -0.07, 0.09), (0.085, 0.17, 0.075), M["shoe"], side + "Foot", collection)
        add_ellipsoid(side + "Shoulder", (s * 0.19, 0, 1.36), (0.115, 0.11, 0.12), outfit, "Chest", collection)
        add_segment(side + "UpperSleeve", (s * 0.20, 0, 1.35), (s * 0.32, 0, 1.11), 0.095, outfit, side + "UpperArm", collection, 0.098)
        add_ellipsoid(side + "Elbow", (s * 0.32, 0, 1.10), (0.079, 0.082, 0.085), outfit, side + "LowerArm", collection)
        add_segment(side + "LowerSleeve", (s * 0.32, 0, 1.08), (s * 0.37, -0.005, 0.89), 0.075, outfit, side + "LowerArm", collection, 0.078)
        add_ellipsoid(side + "Hand", (s * 0.385, -0.015, 0.84), (0.053, 0.034, 0.07), skin_mat, side + "Hand", collection)
    add_ellipsoid("OutfitTorso", (0, -0.006, 1.24), (0.23, 0.137, 0.265), outfit, "Chest", collection)


def build_character(name, display_name, hair_color, skin_mat, iris_mat, hair_style, hair_length, kind):
    collection = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(collection)
    arm = make_armature(name)
    for col in list(arm.users_collection):
        col.objects.unlink(arm)
    collection.objects.link(arm)
    created = []
    if kind == "uniform":
        add_standard_body(collection, skin_mat, M["green"])
        add_ellipsoid("WhiteUniformBand", (0, -0.004, 1.08), (0.231, 0.141, 0.062), M["white"], "Chest", collection)
        add_ellipsoid("DarkCollar", (0, -0.115, 1.405), (0.12, 0.035, 0.055), M["navy"], "Chest", collection)
        for s, side in ((1, "Left"), (-1, "Right")):
            add_segment(side + "NavySleeve", (s * 0.22, 0, 1.32), (s * 0.32, 0, 1.08), 0.098, M["navy"], side + "UpperArm", collection, 0.1)
            add_ellipsoid(side + "Cuff", (s * 0.37, 0, 0.91), (0.08, 0.085, 0.038), M["navy"], side + "LowerArm", collection)
        add_ellipsoid("ChestBadge", (-0.145, -0.139, 1.28), (0.048, 0.009, 0.067), M["navy"], "Chest", collection)
        add_ellipsoid("BadgeMark", (-0.145, -0.15, 1.28), (0.015, 0.006, 0.04), M["badge_gold"], "Chest", collection)
        add_ellipsoid("JacketZipper", (0.0, -0.143, 1.23), (0.006, 0.008, 0.16), M["zipper"], "Chest", collection)
    elif kind == "parka":
        add_standard_body(collection, skin_mat, M["brown"], M["trouser"])
        add_ellipsoid("ParkaBody", (0, -0.01, 1.23), (0.25, 0.16, 0.28), M["brown"], "Chest", collection)
        for s, side in ((1, "Left"), (-1, "Right")):
            add_segment(side + "OrangeSleeve", (s * 0.22, 0, 1.32), (s * 0.32, 0, 1.08), 0.11, M["orange"], side + "UpperArm", collection, 0.11)
            add_ellipsoid(side + "OrangeCuff", (s * 0.37, -0.005, 0.90), (0.084, 0.09, 0.05), M["orange"], side + "LowerArm", collection)
            add_ellipsoid(side + "Pocket", (s * 0.12, -0.163, 1.12), (0.07, 0.008, 0.055), M["brown"], "Chest", collection)
        add_ellipsoid("ParkaZip", (0, -0.171, 1.22), (0.009, 0.008, 0.22), M["zipper"], "Chest", collection)
        add_ellipsoid("HoodBack", (0, 0.085, 1.63), (0.245, 0.16, 0.27), M["brown"], "Head", collection)
        add_glassesless_hood_rim(collection)
        add_ellipsoid("HoodLining", (0, -0.06, 1.60), (0.19, 0.018, 0.205), M["hood_inner"], "Head", collection)
    elif kind == "ape":
        add_standard_body(collection, skin_mat, M["skin_deep"], M["trouser"])
        # Keep the torso bare so the portrait's glasses, filter-like muzzle and chest ink stay distinctive.
        add_ellipsoid("BareTorso", (0, -0.012, 1.24), (0.22, 0.13, 0.265), skin_mat, "Chest", collection)
        add_ellipsoid("TattooCenter", (0, -0.147, 1.27), (0.012, 0.009, 0.14), M["tattoo"], "Chest", collection)
        for s in (-1, 1):
            add_segment("TattooWing", (0, -0.15, 1.33), (s * 0.17, -0.14, 1.23), 0.015, M["tattoo"], "Chest", collection, 0.008)
            add_segment("TattooTip", (s * 0.16, -0.14, 1.23), (s * 0.19, -0.135, 1.34), 0.011, M["tattoo"], "Chest", collection, 0.007)
            for i in range(3):
                add_ellipsoid("Stubble", (s * (0.07 + i * 0.02), -0.153, 1.59 - i * 0.012), (0.004, 0.003, 0.004), M["stubble"], "Head", collection)
        add_ellipsoid("ApeEar", (-0.22, -0.005, 1.61), (0.072, 0.048, 0.10), skin_mat, "Head", collection)
        add_ellipsoid("ApeEar", (0.22, -0.005, 1.61), (0.072, 0.048, 0.10), skin_mat, "Head", collection)
    elif kind == "tee":
        add_standard_body(collection, skin_mat, M["black"])
        add_ellipsoid("TeeFront", (0, -0.142, 1.23), (0.18, 0.012, 0.18), M["black"], "Chest", collection)
        # A compact, original trident-inspired emblem.
        add_cylinder("TridentStem", (0, -0.164, 1.08), (0, -0.164, 1.37), 0.018, M["white"], "Chest", collection)
        add_cylinder("TridentLeft", (-0.105, -0.164, 1.23), (-0.075, -0.164, 1.39), 0.015, M["white"], "Chest", collection)
        add_cylinder("TridentRight", (0.105, -0.164, 1.23), (0.075, -0.164, 1.39), 0.015, M["white"], "Chest", collection)
        add_cylinder("TridentCrossbar", (-0.105, -0.164, 1.23), (0.105, -0.164, 1.23), 0.012, M["white"], "Chest", collection)
    elif kind == "coat":
        add_standard_body(collection, skin_mat, M["charcoal"])
        add_ellipsoid("LongCoat", (0, -0.018, 1.16), (0.23, 0.14, 0.34), M["charcoal"], "Chest", collection)
        add_ellipsoid("CoatCenter", (0, -0.151, 1.17), (0.08, 0.01, 0.28), M["black"], "Chest", collection)
        add_ellipsoid("ShirtCollar", (0, -0.16, 1.385), (0.065, 0.012, 0.035), M["white"], "Chest", collection)

    head_center = (0, -0.005, 1.60)
    head_scale = (0.16, 0.145, 0.205)
    monkey = kind == "ape"
    if kind == "parka":
        head_center, head_scale = (0, -0.005, 1.60), (0.15, 0.14, 0.19)
    if monkey:
        head_center, head_scale = (0, -0.01, 1.60), (0.17, 0.145, 0.20)
    add_face(collection, skin_mat, iris_mat, head_center, head_scale, monkey)
    if kind != "parka":
        add_hair(collection, hair_color, hair_style, hair_length)
    if kind in ("uniform", "ape"):
        lens = M["pink"] if kind == "uniform" else M["skin_light"]
        frame = M["pink"] if kind == "uniform" else M["glass"]
        add_glasses("Glasses", frame, lens, collection)
    if kind == "parka":
        # Hood sits behind the face and the fabric rim traces its opening.
        pass
    if kind == "uniform":
        # Distinctive green-white/navy jacket panels and a gold patch.
        add_ellipsoid("WhiteShoulderStripe", (0, -0.119, 1.39), (0.22, 0.02, 0.025), M["white"], "Chest", collection)
    if kind == "ape":
        add_ellipsoid("HairPart", (0, -0.13, 1.75), (0.09, 0.024, 0.045), hair_color, "Head", collection)

    meshes = [obj for obj in collection.objects if obj.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    body = bpy.context.object
    body.name = name + "_SkinnedMesh"
    body.parent = arm
    mod = body.modifiers.new("Humanoid Deformation", "ARMATURE")
    mod.object = arm
    mod.use_vertex_groups = True
    body["character_name"] = display_name
    body["rig_notes"] = "Unity Humanoid bone names; one-weight modular skinning for clean stylized joints."

    # Export an isolated, origin-centered FBX with a named humanoid armature.
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = arm
    fbx_path = os.path.join(FBX_DIR, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        use_armature_deform_only=False,
        bake_anim=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        path_mode="AUTO",
    )
    arm.select_set(False)
    body.select_set(False)
    return collection, arm, body


def add_glassesless_hood_rim(collection):
    # A thick elliptical fabric edge around the hood opening.
    verts, faces = [], []
    steps = 40
    for layer, (rx, rz, y) in enumerate(((0.225, 0.25, -0.112), (0.175, 0.20, -0.135))):
        for i in range(steps):
            a = 2 * math.pi * i / steps
            verts.append((rx * math.cos(a), y, 1.61 + rz * math.sin(a)))
    for i in range(steps):
        j = (i + 1) % steps
        faces.append((i, j, steps + j, steps + i))
    add_mesh("HoodFaceTrim", verts, faces, M["orange"], "Head", collection, smooth=False)


def add_stage():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1500
    scene.render.resolution_y = 760
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.world.color = (0.045, 0.06, 0.085)
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.color_mode = "RGBA"

    def aim(obj, point):
        obj.rotation_euler = (Vector(point) - obj.location).to_track_quat("-Z", "Y").to_euler()

    bpy.ops.object.camera_add(location=(0, -8.4, 2.35))
    camera = bpy.context.object
    camera.name = "PreviewCamera"
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 6.35
    aim(camera, (0, 0, 0.94))
    scene.camera = camera
    for loc, power, size in (((-3, -4, 6), 900, 5), ((3, 1, 4), 1100, 4), ((0, 3, 5), 700, 3)):
        bpy.ops.object.light_add(type="AREA", location=loc)
        light = bpy.context.object
        light.data.energy = power
        light.data.shape = "DISK"
        light.data.size = size
        aim(light, (0, 0, 1.0))

    # A neutral stage is present in the .blend preview but excluded from FBX exports.
    floor_mat = material("Preview - floor", "303A48")
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -0.015))
    floor = bpy.context.object
    floor.name = "PreviewFloor"
    floor.data.materials.append(floor_mat)
    return scene


def main():
    clear_scene()
    specs = [
        ("Character01_Uniform", "Forest Patrol", M["hair_wine"], M["skin_light"], M["iris_green"], "wavy", 1.37, "uniform"),
        ("Character02_HoodedParka", "Winter Runner", M["hair_dark"], M["skin"], M["iris_brown"], "short", 1.48, "parka"),
        ("Character03_GlassesPortrait", "Muzzle Filter", M["hair_blonde"], M["skin_deep"], M["iris_brown"], "short", 1.43, "ape"),
        ("Character04_BlackTee", "Black Tee", M["hair_brown"], M["skin_light"], M["iris_brown"], "middle", 1.42, "tee"),
        ("Character05_LongCoat", "Long-Haired Guest", M["hair_brown"], M["skin_light"], M["iris_green"], "long", 1.27, "coat"),
    ]
    built = []
    for spec in specs:
        built.append(build_character(*spec))

    positions = (-2.35, -1.18, 0.0, 1.18, 2.35)
    for (collection, arm, body), x in zip(built, positions):
        arm.location.x = x
        # Character roots remain easy to select as a group in the source scene.
        collection["exported_fbx"] = os.path.relpath(os.path.join(FBX_DIR, arm.name.replace("_Rig", "") + ".fbx"), OUT_DIR)
    add_stage()
    bpy.context.scene.render.filepath = os.path.join(OUT_DIR, "CharacterLineup.png")
    bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE_DIR, "CharacterPack.blend"))
    print("CHARACTER_PACK_OK")
    for path in sorted(os.listdir(FBX_DIR)):
        if path.lower().endswith(".fbx"):
            print("FBX:", path, os.path.getsize(os.path.join(FBX_DIR, path)))


if __name__ == "__main__":
    main()
