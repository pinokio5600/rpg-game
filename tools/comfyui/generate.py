"""ComfyUI API로 캐릭터 컨셉 이미지를 생성한다.

사전 조건:
  - ComfyUI 실행 중 (C:\\workspace\\ComfyUI\\run_nvidia_gpu.bat, http://127.0.0.1:8188)
  - models/checkpoints/sd_xl_base_1.0.safetensors
  - models/controlnet/openpose_sdxl_xinsir.safetensors
  - input/pose_apose_front.png (draw_pose.py로 생성)

사용 예:
  python generate.py adventurer --seeds 11 22 33 44
  python generate.py knight --seeds 22
  python generate.py knight --no-pose          # 포즈 고정 없이
결과는 C:\\workspace\\ComfyUI\\ComfyUI\\output 에 저장된다.
"""
import argparse
import json
import time
import urllib.error
import urllib.request

SERVER = "http://127.0.0.1:8188"
CHECKPOINT = "sd_xl_base_1.0.safetensors"
CONTROLNET = "openpose_sdxl_xinsir.safetensors"
POSE_IMAGE = "pose_apose_front.png"

# 모든 캐릭터 공통: 정면, A포즈, 맨손, 단색 배경 (Tripo 변환 + Mixamo 리깅용)
# 화풍: 반실사 (사실적인 비율·재질, 차분한 색). 만화·애니메이션풍은 네거티브로 막는다.
COMMON_TAIL = (
    "empty hands, open hands, unarmed, no weapon, "
    "front view, facing the viewer, A-pose, symmetrical, "
    "photorealistic, realistic proportions, realistic anatomy, detailed skin texture, skin pores, "
    "gritty, rough handmade medieval fabric, dirt and wear, muted desaturated colors, "
    "dark medieval fantasy, realistic 3D game character model, unreal engine 5 render, high detail, "
    "plain flat light gray seamless studio background, evenly lit, clean silhouette, soft studio lighting"
)
COMMON_NEGATIVE = (
    "cartoon, anime, manga, pixar, disney, chibi, toon, stylized, big eyes, cute, "
    "painting, oil painting, painterly, brush strokes, canvas texture, illustration, sketch, vignette, "
    "dark background, grunge background, smooth skin, airbrushed, doll, glossy plastic, oversaturated, "
    "modern clothing, buttons, jeans, cowboy, "
    "sword, shield, weapon, spear, axe, bow, holding object, cape, cloak, flowing cloth, "
    "photo, cropped, out of frame, multiple characters, side view, back view, three-quarter view, "
    "busy background, text, watermark, extra limbs, extra arms, deformed hands"
)

PRESETS = {
    # ── 종족 (남녀) ── 시작 복장은 초보 차림. 망토·후드·긴 코트 금지
    "human_male": {
        "prompt": (
            "full body 3D character model of a human man in his late twenties, medieval peasant turned adventurer, "
            "short messy dark brown hair, weathered rugged face, stubble, face visible, "
            "coarse undyed linen tunic, padded brown gambeson vest, rough leather belt with small pouch, "
            "wool trousers wrapped with cloth leg wraps, worn leather boots, leather bracers, "
        ),
        "negative": "hood, scarf, armor, plate armor, helmet, hat, beard",
    },
    "human_female": {
        "prompt": (
            "full body 3D character model of a human woman in her twenties, medieval peasant turned adventurer, "
            "dark brown hair tied back in a low braid, weathered natural face, face visible, "
            "coarse undyed linen tunic, padded brown gambeson vest, rough leather belt with small pouch, "
            "wool trousers wrapped with cloth leg wraps, worn leather boots, leather bracers, "
        ),
        "negative": "hood, scarf, armor, plate armor, helmet, hat, revealing clothes, cleavage, skirt",
    },
    # 스켈레톤은 시작이 약함: 낡은 천 조각만. 가는 맨뼈는 Tripo에서 깨지므로 굵은 뼈 + 천으로 덮음
    # 스켈레톤 (종족): 남녀 구분 없음. 옷 없이 뼈만. 가는 뼈는 Tripo에서 깨지므로 굵은 뼈
    "skeleton_pc": {
        "prompt": (
            "full body 3D character model of an undead skeleton, bare bones only, no clothes, "
            "thick sturdy heavy bones, broad ribcage, "
            "(ancient weathered bones:1.4), (yellowed brownish stained bone:1.3), "
            "(deep cracks, chipped and broken edges:1.2), dirt and grime in the crevices, rough porous bone surface, "
            "dark empty eye sockets, "
        ),
        "negative": (
            "clean bone, white bone, smooth, polished, plastic, toy, museum model, medical, anatomy model, "
            "cloth, rags, clothes, robe, armor, helmet, belt, boots, "
            "flesh, skin, muscles, zombie, wings, horns, blue, glow"
        ),
    },
    # ── 이전 프리셋 (만화풍 시절 것, 참고용) ──
    # 기본 캐릭터 (확정: seed 22)
    "adventurer": {
        "prompt": (
            "full body character concept art of a young male adventurer, "
            "classic medieval fantasy, beginner traveler, short brown hair, face visible, determined expression, "
            "simple off-white linen shirt, brown leather vest, leather belt with small pouch, "
            "dark brown trousers, leather boots, fingerless leather gloves, muted earthy colors, "
        ),
        "negative": "hood, scarf, armor, plate armor, helmet, hat",
    },
    # 변신 형태 후보 (추천: seed 22)
    "knight": {
        "prompt": (
            "full body character concept art of a male knight, "
            "classic medieval high fantasy, noble royal knight, polished steel plate armor, "
            "gold trim, deep crimson tabard, closed great helm, "
        ),
        "negative": "",
    },
    # 첫 몬스터 후보 (사람형: Mixamo 모션 재사용)
    "goblin": {
        "prompt": (
            "full body character concept art of a feral goblin creature monster, "
            "classic medieval dark fantasy, bald hairless head, wrinkled mottled olive green skin, "
            "small short creature, hunched back, bent knees, short bowed legs, gaunt bony body, visible ribs, "
            "long thin arms reaching the knees, long bony fingers with claws, "
            "large bat-like pointed ears, snarling wide open mouth with jagged sharp teeth, beady yellow eyes, "
            "only a ragged dirty cloth loincloth, barefoot with long toes, "
        ),
        "negative": (
            "hair, mohawk, clothes, shirt, jacket, vest, pants, shorts, bag, scarf, armor, "
            "muscular, abs, bodybuilder, broad shoulders, orc, hulk, "
            "human, elf, cute, chibi, smiling, tail, wings, robe"
        ),
    },
    "skeleton": {
        "prompt": (
            "full body character concept art of an undead skeleton warrior monster, "
            "classic medieval dark fantasy, humanoid skeleton, glowing red eye sockets, "
            "rusty dented iron chest plate, broken iron helmet, tattered short cloth skirt, bone arms and legs, "
            "weathered bone color, "
        ),
        "negative": "flesh, skin, zombie, robe, wings, cute, chibi",
    },
}


def build(preset, seed, use_pose, strength):
    p = PRESETS[preset]
    prompt = p["prompt"] + COMMON_TAIL
    negative = COMMON_NEGATIVE + (", " + p["negative"] if p["negative"] else "")
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CHECKPOINT}},
        "2": {"class_type": "CLIPTextEncode", "inputs": {"text": prompt, "clip": ["1", 1]}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"text": negative, "clip": ["1", 1]}},
        "4": {"class_type": "EmptyLatentImage",
              "inputs": {"width": 832, "height": 1216, "batch_size": 1}},
        "6": {"class_type": "VAEDecode", "inputs": {"samples": ["5", 0], "vae": ["1", 2]}},
        "7": {"class_type": "SaveImage",
              "inputs": {"images": ["6", 0], "filename_prefix": f"{preset}_apose_s{seed}"}},
    }
    pos, neg = ["2", 0], ["3", 0]
    if use_pose:
        wf["10"] = {"class_type": "LoadImage", "inputs": {"image": POSE_IMAGE}}
        wf["11"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}}
        wf["12"] = {"class_type": "ControlNetApplyAdvanced",
                    "inputs": {"positive": pos, "negative": neg, "control_net": ["11", 0],
                               "image": ["10", 0], "strength": strength,
                               "start_percent": 0.0, "end_percent": 1.0, "vae": ["1", 2]}}
        pos, neg = ["12", 0], ["12", 1]
    wf["5"] = {"class_type": "KSampler",
               "inputs": {"model": ["1", 0], "positive": pos, "negative": neg,
                          "latent_image": ["4", 0], "seed": seed, "steps": 30, "cfg": 7.0,
                          "sampler_name": "dpmpp_2m", "scheduler": "karras", "denoise": 1.0}}
    return wf


def run(workflow):
    req = urllib.request.Request(f"{SERVER}/prompt",
                                 data=json.dumps({"prompt": workflow}).encode(),
                                 headers={"Content-Type": "application/json"})
    try:
        pid = json.load(urllib.request.urlopen(req))["prompt_id"]
    except urllib.error.HTTPError as e:
        print("SUBMIT ERROR", e.read().decode()[:2000])
        return
    while True:
        hist = json.load(urllib.request.urlopen(f"{SERVER}/history/{pid}"))
        if pid in hist:
            entry = hist[pid]
            if entry.get("status", {}).get("status_str") == "error":
                print("ERROR", json.dumps(entry["status"], ensure_ascii=False)[:2000])
                return
            for node in entry.get("outputs", {}).values():
                for img in node.get("images", []):
                    print("IMAGE", img["filename"], flush=True)
            return
        time.sleep(1)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("preset", choices=PRESETS.keys())
    ap.add_argument("--seeds", type=int, nargs="+", default=[11, 22, 33, 44])
    ap.add_argument("--no-pose", action="store_true", help="ControlNet 포즈 고정 끄기")
    ap.add_argument("--strength", type=float, default=0.85, help="포즈 고정 강도 (0~1)")
    args = ap.parse_args()
    for s in args.seeds:
        run(build(args.preset, s, not args.no_pose, args.strength))


if __name__ == "__main__":
    main()
