// 수면 텍스처에 물결 고리를 더해 그린다. rgb는 빛, a는 물의 높이다.
Shader "Maengnori/SurfaceRing"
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

            StructuredBuffer<RingData> _Rings;

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float2 xz : TEXCOORD0;
                nointerpolation float2 center : TEXCOORD1;
                nointerpolation float4 color : TEXCOORD2;
                nointerpolation float4 info : TEXCOORD3; // 반지름, 폭, 높이, 종류
            };

            // pos.x: 0~1 둘레, pos.y: -1 안쪽 / 1 바깥쪽
            Varyings Vert(float3 pos : POSITION, uint id : SV_InstanceID)
            {
                RingData d = _Rings[id];
                float s, c;
                sincos(pos.x * 6.2831853, s, c);
                float band = d.width * 4.5 + .12;
                float r = max(0, d.radius + pos.y * band);
                r /= pos.y > 0 ? cos(3.14159 / 72) : 1;
                Varyings o;
                o.xz = d.center + float2(c, s) * r;
                o.cs = SurfaceClip(o.xz);
                o.center = d.center;
                o.color = d.color;
                o.info = float4(d.radius, d.width, d.height, d.kind);
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 q = i.xz - i.center;
                float r = length(q), a = atan2(q.y, q.x);
                float kind = i.info.w;
                // 붓으로 그은 선처럼 굵기가 살짝 흔들린다
                // 각도가 아니라 둘레의 점으로 잡음을 읽는다. 각도는 뒤쪽에서 한 바퀴를 건너뛰어 선이 끊긴다
                float2 dir = q / max(r, 1e-4);
                float wob = kind < 1.5 ? (ValueNoise(dir * 4.2 + i.center.xy * 3 + i.info.x * .5) - .5) * i.info.y * .8 : 0;
                float d = r - i.info.x + wob;
                float w = i.info.y;
                float ln = exp(-d * d / (w * w * .32));
                float halo = exp(-abs(d) / (w * 1.7)) * .22;
                float inside = d < 0 ? exp(d / (w * 6)) * .07 : 0;
                float light = (ln + halo + inside) * i.color.a;
                if (kind > .5 && kind < 1.5)
                {
                    float dash = smoothstep(.35, .5, abs(frac(a * 24 / 6.2831853 + SCREEN_TIME * .25) - .5) * 2);
                    light = ln * dash * i.color.a;
                }
                // 띠의 끝에서 빛이 남아 있으면 원판의 테두리가 보인다
                float band = w * 4.5 + .12, cut = saturate(1 - abs(r - i.info.x) / band);
                float soft = smoothstep(0, .55, cut);
                light *= soft;
                float hw = w * 2.1 + .05;
                float h = exp(-d * d / (hw * hw)) * cos(d / hw * 2.2) * i.info.z * soft;
                return float4(i.color.rgb * light, h);
            }
            ENDHLSL
        }
    }
}
