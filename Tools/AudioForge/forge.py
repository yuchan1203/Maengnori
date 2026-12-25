"""맥놀이의 음악과 종, 두드림을 numpy로 합성한다. 나머지 소리는 eleven.py가 굽는다.

    python Tools/AudioForge/forge.py [이름 조각…]

이름 조각을 주면 그 소리만 다시 굽는다. 짧은 소리는 WAV, 긴 바탕음은 OGG로
Assets/_Game/Audio에 쓴다. 난수 씨앗이 고정돼 있어 몇 번을 돌려도 같은 소리가 나온다.
"""
import os
import subprocess
import sys
import wave
import zlib
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt, sosfiltfilt

SR = 44100
OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "_Game", "Audio")
C4 = 261.6256
# 궁 상 각 치 우 = 도 레 미 솔 라. 어느 둘이 겹쳐도 어울린다
STEP = {"C": 0, "D": 2, "E": 4, "G": 7, "A": 9}


def hz(name):
    """'A3' 같은 이름을 진동수로."""
    return C4 * 2 ** ((STEP[name[0]] + 12 * (int(name[1]) - 4)) / 12)


def rng(name):
    return np.random.default_rng(zlib.crc32(name.encode()))


def tt(sec):
    return np.arange(int(sec * SR)) / SR


def env(t, attack, decay, curve=1.0):
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    a = a * a * (3 - 2 * a)
    return a * np.exp(-np.maximum(t - attack, 0) / decay * curve)


def lp(x, f, order=2):
    return sosfilt(butter(order, min(f, SR * 0.45), "low", fs=SR, output="sos"), x, axis=0)


def hp(x, f, order=2):
    return sosfilt(butter(order, f, "high", fs=SR, output="sos"), x, axis=0)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, min(hi, SR * 0.45)], "band", fs=SR, output="sos"), x, axis=0)


def fade_out(x, sec=0.05):
    n = min(len(x), int(sec * SR))
    w = np.linspace(1, 0, n) ** 1.5
    x = x.copy()
    x[-n:] *= w if x.ndim == 1 else w[:, None]
    return x


def norm(x, peak=0.9):
    return x / max(1e-9, np.abs(x).max()) * peak


def st(x):
    return np.stack([x, x], 1) if x.ndim == 1 else x


def pad_to(x, sec):
    n = int(sec * SR)
    if len(x) >= n:
        return x[:n]
    z = np.zeros((n,) + x.shape[1:])
    z[: len(x)] = x
    return z


def mix(dst, src, at, gain=1.0, pan=0.0):
    """dst(스테레오)에 src를 at초 자리에 얹는다."""
    i = int(at * SR)
    if i >= len(dst):
        return
    s = st(src)[: len(dst) - i]
    l, r = np.cos((pan + 1) * np.pi / 4) * 1.414, np.sin((pan + 1) * np.pi / 4) * 1.414
    dst[i : i + len(s), 0] += s[:, 0] * gain * l
    dst[i : i + len(s), 1] += s[:, 1] * gain * r


def wrap(dst, src, at, gain=1.0, pan=0.0):
    """끝을 넘친 꼬리를 앞으로 돌려, 되풀이해도 이음매가 없게 얹는다."""
    n = len(dst)
    s = st(src)
    idx = (int(at * SR) + np.arange(len(s))) % n
    l, r = np.cos((pan + 1) * np.pi / 4) * 1.414, np.sin((pan + 1) * np.pi / 4) * 1.414
    np.add.at(dst[:, 0], idx, s[:, 0] * gain * l)
    np.add.at(dst[:, 1], idx, s[:, 1] * gain * r)


# ─── 울림 공간 ────────────────────────────────────────────────────────


def lake_ir(sec=2.6, bright=5200, seed="lake"):
    """산에 둘러싸인 호수. 처음엔 듬성하고 갈수록 고르며 높은 소리부터 사라진다."""
    r = rng(seed)
    t = tt(sec)
    out = []
    for _ in range(2):
        n = r.standard_normal(len(t))
        dense = np.clip(t / 0.12, 0, 1)
        hi = lp(n, bright) * np.exp(-t / (sec * 0.10))
        mid = bp(n, 220, 2200) * np.exp(-t / (sec * 0.20)) * 1.2
        low = lp(n, 420) * np.exp(-t / (sec * 0.24)) * 1.4
        x = (hi + mid + low) * dense
        for k in range(7):
            i = int((0.018 + 0.026 * k + r.random() * 0.02) * SR)
            x[i] += (1.6 - k * 0.18) * r.choice([-1, 1])
        out.append(hp(x, 90))
    ir = np.stack(out, 1)
    return ir / np.sqrt((ir ** 2).sum(0))


def reverb(x, wet, sec=2.6, tail=None, bright=5200):
    ir = lake_ir(sec, bright)
    s = st(x)
    if tail is not None:
        s = pad_to(s, len(s) / SR + tail)
    w = np.stack([fftconvolve(s[:, c], ir[:, c])[: len(s)] for c in range(2)], 1)
    return s * (1 - wet * 0.4) + w * wet


def mono(x):
    return x.mean(1) if x.ndim == 2 else x


# ─── 다섯 음의 악기 ───────────────────────────────────────────────────


def bell(f, sec=3.0, bright=1.0, beat=0.7, decay=1.0):
    """쇠종. 짝지은 두 부분음이 조금 어긋나 맥놀이가 생긴다."""
    t = tt(sec)
    x = np.zeros_like(t)
    parts = [(0.5, 0.40, 2.6), (1.0, 1.0, 2.0), (1.19, 0.32, 1.3), (1.5, 0.22, 1.0), (2.0, 0.55, 1.15),
             (2.52, 0.20, 0.7), (3.02, 0.16, 0.55), (4.1, 0.13, 0.38), (5.4, 0.08, 0.24), (6.8, 0.05, 0.16)]
    for r, a, d in parts:
        if f * r > 15000:
            continue
        a *= bright if r > 1.6 else 1
        e = env(t, 0.003 if r > 1.5 else 0.008, d * decay)
        df = beat * (0.5 if r < 1.1 else 1)
        x += a * e * (0.56 * np.sin(2 * np.pi * (f * r - df / 2) * t) + 0.44 * np.sin(2 * np.pi * (f * r + df / 2) * t + 0.3))
    n = rng(f"bell{f:.1f}").standard_normal(len(t)) * np.exp(-t / 0.006)
    return x + bp(n, 1500, 7000) * 0.10 * bright


def gung(f, sec=3.0):
    return norm(lp(bell(f, sec, 0.75, 0.8), 6500), 0.8)


def sang(f, sec=2.2):
    """편경. 돌로 만든 막대라 부분음이 넓게 벌어지고 짧게 빛난다."""
    t = tt(sec)
    x = np.zeros_like(t)
    for r, a, d in [(1, 1.0, 0.95), (2.76, 0.42, 0.42), (5.40, 0.24, 0.20), (8.93, 0.10, 0.09), (2.0, 0.10, 0.6)]:
        if f * r < 16000:
            x += a * env(t, 0.0015, d) * np.sin(2 * np.pi * f * r * t * (1 + 0.0004 * np.exp(-t / 0.02)))
    x += 0.10 * env(t, 0.001, 0.7) * np.sin(2 * np.pi * (f + 1.1) * t)
    n = rng(f"sang{f:.1f}").standard_normal(len(t)) * np.exp(-t / 0.003)
    return norm(x + hp(n, 3000) * 0.12, 0.72)


def u(f, sec=2.6):
    """물 채운 잔. 부드럽게 일어나 살짝 가라앉고, 물방울이 하나 튄다."""
    t = tt(sec)
    drop = 1 + 0.018 * np.exp(-t / 0.05)
    vib = 1 + 0.0022 * np.sin(2 * np.pi * 4.6 * t) * np.clip(t / 0.5, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * drop * vib) / SR
    x = env(t, 0.022, 1.0) * np.sin(ph) + 0.20 * env(t, 0.03, 0.6) * np.sin(2 * ph + 0.4) + 0.06 * env(t, 0.02, 0.3) * np.sin(3.01 * ph)
    tb = tt(0.10)
    blip = np.sin(2 * np.pi * np.cumsum(f * 2 * (1 + 1.3 * tb / 0.10)) / SR) * np.exp(-tb / 0.022) * np.clip(tb / 0.003, 0, 1)
    x[: len(tb)] += blip * 0.30
    return norm(x, 0.78)


def gak(f, sec=1.1):
    """속 빈 나무."""
    t = tt(sec)
    x = np.zeros_like(t)
    for r, a, d in [(1, 1.0, 0.24), (3.93, 0.34, 0.075), (9.2, 0.12, 0.028), (0.5, 0.16, 0.16)]:
        if f * r < 15000:
            x += a * env(t, 0.0012, d) * np.sin(2 * np.pi * f * r * t)
    n = rng(f"gak{f:.1f}").standard_normal(len(t))
    x += bp(n, f * 1.4, f * 4.5) * np.exp(-t / 0.010) * 0.30
    return norm(x, 0.85)


def chi(f, sec=2.6):
    """가야금. 뜯고 나서 줄을 살짝 눌러 떤다."""
    n = int(sec * SR)
    r = rng(f"chi{f:.1f}")
    period = SR / f
    size = int(period)
    exc = lp(r.uniform(-1, 1, size), 5200, 1)
    # 줄의 13% 자리를 뜯는다
    k = max(1, int(size * 0.13))
    exc = exc - np.roll(exc, k) * 0.9
    buf = exc.copy()
    out = np.zeros(n)
    damp = 0.9965 ** (f / 220) * 0.9992
    prev = 0.0
    # 순환 지연선을 덩어리로 돌린다
    pos = 0
    while pos < n:
        m = min(size, n - pos)
        out[pos : pos + m] = buf[:m]
        nxt = np.empty(size)
        shifted = np.concatenate(([buf[-1]], buf[:-1]))
        nxt = damp * (0.62 * buf + 0.38 * shifted)
        buf = nxt
        pos += m
    # 지연선의 정수 길이가 낸 음높이 오차와 농현을 다시 읽어 맞춘다
    t = np.arange(n) / SR
    fact = f * size / SR * 1.0
    bend = 1 + 0.006 * np.sin(2 * np.pi * 5.1 * t) * np.clip((t - 0.18) / 0.35, 0, 1) * np.exp(-t / 1.2)
    rd = np.cumsum(fact * bend)
    x = np.interp(rd, np.arange(n), out, right=0)
    body = bp(x, 180, 900) * 0.6
    return norm((x + body) * env(t, 0.001, 1.5), 0.85)


# 악보가 쓰는 음. 놀이의 차례(궁 상 우 각 치)로 낮은 옥타브부터 센다
SONG = [letter + str(o) for o in (3, 4, 5) for letter in "CDAEG"]


def even_out(x, rms, sec=0.4):
    """뜯은 직후 sec초의 크기를 맞춘다. 높이가 달라도 가락이 고르게 들린다."""
    head = hp(mono(x), 160)[: int(sec * SR)]
    x = x * (rms / np.sqrt((head ** 2).mean() + 1e-12))
    return x * min(1, 0.86 / np.abs(x).max())


def song(k):
    """악보의 줄. 두 줄을 나란히 매어 함께 뜯는다. 아주 조금 어긋나 끝이 천천히 일렁인다."""
    f = hz(SONG[k - 1])
    sec = 3.6 if k <= 5 else 3.0 if k <= 10 else 2.4
    t = tt(sec)
    a, b = chi(f, sec), chi(f * 1.0018, sec)
    x = 0.70 * a + 0.38 * b
    # 오동나무 울림통이 받치는 몸통 소리와 손끝이 줄을 놓는 소리
    x += 0.32 * env(t, 0.005, 0.55 * (262 / f) ** 0.35) * np.sin(2 * np.pi * f * t)
    x += bp(a, 110, 420) * 0.45
    n = rng(f"pluck{k}").standard_normal(len(t))
    x += bp(n, 700, 3400) * np.exp(-t / 0.007) * 0.16
    x = lp(x, 3600 + 1.8 * f, 1)
    x = mono(reverb(pad_to(norm(x, 0.8), sec + 1.2), 0.24, 2.2, bright=4200))
    return fade_out(even_out(x, 0.16), 0.5)


def boat_flute(note):
    """조각배의 대금 한 음. 숨이 먼저 새고, 갈대청이 얇게 떤다."""
    f = hz(note)
    sec = 0.95
    x = flute(f, sec, slide=f * 0.965, soft=0.03)
    t = np.arange(len(x)) / SR
    buzz = hp(np.tanh(3.2 * x), f * 3.5) * 0.16 * np.clip((t - 0.05) / 0.12, 0, 1)
    n = rng("breath" + note).standard_normal(len(x))
    chiff = bp(n, f * 0.9, f * 3.2) * np.exp(-t / 0.045) * 0.22
    y = (x + buzz + chiff) * (0.35 + 0.65 * np.exp(-np.maximum(t - 0.30, 0) / 0.55))
    return fade_out(even_out(reverb(pad_to(y, sec + 1.9), 0.42, 2.8, bright=3800), 0.15, 0.6), 0.6)


def ghost(f, sec=5.0):
    """여운꽃. 멀리서 누군가 그릇을 문지르는 소리."""
    t = tt(sec)
    x = np.zeros_like(t)
    for r, a, d in [(1, 1, 1.9), (2.005, 0.34, 1.3), (2.72, 0.20, 1.1), (4.02, 0.08, 0.7)]:
        for s in (-1, 1):
            x += a * 0.5 * env(t, 0.13, d) * np.sin(2 * np.pi * (f * r + s * 0.55) * t + s)
    air = bp(rng(f"gh{f:.1f}").standard_normal(len(t)), f * 0.98, f * 1.02 + 8, 1) * env(t, 0.25, 1.1)
    return norm(x + air / max(1e-6, np.abs(air).max()) * 0.24, 0.7)


# ─── 두드림과 사건 ────────────────────────────────────────────────────


def plip(f0, f1, sec, a=1.0):
    t = tt(sec)
    f = f0 + (f1 - f0) * (t / sec) ** 0.7
    return a * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.clip(t / 0.002, 0, 1) * np.exp(-t / (sec * 0.28))


def tap():
    x = np.zeros((int(0.9 * SR), 2))
    mix(x, plip(420, 980, 0.13), 0, 0.55)
    mix(x, plip(760, 1650, 0.07), 0.045, 0.22, 0.3)
    t = tt(0.5)
    mix(x, env(t, 0.002, 0.09) * np.sin(2 * np.pi * 131 * t * (1 + 0.5 * np.exp(-t / 0.02))), 0, 0.55)
    n = rng("tap").standard_normal(int(0.2 * SR))
    mix(x, bp(n, 1800, 7000) * np.exp(-tt(0.2) / 0.02), 0, 0.10)
    return norm(reverb(x, 0.35, 1.6), 0.8)


def ink_dab(n):
    """솜을 싼 먹방망이가 젖은 종이에 닿는 소리. 맑은 음 없이 짧고 폭신하다."""
    sec = 0.32
    t = tt(sec)
    noise = rng(f"dab{n}").standard_normal(len(t))
    low = 92 + 9 * n
    x = np.sin(2 * np.pi * np.cumsum(low + 70 * np.exp(-t / 0.009)) / SR) * env(t, 0.004, 0.030)
    x += bp(noise, 160, 820) * env(t, 0.003, 0.020) * 1.5
    x += bp(noise, 1500, 4200) * env(t, 0.002, 0.009) * 0.22
    return norm(fade_out(mono(reverb(x, 0.10, 0.6)), 0.08), 0.7)


def grit(name, sec, rate, shape=None):
    """알갱이가 긁히고 구르는 결. 1초에 rate개쯤 튀고, shape가 큰 데서 더 잦고 세다."""
    r = rng(name)
    n = int(sec * SR)
    w = np.ones(n) if shape is None else shape[:n]
    hit = r.random(n) < rate / SR * w
    return hit * r.exponential(1.0, n) * r.choice([-1, 1], n) * w


def broom(n):
    """싸리비가 언 눈을 쓰는 소리. 가지 끝이 얼음 알갱이를 넘을 때마다 짧게 튄다."""
    sec = 0.55
    t = tt(sec)
    stroke = np.sin(np.pi * np.clip(t / (0.34 + 0.03 * n), 0, 1)) ** 1.3
    x = bp(grit(f"broom{n}a", sec, 2600, stroke), 2100, 7800, 1) * 1.5
    x += bp(grit(f"broom{n}b", sec, 520, stroke), 650, 2400, 1) * 2.2
    x += bp(rng(f"broom{n}").standard_normal(len(t)), 260, 900) * stroke * 0.16
    # 튀는 알갱이 하나가 전체 크기를 정하지 않게 고르게 눌러 담는다. 그래야 셋의 크기가 같다
    x = np.tanh(x / np.sqrt((x ** 2).mean()) * 0.24)
    return norm(fade_out(mono(reverb(x, 0.12, 0.8)), 0.08), 0.62)


def earth(n):
    """손바닥으로 젖은 흙을 다독이는 소리. 모서리 없이 둥글게 닿고, 눌린 흙의 부스러기가 뒤따라 구른다.
    박자를 알려 주는 소리라 낮은 쪽에만 힘을 두지 않는다. 노트북 스피커에서도 음악 위로 들려야 한다."""
    sec = 0.46
    t = tt(sec)
    noise = rng(f"earth{n}").standard_normal(len(t))
    x = np.sin(2 * np.pi * np.cumsum(88 + 12 * n + 60 * np.exp(-t / 0.018)) / SR) * env(t, 0.005, 0.060) * 0.4
    x += lp(bp(noise, 190, 560), 700) * env(t, 0.010, 0.044) * 3.8
    x += bp(noise, 480, 1100) * env(t, 0.012, 0.030) * 1.5
    crumbs = np.exp(-t / 0.09) * np.clip((t - 0.04) / 0.06, 0, 1)
    x += bp(grit(f"earth{n}c", sec, 700, crumbs), 900, 3000) * 0.8
    return norm(np.tanh(fade_out(mono(reverb(norm(x, 0.8), 0.06, 0.5)), 0.08)), 0.8)


def collar():
    """개 목에 단 쇠방울. 안의 구슬이 쉴 새 없이 부딪는다. 길게 우는 호수의 종과 헷갈리지 않게 음도 여운도 없이 짧게 끊는다."""
    r = rng("collar")
    x = np.zeros((int(0.9 * SR), 2))
    t = tt(0.3)
    for at, g in [(0, 1), (0.046, 0.5), (0.088, 0.8), (0.150, 0.45), (0.196, 0.7), (0.262, 0.35), (0.318, 0.45), (0.402, 0.22), (0.470, 0.12)]:
        ring = sum(r.uniform(0.4, 1) * np.sin(2 * np.pi * f * r.uniform(0.997, 1.003) * t + r.uniform(0, 6)) * np.exp(-t / d)
                   for f, d in [(2310, 0.050), (3170, 0.060), (4390, 0.045), (5640, 0.030), (7130, 0.020)])
        ring += bp(r.standard_normal(len(t)), 3000, 9000) * np.exp(-t / 0.003) * 1.2
        mix(x, ring * np.clip(t / 0.0006, 0, 1), at, g, r.uniform(-0.2, 0.2))
    return norm(fade_out(reverb(x, 0.14, 0.9), 0.2), 0.5)


def splash(n):
    """물에 뛰어드는 소리. 첫째는 개가 온몸으로 풍덩 들어가고, 둘째는 막대가 가볍게 떨어진다."""
    big = n == 1
    sec = 1.5 if big else 0.9
    x = np.zeros((int(sec * SR), 2))
    t = tt(0.8)
    r = rng(f"splash{n}")
    noise = r.standard_normal(len(t))
    if big:
        mix(x, np.sin(2 * np.pi * np.cumsum(74 + 130 * np.exp(-t / 0.05)) / SR) * env(t, 0.006, 0.11), 0, 0.8)
        mix(x, bp(noise, 150, 620) * env(t, 0.014, 0.13), 0, 1.5)
        mix(x, bp(noise, 800, 5200) * env(t, 0.045, 0.17), 0.01, 0.42)
    else:
        mix(x, bp(noise, 420, 2600) * env(t, 0.005, 0.045), 0, 0.9)
    # 거품이 올라오고 튄 물방울이 떨어진다
    for _ in range(26 if big else 9):
        f = r.uniform(170, 520) if big else r.uniform(380, 900)
        mix(x, plip(f, f * r.uniform(1.4, 2.1), r.uniform(0.05, 0.13)), 0.08 + r.exponential(0.16 if big else 0.07), r.uniform(0.08, 0.30), r.uniform(-0.6, 0.6))
    for _ in range(16 if big else 6):
        f = r.uniform(900, 2300)
        mix(x, plip(f, f * r.uniform(1.2, 1.7), r.uniform(0.02, 0.05)), 0.22 + r.exponential(0.22), r.uniform(0.02, 0.09), r.uniform(-0.8, 0.8))
    return norm(fade_out(reverb(x, 0.24, 1.5), 0.25), 0.8 if big else 0.6)


def lap(n):
    """손이나 발로 물을 미는 찰랑임. 물방울 없이 물이 밀려났다가 한 번 되돌아온다."""
    x = np.zeros((int(1.0 * SR), 2))
    t = tt(0.8)
    r = rng(f"lap{n}")
    noise, slow = r.standard_normal(len(t)), lp(r.standard_normal(len(t)), 14)
    # 고르지 않은 물결의 결. 크기가 느리게 일렁인다
    sway = 1 + 0.55 * slow / (np.abs(slow).max() + 1e-9)
    push = np.exp(-((t - 0.13) / 0.075) ** 2) + 0.45 * np.exp(-((t - 0.36 - 0.03 * n) / 0.10) ** 2)
    mix(x, bp(noise, 230, 820) * push * sway, 0, 1.0, -0.15)
    mix(x, bp(noise, 820, 2600) * np.roll(push, int(0.03 * SR)) * sway, 0, 0.26, 0.2)
    return norm(fade_out(reverb(x, 0.22, 1.3), 0.2), 0.6)


def heavy():
    sec = 3.6
    x = np.zeros((int(sec * SR), 2))
    t = tt(sec)
    boom = np.sin(2 * np.pi * np.cumsum(58 + 70 * np.exp(-t / 0.05)) / SR) * env(t, 0.003, 0.42)
    mix(x, boom, 0, 1.0)
    mix(x, bell(hz("C3"), sec, 0.8, 1.2, 0.9), 0, 0.50)
    mix(x, bell(hz("G3"), sec, 0.5, 1.6, 0.6), 0.01, 0.18)
    n = rng("heavy").standard_normal(len(t))
    mix(x, bp(n, 300, 3200) * np.exp(-t / 0.16) * np.clip(t / 0.01, 0, 1), 0, 0.26)
    r = rng("heavyd")
    for _ in range(26):
        mix(x, plip(r.uniform(500, 1500), r.uniform(1200, 3200), r.uniform(0.03, 0.09)), 0.05 + r.exponential(0.16), r.uniform(0.03, 0.12), r.uniform(-0.8, 0.8))
    return norm(fade_out(reverb(x, 0.42, 3.0), 0.5), 0.92)


def stone_hit():
    sec = 0.7
    t = tt(sec)
    r = rng("hit")
    n = r.standard_normal(len(t))
    x = np.sin(2 * np.pi * np.cumsum(95 + 120 * np.exp(-t / 0.012)) / SR) * env(t, 0.001, 0.07)
    x += bp(n, 900, 4200) * np.exp(-t / 0.012) * 0.6
    for d, g in [(0.012, 0.5), (0.027, 0.36), (0.050, 0.22), (0.082, 0.12)]:
        i = int(d * SR)
        x[i:] += bp(n, 1600, 7000)[: len(t) - i] * np.exp(-t[: len(t) - i] / 0.005) * g
    return norm(mono(reverb(x, 0.25, 1.2)), 0.75)


def stone_break():
    sec = 6.5
    x = np.zeros((int(sec * SR), 2))
    t = tt(sec)
    r = rng("break")
    n1, n2 = r.standard_normal(len(t)), r.standard_normal(len(t))
    mix(x, np.sin(2 * np.pi * np.cumsum(38 + 110 * np.exp(-t / 0.06)) / SR) * env(t, 0.002, 0.75), 0, 1.0)
    mix(x, lp(n1, 260) * np.exp(-t / 1.1), 0, 1.3)
    mix(x, np.stack([bp(n1, 700, 6000), bp(n2, 700, 6000)], 1) * (np.exp(-t / 0.05) * 0.9 + np.exp(-t / 0.45) * 0.14)[:, None], 0, 0.7)
    for _ in range(46):
        at = r.exponential(0.42)
        s = bp(r.standard_normal(int(0.06 * SR)), r.uniform(500, 1800), r.uniform(2600, 7500)) * np.exp(-tt(0.06) / r.uniform(0.003, 0.012))
        mix(x, s, at, r.uniform(0.15, 0.7) * np.exp(-at), r.uniform(-0.9, 0.9))
    for k, note in enumerate(["C3", "G3", "C4", "D4", "G4", "C5", "E5", "A5"]):
        mix(x, bell(hz(note), sec - 0.4, 0.8, 0.9, 1.5), 0.16 + k * 0.075, 0.34 * 0.9 ** k, (-1) ** k * 0.45)
    return norm(fade_out(reverb(x, 0.55, 4.2), 1.2), 0.95)


def stone_rise():
    sec = 3.6
    t = tt(sec)
    r = rng("rise")
    sw = np.sin(np.pi * np.clip(t / sec, 0, 1)) ** 1.3
    x = np.zeros((len(t), 2))
    for c in range(2):
        n = r.standard_normal(len(t))
        x[:, c] = lp(n, 140, 3) * 3.0 * sw * (1 + 0.5 * np.sin(2 * np.pi * 5.3 * t + c)) + bp(n, 250, 1300) * 0.22 * sw
    for _ in range(60):
        mix(x, plip(r.uniform(180, 500), r.uniform(500, 1200), r.uniform(0.05, 0.16)), r.uniform(0.2, 3.0), r.uniform(0.02, 0.09), r.uniform(-0.8, 0.8))
    return norm(fade_out(reverb(x, 0.25, 2.0), 0.4), 0.7)


def fever_start():
    sec = 5.5
    x = np.zeros((int(sec * SR), 2))
    t = tt(sec)
    # 두 종이 조금씩 어긋나 커다란 맥놀이를 만든다
    for f, g in [(hz("C3"), 0.7), (hz("G3"), 0.45), (hz("C4"), 0.45), (hz("E4"), 0.25), (hz("C5"), 0.2)]:
        e = env(t, 0.02, 1.7)
        l = np.sin(2 * np.pi * (f - 1.6) * t) + np.sin(2 * np.pi * (f + 1.6) * t)
        rr = np.sin(2 * np.pi * (f - 1.6) * t + 0.4) + np.sin(2 * np.pi * (f + 1.6) * t - 0.5)
        x += np.stack([l, rr], 1) * (e * g * 0.5)[:, None]
    for k, note in enumerate(["G3", "C4", "D4", "E4", "G4", "A4", "C5", "D5", "E5", "G5"]):
        mix(x, sang(hz(note), 1.6), 0.03 + k * 0.045, 0.20, -0.6 + k * 0.13)
    boom = np.sin(2 * np.pi * np.cumsum(46 + 80 * np.exp(-t / 0.05)) / SR) * env(t, 0.003, 0.6)
    mix(x, boom, 0, 0.8)
    return norm(fade_out(reverb(x, 0.45, 3.4), 1.0), 0.92)


def big_bell(f=66.0, sec=16.0):
    """범종. 바탕음 둘이 0.35Hz 어긋나 3초마다 숨을 쉰다."""
    t = tt(sec)
    x = np.zeros((len(t), 2))
    parts = [(1.0, 1.0, 9.0, 0.35), (2.62, 0.75, 5.2, 0.22), (1.98, 0.22, 4.0, 0.5), (3.43, 0.30, 3.0, 0.6), (4.55, 0.24, 2.2, 0.8), (5.68, 0.20, 1.6, 1.1),
             (7.02, 0.16, 1.1, 1.3), (8.35, 0.12, 0.8, 1.7), (9.9, 0.09, 0.55, 2.1), (12.2, 0.06, 0.35, 2.4), (15.1, 0.04, 0.22, 3.0)]
    for r, a, d, b in parts:
        e = env(t, 0.004 if r > 2.7 else 0.018, d)
        for c, ph in enumerate((0.0, 0.7)):
            x[:, c] += a * e * (0.55 * np.sin(2 * np.pi * (f * r - b / 2) * t + ph) + 0.45 * np.sin(2 * np.pi * (f * r + b / 2) * t + ph * 1.7))
    n = rng("bigbell").standard_normal(len(t))
    mix(x, lp(n, 900) * np.exp(-t / 0.035), 0, 1.0)
    mix(x, bp(n, 900, 5200) * np.exp(-t / 0.014), 0, 0.35)
    return norm(fade_out(reverb(x, 0.38, 5.0), 3.0), 0.95)


def wind_bell():
    sec = 3.4
    x = np.zeros((int(sec * SR), 2))
    r = rng("wind")
    t0 = 0.0
    for k in range(5):
        f = hz(["E6", "G6", "A6", "D6", "E6"][k]) * (1 + r.uniform(-0.004, 0.004))
        t = tt(2.2)
        s = sum(a * env(t, 0.001, d) * np.sin(2 * np.pi * f * q * t) for q, a, d in [(1, 1, 0.75), (2.32, 0.4, 0.34), (4.25, 0.18, 0.14)])
        mix(x, s, t0, [0.7, 0.42, 0.55, 0.3, 0.2][k], r.uniform(-0.6, 0.6))
        t0 += r.uniform(0.07, 0.26)
    return norm(fade_out(reverb(x, 0.42, 2.6), 0.5), 0.55)


def cloud_gong():
    """운판. 얇은 쇠판이라 부분음이 촘촘하고 떨린다."""
    sec = 4.0
    t = tt(sec)
    r = rng("cloud")
    x = np.zeros((len(t), 2))
    for k in range(26):
        f = 190 * (1 + k * 0.62 + r.uniform(-0.12, 0.12))
        d = 1.7 / (1 + k * 0.16)
        a = 1.0 / (1 + k * 0.30)
        for c in range(2):
            x[:, c] += a * env(t, 0.002 + 0.03 * (k > 8), d) * np.sin(2 * np.pi * f * t + r.uniform(0, 6)) * (1 + 0.25 * np.sin(2 * np.pi * r.uniform(2, 6) * t))
    n = r.standard_normal(len(t))
    mix(x, bp(n, 1200, 8000) * np.exp(-t / 0.02), 0, 0.5)
    return norm(fade_out(reverb(x, 0.40, 3.0), 0.7), 0.72)


def drum():
    """법고. 가죽이 깊게 눌렸다 돌아온다."""
    sec = 3.0
    t = tt(sec)
    x = np.zeros((len(t), 2))
    f = 62 + 46 * np.exp(-t / 0.035)
    s = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(t, 0.002, 0.40) + 0.45 * np.sin(2 * np.pi * np.cumsum(f * 1.59) / SR) * env(t, 0.002, 0.18)
    s += 0.25 * np.sin(2 * np.pi * np.cumsum(f * 2.14) / SR) * env(t, 0.002, 0.12)
    mix(x, s, 0, 1)
    n = rng("drum").standard_normal(len(t))
    mix(x, bp(n, 160, 1500) * np.exp(-t / 0.022), 0, 0.8)
    return norm(fade_out(reverb(x, 0.45, 3.2), 0.6), 0.92)


def silence():
    """소리를 빨아들인다."""
    sec = 2.2
    t = tt(sec)
    r = rng("silence")
    x = np.zeros((len(t), 2))
    up = np.clip(t / 0.75, 0, 1) ** 3 * (t < 0.75)
    down = (t >= 0.75) * np.exp(-(t - 0.75) / 0.28)
    for c in range(2):
        n = r.standard_normal(len(t))
        x[:, c] = bp(n, 300, 2600) * up * 0.7 + lp(n, 200) * down * 2.6
    x += (np.sin(2 * np.pi * np.cumsum(150 - 62 * np.clip(t / 1.2, 0, 1)) / SR) * (up + down) * 0.6)[:, None]
    return norm(fade_out(reverb(x, 0.25, 2.0), 0.3), 0.6)


def still():
    """고요에 드는 숨. 음이 하나씩 물에 잠긴다."""
    sec = 6.5
    x = np.zeros((int(sec * SR), 2))
    for k, note in enumerate(["E5", "D5", "C5", "A4", "G4", "E4", "C4"]):
        mix(x, u(hz(note), 3.2), k * 0.20, 0.34, 0.6 - k * 0.2)
    mix(x, bell(hz("C3"), 5.0, 0.5, 0.6, 1.6), 1.45, 0.62)
    t = tt(sec)
    n = bp(rng("still").standard_normal(len(t)), 200, 1500) * np.exp(-((t - 1.2) / 0.9) ** 2)
    mix(x, n, 0, 0.30)
    return norm(fade_out(reverb(x, 0.55, 4.5), 1.5), 0.8)


def star_lit():
    sec = 3.2
    x = np.zeros((int(sec * SR), 2))
    for k, note in enumerate(["G5", "C6", "D6", "G6", "A6"]):
        mix(x, sang(hz(note), 1.8), k * 0.055, 0.36 - k * 0.03, -0.5 + k * 0.25)
    mix(x, ghost(hz("C5"), 3.0), 0.05, 0.35)
    return norm(fade_out(reverb(x, 0.50, 3.0), 0.7), 0.7)


def visitor_catch():
    sec = 2.4
    x = np.zeros((int(sec * SR), 2))
    for k, note in enumerate(["C5", "E5", "G5", "A5", "C6", "E6"]):
        mix(x, chi(hz(note), 1.6), k * 0.062, 0.45, -0.6 + k * 0.24)
        mix(x, sang(hz(note), 1.2), k * 0.062, 0.18, 0.6 - k * 0.24)
    return norm(fade_out(reverb(x, 0.35, 2.4), 0.5), 0.8)


def target_done():
    sec = 3.6
    x = np.zeros((int(sec * SR), 2))
    r = rng("target")
    for k in range(16):
        mix(x, plip(r.uniform(900, 2200), r.uniform(1800, 4200), r.uniform(0.03, 0.07)), r.uniform(0, 0.5), r.uniform(0.05, 0.2), r.uniform(-0.8, 0.8))
    for k, note in enumerate(["C4", "G4", "C5", "E5", "G5"]):
        mix(x, ghost(hz(note), 3.4), 0.10 + k * 0.07, 0.34, -0.5 + k * 0.25)
        mix(x, sang(hz(note) * 2, 1.4), 0.10 + k * 0.07, 0.12)
    return norm(fade_out(reverb(x, 0.45, 3.0), 0.8), 0.75)


# ─── 화면 소리 ────────────────────────────────────────────────────────


def ui_hover():
    t = tt(0.06)
    return norm(env(t, 0.001, 0.008) * np.sin(2 * np.pi * 1450 * t), 0.22)


def ui_click():
    t = tt(0.18)
    x = env(t, 0.001, 0.022) * np.sin(2 * np.pi * 620 * t) + 0.4 * env(t, 0.001, 0.01) * np.sin(2 * np.pi * 1710 * t)
    return norm(x + bp(rng("click").standard_normal(len(t)), 900, 3600) * np.exp(-t / 0.004) * 0.4, 0.5)


def ui_buy():
    x = np.zeros((int(1.0 * SR), 2))
    mix(x, plip(520, 1250, 0.09), 0, 0.5)
    mix(x, sang(hz("G5"), 0.8), 0.025, 0.35, -0.2)
    mix(x, sang(hz("C6"), 0.8), 0.075, 0.28, 0.2)
    return norm(mono(fade_out(reverb(x, 0.25, 1.4), 0.2)), 0.55)


def ui_deny():
    t = tt(0.25)
    x = env(t, 0.002, 0.045) * np.sin(2 * np.pi * np.cumsum(170 - 60 * t / 0.25) / SR)
    x += 0.5 * np.roll(x, int(0.075 * SR)) * (t > 0.075)
    return norm(lp(x, 900), 0.5)


def swish(up):
    sec = 0.42
    t = tt(sec)
    n = rng("swish").standard_normal(len(t))
    p = t / sec if up else 1 - t / sec
    out = np.zeros_like(t)
    for k in range(6):
        c = 500 * 2 ** (k * 0.55)
        w = np.exp(-((p * 5 - k) / 1.1) ** 2)
        out += bp(n, c, c * 1.8) * w
    return norm(out * np.sin(np.pi * t / sec) ** 0.8, 0.30)


def achievement():
    sec = 3.0
    x = np.zeros((int(sec * SR), 2))
    for k, note in enumerate(["G4", "C5", "E5"]):
        mix(x, bell(hz(note), 2.6, 0.9, 1.0, 0.8), k * 0.11, 0.42, -0.3 + k * 0.3)
    return norm(fade_out(reverb(x, 0.38, 2.6), 0.6), 0.6)


def unlock():
    sec = 4.4
    x = np.zeros((int(sec * SR), 2))
    for k, note in enumerate(["C4", "G4", "C5", "D5", "G5", "C6"]):
        mix(x, chi(hz(note), 2.2), k * 0.09, 0.40, -0.5 + k * 0.2)
    for k, note in enumerate(["C4", "G4", "E5"]):
        mix(x, bell(hz(note), 3.6, 0.8, 0.9, 1.1), 0.50 + k * 0.03, 0.30, -0.3 + k * 0.3)
    return norm(fade_out(reverb(x, 0.45, 3.2), 0.9), 0.75)


# ─── 바탕 ─────────────────────────────────────────────────────────────


def color_noise(n, shape, r):
    """길이 n이 그대로 한 주기인 잡음. 되풀이해도 이음매가 없다."""
    f = np.fft.rfftfreq(n, 1 / SR)
    s = shape(np.maximum(f, 1)) * np.exp(2j * np.pi * r.random(len(f)))
    s[0] = 0
    x = np.fft.irfft(s, n)
    return x / np.sqrt((x ** 2).mean())


def slow_wave(n, r, cycles, lo, hi):
    """한 주기 안에서 닫히는 느린 오르내림."""
    t = np.arange(n) / n
    x = sum(np.sin(2 * np.pi * (c * t + r.random())) / (i + 1) ** 0.5 for i, c in enumerate(cycles))
    x = (x - x.min()) / (x.max() - x.min())
    return lo + (hi - lo) * x


def band(f, c, w):
    return np.exp(-(np.log2(f / c) / w) ** 2)


def water_bed(n, r, gain=1.0):
    x = np.stack([color_noise(n, lambda f: band(f, 340, 1.3) / f ** 0.35, r) for _ in range(2)], 1)
    return x * slow_wave(n, r, [3, 5, 8, 13], 0.45, 1.0)[:, None] * 0.05 * gain


def cricket(f, r):
    n = int(r.integers(3, 6))
    sec = n * 0.030 + 0.05
    t = tt(sec)
    p = (t % 0.030) / 0.030
    g = np.where(t < n * 0.030, np.sin(np.pi * np.clip(p / 0.72, 0, 1)) ** 2, 0)
    return np.sin(2 * np.pi * f * t) * g


def ambience(kind):
    sec = 32.0
    n = int(sec * SR)
    r = rng("amb" + kind)
    x = np.zeros((n, 2))
    if kind == "late_summer":
        x += water_bed(n, r)
        for k in range(7):
            f, pan, period, g = r.uniform(3700, 5200), r.uniform(-0.95, 0.95), sec / int(r.integers(34, 64)), r.uniform(0.012, 0.034)
            on = slow_wave(n, r, [1, 2, 3], -0.4, 1.0)
            for i in range(int(round(sec / period))):
                at = i * period + r.uniform(-0.02, 0.02)
                v = on[int(at * SR) % n]
                if v > 0:
                    wrap(x, cricket(f, r), at % sec, g * v, pan)
        for _ in range(9):
            wrap(x, plip(r.uniform(300, 600), r.uniform(700, 1500), 0.12), r.uniform(0, sec), 0.05, r.uniform(-0.8, 0.8))
    elif kind == "winter":
        for c in range(2):
            low = color_noise(n, lambda f: band(f, 240, 0.8), r) * slow_wave(n, r, [1, 2, 5], 0.25, 1)
            hiss = color_noise(n, lambda f: band(f, 760, 0.30), r) * slow_wave(n, r, [2, 3, 5, 9], 0, 1) ** 2
            x[:, c] += low * 0.055 + hiss * 0.030
        for _ in range(7):
            # 멀리서 얼음이 운다
            t = tt(1.6)
            f0 = r.uniform(260, 620)
            s = np.sin(2 * np.pi * np.cumsum(f0 * (1 + 1.4 * np.exp(-t / 0.05))) / SR) * env(t, 0.002, 0.22)
            wrap(x, mono(reverb(s, 0.6, 3.0)), r.uniform(0, sec), 0.035, r.uniform(-0.9, 0.9))
    return norm(hp_loop(x, 60), 0.6)


def hp_loop(x, f):
    """주기를 지키면서 낮은 떨림을 뺀다."""
    n = len(x)
    fr = np.fft.rfftfreq(n, 1 / SR)
    g = (fr / f) ** 2 / (1 + (fr / f) ** 2)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], n, axis=0)


PADS = {
    # 계절마다 네 화음. 바탕음은 늘 다섯 음 안에 머문다
    "late_summer": ([("C2", "G2", "C3", "E3", "G3", "D4"), ("A2", "E3", "G3", "C4", "D4"), ("G2", "D3", "G3", "A3", "D4"), ("C2", "G2", "D3", "E3", "A3")], 0.9, 0.25),
    "autumn": ([("A1", "E2", "A2", "C3", "E3", "G3"), ("G2", "D3", "A3", "C4"), ("A1", "E2", "G2", "D3", "C4"), ("D2", "A2", "C3", "E3", "A3")], 0.55, 0.15),
    "winter": ([("E2", "A2", "D3", "G3", "A3", "E4"), ("C2", "G2", "D3", "E4", "A4"), ("A1", "E2", "D3", "G3", "D4"), ("G2", "D3", "E3", "A3", "E4")], 1.25, 0.10),
    "spring": ([("C2", "G2", "E3", "G3", "A3", "D4"), ("G2", "D3", "E3", "A3", "C4"), ("A2", "E3", "G3", "C4", "E4"), ("G2", "C3", "D3", "G3", "E4")], 1.1, 0.35),
    "summer": ([("D2", "A2", "D3", "G3", "A3"), ("C2", "G2", "C3", "D3", "G3"), ("D2", "A2", "C3", "E3", "A3"), ("A1", "E2", "A2", "D3", "G3")], 0.6, 0.20),
    "last_night": ([("C2", "G2", "C3", "G3", "C4", "D4", "E4"), ("A1", "A2", "E3", "G3", "C4", "E4"), ("G2", "D3", "G3", "A3", "D4"), ("C2", "G2", "E3", "G3", "C4", "G4")], 1.0, 0.45),
}


def pad(kind):
    chords, bright, voice = PADS[kind]
    sec = 48.0
    n = int(sec * SR)
    r = rng("pad" + kind)
    t = np.arange(n) / SR
    x = np.zeros((n, 2))
    seg = sec / len(chords)
    for ci, chord in enumerate(chords):
        # 화음마다 솟았다 잦아드는 창. 다음 화음과 길게 겹친다
        d = (t / sec - (ci + 0.5) / len(chords) + 0.5) % 1 - 0.5
        w = np.clip(1 - np.abs(d) * len(chords) / 1.25, 0, 1)
        w = w * w * (3 - 2 * w)
        for ni, note in enumerate(chord):
            f = hz(note)
            g = 0.9 / (1 + 0.32 * ni)
            for h in range(1, 9):
                fh = f * h
                if fh > 5200:
                    break
                a = g / h ** (2.1 - 0.7 * bright) * (0.55 if h % 2 == 0 else 1)
                for c in range(2):
                    # 한 주기가 정수 번 떨어지도록 진동수를 맞춰 이음매를 없앤다
                    k = round((fh * (1 + r.uniform(-0.0016, 0.0016))) * sec)
                    lfo = 0.72 + 0.28 * np.sin(2 * np.pi * (int(r.integers(2, 9)) * t / sec + r.random()))
                    x[:, c] += a * w * lfo * np.sin(2 * np.pi * (k * t / sec + r.random()))
            if voice > 0 and ni >= 2:
                # 멀리서 흥얼거리는 목소리
                for c in range(2):
                    k = round(f * sec)
                    vib = 0.9 * np.sin(2 * np.pi * (round(4.7 * sec) * t / sec + r.random()))
                    s = np.zeros(n)
                    for h in range(1, 13):
                        fm = np.exp(-(((f * h) - 520) / 210) ** 2) + 0.55 * np.exp(-(((f * h) - 1050) / 260) ** 2) + 0.12 / h
                        s += fm * np.sin(2 * np.pi * h * (k * t / sec) + h * 0.05 * vib + r.random() * 6)
                    x[:, c] += s * w * voice * 0.16 / (1 + ni * 0.2)
    # 드문드문 놓이는 종과 줄
    scale = ["C4", "D4", "E4", "G4", "A4", "C5", "D5", "E5", "G5"]
    for i in range(14):
        at = (i + r.uniform(0.1, 0.9)) * sec / 14
        note = scale[int(r.integers(0, len(scale)))]
        s = {"late_summer": lambda: chi(hz(note), 3), "autumn": lambda: gung(hz(note), 3.4), "winter": lambda: sang(hz(note) * 2, 2.4), "spring": lambda: chi(hz(note), 3),
             "summer": lambda: gak(hz(note), 1.2), "last_night": lambda: gung(hz(note), 4)}[kind]()
        wrap(x, reverb(pad_to(s, len(s) / SR + 3.2), 0.75, 4.0), at, 0.20 if kind != "winter" else 0.12, r.uniform(-0.7, 0.7))
    return norm(hp_loop(x, 34), 0.62)


def fever_loop():
    """맥놀이 동안 낮게 깔리는 떨림."""
    sec = 12.0
    n = int(sec * SR)
    t = np.arange(n) / SR
    r = rng("fever")
    x = np.zeros((n, 2))
    for note, g in [("C2", 1.0), ("G2", 0.7), ("C3", 0.6), ("G3", 0.30), ("C4", 0.24), ("E4", 0.14)]:
        f = hz(note)
        for h in range(1, 6):
            for c in range(2):
                a, b = round((f * h - 1.0) * sec), round((f * h + 1.0) * sec)
                p = r.random()
                x[:, c] += g / h ** 1.5 * 0.5 * (np.sin(2 * np.pi * (a * t / sec + p)) + np.sin(2 * np.pi * (b * t / sec + p + c * 0.12)))
    pulse = 0.72 + 0.28 * np.cos(2 * np.pi * 24 * t / sec)
    return norm(x * pulse[:, None], 0.6)


def flute(f, sec, slide=None, soft=0.0):
    """대금. 숨소리가 섞이고, 길게 끌면 흔들린다."""
    t = tt(sec + 0.25)
    bend = np.ones_like(t)
    if slide:
        bend = 1 + (slide / f - 1) * np.exp(-t / 0.045)
    vib = 1 + 0.0075 * np.sin(2 * np.pi * 4.9 * t) * np.clip((t - 0.35) / 0.5, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * bend * vib) / SR
    e = np.clip(t / (0.06 + soft), 0, 1) ** 0.8 * np.clip((sec + 0.22 - t) / 0.22, 0, 1)
    e = e * (0.82 + 0.18 * np.sin(np.pi * np.clip(t / sec, 0, 1)))
    x = np.sin(ph) + 0.42 * np.sin(2 * ph + 0.3) + 0.20 * np.sin(3 * ph) + 0.09 * np.sin(4 * ph) + 0.05 * np.sin(5 * ph)
    n = rng(f"fl{f:.0f}{sec:.2f}").standard_normal(len(t))
    air = bp(n, f * 1.5, f * 5.5) * 0.16 + hp(n, 4200) * 0.03
    return (x * 0.55 + air) * e


# 본조 아리랑. (음, 박) 한 마디 세 박
ARIRANG = [
    ("G4", 1.5), ("A4", .5), ("G4", .5), ("A4", .5), ("C5", 1.5), ("D5", .5), ("C5", .5), ("D5", .5),
    ("E5", 1), ("D5", .5), ("C5", .5), ("A4", .5), ("G4", .5), ("G4", 1.5), ("A4", .5), ("G4", .5), ("A4", .5),
    ("C5", 1.5), ("D5", .5), ("C5", .5), ("D5", .5), ("E5", .5), ("D5", .5), ("C5", .5), ("A4", .5), ("G4", .5), ("A4", .5),
    ("C5", 1.5), ("D5", .5), ("C5", 1), ("C5", 3),
    ("G5", 1.5), ("G5", .5), ("G5", 1), ("G5", 1), ("E5", 1), ("D5", 1),
    ("E5", 1), ("D5", .5), ("C5", .5), ("A4", .5), ("G4", .5), ("G4", 1.5), ("A4", .5), ("G4", .5), ("A4", .5),
    ("C5", 1.5), ("D5", .5), ("C5", .5), ("D5", .5), ("E5", .5), ("D5", .5), ("C5", .5), ("A4", .5), ("G4", .5), ("A4", .5),
    ("C5", 1.5), ("D5", .5), ("C5", 1), ("C5", 3),
]
CHORDS = [("C3", "G3", "E4"), ("C3", "G3", "C4"), ("A2", "E3", "C4"), ("G2", "D3", "G3"), ("A2", "E3", "C4"), ("G2", "D3", "A3"), ("C3", "G3", "D4"), ("C3", "G3", "E4"),
          ("C3", "G3", "E4"), ("A2", "G3", "C4"), ("A2", "E3", "C4"), ("G2", "D3", "G3"), ("A2", "E3", "C4"), ("G2", "D3", "A3"), ("C3", "G3", "D4"), ("C3", "G3", "E4")]


def dawn():
    """끝. 아리랑이 한 악기로 시작해 하나씩 늘고, 두 번째에는 모두가 함께 울린다."""
    beat = 60 / 74
    bar = beat * 3
    intro = 2 * bar
    total = intro + 32 * bar + 11
    x = np.zeros((int(total * SR), 2))
    dry = np.zeros_like(x)
    # 바탕의 숨
    t = np.arange(len(x)) / SR
    for i in range(34):
        c = CHORDS[(i - 2) % 16] if i >= 2 else ("C3", "G3", "C4")
        at, d = i * bar, bar * 1.9
        tp = tt(d)
        w = np.sin(np.pi * tp / d) ** 1.2
        g = 0.05 + 0.10 * min(1, i / 20)
        for ni, note in enumerate(c + (c[0][0] + str(int(c[0][1]) - 1),)):
            f = hz(note)
            for h in range(1, 7):
                a = g / h ** 1.6
                for ch in range(2):
                    det = 1 + (0.0012 if ch else -0.0012)
                    i0 = int(at * SR)
                    s = (a * w * np.sin(2 * np.pi * f * h * det * tp + ni + h))[: len(x) - i0]
                    x[i0 : i0 + len(s), ch] += s
    # 가락
    for verse in range(2):
        pos = intro + verse * 16 * bar
        prev = None
        for note, beats in ARIRANG:
            f = hz(note)
            d = beats * beat
            if verse == 0:
                mix(dry, chi(f, 2.8), pos, 0.42, -0.15)
                mix(dry, flute(f, d * 0.96, prev, 0.02), pos, 0.15, 0.2)
            else:
                mix(dry, flute(f, d * 0.98, prev), pos, 0.30, 0.12)
                mix(dry, flute(f / 2, d * 0.98, None, 0.05), pos, 0.14, -0.25)
                mix(dry, chi(f, 2.6), pos, 0.30, -0.3)
                if beats >= 1:
                    mix(dry, bell(f, 2.6, 0.8, 1.0, 0.8), pos, 0.13, 0.35)
            prev = f
            pos += d
    # 가야금 분산화음
    for i in range(32):
        c = CHORDS[i % 16]
        at = intro + i * bar
        notes = [c[0], c[1], c[2], c[1], c[2], c[1]]
        g = 0.12 if i < 8 else 0.18 if i < 16 else 0.24
        for k, note in enumerate(notes):
            if i < 4 and k % 2:
                continue
            mix(dry, chi(hz(note), 2.0), at + k * beat / 2, g * (1 if k == 0 else 0.75), 0.4 - 0.13 * k)
        if i >= 16:
            mix(dry, sang(hz(c[2]) * 2, 1.6), at + beat * 1.5, 0.06, 0.6)
            mix(dry, pad_to(mono(drum()), 2.2), at, 0.16)
        if i % 8 == 0 and i > 0:
            mix(dry, big_bell(66.0, 9.0), at, 0.24 + 0.10 * (i >= 16))
    mix(dry, big_bell(66.0, 10.5), intro + 32 * bar - bar, 0.42)
    x = x + reverb(dry, 0.42, 3.8)
    x *= np.clip(t / 1.5, 0, 1)[:, None]
    # 큰 소리를 부드럽게 눌러 두 번째 절이 넘치지 않게 한다
    x = np.tanh(x / np.abs(x).max() * 1.7) / np.tanh(1.7)
    return norm(fade_out(x, 5), 0.9)


def melody_hum():
    """타이틀 바탕. 아리랑 첫 소절을 아주 느리게, 물속에서 듣는 듯이."""
    sec = 48.0
    x = np.zeros((int(sec * SR), 2))
    beat, pos = 1.35, 2.0
    for note, beats in ARIRANG[:18] + [("C5", 3)]:
        f = hz(note)
        wrap(x, reverb(pad_to(lp(gung(f, 4.0), 2600), 8.0), 0.9, 5.0), pos, 0.36, 0.25 * np.sin(pos))
        pos += beats * beat
    n = len(x)
    t = np.arange(n) / SR
    r = rng("hum")
    for note, g in [("C2", 0.5), ("G2", 0.4), ("C3", 0.3), ("D3", 0.12), ("G3", 0.14)]:
        for h in range(1, 5):
            for c in range(2):
                k = round(hz(note) * h * (1 + r.uniform(-0.001, 0.001)) * sec)
                lfo = 0.6 + 0.4 * np.sin(2 * np.pi * (int(r.integers(1, 5)) * t / sec + r.random()))
                x[:, c] += g * 0.16 / h ** 1.7 * lfo * np.sin(2 * np.pi * (k * t / sec + r.random()))
    return norm(hp_loop(x, 34), 0.6)


# ─── 굽기 ─────────────────────────────────────────────────────────────

NOTES = {
    "gung": (gung, "C", [3, 4, 5]), "sang": (sang, "D", [4, 5, 6]), "u": (u, "A", [3, 4, 5]),
    "gak": (gak, "E", [3, 4, 5]), "chi": (chi, "G", [3, 4, 5]), "ghost": (ghost, "C", [4, 5]),
}
LONG = {"pad_", "amb_", "fever_loop", "rain_loop", "dawn", "title"}


def jobs():
    j = {}
    for name, (fn, letter, octs) in NOTES.items():
        for o in octs:
            j[f"{name}_{o}"] = (name, letter + str(o))
    for n in ["tap", "heavy", "stone_hit", "stone_break", "stone_rise", "fever_start", "big_bell", "wind_bell", "cloud_gong", "drum",
              "silence", "still", "star_lit", "visitor_catch", "target_done", "ui_hover", "ui_click", "ui_buy", "ui_deny", "achievement", "unlock", "fever_loop", "dawn"]:
        j[n] = (n, None)
    j["ui_open"], j["ui_close"], j["title"] = ("swish", True), ("swish", False), ("melody_hum", None)
    for k in (1, 2, 3):
        j[f"ink_dab_{k}"] = ("ink_dab", k)
        j[f"broom_{k}"], j[f"lap_{k}"] = ("broom", k), ("lap", k)
    for k in (1, 2):
        j[f"earth_{k}"], j[f"splash_{k}"] = ("earth", k), ("splash", k)
    j["collar"] = ("collar", None)
    for k in range(1, len(SONG) + 1):
        j[f"song_{k}"] = ("song", k)
    for k, note in enumerate(["G4", "A4", "C5", "D5", "E5", "G5"]):
        j[f"flute_{k + 1}"] = ("boat_flute", note)
    for k in PADS:
        j["pad_" + k] = ("pad", k)
    for k in ("late_summer", "winter"):
        j["amb_" + k] = ("ambience", k)
    return j


def write(name, x):
    x = np.clip(np.nan_to_num(x), -1, 1)
    ch = 1 if x.ndim == 1 else 2
    is_long = any(name.startswith(p) for p in LONG)
    path = os.path.join(OUT, name + ".wav")
    data = (x * 32767 + rng("dither" + name).uniform(-0.5, 0.5, x.shape)).round().clip(-32768, 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(ch)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    if is_long:
        ogg = path[:-4] + ".ogg"
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", path, "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
        os.remove(path)
    rms = 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)
    return f"{name:18s} {len(x) / SR:6.2f}s ch{ch} peak {np.abs(x).max():.2f} rms {rms:6.1f}dB"


def run(item):
    name, (fn, arg) = item
    f = globals()[fn]
    if fn in NOTES:
        x = mono(reverb(pad_to(f(hz(arg)), {"gak": 1.6}.get(fn, 3.4) if fn != "ghost" else 5.4), 0.22, 2.0))
        x = norm(fade_out(x, 0.4), 0.85)
    else:
        x = f() if arg is None else f(arg)
    return write(name, x)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    want = sys.argv[1:]
    todo = [i for i in jobs().items() if not want or any(w in i[0] for w in want)]
    # 오래 걸리는 것부터 나눠 주어야 마지막에 하나만 남지 않는다
    todo.sort(key=lambda i: (not i[0].startswith("dawn"), not i[0].startswith("pad"), not i[0].startswith("amb"), i[0]))
    with ProcessPoolExecutor(max_workers=8) as ex:
        for line in ex.map(run, todo):
            print(line, flush=True)
