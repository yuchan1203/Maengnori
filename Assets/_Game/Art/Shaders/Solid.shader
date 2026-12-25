// 누각과 악기처럼 손에 잡히는 것들. 정점색 rgb는 바탕색, a는 스스로 내는 빛이다.
Shader "Maengnori/Solid"
{
    Properties
    {
        _Gloss ("윤기", Range(0, 1)) = .2
        _Emit ("빛", Color) = (1, .72, .36, 1)
        _EmitGain ("빛의 세기", Float) = 0
        _Wet ("젖음", Range(0, 1)) = 1
        _Grain ("결", Range(0, 1)) = .35
        _Fade ("사라짐", Range(0, 1)) = 0
        _FadeColor ("사라질 때의 빛", Color) = (1, .8, .5, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Solid"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Emit, _FadeColor;
            float _Gloss, _EmitGain, _Wet, _Grain, _Fade;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float3 n : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 n : TEXCOORD1;
                float4 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float3 os : TEXCOORD4;
            };

            Varyings Vert(Attributes a)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(a.pos);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(a.n);
                o.color = a.color;
                o.uv = a.uv;
                o.os = a.pos;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float3 V = normalize(_WorldSpaceCameraPos - i.ws);
                float3 n = normalize(i.n);
                n = dot(n, V) < 0 ? -n : n;
                float grain = ValueNoise3(i.os * float3(9, 26, 9)) * .6 + ValueNoise3(i.os * 31) * .4;
                float3 albedo = i.color.rgb * lerp(1, .62 + grain * .76, _Grain);
                // 먹과 단청은 한 번에 고르게 칠해지지 않는다. 넓은 붓이 지나간 자리마다 짙고 옅다
                float wash = ValueNoise3(i.os * float3(1.5, 2.3, 1.5) + 3) * .62 + ValueNoise3(i.os * float3(4.3, 6.1, 4.3)) * .38;
                albedo *= .66 + .68 * wash;
                // 막 물에서 올라온 자리는 젖어 어둡고 반들거린다
                float wet = exp(-max(i.ws.y, 0) * 1.3) * _Wet;
                albedo *= 1 - wet * .45;
                float3 c = NightLight(albedo, n, i.ws, .3);
                // 둘레의 연꽃이 벽과 기단, 처마 밑을 물들인다. 누각 아래에는 꽃이 없으니 바라보는 쪽의 빛을 가져온다
                float2 away = n.xz / max(length(n.xz), .2);
                float3 field = GlowAt(i.ws.xz + away * 1.6) + GlowAt(i.ws.xz + away * 3.2) * .8 + GlowAt(i.ws.xz + away * 5.2) * .5;
                float side = saturate(1.05 - n.y) * lerp(1, .55, saturate(-n.y));
                c += (albedo * 2.6 + .012) * field * side * exp(-max(i.ws.y, 0) * .30);
                float3 H = normalize(V + _MoonDir.xyz);
                float gloss = saturate(_Gloss + wet * .5);
                c += _MoonColor.rgb * pow(saturate(dot(n, H)), lerp(12, 90, gloss)) * gloss * .45;
                // 옆으로 비껴 선 면에는 먹선이 선다
                float facing = saturate(dot(n, V));
                c *= 1 - .55 * smoothstep(.36, .10, facing) * (.6 + .4 * wash);
                float rim = pow(1 - facing, 3.2);
                c += _MoonColor.rgb * rim * .16 * saturate(n.y * .5 + .6);
                c += _Emit.rgb * i.color.a * _EmitGain;
                c = lerp(c, c * lerp(float3(1.35, 1.05, .85), 1.10, _Noon) + albedo * lerp(float3(.62, .34, .18), .30, _Noon), _Dawn);
                if (_Fade > .001)
                {
                    float nn = ValueNoise3(i.os * 6) * .7 + ValueNoise3(i.os * 17) * .3;
                    clip(nn - _Fade);
                    c += _FadeColor.rgb * smoothstep(.12, 0, nn - _Fade) * 2.5;
                }
                return half4(ApplyMist(Sink(c, i.ws), i.ws), 1);
            }
            ENDHLSL
        }
    }
}
