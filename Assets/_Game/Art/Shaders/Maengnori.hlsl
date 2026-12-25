#ifndef MAENGNORI_INCLUDED
#define MAENGNORI_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// ─── 모든 셰이더가 함께 쓰는 전역 값. SkyView와 LakeView가 채운다 ───
float4 _ToneColor[8];      // rgb: 음의 색
float4 _ToneShape[8];      // x 길이, y 폭, z 벌어짐, w 뾰족함
float4 _MoonDir;           // xyz: 달을 향한 방향
float4 _MoonColor;
float4 _AmbientTop, _AmbientBottom;
float4 _MistColor;         // rgb, a: 진하기
float4 _LakeInfo;          // x 호수 반지름, y 수면 텍스처의 반폭, z 화면 시각, w 안개가 물러난 정도
float4 _SeasonTint;
float _ReflectPass;        // 1이면 물에 비친 모습을 그리는 중
float _Dawn;               // 0 밤, 1 해가 떠 있는 동안
float _Noon;               // 0 해돋이와 해넘이의 붉은 빛, 1 한낮의 흰 빛
float _Fever;              // 맥놀이의 세기
float4 _Focus[4];          // 또렷이 보일 자리. xy 자리, z 반지름, w 세기
float _FieldDim;           // 붓을 든 동안 밭 전체가 물러난 정도
float _Crowd;              // 밭이 찬 정도. 찰수록 가만한 꽃은 여려지고 울린 꽃만 빛난다

TEXTURE2D(_SurfaceTex); SAMPLER(sampler_SurfaceTex); // rgb 물결 빛, a 높이
TEXTURE2D(_GlowTex);    SAMPLER(sampler_GlowTex);    // 연꽃이 물에 드리운 빛

#define SCREEN_TIME _LakeInfo.z

// 한 송이, 한 줄의 꼭짓점은 모두 같은 값을 낸다. 웹에서는 flat이 도형 셰이더로 흉내 내져 느리므로 그냥 이어 붙인다
#if defined(SHADER_API_GLES3)
#define FLAT
#else
#define FLAT nointerpolation
#endif

// ─── 한꺼번에 그리는 것들의 자료 ─────────────────────────────────
// 하나가 화소 셋이고 한 줄에 예순넷씩 놓인다. C#의 Rows가 채운다

#define ROW(tex, id, k) LOAD_TEXTURE2D_LOD(tex, int2(((id) & 63) * 3 + (k), (id) >> 6), 0)

struct LotusData
{
    float2 pos;
    float tone;
    float seed;
    float age;      // 울린 뒤 지난 시간
    float ready;    // 깨어난 뒤 지난 시간. 음수면 깨어나기까지 남은 시간
    float born;
    float streak;
    float mute;
    float scale;
    float loud;     // 이 울림이 얼마나 밝게 터지는지
    float alone;    // 1이면 따로 띄운 꽃. 둘레와 함께 물러나지 않는다
};

TEXTURE2D_FLOAT(_Lotus);

LotusData ReadLotus(uint id)
{
    float4 a = ROW(_Lotus, id, 0), b = ROW(_Lotus, id, 1), c = ROW(_Lotus, id, 2);
    LotusData d;
    d.pos = a.xy; d.tone = a.z; d.seed = a.w;
    d.age = b.x; d.ready = b.y; d.born = b.z; d.streak = b.w;
    d.mute = c.x; d.scale = c.y; d.loud = c.z; d.alone = c.w;
    return d;
}

struct RingData
{
    float2 center;
    float radius;
    float width;
    float4 color;   // rgb, a 세기
    float height;
    float kind;     // 0 물결, 1 점선, 2 침묵
};

TEXTURE2D_FLOAT(_Rings);

RingData ReadRing(uint id)
{
    float4 a = ROW(_Rings, id, 0), b = ROW(_Rings, id, 1), c = ROW(_Rings, id, 2);
    RingData d;
    d.center = a.xy; d.radius = a.z; d.width = a.w;
    d.color = b;
    d.height = c.x; d.kind = c.y;
    return d;
}

// ─── 잡음 ────────────────────────────────────────────────────────

float Hash11(float p)
{
    p = frac(p * .1031);
    p *= p + 33.33;
    return frac(p * (p + p));
}

float Hash21(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float2 Hash22(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * float3(.1031, .1030, .0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

float3 Hash33(float3 p)
{
    p = frac(p * float3(.1031, .1030, .0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
}

float ValueNoise3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float n = i.x + i.y * 157 + 113 * i.z;
    float4 a = float4(Hash11(n), Hash11(n + 1), Hash11(n + 157), Hash11(n + 158));
    float4 b = float4(Hash11(n + 113), Hash11(n + 114), Hash11(n + 270), Hash11(n + 271));
    float4 c = lerp(a, b, f.z);
    float2 d = lerp(c.xz, c.yw, f.x);
    return lerp(d.x, d.y, f.y);
}

float Fbm(float2 p, int octaves)
{
    float v = 0, a = .5;
    for (int i = 0; i < octaves; i++)
    {
        v += a * ValueNoise(p);
        p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 17.3;
        a *= .5;
    }
    return v;
}

// x: 가장 가까운 경계까지의 거리, y: 칸 번호
float2 Voronoi(float2 p)
{
    float2 n = floor(p), f = frac(p);
    float2 mg = 0, mr = 0;
    float md = 8;
    for (int j = -1; j <= 1; j++)
    for (int i = -1; i <= 1; i++)
    {
        float2 g = float2(i, j), o = Hash22(n + g), r = g + o - f;
        float d = dot(r, r);
        if (d < md) { md = d; mr = r; mg = g; }
    }
    md = 8;
    for (int y = -2; y <= 2; y++)
    for (int x = -2; x <= 2; x++)
    {
        float2 g = mg + float2(x, y), o = Hash22(n + g), r = g + o - f;
        if (dot(mr - r, mr - r) > 1e-5) md = min(md, dot(.5 * (mr + r), normalize(r - mr)));
    }
    return float2(md, Hash21(n + mg));
}

// ─── 수면 텍스처 ─────────────────────────────────────────────────

float2 SurfaceUV(float2 xz) { return xz / (2 * _LakeInfo.y) + .5; }

float4 SurfaceClip(float2 xz)
{
    float4 p = float4(xz / _LakeInfo.y, .5, 1);
#if UNITY_UV_STARTS_AT_TOP
    p.y = -p.y;
#endif
    return p;
}

float EdgeMask(float2 uv)
{
    float2 e = smoothstep(0, .02, uv) * smoothstep(0, .02, 1 - uv);
    return e.x * e.y;
}

float WaterHeight(float2 xz)
{
    float2 uv = SurfaceUV(xz);
    float h = SAMPLE_TEXTURE2D_LOD(_SurfaceTex, sampler_SurfaceTex, uv, 0).a * EdgeMask(uv);
    return h / (1 + abs(h) * 1.4); // 물결이 한데 몰려도 연꽃이 튀어 오르지 않게 누른다
}

float3 GlowAt(float2 xz)
{
    float2 uv = SurfaceUV(xz);
    return SAMPLE_TEXTURE2D_LOD(_GlowTex, sampler_GlowTex, uv, 0).rgb * EdgeMask(uv);
}

// 물결과 붓길의 빛. 잎 위로도 이어져 연꽃이 빽빽해도 끊겨 보이지 않는다
float3 SurfaceLight(float2 xz)
{
    float2 uv = SurfaceUV(xz);
    return SAMPLE_TEXTURE2D(_SurfaceTex, sampler_SurfaceTex, uv).rgb * EdgeMask(uv);
}

// 1이면 그대로, 0이면 다 물러났다. 표적 둘레의 연꽃은 어두워져 그 자리를 내준다
float Yield(float2 xz)
{
    float k = 1 - _FieldDim;
    for (int i = 0; i < 4; i++)
        k *= 1 - _Focus[i].w * smoothstep(1, .45, length(xz - _Focus[i].xy) / max(_Focus[i].z, .01));
    return k;
}

// ─── 빛과 안개 ───────────────────────────────────────────────────

// 구름 그늘이 꽃밭을 천천히 지나간다. 가만한 꽃과 잎이 덩어리로 밝고 어두워져 넓은 밭이 납작해 보이지 않는다
float CloudShade(float2 xz)
{
    float2 p = xz * .15 + float2(SCREEN_TIME * .035, SCREEN_TIME * .016);
    float k = ValueNoise(p) * .68 + ValueNoise(p * 2.3 + 7.1) * .32;
    return lerp(1, lerp(.42, 1.22, smoothstep(.30, .68, k)), _Crowd * (1 - _Dawn));
}

float3 NightLight(float3 albedo, float3 n, float3 ws, float wrap)
{
    float l = saturate((dot(n, _MoonDir.xyz) + wrap) / (1 + wrap));
    float3 amb = lerp(_AmbientBottom.rgb, _AmbientTop.rgb, n.y * .5 + .5);
    float3 under = GlowAt(ws.xz) * saturate(.65 - n.y * .5) * exp(-max(ws.y, 0) * .45);
    return albedo * (_MoonColor.rgb * l + amb + under * 1.6);
}

float MistAmount(float3 ws)
{
    float r = length(ws.xz);
    float n = Fbm(ws.xz * .045 + float2(SCREEN_TIME * .012, SCREEN_TIME * .007), 3) - .5;
    // 한낮에는 먹이 종이에 번지다 멎은 가장자리가 된다
    float edge = _LakeInfo.x + 1.5 + n * lerp(9, 13, _Noon);
    float bank = smoothstep(edge, edge + lerp(17, 11, _Noon), r);
    float high = exp(-max(ws.y - 1, 0) * .09);
    return saturate(bank * high * _MistColor.a);
}

float3 ApplyMist(float3 c, float3 ws)
{
    return lerp(c, _MistColor.rgb, MistAmount(ws));
}

// 호수 건너편은 밤안개만큼 물러난다. 같은 크기의 연꽃이 가득해도 앞뒤가 읽힌다
float3 Aerial(float3 c, float3 ws)
{
    float near = length(_WorldSpaceCameraPos), d = length(_WorldSpaceCameraPos - ws);
    float far = saturate((d - near) / (_LakeInfo.x * 1.05) + .10);
    return lerp(c, _MistColor.rgb * .8 + c * .22, far * far * .62 * (1 - _Dawn));
}

// 물에 잠긴 부분은 깊이만큼 어둠에 먹힌다
float3 Sink(float3 c, float3 ws)
{
    float d = max(0, -ws.y);
    return lerp(_AmbientBottom.rgb * .10, c, exp(-d * 2.0) * (d > 0 ? .6 : 1));
}

void ClipReflection(float3 ws)
{
    if (_ReflectPass > .5) clip(ws.y + .015);
}

float EaseOutBack(float t)
{
    t = saturate(t) - 1;
    return 1 + 2.7 * t * t * t + 1.7 * t * t;
}

#endif
