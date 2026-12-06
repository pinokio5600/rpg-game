"""Tripo에서 받은 GLB를 게임용으로 정리해서 FBX로 내보낸다 (Mixamo 업로드용).

하는 일:
  1. GLB 불러오기, 메시 하나로 합치기
  2. 삼각형 수 줄이기 (Decimate)
  3. 키 맞추기, 원점을 발바닥 가운데로
  4. 텍스처 해상도 줄이기
  5. FBX 내보내기 (텍스처 포함) + 미리보기 이미지 렌더

실행 (Blender를 화면 없이 실행):
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b -P tools/blender/prepare_model.py -- ^
      art/models/goblin/goblin.glb --height 1.0 --tris 10000

결과: 입력 파일 옆에 <이름>_game.fbx, <이름>_preview.png
"""
import argparse
import math
import os
import sys

import bpy
from mathutils import Vector


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("input")
    ap.add_argument("--height", type=float, default=None, help="키(m). 생략하면 원래 크기 유지")
    ap.add_argument("--tris", type=int, default=10000, help="목표 삼각형 수")
    ap.add_argument("--texture", type=int, default=1024, help="텍스처 최대 한 변(px)")
    ap.add_argument("--clip-top", type=float, nargs=2, metavar=("Z", "HALF_WIDTH"), default=None,
                    help="머리 위로 튀어나온 것(뿔 등) 깎기: 원본 기준 높이 Z(뿔이 시작되는 높이) 위, "
                         "중심에서 좌우 HALF_WIDTH 안쪽을 둥근 정수리 곡면으로 다듬는다")
    return ap.parse_args(argv)


def tri_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def weld(obj, dist=1e-5):
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    n = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=dist)
    print(f"RESULT weld: {n} -> {len(bm.verts)} verts")
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()


def clip_top(obj, z_cut, half_width, smooth_band=0.03):
    """머리 위 뿔 등을 깎아 둥근 정수리로 만든다.

    z_cut 바로 아래 두피(뿔 없는 부분)에 구를 맞춰 정수리 곡면을 추정하고,
    z_cut 근처 위쪽 + 좌우 중심 half_width 안에서 그 구 밖으로 튀어나온 정점을 구 표면으로 끌어당긴다.
    """
    import bmesh
    import numpy as np
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)

    # 1) 두피에 구 맞추기 (귀를 피하려고 좌우 폭을 좁게)
    fit = np.array([v.co[:] for v in bm.verts
                    if z_cut - 0.10 < v.co.z < z_cut - 0.015 and abs(v.co.x) < half_width * 0.65])
    A = np.c_[2 * fit, np.ones(len(fit))]
    b = (fit ** 2).sum(1)
    sol, *_ = np.linalg.lstsq(A, b, rcond=None)
    c = Vector(sol[:3])
    r = math.sqrt(sol[3] + c.length_squared)

    # 2) 구 밖으로 튀어나온 정점을 구 표면으로
    moved = 0
    for v in bm.verts:
        if abs(v.co.x) < half_width and v.co.z > z_cut - 0.015:
            d = v.co - c
            if d.length > r:
                v.co = c + d.normalized() * r
                moved += 1

    # 3) 주변 매끄럽게
    band = [v for v in bm.verts
            if abs(v.co.x) < half_width + 0.01 and v.co.z > z_cut - smooth_band]
    for _ in range(6):
        bmesh.ops.smooth_vert(bm, verts=band, factor=0.5,
                              use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.to_mesh(me)
    bm.free()
    me.update()
    print(f"RESULT clip_top: skull sphere center z={c.z:.3f} r={r:.3f}, {moved} verts pulled in")


def main():
    args = parse_args()
    src = os.path.abspath(args.input)
    stem = os.path.splitext(src)[0]

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=src)

    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = os.path.basename(stem)

    # 부모(빈 노드) 떼고 변환 적용
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in list(bpy.context.scene.objects):
        if o is not obj:
            bpy.data.objects.remove(o, do_unlink=True)

    # 0) 텍스처 경계에서 갈라진 정점 붙이기 (안 하면 다듬거나 줄일 때 틈이 벌어짐. UV는 그대로 유지됨)
    weld(obj)

    # 0-1) 머리 위 튀어나온 것 깎기 (줄이기 전 고해상도 상태에서)
    if args.clip_top:
        clip_top(obj, *args.clip_top)

    # 1) 삼각형 줄이기
    before = tri_count(obj)
    if before > args.tris:
        mod = obj.modifiers.new("Decimate", "DECIMATE")
        mod.ratio = args.tris / before
        mod.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    after = tri_count(obj)

    # 2) 키 맞추기
    zs = [(obj.matrix_world @ v.co).z for v in obj.data.vertices]
    h = max(zs) - min(zs)
    if args.height:
        s = args.height / h
        obj.scale = (s, s, s)
        bpy.ops.object.transform_apply(scale=True)

    # 3) 원점을 발바닥 가운데로, 바닥을 z=0에
    vs = [obj.matrix_world @ v.co for v in obj.data.vertices]
    cx = (max(v.x for v in vs) + min(v.x for v in vs)) / 2
    cy = (max(v.y for v in vs) + min(v.y for v in vs)) / 2
    mz = min(v.z for v in vs)
    bpy.context.scene.cursor.location = (cx, cy, mz)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    obj.location = (0, 0, 0)

    # 부드러운 셰이딩
    bpy.ops.object.shade_smooth()

    # 4) 텍스처 줄이기 + 파일로 꺼내기 (FBX 임베드용)
    tex_dir = os.path.join(os.path.dirname(src), "textures")
    os.makedirs(tex_dir, exist_ok=True)
    for i, img in enumerate(bpy.data.images):
        if img.size[0] == 0:
            continue
        w, hh = img.size
        if max(w, hh) > args.texture:
            k = args.texture / max(w, hh)
            img.scale(int(w * k), int(hh * k))
        path = os.path.join(tex_dir, f"{obj.name}_{i}.png")
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()

    dims = obj.dimensions
    print(f"RESULT tris {before} -> {after}, size x{dims.x:.2f} y{dims.y:.2f} z{dims.z:.2f} m")

    # 5) FBX 내보내기
    fbx = stem + "_game.fbx"
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=False, path_mode="COPY",
                             embed_textures=True, apply_unit_scale=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False)
    print("RESULT fbx", fbx)

    render_preview(obj, stem + "_preview.png")


def render_preview(obj, out):
    """정면 / 쿼터뷰 / 뒷면 3장을 한 이미지로."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.render.resolution_x, scene.render.resolution_y = 512, 768
    scene.render.film_transparent = False
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = max(obj.dimensions.z, obj.dimensions.x) * 1.15
    cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    center = Vector((0, 0, obj.dimensions.z / 2))
    shots = []
    for name, ang in (("front", 0), ("quarter", 45), ("back", 180)):
        a = math.radians(ang)
        # Blender에서 캐릭터 정면은 -Y 방향
        cam.location = center + Vector((math.sin(a) * 5, -math.cos(a) * 5, 0))
        direction = center - cam.location
        cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        path = out.replace(".png", f"_{name}.png")
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        shots.append(path)

    # 3장 이어 붙이기
    imgs = [bpy.data.images.load(p) for p in shots]
    w, h = imgs[0].size
    sheet = bpy.data.images.new("sheet", w * len(imgs), h)
    px = [0.0] * (w * len(imgs) * h * 4)
    for k, im in enumerate(imgs):
        src = list(im.pixels)
        for y in range(h):
            row = src[y * w * 4:(y + 1) * w * 4]
            start = (y * w * len(imgs) + k * w) * 4
            px[start:start + w * 4] = row
    sheet.pixels = px
    sheet.filepath_raw = out
    sheet.file_format = "PNG"
    sheet.save()
    for p in shots:
        os.remove(p)
    print("RESULT preview", out)


if __name__ == "__main__":
    main()
