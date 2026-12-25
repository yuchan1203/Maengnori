"""일레븐랩스로 만든 소리를 다듬어 놀이에 넣는다.

    python Tools/AudioForge/eleven.py [이름 조각…]

raw/에는 고른 원본을, raw/prompts.json에는 그때 쓴 말을 남겼다. 여기서 앞뒤를 자르고,
깔린 잡음을 걷고, 호수의 울림을 얇게 입히고, 크기를 맞춰 Assets/_Game/Audio에 쓴다.
음이 있는 것은 놀이의 다섯 음에 맞춘다. 이름 조각을 주면 그 소리만 다시 굽는다.
"""
import os
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from scipy.signal import fftconvolve, istft, lfilter, stft

import forge
from forge import SR, fade_out, hp, hz, lp, mix, mono, reverb, rng, sang, st, tt, wrap, write

RAW = os.path.join(os.path.dirname(os.path.abspath(__file__)), "raw")


# ─── 다듬는 연장 ──────────────────────────────────────────────────────


def raw(name):
    data = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(RAW, name + ".mp3"), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"],
                          capture_output=True, check=True).stdout
    return np.frombuffer(data, "<f4").reshape(-1, 2).astype(float)


def cut(x, a, b, fade_in=0.004, fade=0.06):
    """a초부터 b초까지. 양 끝을 짧게 여닫는다."""
    x = x[int(a * SR): int(b * SR)].copy()
    n = min(len(x), max(1, int(fade_in * SR)))
    x[:n] *= np.sin(np.linspace(0, np.pi / 2, n))[:, None] ** 2
    return fade_out(x, fade)


def hit(name, sec, pre=0.006, fade=0.06, at=0.0):
    """소리가 터지는 자리를 찾아 거기서부터 sec초. at초보다 앞은 보지 않는다."""
    x = raw(name)
    i = int(at * SR)
    e = np.convolve((x[i:] ** 2).sum(1), np.ones(220) / 220, "same")
    a = max(0, i / SR + np.argmax(e > e.max() * 0.02) / SR - pre)
    return cut(x, a, a + sec, pre, fade)


def clean(x, most=18):
    """가장 조용한 순간에 들리는 것을 잡음으로 보고, 그만큼을 most dB까지 덜어 낸다."""
    n = 2048
    _, _, z = stft(np.pad(x, ((n, n), (0, 0))).T, SR, nperseg=n)
    p = np.abs(z) ** 2
    floor = np.quantile(p, 0.12, axis=-1, keepdims=True)
    k = np.ones(5) / 5
    near = np.apply_along_axis(lambda v: np.convolve(v, k, "same"), -1, p)
    g = np.sqrt(np.clip(1 - 2.5 * floor / np.maximum(near, 1e-14), 10 ** (-most / 10), 1))
    _, y = istft(z * g, SR, nperseg=n)
    return y.T[n: n + len(x)]


def slow(x, r):
    """r배 느리고 낮게."""
    n = int(len(x) * r)
    i = np.arange(n) / r
    return np.stack([np.interp(i, np.arange(len(x)), x[:, c]) for c in range(2)], 1)


def pitch(x, was, to):
    """was Hz로 울리는 것을 to Hz로 옮긴다."""
    return slow(x, was / to)


def swell(x, sec, power=1.5):
    """앞쪽 sec초를 천천히 연다."""
    n = min(len(x), int(sec * SR))
    x = x.copy()
    x[:n] *= (np.linspace(0, 1, n) ** power)[:, None]
    return x


def ring(sec):
    return np.zeros((int(sec * SR), 2))


def chain(parts, over=2.0):
    """토막을 겹쳐 이어 끝과 처음까지 맞물린 고리로 만든다."""
    n = int(over * SR)
    w = np.sin(np.linspace(0, np.pi / 2, n))[:, None]
    out = np.zeros((sum(len(p) - n for p in parts), 2))
    at = 0
    for p in parts:
        p = p.copy()
        p[:n] *= w
        p[-n:] *= w[::-1]
        wrap(out, p / 1.414, at / SR)
        at += len(p) - n
    return out * 1.0


def bed(parts, sec, over=3.0):
    """토막을 되풀이해 이어 꼭 sec초짜리 고리를 만든다."""
    n, need, out = int(over * SR), int(sec * SR), []
    while need > 0:
        p = parts[len(out) % len(parts)]
        m = len(p) - n
        # 마지막 토막이 겹치는 자리보다 짧아지지 않게 앞 토막을 줄인다
        m = need if need <= m else min(m, need - n)
        out.append(p[: m + n])
        need -= m
    return chain(out, over)


def around(x, fn):
    """고리를 거른다. 끝자락을 앞에 붙여 먼저 돌려야 처음과 끝이 어긋나지 않는다."""
    n = min(len(x), SR)
    return fn(np.concatenate([x[-n:], x]))[n:]


def even(x, keep=0.45, sec=1.5):
    """고리의 출렁이는 크기를 눌러 고르게 한다."""
    n = int(sec * SR)
    w = np.hanning(n)
    p = (x ** 2).mean(1)
    e = fftconvolve(np.concatenate([p[-n:], p, p[:n]]), w / w.sum(), "same")[n:-n]
    e = np.sqrt(np.maximum(e, e.max() * 1e-4))
    return x * ((e / e.mean()) ** (keep - 1))[:, None]


def loud(x, window=0.1):
    """귀에 들리는 크기. 가장 큰 window초를 잰다. 0이면 전체 평균."""
    y = st(x)
    y = lfilter([1.53090959966428, -2.65097995154727, 1.16916686159046], [1, -1.66363794135929, 0.71238064688380], y, axis=0)
    y = lfilter([1, -2, 1], [1, -1.98916967362979, 0.98919159781614], y, axis=0)
    p = (y ** 2).sum(1)
    if window == 0 or len(p) <= int(window * SR):
        e = p.mean()
    else:
        n = int(window * SR)
        c = np.concatenate([[0], np.cumsum(p)])
        e = ((c[n:] - c[:-n]) / n).max()
    return -0.691 + 10 * np.log10(e + 1e-14)


def level(x, db, window=0.1):
    """크기를 db에 맞춘다. 튀는 꼭대기는 부드럽게 눌러 넘치지 않게 한다."""
    for _ in range(3):
        x = x * 10 ** ((db - loud(x, window)) / 20)
        top = np.abs(x).max()
        if top > 0.9:
            k = 0.6
            a = np.abs(x)
            x = np.where(a > k, np.sign(x) * (k + (0.92 - k) * np.tanh((a - k) / (0.92 - k))), x)
    return x


def lake(x, wet=0.25, tail=1.4, bright=5200):
    return reverb(x, wet, max(1.2, tail * 1.2), tail, bright)


def pass_by(x, a, b):
    """a쪽에서 b쪽으로 지나가게 한다."""
    p = (np.linspace(a, b, len(x)) + 1) * np.pi / 4
    m = mono(x)
    return np.stack([m * np.cos(p), m * np.sin(p)], 1) * 1.414


def unit(x):
    """크기를 1로 고른다. 울리는 동안의 평균을 잰다."""
    e = np.convolve((st(x) ** 2).mean(1), np.ones(2205) / 2205, "same")
    return x / np.sqrt(e[e > e.max() * 0.03].mean() + 1e-14) * 0.25


def arc(x, rise=0.5, power=1.5):
    """부풀었다 사그라드는 모양. rise가 작을수록 앞에서 부푼다."""
    return x * (np.sin(np.pi * np.linspace(0, 1, len(x)) ** rise) ** power)[:, None]


def breath(sec, mid, wide, seed):
    """음정 없는 부드러운 숨결. mid Hz 둘레의 어두운 바람이다."""
    n = int(sec * SR)
    r = rng(seed)
    return unit(np.stack([forge.color_noise(n, lambda f: forge.band(f, mid, wide) / f ** 0.4, r) for _ in range(2)], 1))


MAKE = {}


def bake(name):
    f, db, window = MAKE[name]
    return f"{write(name, level(f(), db, window))} 크기 {db}"


def sound(name, db, window=0.1):
    """다듬은 소리에 이름과 크기를 붙인다. window가 0이면 평균 크기를 맞춘다."""
    def keep(f):
        MAKE[name] = (f, db, window)
        return f
    return keep


def many(name, count, db):
    """번갈아 날 소리 여럿. 함수는 몇째인지를 받는다."""
    def keep(f):
        for k in range(count):
            MAKE[f"{name}_{k + 1}"] = (lambda k=k: f(k), db, 0.1)
        return f
    return keep


# ─── 찾아오는 것과 돋는 것 ────────────────────────────────────────────


@sound("visitor_crane", -20)
def visitor_crane():
    """큰 새가 느리게 날개를 젓고 지나가며, 멀리서 한 번 운다."""
    out = ring(3.4)
    for k in range(5):
        beat = arc(breath(0.62, 430 if k % 2 == 0 else 520, 0.55, f"wing{k}"), 0.55, 2.0)
        mix(out, beat, k * 0.56, [0.55, 0.9, 1.0, 0.7, 0.4][k], -0.6 + k * 0.3)
    call = lp(hp(cut(raw("crane_2"), 0.42, 2.2, 0.10, 0.9), 420), 2300)
    mix(out, unit(call), 1.0, 0.16, 0.2)
    return lake(lp(out, 2300), 0.36, 2.0, 3000)


@sound("visitor_moth", -21)
def visitor_moth():
    """날개가 잘게 떨리고, 그 밑에 빛이 아주 옅게 떤다."""
    t = tt(1.5)
    beat = (np.abs(np.sin(np.pi * 12 * t + 1.6 * np.sin(2 * np.pi * 0.9 * t))) ** 1.5)[:, None]
    out = ring(1.5)
    mix(out, arc(breath(1.5, 1100, 0.7, "moth"), 0.6) * beat, 0, 0.8)
    mix(out, arc(unit(pitch(cut(raw("bowl_3"), 0.6, 2.2), 621.0, hz("E5")))[: len(t)], 0.6) * (0.4 + 0.6 * beat), 0, 0.30)
    return lake(lp(out, 2600), 0.24, 1.0, 3600)


@sound("visitor_swallow", -21)
def visitor_swallow():
    x = hp(cut(clean(raw("swallow_3")), 0.12, 1.75, 0.03, 0.2), 1700, 4)
    return lake(lp(pass_by(x, -0.7, 0.7), 4600), 0.34, 1.5, 5000)


@sound("frost_spawn", -20)
def frost_spawn():
    """차고 맑은 것이 셋, 물 위로 번진다."""
    bowl = cut(raw("bowl_3"), 0.24, 3.0, 0.05, 1.6)
    out = ring(1.8)
    for k, note in enumerate(["E6", "G6", "D6"]):
        mix(out, unit(pitch(bowl, 621.0, hz(note))), k * 0.13, [0.8, 0.5, 0.6][k], -0.4 + k * 0.4)
    mix(out, unit(lp(hp(cut(raw("frost_spawn_b_3"), 0.21, 1.10, 0.12, 0.4), 700), 3600)), 0.02, 0.22)
    return fade_out(lake(lp(out, 5200), 0.42, 1.8, 5200), 0.6)


@sound("sprout_spawn", -19)
def sprout_spawn():
    """진흙 밑에서 거품이 둘 오르고, 여린 나무 소리가 하나 돋는다."""
    out = ring(1.2)
    a, b = (unit(lp(hit(n, 0.25, pre=0.014, fade=0.12), 1500)) for n in ("fish_1", "plop_3"))
    mix(out, slow(a, 1.7), 0, 0.50, -0.2)
    mix(out, slow(b, 1.45), 0.17, 0.55, 0.15)
    mix(out, slow(a, 1.25), 0.33, 0.45, 0.0)
    mix(out, lp(forge.gak(hz("C5"), 0.8), 2000), 0.40, 0.36)
    return lake(out, 0.28, 1.2, 3600)


@many("frost_touch", 2, -18.5)
def frost_touch(k):
    x = hit(["frost_touch_b_1", "frost_touch_b_2"][k], 0.30, fade=0.16)
    return lake(lp(hp(x, 300), [4800, 4000][k]), 0.36, 1.1, 5000)


@many("sprout_touch", 2, -18.5)
def sprout_touch(k):
    """여린 나무 소리 하나에 물기가 묻는다."""
    out = ring(0.7)
    mix(out, lp(forge.gak(hz(["C5", "D5"][k]), 0.6), 2200), 0, 0.5)
    mix(out, unit(lp(hit("plop_3", 0.25, pre=0.012, fade=0.1), 1700)), 0.01, 0.35)
    return lake(out, 0.28, 1.0)


# ─── 붓과 두루마리 ────────────────────────────────────────────────────


@sound("brush_up", -22)
def brush_up():
    """붓을 들어 올린다. 내려놓을 때보다 높고 가볍다."""
    x = lp(hp(slow(hit("brush_down_1", 0.36, pre=0.014, fade=0.24), 0.84), 120), 1700)
    return lake(x, 0.20, 0.8)


@sound("brush_down", -19)
def brush_down():
    x = lp(hp(hit("brush_down_1", 0.42, pre=0.012, fade=0.25), 90), 1500)
    return lake(x, 0.22, 0.8)


@sound("loop_close", -17)
def loop_close():
    """물방울 하나에 맑은 주발 둘이 맞물린다."""
    bowl = cut(raw("bowl_3"), 0.24, 1.9, 0.006, 1.2)
    out = ring(2.0)
    mix(out, unit(lp(hit("plop_3", 0.25, pre=0.01, fade=0.1), 2000)), 0, 0.45)
    for k, note in enumerate(["G4", "C5"]):
        mix(out, unit(pitch(bowl, 621.0, hz(note))) * np.exp(-tt(1.66 * 621.0 / hz(note)) / 0.6)[: len(pitch(bowl, 621.0, hz(note))), None], 0.05 + k * 0.15, [0.8, 0.6][k], -0.25 + k * 0.5)
    return fade_out(lake(lp(out, 4200), 0.36, 1.6), 0.5)


@sound("scroll_open", -17)
def scroll_open():
    out = ring(1.3)
    mix(out, lp(cut(clean(raw("scroll_open_b_2")), 0.16, 1.20, 0.06, 0.2), 6500), 0)
    mix(out, hit("brush_down_2", 0.35, fade=0.15), 0.80, 0.22)
    return lake(out, 0.15, 0.7)


@sound("scroll_close", -17)
def scroll_close():
    out = ring(1.0)
    mix(out, lp(slow(cut(clean(raw("scroll_close_1")), 0.12, 0.90, 0.05, 0.2), 0.72), 6000), 0)
    mix(out, hit("brush_down_2", 0.35, fade=0.15), 0.47, 0.42)
    return lake(out, 0.15, 0.7)


@sound("page", -21)
def page():
    """악보 한 장을 넘긴다."""
    x = lp(hp(cut(clean(raw("scroll_open_b_2")), 0.20, 0.86, 0.05, 0.22), 260), 5200)
    return lake(slow(x, 0.86), 0.14, 0.6)


@sound("peel", -17)
def peel():
    """젖은 종이를 비석에서 한 번에 걷는다. 끝에 물방울이 하나 듣는다."""
    out = ring(2.0)
    mix(out, lp(slow(cut(clean(raw("scroll_open_4")), 0.20, 1.10, 0.10, 0.30), 1.35), 3000), 0)
    mix(out, unit(lp(hit("plop_3", 0.25, pre=0.012, fade=0.1), 1800)), 1.22, 0.14)
    return lake(out, 0.18, 0.8)


# ─── 조각배 ───────────────────────────────────────────────────────────


def creak(sec, lo, hi, seed):
    """나무가 비벼지며 삐걱이는 소리. 잘게 걸렸다 미끄러지는 두드림이 이어진 것이다."""
    n = int(sec * SR)
    r = rng(seed)
    x = np.zeros(n)
    at = 0.0
    while at < sec - 0.02:
        x[int(at * SR)] += r.uniform(0.6, 1.0)
        at += 1 / (lo + (hi - lo) * np.sin(np.pi * at / sec)) * r.uniform(0.9, 1.1)
    t = tt(0.05)
    body = sum(g * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, g, d in ((310, 1.0, 0.012), (640, 0.6, 0.008), (1120, 0.25, 0.005)))
    return arc(st(fftconvolve(x, body)[:n]), 0.8, 1.2)


@sound("boat", -21)
def boat():
    """노 젓는 작은 나무배. 노가 물을 밀 때마다 나무가 낮게 삐걱이고 뱃전에 물이 찰랑인다."""
    out = ring(7.0)
    water = lp(hp(cut(raw("lapping_1"), 4.0, 11.0, 1.4, 2.6), 110), 1300)
    mix(out, unit(water), 0, 0.42)
    knock = unit(lp(slow(hit("brush_down_1", 0.5, fade=0.25), 1.9), 760))
    for k, (at, g, pan) in enumerate([(0.35, 0.30, -0.35), (2.45, 0.38, -0.15), (4.55, 0.24, 0.05)]):
        mix(out, unit(creak(0.42, 26, 58, f"creak{k}")), at, g * 0.36, pan)
        mix(out, knock, at + 0.40, g * 0.55, pan)
        mix(out, arc(breath(1.25, 420, 0.8, f"oar{k}"), 0.5), at + 0.45, g * 1.1, pan + 0.2)
    return fade_out(lake(out, 0.26, 1.4, 3600), 1.2)


# ─── 계절이 바뀌는 순간 ───────────────────────────────────────────────


@sound("season_autumn", -18)
def season_autumn():
    """처마 끝 풍경이 멀리서 흔들리고 가랑잎이 쓸린다."""
    out = ring(5.6)
    mix(out, unit(lp(forge.wind_bell(), 3600)), 0.5, 0.75, 0.25)
    leaf = unit(lp(hp(cut(raw("season_autumn_b_1"), 0.15, 3.70, 1.2, 1.6), 260), 2100))
    mix(out, leaf, 0, 0.30, -0.4)
    return fade_out(lake(out, 0.50, 3.0, 3800), 1.2)


@sound("season_winter", -16.5)
def season_winter():
    """언 호수가 멀리서 길게 운다. 얼음을 타고 온 소리는 높은 데서 낮은 데로 떨어진다."""
    out = ring(4.6)
    t = tt(1.8)
    for at, note, g, pan in [(0, "E4", 1.0, -0.4), (0.95, "A3", 0.75, 0.4), (2.05, "D4", 0.45, 0.0)]:
        cry = np.sin(2 * np.pi * np.cumsum(hz(note) * (1 + 1.5 * np.exp(-t / 0.05))) / SR) * forge.env(t, 0.014, 0.34)
        mix(out, cry, at, g * 0.5, pan)
    ice = slow(cut(clean(raw("season_winter_b_2")), 0.22, 1.8, 0.25, 0.9), 1.9)
    mix(out, unit(lp(ice, 1800)), 0.05, 0.16)
    return fade_out(lake(hp(lp(out, 2600), 90), 0.80, 4.2, 2800), 1.5)


@sound("season_spring", -19)
def season_spring():
    """얼음 녹은 물이 여기저기서 한 방울씩 듣고, 멀리서 가늘게 흐른다."""
    r = rng("season_spring")
    out = ring(6.0)
    drops = [unit(lp(x, 3200)) for x in (hit("drop_4", 0.5, pre=0.012, fade=0.3), hit("plop_3", 0.25, pre=0.012, fade=0.1))]
    for k, at in enumerate([0.35, 1.15, 1.75, 2.60, 3.05, 3.80, 4.45]):
        mix(out, slow(drops[k % 2], [1.0, 1.26, 0.84, 1.12, 1.5, 0.94, 1.19][k]), at, r.uniform(0.35, 0.6), r.uniform(-0.8, 0.8))
    mix(out, unit(lp(cut(raw("season_spring_2"), 0, 4.0, 1.8, 2.0), 2200)), 1.4, 0.20)
    return lake(fade_out(out, 1.0), 0.30, 1.8, 4600)


@sound("season_summer", -18)
def season_summer():
    """굵은 방울이 하나둘 듣다가 가는 비로 번진다."""
    r = rng("season_summer")
    out = ring(8.0)
    drops = [unit(lp(x, 3000)) for x in (hit("fish_1", 0.25, pre=0.01, fade=0.12), hit("fish_3", 0.25, pre=0.01, fade=0.12), hit("plop_3", 0.25, pre=0.01, fade=0.1))]
    for k in range(26):
        at = 4.2 * (k / 26) ** 0.55 + r.uniform(0, 0.12)
        mix(out, slow(drops[int(r.integers(3))], r.uniform(0.7, 1.3)), at, r.uniform(0.18, 0.5) * (1 - 0.6 * k / 26), r.uniform(-0.9, 0.9))
    mix(out, unit(lp(hp(cut(raw("drizzle_1"), 2, 9, 3.4, 2.6), 180), 4600)), 1.0, 0.62)
    return fade_out(lake(out, 0.18, 1.2), 1.2)


@sound("season_last_night", -17)
def season_last_night():
    """화로의 불씨 너머로 큰 종이 멀리서 길게 운다."""
    out = ring(9.0)
    mix(out, unit(lp(hp(cut(raw("ember_2"), 1, 8, 1.2, 3.0), 160), 2600)), 0, 0.09)
    toll = hp(lp(forge.big_bell(66.0, 9.0), 1400), 55)
    mix(out, swell(toll / np.abs(toll).max(), 0.12), 0.3, 0.5)
    return fade_out(lake(out, 0.42, 2.8, 3000), 3.0)


# ─── 종각과 호수의 일 ─────────────────────────────────────────────────


@sound("pavilion_rise", -20)
def pavilion_rise():
    """물에 잠긴 종이 낮게 울고, 솟은 처마에서 물방울이 듣는다."""
    sec = 5.6
    r = rng("rise")
    out = ring(sec)
    hum = hp(lp(forge.big_bell(66.0, sec), 620), 60)
    mix(out, swell(unit(hum), 1.4, 1.4), 0, 0.60)
    knock = unit(lp(slow(hit("brush_down_2", 0.45, pre=0.02, fade=0.25), 2.0), 620))
    for at, g, pan in [(0.7, 0.35, -0.3), (2.0, 0.5, 0.25)]:
        mix(out, knock, at, g, pan)
    drops = drips(2000, 0.75)
    for k, at in enumerate([0.95, 1.60, 2.15, 2.60, 3.25, 4.10]):
        mix(out, slow(drops[k % 2], r.uniform(0.9, 1.5)), at, r.uniform(0.14, 0.28), r.uniform(-0.8, 0.8))
    return fade_out(lake(out, 0.40, 2.6, 2600), 1.6)


@sound("bell_ready", -15)
def bell_ready():
    """당목이 툭 걸리고, 종이 칠 때를 기다리며 낮게 떤다."""
    out = ring(4.2)
    mix(out, lp(slow(hit("brush_down_2", 0.45, fade=0.2), 1.5), 1800), 0, 0.8)
    hum = lp(forge.big_bell(66.0, 4.0), 480)
    mix(out, swell(hum / np.abs(hum).max(), 0.9, 1.2), 0.10, 0.16)
    return fade_out(lake(out, 0.30, 0.8), 1.6)


@sound("koi", -19)
def koi():
    """잉어들이 모여 물낯을 뽀끔거린다."""
    r = rng("koi")
    out = ring(2.4)
    plops = [unit(lp(hit(n, 0.25, pre=0.012, fade=0.12), 2400)) for n in ("fish_1", "fish_3", "plop_3")]
    for k, at in enumerate([0, 0.16, 0.41, 0.55, 0.83, 1.02, 1.34, 1.62]):
        mix(out, slow(plops[k % 3], r.uniform(0.95, 1.55)), at, [0.4, 0.6, 0.5, 0.7, 0.45, 0.5, 0.35, 0.25][k], r.uniform(-0.7, 0.7))
    mix(out, arc(unit(lp(hp(cut(raw("lapping_1"), 1.0, 3.4, 0.6, 0.8), 90), 600)), 0.8), 0, 0.20)
    return lake(out, 0.30, 1.3)


@sound("enlightened", -10.5)
def enlightened():
    """주발을 세 번. 도 미 솔로 쌓인다."""
    bowl = cut(raw("bowl_3"), 0.24, 5.9, 0.004, 1.5)
    out = ring(8.0)
    for k, note in enumerate(["C5", "E5", "G5"]):
        mix(out, pitch(bowl, 621.0, hz(note)), k * 0.34, [1, 0.62, 0.5][k], [0, -0.4, 0.4][k])
    return fade_out(lake(out, 0.38, 0.5), 2.0)


@many("stone_dull", 3, -13)
def stone_dull(k):
    """조건을 못 맞춘 물결이 돌에 둔하게 부딪힌다."""
    return mono(lake(lp(hp(hit(f"stone_dull_{k + 1}", 0.35, fade=0.15), 65), 1800), 0.16, 0.6))


@many("plant", 3, -17)
def plant(k):
    """연꽃이 물에 앉는다. 둥근 물방울에 여린 나무 소리가 받친다."""
    note, low = [("D5", "G3"), ("E5", "A3"), ("C5", "E3")][k]
    out = ring(0.7)
    mix(out, unit(lp(pitch(hit("drop_4", 0.40, pre=0.016, fade=0.22), 997, hz(note)), 1900)), 0, 0.55)
    mix(out, lp(forge.gak(hz(low), 0.5), 1500), 0.005, 0.28)
    return mono(fade_out(lake(hp(out, 130), 0.20, 0.7), 0.4))


# ─── 해 뜬 아침 ───────────────────────────────────────────────────────


BED = 48.0


def shore(top=600):
    """물가에 찰랑이는 물결. 거품 소리는 걷어 내고 어두운 출렁임만 남긴다."""
    x = bed([hp(raw("lapping_1"), 90), hp(raw("shore_2"), 90)], BED, 2.5)
    return unit(even(around(x, lambda y: lp(y, top, 3)), 0.5))


def dots(out, seed, clips, count, lo, hi):
    """물방울 몇 개를 고르지 않게 떨어뜨린다."""
    r = rng(seed)
    for k in range(count):
        wrap(out, slow(clips[k % len(clips)], r.choice([0.84, 1.0, 1.12, 1.26, 1.5])), r.uniform(0, len(out) / SR), r.uniform(lo, hi), r.uniform(-0.9, 0.9))


def drips(top=2800, wet=0.4):
    return [unit(lake(lp(x, top), wet, 1.8)) for x in (hit("drop_4", 0.5, pre=0.012, fade=0.3), hit("plop_3", 0.25, pre=0.012, fade=0.1), hit("fish_1", 0.25, pre=0.012, fade=0.12))]


def scatter(out, seed, clips, count, lo, hi, spread=0.9):
    """고리 위에 clips를 띄엄띄엄 흩어 놓는다."""
    r = rng(seed)
    sec = len(out) / SR
    for k in range(count):
        wrap(out, clips[k % len(clips)], (k + r.uniform(0.1, 0.9)) * sec / count % sec, r.uniform(lo, hi), r.uniform(-spread, spread))


@sound("amb_dawn", -15)
def amb_dawn():
    """해가 뜬 물가. 산새가 저마다 운다."""
    out = shore(700) * 0.18
    birds = [unit(lake(lp(cut(hp(raw(n), 1700, 4), a, b, 0.3, 0.6), 6500), 0.18, 1.2)) for n, a, b in
             (("birds_1", 1.6, 6.4), ("birds_2", 1.7, 4.0), ("birds_1", 6.6, 9.6), ("birds_2", 6.6, 9.0))]
    scatter(out, "birds", birds, 9, 0.25, 0.60)
    dots(out, "dawn drops", drips(), 6, 0.08, 0.2)
    return out


# ─── 옛 소리를 바꾼 것 ────────────────────────────────────────────────


@sound("charge", -14.2)
def charge():
    """숨을 모은다. 주발과 물결을 거꾸로 돌려, 숨이 다 차는 0.85초에 가장 크고 천천히 놓인다."""
    bowl = cut(raw("bowl_3"), 0.27, 4.2, 0.002, 1.2)
    after = ring(1.5)
    for note, g in [("C4", 1.0), ("G4", 0.55), ("C5", 0.35)]:
        mix(after, unit(pitch(bowl, 621.0, hz(note))), 0, g)
    mix(after, unit(lp(hit("heavy_3", 0.95, fade=0.3), 1700)), 0, 0.38)
    n = int(0.85 * SR)
    up = after[:n][::-1] * (np.linspace(0, 1, n) ** 1.9)[:, None]
    hold = after[: int(1.3 * SR)] * (np.linspace(1, 0, int(1.3 * SR)) ** 1.8)[:, None]
    return np.concatenate([up, hold])


@many("thunder", 3, -13.5)
def thunder(k):
    """산 너머에서 구르는 천둥. 쉭 소리는 걷어 낸다."""
    x = lp(hp(cut(raw(f"thunder_{k + 1}"), 0, 5.7, [0.5, 0.2, 0.2][k], 2.4), 48), [800, 1000, 1000][k])
    return fade_out(x, 1.5)


@sound("wooden_fish", -14)
def wooden_fish():
    """목어. 한 번 두드린 소리로 점점 잦게 다섯 번을 친다."""
    out = ring(1.8)
    knock = unit(lp(hit("wooden_fish_b_2", 0.30, pre=0.004, fade=0.2), 2600))
    for k, (at, g, f) in enumerate([(0, 1, 330), (0.24, 0.76, 330), (0.44, 0.60, 330), (0.60, 0.46, 370), (0.73, 0.34, 370)]):
        mix(out, pitch(knock, 294, f), at, g, -0.3 + k * 0.15)
    return fade_out(reverb(out, 0.22, 1.4), 0.4)


@many("brush", 3, -18)
def brush(k):
    """붓이 종이를 한 번 지난다."""
    a, b, r = [(0.34, 1.24, 0.80), (0.38, 1.20, 0.87), (0.30, 1.22, 0.74)][k]
    return mono(lp(slow(cut(clean(raw("scroll_open_4")), a, b, 0.08, 0.30), r), 4600))


@sound("rain_loop", -15, 0)
def rain_loop():
    """지나가는 비. 방울이 하나하나 들리는 가는 비다."""
    a = hp(raw("drizzle_1"), 170)
    return around(chain([a, slow(a, 1.15)], 2.0), lambda y: lp(y, 5600))


def far_bugs(r, seed, lo=0.25):
    """멀리서 한 덩어리로 우는 풀벌레. r배 느리게 해 높이를 낮춘다."""
    x = slow(raw("bug_1"), r)
    x = around(bed([x, x[::-1]], BED, 4.0), lambda y: lp(hp(y, 3700 / r, 4), 7000 / r, 3))
    return unit(x) * np.maximum(0, forge.slow_wave(len(x), rng(seed), [1, 2, 3, 5], lo, 1))[:, None]


@sound("amb_autumn", -18)
def amb_autumn():
    """풀벌레가 성겨지고, 가랑잎이 드문드문 물가를 구른다."""
    out = shore(500) * 0.15
    out += far_bugs(1.75, "autumn", -0.7) * 0.34
    leaves = [arc(unit(lake(lp(hp(cut(raw(f"season_autumn_b_{k}"), 0.1, 3.6, 0.6, 1.4), 300), 2400), 0.35, 1.6)), 0.7) for k in (2, 3, 1)]
    scatter(out, "leaves", leaves, 4, 0.10, 0.20)
    scatter(out, "autumn eaves", [unit(lp(lake(forge.wind_bell(), 0.7, 2.5, 3000), 3000))], 2, 0.10, 0.16)
    return out


@sound("amb_spring", -20)
def amb_spring():
    """멀리 가는 물이 흐르고, 건너편에서 개구리 몇이 운다."""
    s = raw("season_spring_2")
    out = unit(even(around(bed([slow(s, r) for r in (1.0, 1.2, 1.1, 1.3, 1.15, 1.25)], BED, 1.2), lambda y: lp(hp(y, 200), 2100)), 0.4)) * 0.17
    f = lp(hp(raw("frog_2"), 700, 3), 4200)
    frogs = [unit(lake(cut(f, a, a + d, 0.12, 0.4), 0.35, 1.6, 4200)) for a, d in ((0.3, 1.9), (3.0, 2.6), (6.1, 1.7))]
    scatter(out, "frogs", frogs, 9, 0.16, 0.42)
    dots(out, "spring drops", drips(), 14, 0.10, 0.32)
    return out


@sound("amb_summer", -15)
def amb_summer():
    """가는 밤비와 개구리."""
    a = hp(raw("drizzle_1"), 170)
    out = unit(around(bed([a, slow(a, 1.2), slow(a, 1.1)], BED, 3.0), lambda y: lp(y, 4600))) * 0.42
    f = lp(hp(raw("rain_frogs_2"), 450, 3), 4200)
    frogs = [unit(lake(cut(f, t, t + 3.6, 0.8, 1.4), 0.35, 1.6, 4200)) for t in (2.0, 12.0, 21.0)]
    scatter(out, "summer frogs", frogs, 7, 0.40, 0.75)
    return out


@sound("amb_last_night", -16)
def amb_last_night():
    """화로에서 숯이 잘게 튄다. 풍경이 먼 데서 두어 번 흔들린다."""
    e = lp(hp(raw("ember_2"), 170), 4200)
    out = unit(bed([slow(e, r) for r in (1.0, 1.12, 1.05, 1.18)], BED, 2.5)) * 0.42
    out += breath(BED, 240, 0.6, "eaves") * forge.slow_wave(len(out), rng("eaves"), [1, 2, 3], 0.2, 1)[:, None] * 0.22
    scatter(out, "eaves", [unit(lp(lake(forge.wind_bell(), 0.7, 2.6, 3000), 3000))], 3, 0.14, 0.24)
    return out


if __name__ == "__main__":
    want = sys.argv[1:]
    todo = [n for n in MAKE if not want or any(w in n for w in want)]
    with ProcessPoolExecutor(max_workers=6) as ex:
        for line in ex.map(bake, todo):
            print(line, flush=True)
