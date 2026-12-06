"""
녹슨 단검: 로우폴리 모델 + 가방 아이콘을 만든다.

실행:
  blender -b --python tools/blender/make_rusty_dagger.py -- <프로젝트 루트>

결과:
  art/models/weapons/rusty_dagger.blend              원본
  client/Assets/Resources/Weapons/rusty_dagger.fbx   게임용 (WeaponVisual 이 손에 쥐여 줌)
  client/Assets/Resources/Icons/rusty_dagger.png     가방 아이콘 (256x256, 투명 배경)
  art/models/weapons/rusty_dagger_preview.png        확인용

모델 규칙 (WeaponVisual 과 약속): 기준점 = 손잡이 가운데, 날 = 위(+Y, Blender 에선 +Z), 단위 m.
칼날 폭은 X 방향, 두께는 Y 방향.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
NAME = "rusty_dagger"

# 크기 (m)
GRIP_LEN = 0.095
GRIP_R = 0.013
GUARD = (0.085, 0.016, 0.018)   # 폭, 두께, 높이
BLADE_LEN = 0.28
BLADE_W = 0.036                # 날 뿌리 폭
BLADE_T = 0.009                # 날 두께 (가운데 능선)
POMMEL_R = 0.018


def material(name, color, metallic, roughness):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    m.metallic = metallic
    m.roughness = roughness
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return m


def new_object(name, bm, mat):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def make_blade(mat_blade, mat_rust):
    """마름모 단면, 끝으로 갈수록 좁아지는 날. 군데군데 이 빠진 자리(녹)는 다른 재질."""
    bm = bmesh.new()
    z0 = GRIP_LEN / 2 + GUARD[2]
    # (높이 비율, 폭 비율, 두께 비율) — 뿌리 → 끝. 사이를 잘게 나눠 녹 얼룩을 칠할 면을 만든다
    keys = [(0.0, 1.0, 1.0), (0.18, 1.04, 1.0), (0.55, 0.9, 0.85), (0.82, 0.6, 0.65), (1.0, 0.0, 0.0)]
    profile = []
    for (t0, w0, h0), (t1, w1, h1) in zip(keys, keys[1:]):
        steps = 3 if t1 < 1.0 else 1
        for k in range(steps):
            u = k / steps
            profile.append((t0 + (t1 - t0) * u, w0 + (w1 - w0) * u, h0 + (h1 - h0) * u))
    profile.append(keys[-1])
    rings = []
    for t, w, th in profile:
        z = z0 + BLADE_LEN * t
        hw, ht = BLADE_W / 2 * w, BLADE_T / 2 * th
        if w == 0.0:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            # 마름모: 오른날, 앞 능선, 왼날, 뒤 능선
            rings.append([bm.verts.new(p) for p in ((hw, 0, z), (0, ht, z), (-hw, 0, z), (0, -ht, z))])
    for a, b in zip(rings, rings[1:]):
        if len(b) == 1:
            for i in range(4):
                bm.faces.new((a[i], a[(i + 1) % 4], b[0]))
        else:
            for i in range(4):
                bm.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]))
    bm.faces.new(list(reversed(rings[0])))  # 뿌리 막기
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    # 녹: 뿌리 쪽은 많이, 끝으로 갈수록 드문드문 (매번 같은 모양이 나오게 시드 고정)
    rng = random.Random(7)
    for f in bm.faces:
        c = f.calc_center_median()
        rel = (c.z - z0) / BLADE_LEN
        chance = 0.75 if rel < 0.15 else 0.4 if rel < 0.5 else 0.2
        f.material_index = 1 if rng.random() < chance else 0
    obj = new_object("Blade", bm, mat_blade)
    obj.data.materials.append(mat_rust)
    return obj


def make_box(name, size, center, mat):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(center), verts=bm.verts)
    # 모서리를 살짝 깎아 로우폴리 느낌
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(size) * 0.25, segments=1, affect="EDGES")
    return new_object(name, bm, mat)


def make_grip(mat):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=7, radius1=GRIP_R, radius2=GRIP_R * 0.92, depth=GRIP_LEN)
    # 감은 가죽 끈 느낌: 가운데 고리 두 줄을 살짝 부풀림
    for v in bm.verts:
        if abs(v.co.z) < GRIP_LEN * 0.2:
            v.co.x *= 1.08
            v.co.y *= 1.08
    return new_object("Grip", bm, mat)


def make_pommel(mat):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=POMMEL_R)
    bmesh.ops.scale(bm, vec=Vector((1, 0.8, 0.85)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((0, 0, -GRIP_LEN / 2 - POMMEL_R * 0.6)), verts=bm.verts)
    return new_object("Pommel", bm, mat)


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    steel = material("RustySteel", (0.36, 0.34, 0.32), 0.6, 0.5)
    rust = material("Rust", (0.30, 0.12, 0.05), 0.1, 0.9)
    leather = material("Leather", (0.11, 0.06, 0.035), 0.0, 0.85)
    iron = material("DarkIron", (0.13, 0.12, 0.115), 0.6, 0.6)

    parts = [
        make_blade(steel, rust),
        make_box("Guard", GUARD, (0, 0, GRIP_LEN / 2 + GUARD[2] / 2), iron),
        make_grip(leather),
        make_pommel(iron),
    ]
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = NAME
    obj.data.name = NAME
    for poly in obj.data.polygons:
        poly.use_smooth = False
    return obj


def export(obj):
    art_dir = os.path.join(ROOT, "art", "models", "weapons")
    fbx_dir = os.path.join(ROOT, "client", "Assets", "Resources", "Weapons")
    os.makedirs(art_dir, exist_ok=True)
    os.makedirs(fbx_dir, exist_ok=True)

    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(art_dir, NAME + ".blend"))
    fbx = os.path.join(fbx_dir, NAME + ".fbx")
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    # bake_space_transform: Unity 에서 -90도 회전 없이 바로 +Y 가 위가 되게
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)
    print("RESULT fbx", fbx)
    return art_dir


def render_icon(obj, art_dir):
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"

    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.55, 0.6, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
    scene.world = world

    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 2.6
    sun.rotation_euler = (math.radians(40), math.radians(-20), math.radians(30))
    scene.collection.objects.link(sun)

    # 아이콘 구도: 칼끝이 오른쪽 위를 향하는 대각선, 정면에서
    obj.rotation_euler = (0, math.radians(45), 0)
    bpy.context.view_layer.update()
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = "ORTHO"
    corners = [obj.matrix_world @ Vector(c) for c in obj.bound_box]
    center = sum(corners, Vector()) / 8
    size = max(max(c.x for c in corners) - min(c.x for c in corners),
               max(c.z for c in corners) - min(c.z for c in corners))
    cam.data.ortho_scale = size * 1.12
    cam.location = center + Vector((0, -1.0, 0))
    cam.rotation_euler = (math.radians(90), 0, 0)
    scene.collection.objects.link(cam)
    scene.camera = cam

    icon = os.path.join(ROOT, "client", "Assets", "Resources", "Icons", NAME + ".png")
    os.makedirs(os.path.dirname(icon), exist_ok=True)
    scene.render.filepath = icon
    bpy.ops.render.render(write_still=True)
    print("RESULT icon", icon)

    # 확인용: 조금 비스듬히 크게
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.film_transparent = False
    cam.location = center + Vector((0.45, -0.8, 0.25))
    direction = center - cam.location
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    cam.data.ortho_scale = size * 1.3
    scene.render.filepath = os.path.join(art_dir, NAME + "_preview.png")
    bpy.ops.render.render(write_still=True)
    print("RESULT preview", scene.render.filepath)


if __name__ == "__main__":
    o = build()
    d = export(o)
    render_icon(o, d)
