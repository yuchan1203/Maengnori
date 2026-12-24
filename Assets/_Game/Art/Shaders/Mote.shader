// 울린 연꽃에서 피어오르는 빛 알갱이와 상생을 잇는 빛줄.
Shader "Maengnori/Mote"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "Mote"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            struct MoteData
            {
                float3 a;       // 알갱이: 자리. 빛줄: 시작
                float age;      // 0~1
                float3 b;       // 알갱이: 속도. 빛줄: 끝
                float size;
                float3 color;
                float kind;     // 0 알갱이, 1 빛줄, 2 십자 섬광
            };
            TEXTURE2D_FLOAT(_Motes);

            MoteData ReadMote(uint id)
            {
                float4 a = ROW(_Motes, id, 0), b = ROW(_Motes, id, 1), c = ROW(_Motes, id, 2);
                MoteData d;
                d.a = a.xyz; d.age = a.w;
                d.b = b.xyz; d.size = b.w;
                d.color = c.xyz; d.kind = c.w;
                return d;
            }

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 ws : TEXCOORD1;
                FLAT float4 color : TEXCOORD2;
                FLAT float kind : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION, uint id : SV_InstanceID)
            {
                MoteData d = ReadMote(id);
                Varyings o = (Varyings)0;
                o.kind = d.kind;
                o.uv = pos.xy;
                if (d.age >= 1) { o.cs = float4(0, 0, -10, 1); return o; }
                float fade = 1 - d.age;
                float3 ws;
                if (d.kind > .5 && d.kind < 1.5)
                {
                    float t = pos.x * .5 + .5;
                    float3 p = lerp(d.a, d.b, t);
                    float len = length(d.b - d.a);
                    // 물 위로 낮은 무지개를 그리며 건너간다
                    p.y += sin(t * 3.14159) * len * .24;
                    float3 toCam = normalize(_WorldSpaceCameraPos - p);
                    float3 side = normalize(cross(d.b - d.a, toCam));
                    ws = p + side * pos.y * d.size * (.35 + .65 * sin(t * 3.14159));
                    o.color = float4(d.color * fade * fade * .8, d.age);
                }
                else
                {
                    float3 p = d.a + d.b * d.age;
                    p.x += sin(d.age * 7 + d.size * 90) * .06;
                    float3 toCam = normalize(_WorldSpaceCameraPos - p);
                    float3 right = normalize(cross(float3(0, 1, 0), toCam)), up = cross(toCam, right);
                    float s = d.size * (d.kind > 1.5 ? (.4 + d.age * 1.4) : (1 - d.age * .6));
                    ws = p + (right * pos.x + up * pos.y) * s;
                    o.color = float4(d.color * fade * (d.kind > 1.5 ? fade : 1), d.age);
                }
                o.ws = ws;
                o.cs = TransformWorldToHClip(ws);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float m;
                if (i.kind > .5 && i.kind < 1.5)
                {
                    float t = i.uv.x * .5 + .5;
                    float run = exp(-pow((t - i.color.a * 1.7) / .22, 2));
                    m = exp(-i.uv.y * i.uv.y * 9) * (.16 + run * 1.7) * smoothstep(0, .16, t) * smoothstep(1, .84, t);
                }
                else
                {
                    float r2 = dot(i.uv, i.uv);
                    m = exp(-r2 * 9) * saturate(1 - r2);
                    if (i.kind > 1.5)
                    {
                        float2 q = abs(i.uv);
                        m += (exp(-q.x * 26) + exp(-q.y * 26)) * exp(-r2 * 3.2) * saturate(1 - r2) * .8;
                    }
                }
                return half4(i.color.rgb * m * (1 - MistAmount(i.ws)), 0);
            }
            ENDHLSL
        }
    }
}
