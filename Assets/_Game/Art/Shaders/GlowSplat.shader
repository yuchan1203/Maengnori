// 연꽃이 물과 안개에 드리우는 부드러운 빛. 낮은 해상도 텍스처에 더해 그린다.
Shader "Maengnori/GlowSplat"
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

            StructuredBuffer<LotusData> _Lotus;
            float _GlowGain;

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float3 color : TEXCOORD1;
            };

            Varyings Vert(float3 pos : POSITION, uint id : SV_InstanceID)
            {
                LotusData d = _Lotus[id];
                float flash = exp(-d.age * 4.5);
                float awake = d.ready >= 0 ? saturate(d.ready * 3) : 0;
                float power = (.10 + awake * .42) * (1 - d.mute) + flash * 1.5;
                float size = (1.25 + flash * .8) * d.scale;
                Varyings o;
                o.uv = pos.xy;
                o.cs = SurfaceClip(d.pos + pos.xy * size);
                o.color = _ToneColor[(int)d.tone].rgb * power * _GlowGain;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float r2 = dot(i.uv, i.uv);
                float g = max(0, exp(-r2 * 3.4) - .034);
                return float4(i.color * g, 0);
            }
            ENDHLSL
        }
    }
}
