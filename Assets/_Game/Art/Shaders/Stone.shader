// 침묵석. 맞을수록 금이 번지고, 틈으로 갇힌 소리의 빛이 샌다.
Shader "Maengnori/Stone"
{
    Properties
    {
        _Crack ("금", Range(0, 1)) = 0
        _Hit ("맞은 순간", Range(0, 1)) = 0
        _CrackColor ("새는 빛", Color) = (1, .72, .3, 1)
        _HitColor ("맞은 순간의 빛", Color) = (1, .72, .3, 1)
        _Quiet ("침묵", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Stone"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _CrackColor, _HitColor;
            float _Crack, _Hit, _Quiet;
            CBUFFER_END

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 os : TEXCOORD1;
                float3 n : TEXCOORD2;
                float3 on : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION, float3 n : NORMAL)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(pos);
                o.cs = TransformWorldToHClip(o.ws);
                o.os = pos;
                o.n = TransformObjectToWorldNormal(n);
                o.on = n;
                return o;
            }

            float CrackField(float3 p, float3 n, float scale)
            {
                float3 w = pow(abs(n), 4);
                w /= dot(w, 1);
                float2 warp = float2(ValueNoise3(p * 2.7), ValueNoise3(p * 2.7 + 9)) * .5;
                float e = 9;
                if (w.x > .05) e = min(e, Voronoi((p.zy + warp) * scale).x + (1 - w.x) * .12);
                if (w.y > .05) e = min(e, Voronoi((p.xz + warp) * scale + 5).x + (1 - w.y) * .12);
                if (w.z > .05) e = min(e, Voronoi((p.xy + warp) * scale + 11).x + (1 - w.z) * .12);
                return e;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                // 각진 면을 둥근 덩어리 쪽으로 누그러뜨린다. 면이 또렷하면 바위가 아니라 수정으로 보인다
                float3 body = TransformObjectToWorldNormal(normalize(float3(i.os.x, i.os.y * .30, i.os.z) + 1e-4));
                float3 n = normalize(normalize(i.n) + body * .85), V = normalize(_WorldSpaceCameraPos - i.ws);
                float rough = ValueNoise3(i.os * 5) * .5 + ValueNoise3(i.os * 13) * .3 + ValueNoise3(i.os * 34) * .2;
                float3 albedo = lerp(float3(.020, .024, .036), float3(.115, .125, .155), rough * rough);
                // 위를 보는 면에는 이끼와 달빛이 앉는다
                float moss = smoothstep(.45, .9, n.y) * smoothstep(.42, .66, ValueNoise3(i.os * 3.1 + 4));
                albedo = lerp(albedo, float3(.050, .085, .070), moss * .7);
                albedo *= .55 + .45 * smoothstep(-.2, 1.1, i.os.y);
                // 부벽준. 붓을 옆으로 뉘어 내리찍은 자국이 결을 따라 흐른다
                float sway = ValueNoise3(i.os * 1.9) * 2.6;
                float cut = ValueNoise3(float3(i.os.x * 7.5 + sway, i.os.y * 1.15, i.os.z * 7.5 - sway));
                float dry = ValueNoise3(float3(i.os.x * 19 + sway * 2, i.os.y * 2.4, i.os.z * 19 - sway * 2));
                float stroke = smoothstep(.50, .66, cut) * (.55 + .45 * smoothstep(.30, .62, dry));
                albedo *= 1 - stroke * .72;
                albedo += smoothstep(.62, .80, dry) * smoothstep(.48, .30, cut) * .045;
                float wet = exp(-max(i.ws.y, 0) * 2.2);
                float3 bn = normalize(n + (rough - .5) * .6);
                float3 c = NightLight(albedo, bn, i.ws, .25);
                // 달을 등진 앞면도 물빛과 하늘빛으로 결이 보이게 채운다
                float face = saturate(dot(bn, V));
                float fill = saturate(dot(bn, normalize(float3(-.62, .42, -.66))));
                c += albedo * _AmbientTop.rgb * (.55 * face + .9 * saturate(bn.y) + 3.2 * fill * fill);
                c += albedo * GlowAt(i.ws.xz - V.xz * .9) * 2.2 * saturate(1.2 - i.ws.y * .5);
                float3 H = normalize(V + _MoonDir.xyz);
                c += _MoonColor.rgb * pow(saturate(dot(n, H)), 40) * (.10 + wet * .5) * rough * (1 - stroke);
                // 달을 마주한 가장자리에 빛이 걸려 어두운 물에서도 윤곽이 선다
                c += _MoonColor.rgb * pow(1 - saturate(dot(bn, V)), 2.6) * (.10 + .34 * saturate(dot(bn, _MoonDir.xyz) * .6 + .45));

                // 금은 아래에서부터 위로 번진다
                float spread = _Crack * 1.5 - saturate(i.os.y * .55 + .15) * .55 + (ValueNoise3(i.os * 1.6) - .5) * .5;
                float big = CrackField(i.os, i.on, 1.5), small = CrackField(i.os + 3.3, i.on, 3.6);
                float wB = .010 + .060 * saturate(spread), wS = .006 + .030 * saturate(spread - .35);
                float line1 = smoothstep(wB, wB * .25, big) * saturate(spread * 3);
                float line2 = smoothstep(wS, wS * .25, small) * saturate((spread - .35) * 3);
                float seam = max(line1, line2 * .8);
                float haze = (exp(-big * 11) * saturate(spread * 2) + exp(-small * 16) * saturate(spread - .3)) * .20;
                float beat = .75 + .25 * sin(SCREEN_TIME * 2.2 + i.os.y * 3);
                c = lerp(c, 0, seam * .7);
                c += _CrackColor.rgb * (seam * 2.6 + haze) * beat * (1 + _Hit * 2.2);
                // 제대로 맞은 순간에는 돌 전체가 안에서부터 달아오른다
                c += _HitColor.rgb * _Hit * (pow(1 - saturate(dot(n, V)), 2) * .95 + .15 * (1 - stroke) * (.4 + .6 * exp(-max(i.ws.y, 0) * 1.4)));
                c = lerp(c, c * .25, _Quiet * .7);
                return half4(ApplyMist(Sink(c, i.ws), i.ws), 1);
            }
            ENDHLSL
        }
    }
}
