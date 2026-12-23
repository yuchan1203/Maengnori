// 수면에 놓이는 무늬: 달그림자, 침묵의 그늘, 돌의 남은 힘, 번개 자국.
Shader "Maengnori/SurfaceDecal"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            StructuredBuffer<RingData> _Rings; // radius: 크기, width: 값, kind: 종류

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 xz : TEXCOORD1;
                nointerpolation float4 color : TEXCOORD2;
                nointerpolation float4 info : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION, uint id : SV_InstanceID)
            {
                RingData d = _Rings[id];
                Varyings o;
                o.uv = pos.xy;
                o.xz = d.center + pos.xy * d.radius;
                o.cs = SurfaceClip(o.xz);
                o.color = d.color;
                o.info = float4(d.radius, d.width, d.height, d.kind);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.uv), a = atan2(i.uv.x, i.uv.y);
                float kind = i.info.w, value = i.info.y;
                float3 c = i.color.rgb * i.color.a;
                if (kind < .5)
                {
                    // 달그림자. 달의 바다가 물에 흔들려 비친다
                    float2 q = i.uv + (Fbm(i.xz * 1.1 + SCREEN_TIME * .11, 2) - .5) * .10;
                    float rr = length(q);
                    float disc = smoothstep(1, .90, rr);
                    float sea = Fbm(q * 2.2 + 3.7, 4);
                    float face = lerp(.55, 1.05, smoothstep(.35, .62, sea));
                    // 잔물결이 달빛을 가로로 가른다. 가운데는 맑게 비워 그 위의 연꽃이 묻히지 않게 한다
                    float bend = Fbm(i.xz * .55 + float2(SCREEN_TIME * .05, -SCREEN_TIME * .08), 3);
                    float slit = smoothstep(.18, .62, .5 + .5 * sin(i.xz.y * 6.5 + bend * 15 + SCREEN_TIME * .35));
                    float body = lerp(.16, .40, smoothstep(.15, 1, rr)) * lerp(.30, 1, slit);
                    float halo = exp(-abs(rr - .93) * 11) * .15 * smoothstep(1.0, .9, r);
                    float rimLine = exp(-pow((rr - .93) / .024, 2)) * .85;
                    return float4(c * (disc * face * body + halo + rimLine), 0);
                }
                if (kind < 1.5)
                {
                    // 침묵의 그늘. 빛을 빼앗는다
                    float n = Fbm(float2(a * 2.2, r * 3 - SCREEN_TIME * .35), 3);
                    float m = smoothstep(1, .15, r + (n - .5) * .5);
                    return float4(-c * m, 0);
                }
                if (kind < 2.5)
                {
                    // 돌의 남은 힘: 돌을 두른 가는 호
                    float t = frac(a / 6.2831853 + 1);
                    float ringD = abs(r - .90);
                    float on = step(t, value);
                    float ln = exp(-pow(ringD / .022, 2));
                    float back = exp(-pow(ringD / .012, 2)) * .22;
                    return float4(c * (ln * on + back), 0);
                }
                // 부드러운 빛 웅덩이
                float g = exp(-r * r * 4.2) - .015;
                return float4(c * max(0, g), 0);
            }
            ENDHLSL
        }
    }
}
