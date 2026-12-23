Shader "Maengnori/LotusPad"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry-10" }
        Pass
        {
            Name "Pad"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            StructuredBuffer<LotusData> _Lotus;
            float _LotusSize;

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float2 uv : TEXCOORD1;
                nointerpolation float4 tint : TEXCOORD2;
                nointerpolation float3 state : TEXCOORD3; // 난수, 침묵, 물러남
            };

            Varyings Vert(float3 pos : POSITION, uint id : SV_InstanceID)
            {
                LotusData d = _Lotus[id];
                float yield = Yield(d.pos);
                float size = d.scale * _LotusSize * (.92 + .22 * frac(d.seed * 7.13)) * lerp(.86, 1, yield);
                float s, c;
                sincos(d.seed * 31.4 + 1.3, s, c);
                float2 q = float2(pos.x * c - pos.z * s, pos.x * s + pos.z * c) * size * .45;
                q += float2(c, s) * .05 * size;
                float2 xz = d.pos + q;
                float h = WaterHeight(xz);
                float3 ws = float3(xz.x, clamp(h, -.02, .30) * .45 + .030 + pos.y * .05 * size, xz.y);
                Varyings o;
                o.ws = ws;
                o.cs = TransformWorldToHClip(ws);
                o.uv = pos.xz;
                float awake = d.ready >= 0 ? saturate(d.ready * 3) : 0;
                float glow = (.12 + awake * .5) * (1 - d.mute) + exp(-d.age * 5) * 1.4;
                o.tint = float4(_ToneColor[(int)d.tone].rgb, glow);
                o.state = float3(d.seed, d.mute, yield);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float r = length(i.uv), a = atan2(i.uv.y, i.uv.x);
                // 잎의 갈라진 틈
                clip(r > .06 && abs(a) < .20 * (1.2 - r) ? -1 : 1);
                float vein = smoothstep(.93, 1, cos(a * 11 + sin(r * 6) * .2)) * smoothstep(1, .25, r) * .5;
                float ink = Fbm(i.uv * 3.5 + i.state.x * 50, 3);
                float3 leaf = lerp(float3(.016, .036, .036), float3(.044, .086, .070), ink);
                leaf = lerp(leaf, leaf * 1.9, vein);
                leaf *= lerp(.75, 1.15, r);
                leaf *= 1 + _Dawn * 1.7;
                float rim = smoothstep(.86, 1, r);
                float3 c = leaf * (_MoonColor.rgb * 1.3 + _AmbientTop.rgb * 1.6) + rim * _MoonColor.rgb * .055;
                c += i.tint.rgb * i.tint.w * exp(-r * 2.6) * .42;
                c += GlowAt(i.ws.xz) * leaf * 4;
                c *= lerp(.50, 1, i.state.z);
                c += max(SurfaceLight(i.ws.xz) * .80, -c * .75);
                return half4(ApplyMist(Aerial(c, i.ws), i.ws), 1);
            }
            ENDHLSL
        }
    }
}
