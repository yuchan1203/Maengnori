// 붓길. 수면 텍스처에 그려서 물결과 함께 흔들린다.
Shader "Maengnori/SurfacePath"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            float4 _PathColor;   // rgb, a 세기
            float4 _PathFlow;    // x 흐르는 속도, y 그리는 중인 정도

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float2 uv : TEXCOORD0; // 길을 따라간 거리, 가로 -1~1
                float2 end : TEXCOORD1; // 전체 길이, 닫힘
            };

            Varyings Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, float2 end : TEXCOORD1)
            {
                Varyings o;
                o.cs = SurfaceClip(pos.xz);
                o.uv = uv;
                o.end = end;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float s = i.uv.x, v = i.uv.y;
                // 마른 붓이 지나간 결
                float hair = ValueNoise(float2(s * .55, v * 9)) * .6 + ValueNoise(float2(s * 1.7, v * 21)) * .4;
                float body = smoothstep(1, .35, abs(v) + (hair - .5) * .5);
                float edge = exp(-pow((abs(v) - .72) / .16, 2)) * .8;
                // 물결이 가는 쪽으로 빛이 흐른다
                float f = frac(s / 3.4 - SCREEN_TIME * _PathFlow.x / 3.4);
                float head = pow(f, 7) * smoothstep(1, .97, f);
                float chevron = frac((s - abs(v) * .35) / 1.7 - SCREEN_TIME * _PathFlow.x / 1.7);
                float arrow = smoothstep(.93, 1, chevron) * smoothstep(.95, .4, abs(v)) * _PathFlow.y;
                float ends = i.end.y > .5 ? 1 : smoothstep(0, .5, s) * smoothstep(0, .5, i.end.x - s);
                float light = (body * hair * .26 + edge * .20 + head * body * .55 + arrow * .7) * ends;
                return float4(_PathColor.rgb * light * _PathColor.a, 0);
            }
            ENDHLSL
        }
    }
}
