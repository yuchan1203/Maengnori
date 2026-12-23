"""실행 파일 아이콘을 그린다. 먹빛 밤 위의 황금 연꽃 한 송이와 번지는 물결.

사용법: python Tools/IconForge/icon.py   (Pillow, numpy)
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.environ.get("ICON_OUT") or os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Game", "Art", "Icon", "icon.png")
N, SS = 1024, 2
S = N * SS
INK, NAVY, WASH = (10, 13, 20), (19, 28, 46), (52, 66, 90)
PAPER, GOLD, DEEP = (241, 232, 214), (242, 184, 75), (150, 92, 22)


def lerp(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


def lerp_i(a, b, t):
    return tuple(int(v) for v in lerp(a, b, t))


def petal(length, width, tip=0.62, n=80):
    """끝이 뾰족한 꽃잎의 윤곽. 밑동이 (0,0)이고 위로 자란다."""
    t = np.linspace(0, 1, n)
    w = width * np.sin(np.pi * t ** tip) * (1 - 0.18 * t)
    right = np.stack([w, -t * length], 1)
    left = np.stack([-w, -t * length], 1)[::-1]
    return np.concatenate([right, left])


def turn(p, deg, at):
    a = np.radians(deg)
    c, s = np.cos(a), np.sin(a)
    return [(at[0] + x * c - y * s, at[1] + x * s + y * c) for x, y in p]


def shade(mask, top, bottom, y0, y1):
    """마스크 안을 위아래 색으로 채운다."""
    y = np.clip((np.arange(S) - y0) / max(1, y1 - y0), 0, 1)[:, None, None]
    col = np.array(top)[None, None] * (1 - y) + np.array(bottom)[None, None] * y
    img = np.broadcast_to(col, (S, S, 3)).astype(np.uint8)
    out = Image.fromarray(img, "RGB").convert("RGBA")
    out.putalpha(mask)
    return out


def main():
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32) / S
    d = np.hypot(xx - 0.5, (yy - 0.52) * 1.05)
    t = np.clip(d / 0.72, 0, 1)[..., None]
    base = np.array(WASH) * 0.92 * (1 - t) ** 1.6 + np.array(INK) * (1 - (1 - t) ** 1.6)
    img = Image.fromarray(base.astype(np.uint8), "RGB").convert("RGBA")

    # 안개에 잠긴 달. 연꽃보다 어두워 윤곽을 받쳐 준다
    moon = Image.new("L", (S, S), 0)
    ImageDraw.Draw(moon).ellipse([S * 0.19, S * 0.10, S * 0.81, S * 0.72], fill=255)
    fade = np.clip(1.15 - (np.arange(S) / S - 0.10) / 0.60, 0, 1)[:, None]
    disc = shade(Image.fromarray((np.array(moon) * fade).astype(np.uint8)), lerp(WASH, PAPER, 0.42), lerp(NAVY, WASH, 0.6), S * 0.1, S * 0.72)
    halo = Image.new("RGBA", (S, S), lerp_i(WASH, PAPER, 0.3) + (0,))
    ImageDraw.Draw(halo).ellipse([S * 0.17, S * 0.08, S * 0.83, S * 0.74], fill=lerp_i(WASH, PAPER, 0.3) + (90,))
    img.alpha_composite(halo.filter(ImageFilter.GaussianBlur(60 * SS)))
    img.alpha_composite(disc)

    # 물결. 앞으로 갈수록 굵고 밝다
    cx, cy = S * 0.5, S * 0.735
    rings = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    g = ImageDraw.Draw(rings)
    for r, w, a in ((0.235, 15, 235), (0.355, 11, 150), (0.485, 8, 84)):
        box = [cx - r * S, cy - r * S * 0.36, cx + r * S, cy + r * S * 0.36]
        g.ellipse(box, outline=GOLD + (a,), width=int(w * SS))
    img.alpha_composite(rings.filter(ImageFilter.GaussianBlur(14 * SS)))
    img.alpha_composite(rings)

    # 연꽃의 빛
    glow = Image.new("RGBA", (S, S), (255, 196, 96, 0))
    ImageDraw.Draw(glow).ellipse([S * 0.24, S * 0.34, S * 0.76, S * 0.80], fill=(255, 196, 96, 130))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(92 * SS)))

    # 꽃잎. 바깥에서 안쪽으로 겹친다
    at = (S * 0.5, S * 0.742)
    layers = [
        ((-74, 74), 0.375, 0.074, lerp(DEEP, GOLD, 0.35), DEEP),
        ((-50, 50), 0.455, 0.088, lerp(GOLD, PAPER, 0.10), lerp(DEEP, GOLD, 0.35)),
        ((-26, 26), 0.515, 0.096, lerp(GOLD, PAPER, 0.42), lerp(DEEP, GOLD, 0.70)),
        ((0,), 0.555, 0.104, lerp(GOLD, PAPER, 0.92), lerp(GOLD, PAPER, 0.05)),
    ]
    for angles, length, width, top, bottom in layers:
        for a in angles:
            shape = turn(petal(length * S, width * S), a, at)
            m = Image.new("L", (S, S), 0)
            ImageDraw.Draw(m).polygon(shape, fill=255)
            y0 = min(p[1] for p in shape)
            # 겹친 잎 사이에 먹선을 남겨 작은 크기에서도 갈라져 보이게 한다
            edge = Image.new("RGBA", (S, S), (0, 0, 0, 0))
            ImageDraw.Draw(edge).line(shape + [shape[0]], fill=(34, 22, 10, 255), width=int(9 * SS), joint="curve")
            img.alpha_composite(edge)
            img.alpha_composite(shade(m, top, bottom, y0, at[1]))

    # 꽃술의 빛
    core = Image.new("RGBA", (S, S), (255, 246, 220, 0))
    ImageDraw.Draw(core).ellipse([S * 0.462, S * 0.64, S * 0.538, S * 0.735], fill=(255, 246, 220, 215))
    img.alpha_composite(core.filter(ImageFilter.GaussianBlur(24 * SS)))

    # 네 귀를 둥글린다
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, S - 1, S - 1], radius=int(S * 0.2), fill=255)
    a = np.minimum(np.array(img)[..., 3], np.array(m))
    img.putalpha(Image.fromarray(a))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    img.resize((N, N), Image.LANCZOS).save(OUT)


if __name__ == "__main__":
    main()
