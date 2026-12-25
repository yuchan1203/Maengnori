Shader "Maengnori/Water"
{
    Properties
    {
        _Deep ("깊은 물", Color) = (.018, .026, .045, 1)
        _Shallow ("먹이 풀린 물", Color) = (.045, .066, .105, 1)
        _Mirror ("비침", Range(0, 1)) = .52
        _Distort ("흔들림", Range(0, 2)) = 1
        _Ripple ("물결의 세기", Range(0, 4)) = 1.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Shallow;
            float _Mirror, _Distort, _Ripple;
            CBUFFER_END
            TEXTURE2D(_ReflectTex); SAMPLER(sampler_ReflectTex);
            float4 _SurfaceTex_TexelSize, _ReflectTex_TexelSize;

            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };

            Varyings Vert(float3 pos : POSITION)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(pos);
                o.cs = TransformWorldToHClip(o.ws);
                return o;
            }

            float2 Calm(float2 p, float t)
            {
                float2 g = 0;
                float e = .08;
                float2 q = p * .55 + float2(t * .05, t * .035);
                float a = Fbm(q, 3);
                g += float2(Fbm(q + float2(e, 0), 3) - a, Fbm(q + float2(0, e), 3) - a) / e * .055;
                q = p * 1.9 - float2(t * .11, -t * .07);
                a = ValueNoise(q);
                g += float2(ValueNoise(q + float2(e, 0)) - a, ValueNoise(q + float2(0, e)) - a) / e * .018;
                // 잔물결. 달빛이 비단처럼 매끈하지 않고 잘게 부서지게 한다
                q = p * float2(4.6, 7.4) + float2(t * .23, -t * .31);
                a = ValueNoise(q);
                g += float2(ValueNoise(q + float2(e, 0)) - a, ValueNoise(q + float2(0, e)) - a) / e * float2(.012, .020);
                return g;
            }

            // 물에 비친 모습은 가까울수록 번진다. 물결에 찢긴 꽃잎이 지글거리는 무늬가 되지 않고 수채처럼 풀린다
            float3 Mirror(float2 uv, float dist)
            {
                // 밝은 아침에는 비친 꽃의 색이 얼룩져 보이므로 더 풀어 놓는다
                float lod = lerp(2.5, .4, saturate(dist / 42)) + _Dawn * 1.6;
                float2 r = _ReflectTex_TexelSize.xy * exp2(lod) * .8;
                uv = saturate(uv);
                float3 c = SAMPLE_TEXTURE2D_LOD(_ReflectTex, sampler_ReflectTex, uv, lod).rgb * .28;
                c += SAMPLE_TEXTURE2D_LOD(_ReflectTex, sampler_ReflectTex, uv + r * float2(1, .45), lod).rgb * .18;
                c += SAMPLE_TEXTURE2D_LOD(_ReflectTex, sampler_ReflectTex, uv + r * float2(-.45, 1), lod).rgb * .18;
                c += SAMPLE_TEXTURE2D_LOD(_ReflectTex, sampler_ReflectTex, uv - r * float2(1, .45), lod).rgb * .18;
                c += SAMPLE_TEXTURE2D_LOD(_ReflectTex, sampler_ReflectTex, uv - r * float2(-.45, 1), lod).rgb * .18;
                return c;
            }

            float2 Slope(float2 uv, float texels)
            {
                float2 t = _SurfaceTex_TexelSize.xy * texels;
                float unit = t.x * 2 * _LakeInfo.y * 2;
                return float2(
                    SAMPLE_TEXTURE2D(_SurfaceTex, sampler_SurfaceTex, uv + float2(t.x, 0)).a - SAMPLE_TEXTURE2D(_SurfaceTex, sampler_SurfaceTex, uv - float2(t.x, 0)).a,
                    SAMPLE_TEXTURE2D(_SurfaceTex, sampler_SurfaceTex, uv + float2(0, t.y)).a - SAMPLE_TEXTURE2D(_SurfaceTex, sampler_SurfaceTex, uv - float2(0, t.y)).a) / unit;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ws = i.ws;
                float2 uv = SurfaceUV(ws.xz);
                float mask = EdgeMask(uv);
                float4 surf = SAMPLE_TEXTURE2D(_SurfaceTex, sampler_SurfaceTex, uv) * mask;
                // 가까운 기울기와 먼 기울기를 섞는다. 하나만 읽으면 물마루의 달빛이 화소마다 끊겨 점선이 된다
                float2 g = (Slope(uv, 1.2) + Slope(uv, 2.8)) * .5 * mask * _Ripple * .5;
                g = g / (1 + length(g) * .9);
                g += Calm(ws.xz, SCREEN_TIME);

                float3 N = normalize(float3(-g.x, 1, -g.y));
                float3 toCam = _WorldSpaceCameraPos - ws;
                float dist = length(toCam);
                float3 V = toCam / dist;

                // 먹이 물에 풀린 결
                float2 q = ws.xz * .11;
                float2 warp = float2(Fbm(q + SCREEN_TIME * .010, 3), Fbm(q.yx + 7.7 - SCREEN_TIME * .013, 3));
                float ink = Fbm(q * 1.7 + warp * 2.4, 4);
                float3 deep = lerp(_Deep.rgb, _Shallow.rgb, smoothstep(.30, .72, ink));
                deep += deep * (N.x + N.z) * .7;

                float2 suv = GetNormalizedScreenSpaceUV(i.cs);
                float2 off = N.xz * _Distort * float2(.55, .9) * saturate(14 / dist) * lerp(1, .38, _Dawn);
                float3 refl = Mirror(suv + off, dist);
                float f = pow(1 - saturate(dot(N, V)), 4);
                float mirror = lerp(_Mirror, 1, f);

                // 달이 비친 자리가 하얗게 타지 않게 밝은 쪽을 눌러 담는다
                refl = refl / (1 + max(refl.r, max(refl.g, refl.b)) * .55);
                // 한낮의 호수는 벼루에 고인 먹물이다. 흰 하늘이 비쳐 바래지 않게 한다
                float3 c = deep * lerp(1, .55, _Noon) + refl * mirror * lerp(1, .16, _Noon);

                // 달빛 윤슬
                float3 R = reflect(-V, N);
                float glint = pow(saturate(dot(R, _MoonDir.xyz)), 300) * .85 + pow(saturate(dot(R, _MoonDir.xyz)), 24) * .03;
                c += _MoonColor.rgb * glint * lerp(1, .22, _Noon);

                float3 glow = GlowAt(ws.xz + g * .6);
                c += glow * (.14 + .26 * ink);
                c += max(surf.rgb, -c * .85);

                float alpha = lerp(.80, 1, f);
                float mist = MistAmount(ws);
                // 한낮에는 가장자리가 안개가 아니라 종이에 스민 먹이다. 결을 따라 들쭉날쭉 번진다
                if (_Noon > .001)
                {
                    float fiber = Fbm(ws.xz * float2(.34, .46) + Fbm(ws.xz * 1.1, 2) * .7, 4) - .5;
                    mist = lerp(mist, smoothstep(.08, .92, mist + fiber * saturate(4 * mist * (1 - mist))), _Noon);
                }
                alpha = lerp(alpha, 1, saturate(dist / 60 + mist));
                c = lerp(c, _MistColor.rgb, mist);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
