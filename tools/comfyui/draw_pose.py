"""Draw a front-facing A-pose skeleton in standard OpenPose (COCO-18) colors."""
import math
import sys
from PIL import Image, ImageDraw

W, H = 832, 1216
out = sys.argv[1]

# COCO-18 keypoints. Front view: the character's right side is on the image's left.
P = {
    0: (416, 185),   # nose
    1: (416, 275),   # neck
    2: (326, 285),   # right shoulder
    3: (262, 415),   # right elbow
    4: (204, 540),   # right wrist
    5: (506, 285),   # left shoulder
    6: (570, 415),   # left elbow
    7: (628, 540),   # left wrist
    8: (368, 590),   # right hip
    9: (362, 820),   # right knee
    10: (358, 1050), # right ankle
    11: (464, 590),  # left hip
    12: (470, 820),  # left knee
    13: (474, 1050), # left ankle
    14: (399, 170),  # right eye
    15: (433, 170),  # left eye
    16: (380, 180),  # right ear
    17: (452, 180),  # left ear
}

LIMBS = [(1, 2), (1, 5), (2, 3), (3, 4), (5, 6), (6, 7), (1, 8), (8, 9), (9, 10),
         (1, 11), (11, 12), (12, 13), (1, 0), (0, 14), (14, 16), (0, 15), (15, 17)]

COLORS = [(255, 0, 0), (255, 85, 0), (255, 170, 0), (255, 255, 0), (170, 255, 0),
          (85, 255, 0), (0, 255, 0), (0, 255, 85), (0, 255, 170), (0, 255, 255),
          (0, 170, 255), (0, 85, 255), (0, 0, 255), (85, 0, 255), (170, 0, 255),
          (255, 0, 255), (255, 0, 170), (255, 0, 85)]

STICK = 10   # half-width of each limb ellipse
RADIUS = 9   # keypoint dot radius

canvas = Image.new("RGB", (W, H), (0, 0, 0))

for i, (a, b) in enumerate(LIMBS):
    (x1, y1), (x2, y2) = P[a], P[b]
    mx, my = (x1 + x2) / 2, (y1 + y2) / 2
    length = math.hypot(x2 - x1, y2 - y1) / 2
    ang = math.atan2(y2 - y1, x2 - x1)
    poly = []
    for t in range(0, 360, 10):
        r = math.radians(t)
        ex, ey = length * math.cos(r), STICK * math.sin(r)
        poly.append((mx + ex * math.cos(ang) - ey * math.sin(ang),
                     my + ex * math.sin(ang) + ey * math.cos(ang)))
    layer = Image.new("RGB", (W, H), (0, 0, 0))
    ImageDraw.Draw(layer).polygon(poly, fill=COLORS[i])
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).polygon(poly, fill=int(255 * 0.6))
    canvas.paste(layer, (0, 0), mask)

draw = ImageDraw.Draw(canvas)
for k, (x, y) in P.items():
    draw.ellipse((x - RADIUS, y - RADIUS, x + RADIUS, y + RADIUS), fill=COLORS[k])

canvas.save(out)
print("saved", out)
