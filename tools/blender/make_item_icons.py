"""
아이템 아이콘을 Blender 로 만든다 (로우폴리, 같은 조명·그림체).
무기처럼 3D 모델이 따로 있는 아이템은 그 모델 스크립트가 아이콘도 만든다 (예: make_rusty_dagger.py).

실행:
  blender -b --python tools/blender/make_item_icons.py -- <프로젝트 루트> [아이템id ...]
  (아이템id 를 빼면 전부)

결과:
  client/Assets/Resources/Icons/{아이템id}.png  (256x256, 투명 배경)
"""
import math
import os
import random
import sys

import bmesh
from mathutils import Matrix, Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from icon_common import link, material, render_fit, reset, setup_render  # noqa: E402

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ROOT = args[0] if args else os.getcwd()
ONLY = set(args[1:])


# ---------- 빨간 물약: 둥근 플라스크 + 목 + 코르크 ----------

def potion_red():
    liquid = material("Liquid", (0.55, 0.02, 0.03), roughness=0.15, emission=(0.12, 0.0, 0.0))
    glass = material("Glass", (0.62, 0.72, 0.78), metallic=0.1, roughness=0.1)
    cork = material("Cork", (0.36, 0.22, 0.1), roughness=0.95)
    shine = material("Shine", (1, 1, 1), roughness=0.0, emission=(0.9, 0.9, 0.9))

    # 몸통 (빨간 물약이 가득 찬 둥근 병)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=1.0)
    for v in bm.verts:
        if v.co.z < -0.7:
            v.co.z = -0.7 + (v.co.z + 0.7) * 0.4  # 바닥 살짝 평평
    link("Body", bm, liquid)

    # 목 (유리) — 몸통 위로 좁게, 입구 테두리 살짝 넓게
    bm = bmesh.new()
    seg = 8
    rings = [(0.42, 0.85), (0.3, 1.05), (0.3, 1.45), (0.4, 1.5), (0.4, 1.6), (0.3, 1.62)]
    vs = []
    for r, z in rings:
        vs.append([bm.verts.new((math.cos(2 * math.pi * i / seg) * r, math.sin(2 * math.pi * i / seg) * r, z))
                   for i in range(seg)])
    for a, b in zip(vs, vs[1:]):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    link("Neck", bm, glass)

    # 코르크
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=0.27, radius2=0.33, depth=0.38)
    bmesh.ops.translate(bm, vec=Vector((0, 0, 1.75)), verts=bm.verts)
    link("Cork", bm, cork)

    # 반짝이는 하이라이트 (병 왼쪽 위)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.13)
    bmesh.ops.scale(bm, vec=Vector((0.6, 0.6, 1.4)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((-0.45, -0.75, 0.35)), verts=bm.verts)
    link("Shine", bm, shine)


# ---------- 고블린 귀: 길쭉하고 끝이 뾰족한 귀, 안쪽은 어둡고, 잘린 뿌리는 붉은 살 ----------

def goblin_ear():
    # 고블린 텍스처 평균색(올리브빛 갈색)에 맞춤
    skin = material("Skin", (0.12, 0.095, 0.05), roughness=0.7)
    inner = material("Inner", (0.1, 0.06, 0.045), roughness=0.8)
    flesh = material("Flesh", (0.28, 0.035, 0.03), roughness=0.6)

    bm = bmesh.new()
    seg = 12         # 단면 꼭짓점 수 (테두리와 안쪽을 나눌 만큼)
    steps = 10       # 뿌리 → 끝
    length = 2.2
    rng = random.Random(3)
    rings = []
    for k in range(steps + 1):
        t = k / steps
        # 뿌리에서 조금 올라간 곳이 가장 넓고, 끝으로 갈수록 뾰족
        width = 0.6 * (1 - t) ** 0.75 * (1 + 0.5 * math.sin(math.pi * min(t / 0.45, 1.0))) + 0.02
        thick = 0.13 * (1 - t) + 0.02
        bend = 0.35 * t * t                               # 끝이 뒤로 휨
        side = 0.45 * t * t                               # 끝이 옆으로 휨 (잎사귀처럼)
        z = length * t if k > 0 else length * 0.04      # 뿌리 띠(잘린 살)는 얇게
        if 0.45 < t < 0.6:
            width *= 0.82                                 # 싸우다 생긴 홈
        ring = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            x = math.cos(a) * width
            y = math.sin(a) * thick
            if y < 0:
                y *= 0.4                                  # 앞면(안쪽)은 오목하게 납작
            if y < 0 and abs(x) < width * 0.75:
                y += 0.05 * (1 - t)                       # 안쪽 오목
            ring.append(bm.verts.new((x + side + rng.uniform(-0.015, 0.015), y + bend, z)))
        rings.append(ring)
    for ri, (a, b) in enumerate(zip(rings, rings[1:])):
        for i in range(seg):
            f = bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
            # 앞쪽 가운데 면 = 귀 안쪽 (어두운 색), 뿌리·끝 근처 제외
            mid = (math.sin(2 * math.pi * (i + 0.5) / seg) < -0.85) and 1 <= ri <= steps - 3
            f.material_index = 2 if ri == 0 else 1 if mid else 0   # 뿌리 띠 = 잘린 살
    tip = bm.verts.new((0.45 + 0.1, 0.35 + 0.05, length + 0.25))
    for i in range(seg):
        bm.faces.new((rings[-1][i], rings[-1][(i + 1) % seg], tip))
    base = bm.faces.new(list(reversed(rings[0])))
    base.material_index = 2  # 잘린 단면
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = link("Ear", bm, skin, inner, flesh)
    # 아이콘 구도: 대각선으로 눕히고, 안쪽이 카메라를 보게
    obj.rotation_euler = (math.radians(-10), math.radians(-50), math.radians(0))


ICONS = {
    "potion_red": potion_red,
    "goblin_ear": goblin_ear,
}

if __name__ == "__main__":
    for item_id, build in ICONS.items():
        if ONLY and item_id not in ONLY:
            continue
        reset()
        build()
        setup_render()
        render_fit(os.path.join(ROOT, "client", "Assets", "Resources", "Icons", item_id + ".png"))
