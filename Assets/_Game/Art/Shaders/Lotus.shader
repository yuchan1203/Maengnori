Shader "Maengnori/Lotus"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Lotus"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            float _LotusSize;

            struct Attributes
            {
                float3 pos : POSITION;       // 꽃잎: x 가로(-1~1), y 세로(0~1). 꽃술: 실제 위치
                float4 petal : TEXCOORD0;    // 방위각, 층(0 바깥~1 안쪽), 길이, 폭
                float4 extra : TEXCOORD1;    // 난수 둘, 종류(0 꽃잎, 1 꽃술), 여분
            };

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 n : TEXCOORD1;
                float4 uv : TEXCOORD2;       // u, v, 층, 종류
                FLAT float4 tint : TEXCOORD3; // 음의 색, 번쩍임
                FLAT float4 state : TEXCOORD4; // 벌어짐, 침묵, 구름 그늘, 물러남(따로 띄운 꽃은 2)
            };

            Varyings Vert(Attributes a, uint id : SV_InstanceID)
            {
                LotusData d = ReadLotus(id);
                int tone = (int)d.tone;
                float4 shape = _ToneShape[tone];

                // 깨어 있으면 활짝, 쉬는 동안에는 오므린다. 울리는 순간 한 번 더 젖혀진다
                float awake = d.ready >= 0 ? EaseOutBack(d.ready / .32) : 0;
                float shut = exp(-d.age * 7);
                float open = lerp(.16, 1, max(awake, shut)) + shut * .22;
                open *= 1 - d.mute * .85;
                // 해가 들면 먼 꽃부터 차례로 활짝 핀다. 이제는 아무도 오므라들지 않는다
                float sun = smoothstep(0, .35, _Dawn * 1.6 - (.5 - d.pos.y / (2 * _LakeInfo.x)) - d.seed * .15);
                open = lerp(open, 1.03, sun);
                float flash = exp(-d.age * lerp(5.5, 7.5, _Crowd));
                float t = SCREEN_TIME + d.seed * 40;
                open += sin(t * .9) * .02;

                float3 p, n;
                float layer = a.petal.y;
                if (a.extra.z < .5)
                {
                    float u = a.pos.x, v = a.pos.y;
                    float L = a.petal.z * shape.x, W = a.petal.w * shape.y;
                    // 각도는 수직에서 잰 값. 닫히면 끝이 안으로 말린다
                    float o0 = lerp(1.42, .82, layer) * lerp(1, 1.12, shape.z), o1 = lerp(.62, .12, layer) * shape.z;
                    float c0 = lerp(.80, .50, layer), c1 = lerp(-.55, -.42, layer);
                    float jitter = (a.extra.x - .5) * .16;
                    float f0 = lerp(c0, o0, open) + jitter, f1 = lerp(c1, o1, open) + jitter;
                    float df = f1 - f0;
                    df = abs(df) < 1e-3 ? 1e-3 : df;
                    float f = f0 + df * v;
                    float r = L * (cos(f0) - cos(f)) / df, y = L * (sin(f) - sin(f0)) / df;
                    float w = W * pow(saturate(sin(3.14159 * pow(saturate(v), .72))), lerp(.75, 1.05, shape.w)) * (1 - .15 * v);
                    float cup = lerp(.75, .34, saturate(open));
                    float side = u * w, lift = u * u * w * cup;
                    // 안쪽 면의 법선
                    float2 inN = float2(-cos(f), sin(f));
                    r += inN.x * lift;
                    y += inN.y * lift;
                    float s, c;
                    sincos(a.petal.x, s, c);
                    float3 radial = float3(c, 0, s), tangent = float3(-s, 0, c);
                    p = radial * (r + .035) + tangent * side + float3(0, y, 0);
                    float3 dv = radial * sin(f) + float3(0, cos(f), 0);
                    float3 du = tangent + (radial * inN.x + float3(0, inN.y, 0)) * 2 * u * cup;
                    n = normalize(cross(dv, du));
                }
                else
                {
                    p = a.pos * float3(1, lerp(.8, 1.1, open), 1);
                    n = normalize(a.pos * float3(1, .8, 1) + float3(0, .02, 0));
                }

                float yield = max(Yield(d.pos), d.alone);
                float pop = d.scale * _LotusSize * (1 + flash * .14) * lerp(.80, 1, yield);
                float rs, rc;
                sincos(d.seed * 6.2831 + sin(t * .33) * .05, rs, rc);
                p.xz = float2(p.x * rc - p.z * rs, p.x * rs + p.z * rc);
                n.xz = float2(n.x * rc - n.z * rs, n.x * rs + n.z * rc);

                // 물결 위에서 흔들린다
                float e = .35;
                float h = WaterHeight(d.pos);
                float2 g = float2(WaterHeight(d.pos + float2(e, 0)) - WaterHeight(d.pos - float2(e, 0)),
                                  WaterHeight(d.pos + float2(0, e)) - WaterHeight(d.pos - float2(0, e))) / (2 * e);
                g = clamp(g, -.6, .6);
                p.y += .035;
                float3 q = p * pop;
                q.xz -= g * q.y * .8;
                q.y += dot(g, q.xz) * .8;
                float3 ws = float3(d.pos.x, clamp(h, -.03, .34) * .5 + .02 + sin(t * .7) * .010, d.pos.y) + q;

                Varyings o;
                o.ws = ws;
                o.cs = TransformWorldToHClip(ws);
                o.n = n;
                o.uv = float4(a.pos.xy, layer, a.extra.z);
                o.tint = float4(_ToneColor[tone].rgb, flash * d.loud);
                o.state = float4(saturate(open), d.mute, lerp(CloudShade(d.pos), 1, d.alone), yield + d.alone);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float3 V = normalize(_WorldSpaceCameraPos - i.ws);
                float3 n = normalize(i.n);
                n = dot(n, V) < 0 ? -n : n;
                float open = i.state.x, flash = i.tint.w, mute = i.state.y;
                float3 tone = i.tint.rgb;
                float alone = step(1.5, i.state.w), yield = lerp(.34 + .30 * saturate(flash), 1, saturate(i.state.w));
                // 밭이 차면 가만한 꽃은 색을 거두고 먹빛으로 가라앉는다. 울린 꽃만 제 색으로 터져 물결이 보인다
                float crowd = _Crowd * (1 - _Dawn) * (1 - alone);
                float calm = crowd * (1 - saturate(flash * 1.6));
                tone = lerp(tone, dot(tone, float3(.30, .50, .20)).xxx * float3(.80, .92, 1.10), calm * .42);
                float awake = smoothstep(.2, .8, open);
                float glow = lerp(.05, lerp(lerp(.92, .20, crowd), lerp(.48, .30, _Noon), _Dawn), awake) * (1 - mute) * i.state.z + flash * lerp(1.7, 2.0, crowd);

                if (i.uv.w > .5)
                {
                    // 꽃술. 연등의 심지처럼 빛난다
                    float3 core = lerp(float3(1, .82, .48), tone, .35);
                    float3 c = core * (.25 + glow * 1.5) * yield;
                    return half4(ApplyMist(Aerial(c, i.ws), i.ws), 1);
                }

                float u = i.uv.x, v = i.uv.y;
                // 밑동은 짙고 끝은 밝다. 잎맥은 붓으로 그은 듯 가늘게
                float vein = abs(frac(u * 4.5 + .5) - .5) * 2;
                vein = smoothstep(.72, 1, vein) * (1 - v) * .35;
                float edge = smoothstep(.55, 1, abs(u)) * .35 + smoothstep(.75, 1, v) * .4;
                float3 pale = lerp(tone, float3(1, .97, .92), lerp(.62, .44, _Noon));
                float3 albedo = lerp(tone * .55, pale, saturate(v * .85 + edge * .5));
                albedo *= 1 - vein * .5;
                // 쉬는 꽃은 푸른 꽃받침에 싸인 봉오리로 돌아가 연잎에 묻힌다
                float3 bud = lerp(float3(.020, .052, .044), tone * lerp(.30, .09, crowd), smoothstep(.55, 1, v) * .7);
                albedo = lerp(bud, albedo, awake);
                albedo = lerp(albedo, dot(albedo, .33).xxx * .4, mute);

                float3 lit = NightLight(albedo, n, i.ws, .55);
                // 심지의 빛이 꽃잎을 안에서부터 비춘다
                float inner = exp(-v * 2.1) * 1.25 + .16;
                float back = pow(saturate(dot(-V, n) * .5 + .5), 2) * .35;
                float3 lantern = lerp(tone, float3(1, .86, .62), .22) * (inner + back) * glow;
                float rim = pow(1 - saturate(dot(n, V)), 3) * .22;
                float3 c = lit * lerp(.8, .42, calm) * i.state.z + lantern + pale * rim * (.25 + glow * .5) + tone * flash * .8;
                c *= yield;
                return half4(ApplyMist(Aerial(c, i.ws), i.ws), 1);
            }
            ENDHLSL
        }
    }
}
