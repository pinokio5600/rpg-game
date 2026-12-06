"""
화면 버튼용 아이콘을 Blender 로 만든다 (아이템 아이콘과 같은 조명·그림체).

실행:
  blender -b --python tools/blender/make_ui_icons.py -- <프로젝트 루트>

결과:
  client/Assets/Resources/UI/bag.png   가방 버튼 (256x256, 투명 배경)
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from icon_common import link, material, render_fit, reset, setup_render  # noqa: E402

ROOT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()


def make_bag():
    """끈으로 묶은 가죽 주머니: 통통한 몸통 + 잘록한 목 + 펼쳐진 입구 + 끈 + 금속 장식."""
    leather = material("Leather", (0.24, 0.12, 0.055), roughness=0.85)
    leather_dark = material("LeatherDark", (0.12, 0.06, 0.03), roughness=0.9)
    rope = material("Rope", (0.55, 0.42, 0.24), roughness=0.95)
    brass = material("Brass", (0.75, 0.55, 0.2), metallic=0.8, roughness=0.35)

    # 몸통: 낮은 해상도 구를 아래가 평평하고 통통하게
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=7, radius=1.0)
    for v in bm.verts:
        v.co.x *= 1.0
        v.co.y *= 0.78
        v.co.z *= 0.85
        if v.co.z < -0.55:
            v.co.z = -0.55 + (v.co.z + 0.55) * 0.3  # 바닥을 납작하게
        if v.co.z > 0.55:
            # 위쪽은 목으로 모이게
            k = (v.co.z - 0.55) / 0.3
            v.co.x *= 1 - 0.55 * k
            v.co.y *= 1 - 0.55 * k
    body = link("Body", bm, leather)

    # 목 + 펼쳐진 입구 (주름진 테두리)
    bm = bmesh.new()
    rings = [(0.42, 0.62), (0.32, 0.8), (0.5, 1.02), (0.62, 1.12)]  # (반지름, 높이)
    seg = 10
    verts = []
    for r, z in rings:
        ring = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            rr = r * (1.12 if (i % 2 == 0 and z > 1.0) else 1.0)  # 입구 주름
            ring.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr * 0.8, z)))
        verts.append(ring)
    for a, b in zip(verts, verts[1:]):
        for i in range(seg):
            bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    neck = link("Neck", bm, leather_dark)
    neck.data.materials[0] = leather

    # 입구 안쪽 그림자 (어두운 원판)
    bm = bmesh.new()
    bmesh.ops.create_circle(bm, cap_ends=True, segments=seg, radius=0.58)
    bmesh.ops.scale(bm, vec=Vector((1, 0.8, 1)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((0, 0, 1.06)), verts=bm.verts)
    link("Inside", bm, leather_dark)

    # 묶은 끈
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=False, segments=seg, radius1=0.4, radius2=0.4, depth=0.1)
    bmesh.ops.scale(bm, vec=Vector((1, 0.8, 1)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((0, 0, 0.8)), verts=bm.verts)
    link("Rope", bm, rope)
    # 늘어진 끈 두 가닥
    for i, x in enumerate((0.18, 0.32)):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=Vector((0.06, 0.06, 0.42)), verts=bm.verts)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=Vector(),
                         matrix=__import__("mathutils").Matrix.Rotation(math.radians(18 + i * 14), 3, "Y"))
        bmesh.ops.translate(bm, vec=Vector((x, -0.33, 0.6)), verts=bm.verts)
        link(f"RopeEnd{i}", bm, rope)

    # 앞쪽 덧댄 가죽 + 금속 단추
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector((0.55, 0.06, 0.38)), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector((0, -0.76, -0.05)), verts=bm.verts)
    link("Patch", bm, leather_dark)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.09)
    bmesh.ops.translate(bm, vec=Vector((0, -0.8, 0.05)), verts=bm.verts)
    link("Button", bm, brass)
    return body


if __name__ == "__main__":
    reset()
    make_bag()
    setup_render()
    render_fit(os.path.join(ROOT, "client", "Assets", "Resources", "UI", "bag.png"))
