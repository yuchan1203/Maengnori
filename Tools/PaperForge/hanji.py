"""한지 결을 굽는다. 이어 붙여도 이음매가 보이지 않는 512 타일이고, 흰색에 알파만 담는다.

쓰는 법: python Tools/PaperForge/hanji.py
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Art/UI/Hanji.png"
N, K = 512, 2
M = N * K

random.seed(33)
noise = np.random.RandomState(33)
fiber = np.zeros((M, M), np.float32)


def strands(count, length, width, alpha):
    """닥 섬유 한 겹. 가장자리를 넘은 가닥은 맞은편에 이어 그린다."""
    global fiber
    im = Image.new("L", (M, M), 0)
    draw = ImageDraw.Draw(im)
    for _ in range(count):
        x, y, a = random.random() * M, random.random() * M, random.random() * math.tau
        size, bend = random.uniform(*length) * K, random.uniform(-0.018, 0.018)
        steps, points = max(4, int(size / 6)), [(x, y)]
        for _ in range(steps):
            a += bend + random.uniform(-0.05, 0.05)
            x += math.cos(a) * size / steps
            y += math.sin(a) * size / steps
            points.append((x, y))
        ink, w = int(255 * random.uniform(*alpha)), max(1, round(random.uniform(*width) * K))
        for ox in (-M, 0, M):
            for oy in (-M, 0, M):
                draw.line([(px + ox, py + oy) for px, py in points], fill=ink, width=w, joint="curve")
    fiber = np.maximum(fiber, np.asarray(im, np.float32) / 255)


strands(520, (10, 34), (0.5, 0.6), (0.10, 0.30))
strands(150, (40, 120), (0.5, 0.9), (0.18, 0.45))
strands(26, (70, 170), (0.9, 1.5), (0.35, 0.75))
fine = Image.fromarray((fiber * 255).astype(np.uint8)).resize((N, N), Image.LANCZOS)
fine = np.asarray(fine, np.float32) / 255

# 종이의 얼룩과 발 자국
yy, xx = np.mgrid[0:N, 0:N] / N * math.tau
cloud = np.zeros((N, N))
for _ in range(26):
    kx, ky = noise.randint(-6, 7), noise.randint(-6, 7)
    if kx == 0 and ky == 0:
        continue
    cloud += np.cos(kx * xx + ky * yy + noise.rand() * 6.28) / (1 + math.hypot(kx, ky))
cloud = (cloud - cloud.min()) / (cloud.max() - cloud.min())
laid = 0.5 + 0.5 * np.cos(yy * 64)

alpha = np.clip(0.10 + 0.26 * cloud + 0.035 * laid + 0.07 * noise.rand(N, N) + 0.62 * fine, 0, 1)
tile = np.full((N, N, 4), 255, np.uint8)
tile[..., 3] = (alpha * 255).astype(np.uint8)
Image.fromarray(tile).save(OUT)
print(OUT)
