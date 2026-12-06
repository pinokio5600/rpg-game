"""Mixamo 리깅 결과에서 머리 부분(귀 포함)을 머리 뼈에만 붙인다.

문제: 귀처럼 옆으로 넓게 튀어나온 부분을 Mixamo가 어깨·팔 뼈에 붙여서, 팔이 움직이면 귀가 늘어난다.
해결: 머리 뼈 높이 + start 위의 정점은 머리 뼈 100%, 그 아래 blend 구간은 기존 가중치와 섞는다.

실행:
  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b -P tools/blender/fix_head_weights.py -- ^
      art/models/goblin/goblin_rigged.fbx --start 0.02 --blend 0.02

결과: <이름>_fixed.fbx (뼈대·애니메이션·텍스처 포함)
"""
import argparse
import os
import sys

import bpy

HEAD = "mixamorig:Head"


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("input")
    ap.add_argument("--start", type=float, default=0.02,
                    help="머리 뼈 시작점보다 이만큼(m, 모델 기준) 위부터 머리 뼈 100%%")
    ap.add_argument("--blend", type=float, default=0.02, help="그 아래로 서서히 섞는 구간 길이(m)")
    return ap.parse_args(argv)


def main():
    args = parse_args()
    src = os.path.abspath(args.input)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)

    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    head_z = (arm.matrix_world @ arm.data.bones[HEAD].head_local).z
    z_full = head_z + args.start
    z_from = z_full - args.blend

    for me in meshes:
        head_vg = me.vertex_groups.get(HEAD) or me.vertex_groups.new(name=HEAD)
        groups = {g.index: g for g in me.vertex_groups}
        mw = me.matrix_world
        changed = 0
        for v in me.data.vertices:
            z = (mw @ v.co).z
            if z <= z_from:
                continue
            t = min(1.0, (z - z_from) / max(args.blend, 1e-6))
            old = {g.group: g.weight for g in v.groups}
            total = sum(old.values()) or 1.0
            for gi, w in old.items():
                if gi != head_vg.index:
                    groups[gi].add([v.index], w / total * (1 - t), "REPLACE")
            head_old = old.get(head_vg.index, 0.0) / total
            head_vg.add([v.index], head_old * (1 - t) + t, "REPLACE")
            changed += 1
        # 0이 된 가중치 정리
        for vg in me.vertex_groups:
            for v in me.data.vertices:
                for g in v.groups:
                    if g.group == vg.index and g.weight < 1e-4:
                        vg.remove([v.index])
                        break
        print(f"RESULT {me.name}: head z={head_z:.3f}, {changed} verts reweighted (full above z={z_full:.3f})")

    # 애니메이션 길이를 원래 동작 길이에 맞춤 (안 하면 기본 250프레임으로 늘어남)
    if arm.animation_data and arm.animation_data.action:
        start, end = arm.animation_data.action.frame_range
        bpy.context.scene.frame_start, bpy.context.scene.frame_end = int(start), int(end)

    out = os.path.splitext(src)[0] + "_fixed.fbx"
    bpy.ops.export_scene.fbx(filepath=out, use_selection=False, path_mode="COPY", embed_textures=True,
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False,
                             bake_anim_use_nla_strips=False, armature_nodetype="NULL")
    print("RESULT fbx", out)


if __name__ == "__main__":
    main()
