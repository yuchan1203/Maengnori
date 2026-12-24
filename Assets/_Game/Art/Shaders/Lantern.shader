// 풍등. 한지 안에서 불꽃이 숨 쉬듯 흔들린다.
Shader "Maengnori/Lantern"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Lantern"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            struct LanternData { float3 pos; float scale; float3 color; float seed; float light; };
            TEXTURE2D_FLOAT(_Lanterns);

            LanternData ReadLantern(uint id)
            {
                float4 a = ROW(_Lanterns, id, 0), b = ROW(_Lanterns, id, 1);
                LanternData d;
                d.pos = a.xyz; d.scale = a.w;
                d.color = b.xyz; d.seed = b.w;
                d.light = ROW(_Lanterns, id, 2).x;
                return d;
            }

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 n : TEXCOORD1;
                float2 uv : TEXCOORD2;
                FLAT float4 color : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, uint id : SV_InstanceID)
            {
                LanternData d = ReadLantern(id);
                float t = SCREEN_TIME + d.seed * 30;
                float3 p = pos * d.scale;
                p.x += sin(t * .8) * .10 * p.y;
                p.z += cos(t * .67) * .10 * p.y;
                Varyings o;
                o.ws = d.pos + p;
                o.cs = TransformWorldToHClip(o.ws);
                o.n = n;
                o.uv = uv;
                float flicker = .88 + .12 * sin(t * 7.3) * sin(t * 3.1);
                o.color = float4(d.color, d.light * flicker);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float v = i.uv.y;
                float paper = .82 + .18 * Fbm(i.uv * float2(18, 7), 3);
                float rib = smoothstep(.90, 1, cos(i.uv.x * 6.2831853 * 6)) * .22;
                float fire = exp(-v * 1.9) * 1.5 + .34;
                float3 warm = lerp(float3(1, .50, .16), float3(1, .82, .52), v) * lerp(1, i.color.rgb, .35);
                float3 c = warm * fire * paper * (1 - rib) * i.color.a;
                c += NightLight(float3(.30, .24, .18), i.n, i.ws, .5) * .5;
                return half4(ApplyMist(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
