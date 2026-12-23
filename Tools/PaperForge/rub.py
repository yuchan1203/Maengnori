"""탁본에 쓰는 결 두 장을 굽는다. 둘 다 이어 붙여도 이음매가 보이지 않는 512 타일이다.

RubNoise.png  글자와 선을 흔들고 닳게 하는 값. R·G 잔 떨림, B 닳은 자리, A 느린 휘어짐. 색이 아니라 수이므로 sRGB를 끄고 들여온다.
Rubbing.png   먹방망이로 두드린 바탕. 고르지 않은 먹빛과 먹이 닿지 않은 흰 점이 있다.

쓰는 법: python Tools/PaperForge/rub.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Art/UI"
N = 512


def perlin(cells_x, cells_y, seed):
    """가장자리가 맞물리는 펄린 결 한 겹. 대략 -0.7에서 0.7."""
    rng = np.random.RandomState(seed)
    a = rng.rand(cells_y, cells_x) * 2 * np.pi
    gx, gy = np.cos(a), np.sin(a)
    y, x = np.mgrid[0:N, 0:N]
    u, v = (x + 0.5) * cells_x / N, (y + 0.5) * cells_y / N
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    fu, fv = u - i, v - j

    def corner(di, dj):
        ii, jj = (i + di) % cells_x, (j + dj) % cells_y
        return gx[jj, ii] * (fu - di) + gy[jj, ii] * (fv - dj)

    s, t = fu * fu * fu * (fu * (fu * 6 - 15) + 10), fv * fv * fv * (fv * (fv * 6 - 15) + 10)
    top = corner(0, 0) * (1 - s) + corner(1, 0) * s
    low = corner(0, 1) * (1 - s) + corner(1, 1) * s
    return top * (1 - t) + low * t


def fractal(cells, octaves, seed, ratio=1.0):
    """0에서 1 사이. 가운데가 0.5다."""
    out, amp = np.zeros((N, N)), 1.0
    for k in range(octaves):
        out += perlin(max(1, round(cells * 2 ** k)), max(1, round(cells * ratio * 2 ** k)), seed + 31 * k) * amp
        amp *= 0.5
    return (out + 1) / 2


def save(name, *channels):
    im = np.stack([np.clip(c * 255 + 0.5, 0, 255).astype(np.uint8) for c in channels], -1)
    Image.fromarray(im).save(OUT / name, optimize=True)


# 한 변 512에 놓이는 물결의 수. 0.30이면 세 화소마다 한 번 흔들린다
save("RubNoise.png", fractal(154, 2, 9), fractal(154, 2, 57), fractal(107, 3, 21, 0.91), fractal(23, 3, 4))

# 바탕. 천을 뭉친 먹방망이의 자국이 겹쳐 짙고 옅은 데가 생기고, 돌이 패인 자리와 젖은 종이가 접힌 금에는 먹이 닿지 않는다
rng = np.random.RandomState(12)
yy, xx = np.mgrid[0:N, 0:N]


def wrap(d):
    return (d + N / 2) % N - N / 2


daub = np.zeros((N, N))
for _ in range(210):
    cx, cy, r = rng.rand() * N, rng.rand() * N, rng.uniform(15, 34)
    d = np.sqrt(wrap(xx - cx) ** 2 + wrap(yy - cy) ** 2) / r
    # 방망이의 가장자리에 먹이 몰린다
    daub += rng.uniform(0.3, 1) * (np.exp(-d ** 6) - 0.55 * np.exp(-((d - 1) * 5) ** 2))
daub = (daub - daub.mean()) / daub.std()
cloud, grain = fractal(8, 5, 12, 1.3), fractal(150, 3, 77)
base = 0.060 + 0.085 * np.clip(cloud - 0.36, 0, 1) - 0.0065 * daub + 0.045 * (grain - 0.5)

# 패인 자리. 잘고 흐린 것이 떼로 모여 있고, 큰 것은 드물다
where = np.clip((fractal(13, 3, 91) - 0.50) * 7, 0, 1)
small = np.clip((fractal(128, 2, 5) - 0.66) * 9, 0, 1) * (0.25 + 0.75 * where)
large = np.clip((fractal(46, 3, 63) - 0.755) * 12, 0, 1)
light = 0.17 * small + 0.32 * large

# 접힌 금. 가늘게 끊기며 이어진다
for _ in range(5):
    x, y, a, long_ = rng.rand() * N, rng.rand() * N, rng.choice([0.15, 1.45, 1.7, 2.9]) + rng.uniform(-0.25, 0.25), rng.uniform(170, 420)
    turn = 0.0
    for k in range(int(long_ * 2)):
        turn = turn * 0.96 + rng.normal(0, 0.012)
        a += turn * 0.12
        x, y = x + np.cos(a) * 0.5, y + np.sin(a) * 0.5
        i, j = int(x) % N, int(y) % N
        t = k / (long_ * 2)
        light[j, i] = max(light[j, i], 0.20 * np.sin(t * np.pi) ** 0.5 * (0.35 + 0.65 * grain[j, i] * 1.6) * (cloud[(j * 3) % N, (i * 3) % N] > 0.40))

rgb = [np.clip(base, 0.025, 1) * k + light * m for k, m in ((0.97, 0.99), (1.0, 0.985), (1.09, 0.95))]
save("Rubbing.png", *rgb)
print("굽기 끝", [f"{p.name} {p.stat().st_size // 1024}KB" for p in (OUT / "RubNoise.png", OUT / "Rubbing.png")])
