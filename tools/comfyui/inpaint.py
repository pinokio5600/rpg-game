"""이미지의 일부(타원 영역)만 다시 그린다 (ComfyUI 인페인팅).

나머지 부분은 그대로 두고, 지정한 영역만 프롬프트대로 새로 생성한다.
ComfyUI 내장 Python으로 실행 (PIL 필요):
  C:\\workspace\\ComfyUI\\python_embeded\\python.exe tools/comfyui/inpaint.py ^
      art/concept/monster/goblin_s707.png --box 280 620 500 880 ^
      --prompt "ragged dirty cloth loincloth covering the hips" --seeds 1 2 3 4

--box 는 다시 그릴 영역의 좌상단 x y, 우하단 x y (픽셀). 이 사각형에 꽉 차는 타원을 마스크로 쓴다.
--box 를 여러 번 쓰면 여러 영역을 한 번에 다시 그린다.
결과는 C:\\workspace\\ComfyUI\\ComfyUI\\output 에 <원본이름>_fix_s<시드> 로 저장된다.
"""
import argparse
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(__file__))
from generate import CHECKPOINT, SERVER, run  # noqa: E402

COMFY_INPUT = r"C:\workspace\ComfyUI\ComfyUI\input"
NEGATIVE = ("insect abdomen, bulge, tail, stinger, genitals, extra limbs, deformed, "
            "text, watermark, blurry")


def make_masked_input(src, boxes, feather):
    """원본에 알파 마스크를 넣어 ComfyUI input 폴더에 저장한다 (투명 = 다시 그릴 곳)."""
    img = Image.open(src).convert("RGB")
    mask = Image.new("L", img.size, 0)
    for box in boxes:
        ImageDraw.Draw(mask).ellipse(box, fill=255)
    if feather:
        mask = mask.filter(ImageFilter.GaussianBlur(feather))
    alpha = Image.eval(mask, lambda v: 255 - v)
    rgba = img.copy()
    rgba.putalpha(alpha)
    name = os.path.splitext(os.path.basename(src))[0] + "_inpaint.png"
    rgba.save(os.path.join(COMFY_INPUT, name))
    return name


def build(image_name, prompt, seed, prefix, denoise, negative=NEGATIVE, soft=False):
    """soft=True: 마스크 안의 원본을 지우지 않고 그 위에 덧그린다 (denoise로 얼마나 바꿀지 조절).
    원래 모양(머리 크기·손 위치)을 유지하면서 재질만 바꿀 때 쓴다."""
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CHECKPOINT}},
        "2": {"class_type": "CLIPTextEncode", "inputs": {"text": prompt, "clip": ["1", 1]}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"text": negative, "clip": ["1", 1]}},
        "4": {"class_type": "LoadImage", "inputs": {"image": image_name}},
        "5": {"class_type": "VAEEncodeForInpaint",
              "inputs": {"pixels": ["4", 0], "vae": ["1", 2], "mask": ["4", 1], "grow_mask_by": 8}},
        "6": {"class_type": "KSampler",
              "inputs": {"model": ["1", 0], "positive": ["2", 0], "negative": ["3", 0],
                         "latent_image": ["5", 0], "seed": seed, "steps": 30, "cfg": 7.0,
                         "sampler_name": "dpmpp_2m", "scheduler": "karras", "denoise": denoise}},
        "7": {"class_type": "VAEDecode", "inputs": {"samples": ["6", 0], "vae": ["1", 2]}},
        # 마스크 밖은 원본 픽셀을 그대로 유지
        "8": {"class_type": "ImageCompositeMasked",
              "inputs": {"destination": ["4", 0], "source": ["7", 0], "x": 0, "y": 0,
                         "resize_source": False, "mask": ["4", 1]}},
        "9": {"class_type": "SaveImage", "inputs": {"images": ["8", 0], "filename_prefix": prefix}},
    }
    if soft:
        wf["5"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["4", 0], "vae": ["1", 2]}}
        # LoadImage의 mask = 1 - 알파 → 투명(다시 그릴 곳)이 1
        wf["11"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["5", 0], "mask": ["4", 1]}}
        wf["6"]["inputs"]["latent_image"] = ["11", 0]
    return wf


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("image")
    ap.add_argument("--box", type=int, nargs=4, required=True, action="append", metavar=("X1", "Y1", "X2", "Y2"),
                    help="다시 그릴 영역. 여러 번 써서 여러 곳을 한꺼번에 지정 가능")
    ap.add_argument("--prompt", required=True)
    ap.add_argument("--seeds", type=int, nargs="+", default=[1, 2, 3, 4])
    ap.add_argument("--feather", type=int, default=3, help="마스크 경계 흐림(픽셀)")
    ap.add_argument("--denoise", type=float, default=1.0)
    ap.add_argument("--negative", default="", help="기본 금지어에 덧붙일 단어")
    ap.add_argument("--soft", action="store_true",
                    help="원본을 지우지 않고 덧그리기 (--denoise 0.6~0.85와 함께)")
    ap.add_argument("--tag", default="fix", help="결과 파일 이름에 붙일 말")
    args = ap.parse_args()

    name = make_masked_input(args.image, args.box, args.feather)
    stem = os.path.splitext(os.path.basename(args.image))[0]
    for s in args.seeds:
        neg = NEGATIVE + (", " + args.negative if args.negative else "")
        run(build(name, args.prompt, s, f"{stem}_{args.tag}_s{s}", args.denoise, neg, args.soft))


if __name__ == "__main__":
    main()
