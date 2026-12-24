"""탁본 글씨에 쓰는 글꼴을 굽는다.

Noto Serif KR 가변 글꼴(SIL OFL 1.1)에서 필요한 굵기와 글자만 뽑아 정적 글꼴로 만든다.
숫자는 폭을 하나로 맞춰, 쉬지 않고 바뀌는 수가 좌우로 떨리지 않게 한다.

    python Tools/TypeForge/noto.py [가변 글꼴 경로]
"""
import glob, os, re, struct, sys
from array import array

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = sys.argv[1] if len(sys.argv) > 1 else "C:/Windows/Fonts/NotoSerifKR-VF.ttf"
OUT = os.path.join(ROOT, "Assets/_Game/Art/Fonts")
WEIGHTS = {"Bold": 700, "Black": 900}
EXTRA = "×÷·…→←↑↓∞≤≥○●△▲▽▼「」『』〈〉《》“”‘’–—―※°宮商角徵羽胃危一二三四五六七八九十鐘月火水木金土"


def letters():
    """완성형 한글 2,350자와 아스키, 그리고 코드에 적힌 글자를 모두 담는다."""
    s = set(map(chr, range(0x20, 0x7F))) | set(EXTRA)
    for hi in range(0xB0, 0xC9):
        for lo in range(0xA1, 0xFF):
            s.add(bytes((hi, lo)).decode("euc-kr"))
    for p in glob.glob(os.path.join(ROOT, "Assets/_Game/Scripts/**/*.cs"), recursive=True):
        s |= set(re.findall(r"[가-힣]", open(p, encoding="utf-8").read()))
    return sorted(s)


class Font:
    def __init__(self, path):
        d = self.d = open(path, "rb").read()
        self.t = {}
        for i in range(struct.unpack(">H", d[4:6])[0]):
            tag, _, o, l = struct.unpack(">4sLLL", d[12 + 16 * i:28 + 16 * i])
            self.t[tag.decode()] = d[o:o + l]
        head, maxp, hhea = self.t["head"], self.t["maxp"], self.t["hhea"]
        self.n = struct.unpack(">H", maxp[4:6])[0]
        long_ = struct.unpack(">h", head[50:52])[0]
        self.loca = struct.unpack(f">{self.n + 1}{'L' if long_ else 'H'}", self.t["loca"][:(self.n + 1) * (4 if long_ else 2)])
        if not long_: self.loca = [v * 2 for v in self.loca]
        nh = struct.unpack(">H", hhea[34:36])[0]
        self.hm = [struct.unpack(">Hh", self.t["hmtx"][4 * i:4 * i + 4]) for i in range(nh)]
        self.nh = nh
        self.cmap = self._cmap()
        self._gvar()

    def _cmap(self):
        c, m = self.t["cmap"], {}
        subs = [struct.unpack(">HHL", c[4 + 8 * i:12 + 8 * i]) for i in range(struct.unpack(">H", c[2:4])[0])]
        o = next(o for p, e, o in subs if struct.unpack(">H", c[o:o + 2])[0] == 12)
        for i in range(struct.unpack(">L", c[o + 12:o + 16])[0]):
            a, b, g = struct.unpack(">LLL", c[o + 16 + 12 * i:o + 28 + 12 * i])
            for k in range(a, b + 1): m[k] = g + k - a
        return m

    def advance(self, g): return self.hm[min(g, self.nh - 1)][0]

    def lsb(self, g):
        if g < self.nh: return self.hm[g][1]
        o = self.nh * 4 + (g - self.nh) * 2
        return struct.unpack(">h", self.t["hmtx"][o:o + 2])[0]

    # ─── 굵기 ───
    def _gvar(self):
        v = self.t["gvar"]
        _, _, axes, ns, so, _, flags, ao = struct.unpack(">HHHHLHHL", v[:20])
        self.shared = [struct.unpack(">h", v[so + 2 * i:so + 2 * i + 2])[0] / 16384 for i in range(ns)]
        k = self.n + 1
        off = struct.unpack(f">{k}{'L' if flags & 1 else 'H'}", v[20:20 + k * (4 if flags & 1 else 2)])
        self.goff = [ao + (o if flags & 1 else o * 2) for o in off]

    def place(self, weight):
        """굵기를 0에서 1 사이의 자리로 옮긴다."""
        o = struct.unpack(">4slll", self.t["fvar"][16:32])
        lo, hi = o[1] / 65536, o[3] / 65536
        x = (weight - lo) / (hi - lo)
        a = self.t["avar"]
        pts = [struct.unpack(">hh", a[10 + 4 * i:14 + 4 * i]) for i in range(struct.unpack(">H", a[8:10])[0])]
        pts = [(p / 16384, q / 16384) for p, q in pts]
        for (p0, q0), (p1, q1) in zip(pts, pts[1:]):
            if p0 <= x <= p1: return q0 + (q1 - q0) * (x - p0) / (p1 - p0)

    @staticmethod
    def _points(v, o):
        c = v[o]; o += 1
        if c == 0: return None, o
        if c & 0x80: c = (c & 0x7F) << 8 | v[o]; o += 1
        out, at = [], 0
        while len(out) < c:
            r = v[o]; o += 1
            for _ in range((r & 0x7F) + 1):
                if r & 0x80: at += v[o] << 8 | v[o + 1]; o += 2
                else: at += v[o]; o += 1
                out.append(at)
        return out, o

    @staticmethod
    def _deltas(v, o, n):
        out = []
        while len(out) < n:
            r = v[o]; o += 1
            c = (r & 0x3F) + 1
            if r & 0x80: out += [0] * c
            elif r & 0x40: out += struct.unpack(f">{c}h", v[o:o + 2 * c]); o += 2 * c
            else: out += struct.unpack(f">{c}b", v[o:o + c]); o += c
        return out, o

    def shift(self, g, pts, ends, at):
        """글자 하나의 점들을 굵기에 맞춰 옮긴다. pts의 끝 네 점은 글자 폭을 잰다."""
        v, a, b = self.t["gvar"], self.goff[g], self.goff[g + 1]
        n = len(pts)
        dx, dy = [0.0] * n, [0.0] * n
        if a == b: return pts
        count, do = struct.unpack(">HH", v[a:a + 4])
        o, data = a + 4, a + do
        common = None
        if count & 0x8000: common, data = self._points(v, data)
        for _ in range(count & 0x0FFF):
            size, idx = struct.unpack(">HH", v[o:o + 4]); o += 4
            if idx & 0x8000: peak = struct.unpack(">h", v[o:o + 2])[0] / 16384; o += 2
            else: peak = self.shared[idx & 0x0FFF]
            lo, hi = min(peak, 0), max(peak, 0)
            if idx & 0x4000: lo, hi = (q / 16384 for q in struct.unpack(">hh", v[o:o + 4])); o += 4
            if peak == 0: k = 1
            elif at < lo or at > hi or at == 0: k = 0
            elif at == peak: k = 1
            elif at < peak: k = (at - lo) / (peak - lo)
            else: k = (hi - at) / (hi - peak)
            q, data = data, data + size
            if k == 0: continue
            which = common
            if idx & 0x2000: which, q = self._points(v, q)
            m = n if which is None else len(which)
            xs, q = self._deltas(v, q, m)
            ys, q = self._deltas(v, q, m)
            if which is None:
                for i in range(n): dx[i] += k * xs[i]; dy[i] += k * ys[i]
                continue
            tx, ty = {}, {}
            for i, x, y in zip(which, xs, ys): tx[i] = x; ty[i] = y
            self._fill(pts, ends, tx, 0); self._fill(pts, ends, ty, 1)
            for i, x in tx.items(): dx[i] += k * x
            for i, y in ty.items(): dy[i] += k * y
        return [(x + dx[i], y + dy[i]) for i, (x, y) in enumerate(pts)]

    @staticmethod
    def _fill(pts, ends, t, ax):
        """적혀 있지 않은 점은 같은 획의 이웃한 두 점 사이에서 어림한다."""
        start = 0
        for e in ends:
            known = [i for i in range(start, e + 1) if i in t]
            if known and len(known) < e - start + 1:
                base = {i: t[i] for i in known}
                for a, b in zip(known, known[1:] + known[:1]):
                    i = a
                    while True:
                        i = start if i == e else i + 1
                        if i == b: break
                        ca, cb, c = pts[a][ax], pts[b][ax], pts[i][ax]
                        da, db = base[a], base[b]
                        if ca == cb: t[i] = da if da == db else 0
                        else:
                            if ca > cb: ca, cb, da, db = cb, ca, db, da
                            t[i] = da if c <= ca else db if c >= cb else da + (db - da) * (c - ca) / (cb - ca)
            start = e + 1

    # ─── 모양 ───
    def outline(self, g, at):
        """(점, 획의 끝, 곡선 위의 점인지, 폭)을 돌려준다. 조각으로 된 글자는 풀어 한 덩어리로 만든다."""
        d = self.t["glyf"][self.loca[g]:self.loca[g + 1]]
        adv = self.advance(g)
        if not d:
            p = self.shift(g, [(0, 0), (adv, 0), (0, 0), (0, 0)], [], at)
            return [], [], [], p[1][0] - p[0][0]
        nc, x0 = struct.unpack(">hh", d[:4])
        left = x0 - self.lsb(g)
        ghost = [(left, 0), (left + adv, 0), (0, 0), (0, 0)]
        if nc < 0:
            parts, o = [], 10
            while True:
                fl, sub = struct.unpack(">HH", d[o:o + 4]); o += 4
                ax, ay = struct.unpack(">hh" if fl & 1 else ">bb", d[o:o + (4 if fl & 1 else 2)]); o += 4 if fl & 1 else 2
                m = [1, 0, 0, 1]
                if fl & 8: m[0] = m[3] = struct.unpack(">h", d[o:o + 2])[0] / 16384; o += 2
                elif fl & 0x40: m[0], m[3] = (q / 16384 for q in struct.unpack(">hh", d[o:o + 4])); o += 4
                elif fl & 0x80: m = [q / 16384 for q in struct.unpack(">4h", d[o:o + 8])]; o += 8
                parts.append((sub, ax, ay, m))
                if not fl & 0x20: break
            moved = self.shift(g, [(p[1], p[2]) for p in parts] + ghost, list(range(len(parts))), at)
            P, E, C = [], [], []
            for (sub, _, _, m), (ax, ay) in zip(parts, moved):
                p, e, c, _ = self.outline(sub, at)
                E += [len(P) + q for q in e]
                P += [(x * m[0] + y * m[2] + ax, x * m[1] + y * m[3] + ay) for x, y in p]
                C += c
            w0, w1 = moved[len(parts)], moved[len(parts) + 1]
        else:
            E = list(struct.unpack(f">{nc}H", d[10:10 + 2 * nc]))
            o = 10 + 2 * nc
            o += 2 + struct.unpack(">H", d[o:o + 2])[0]
            n, F = E[-1] + 1, []
            while len(F) < n:
                f = d[o]; o += 1
                F.append(f)
                if f & 8: F += [f] * d[o]; o += 1
            def axis(o, short, same):
                q, out = 0, []
                for f in F:
                    if f & short: q += d[o] if f & same else -d[o]; o += 1
                    elif not f & same: q += struct.unpack(">h", d[o:o + 2])[0]; o += 2
                    out.append(q)
                return out, o
            X, o = axis(o, 2, 16)
            Y, o = axis(o, 4, 32)
            C = [f & 1 for f in F]
            moved = self.shift(g, list(zip(X, Y)) + ghost, E, at)
            P, w0, w1 = moved[:n], moved[n], moved[n + 1]
        return [(x - w0[0], y) for x, y in P], E, C, w1[0] - w0[0]


def glyph(P, E, C):
    if not P: return b"", (0, 0, 0, 0)
    Q = [(round(x), round(y)) for x, y in P]
    xs, ys = [q[0] for q in Q], [q[1] for q in Q]
    box = (min(xs), min(ys), max(xs), max(ys))
    F, X, Y, px, py = [], b"", b"", 0, 0
    for (x, y), c in zip(Q, C):
        f, dx, dy = c, x - px, y - py
        px, py = x, y
        if dx == 0: f |= 16
        elif -256 < dx < 256: f |= 2 | (16 if dx > 0 else 0); X += bytes((abs(dx),))
        else: X += struct.pack(">h", dx)
        if dy == 0: f |= 32
        elif -256 < dy < 256: f |= 4 | (32 if dy > 0 else 0); Y += bytes((abs(dy),))
        else: Y += struct.pack(">h", dy)
        F.append(f)
    F[0] |= 0x40  # 겹친 획이 있다
    fl, i = b"", 0
    while i < len(F):
        k = 1
        while i + k < len(F) and F[i + k] == F[i] and k < 256: k += 1
        fl += bytes((F[i] | 8, k - 1)) if k > 1 else bytes((F[i],))
        i += k
    out = struct.pack(">5h", len(E), *box) + struct.pack(f">{len(E)}H", *E) + b"\0\0" + fl + X + Y
    return out + b"\0" * (-len(out) % 4), box


def table_cmap(pairs):
    """BMP만 쓰므로 4번 꼴 하나면 된다."""
    seg = []
    for c, g in pairs:
        if seg and c == seg[-1][1] + 1 and g - c == seg[-1][2]: seg[-1][1] = c
        else: seg.append([c, c, g - c])
    seg.append([0xFFFF, 0xFFFF, 1])
    n = len(seg)
    p = 1
    while p * 2 <= n: p *= 2
    body = struct.pack(">HHHH", n * 2, p * 2, p.bit_length() - 1, (n - p) * 2)
    body += b"".join(struct.pack(">H", s[1]) for s in seg) + b"\0\0" + b"".join(struct.pack(">H", s[0]) for s in seg)
    body += b"".join(struct.pack(">H", s[2] & 0xFFFF) for s in seg) + b"\0\0" * n
    return struct.pack(">HHHHL", 0, 1, 3, 1, 12) + struct.pack(">HHH", 4, len(body) + 6, 0) + body


def table_name(font, style):
    old, keep = font.t["name"], {}
    _, c, so = struct.unpack(">HHH", old[:6])
    for i in range(c):
        p, e, la, ni, ln, of = struct.unpack(">6H", old[6 + 12 * i:18 + 12 * i])
        if p == 3 and la == 0x409: keep[ni] = old[so + of:so + of + ln]
    u = lambda s: s.encode("utf-16be")
    names = {0: keep[0], 1: u("Noto Serif KR " + style), 2: u("Regular"), 3: u("Noto Serif KR " + style + " subset"), 4: u("Noto Serif KR " + style),
             5: keep[5], 6: u("NotoSerifKR-" + style), 7: keep.get(7, b""), 13: keep[13], 14: keep[14]}
    rec, data = b"", b""
    for i, s in sorted(names.items()):
        rec += struct.pack(">6H", 3, 1, 0x409, i, len(s), len(data)); data += s
    return struct.pack(">HHH", 0, len(names), 6 + 12 * len(names)) + rec + data


def bake(font, style, weight, chars):
    at = font.place(weight)
    chars = [c for c in chars if ord(c) in font.cmap]
    gids = [0] + [font.cmap[ord(c)] for c in chars]
    shapes = [font.outline(g, at) for g in gids]
    # 숫자의 폭을 하나로
    digits = [i + 1 for i, c in enumerate(chars) if c in "0123456789"]
    wide = max(shapes[i][3] for i in digits)
    for i in digits:
        P, E, C, w = shapes[i]
        shapes[i] = [(x + (wide - w) / 2, y) for x, y in P], E, C, wide
    glyf, loca, hmtx, boxes = [], [0], b"", []
    for P, E, C, w in shapes:
        b, box = glyph(P, E, C)
        glyf.append(b); loca.append(loca[-1] + len(b)); boxes.append(box)
        hmtx += struct.pack(">Hh", round(w), box[0])
    n = len(shapes)
    ink = [b for b, s in zip(boxes, shapes) if s[0]]
    head = bytearray(font.t["head"])
    head[8:12] = b"\0" * 4
    head[36:44] = struct.pack(">4h", min(b[0] for b in ink), min(b[1] for b in ink), max(b[2] for b in ink), max(b[3] for b in ink))
    head[50:52] = struct.pack(">h", 1)
    hhea = bytearray(font.t["hhea"])
    hhea[10:12] = struct.pack(">H", max(round(s[3]) for s in shapes))
    hhea[34:36] = struct.pack(">H", n)
    maxp = struct.pack(">LHHHHHHHHHHHHHH", 0x10000, n, max(len(s[0]) for s in shapes), max(len(s[1]) for s in shapes), 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0)
    os2 = bytearray(font.t["OS/2"])
    os2[4:6] = struct.pack(">H", weight)
    os2[62:64] = struct.pack(">H", 0x40)
    os2[64:68] = struct.pack(">HH", ord(chars[0]), ord(chars[-1]))
    T = {"OS/2": bytes(os2), "cmap": table_cmap([(ord(c), i + 1) for i, c in enumerate(chars)]), "glyf": b"".join(glyf), "head": bytes(head), "hhea": bytes(hhea),
         "hmtx": hmtx, "loca": struct.pack(f">{n + 1}L", *loca), "maxp": maxp, "name": table_name(font, style), "post": struct.pack(">LlhhLLLLL", 0x30000, 0, -125, 50, 0, 0, 0, 0, 0)}

    def total(b):
        a = array("I", b + b"\0" * (-len(b) % 4)); a.byteswap()
        return sum(a) & 0xFFFFFFFF
    k = len(T)
    p = 1
    while p * 2 <= k: p *= 2
    out, dirs, o = b"", b"", 12 + 16 * k
    for tag in sorted(T):
        b = T[tag]
        dirs += struct.pack(">4sLLL", tag.encode(), total(b), o + len(out), len(b))
        out += b + b"\0" * (-len(b) % 4)
    file = bytearray(struct.pack(">LHHHH", 0x10000, k, p * 16, p.bit_length() - 1, (k - p) * 16) + dirs + out)
    at_head = file.index(T["head"], 12 + 16 * k)
    file[at_head + 8:at_head + 12] = struct.pack(">L", (0xB1B0AFBA - total(bytes(file))) & 0xFFFFFFFF)
    path = os.path.join(OUT, f"NotoSerifKR-{style}.ttf")
    open(path, "wb").write(file)
    print(f"{style}: 글자 {n - 1}개, {len(file) / 1e6:.2f}MB, 숫자 폭 {round(wide)}")


if __name__ == "__main__":
    font, chars = Font(SRC), letters()
    for style, weight in WEIGHTS.items(): bake(font, style, weight, chars)
