// 물고기와 새. 몸을 흔들며 스스로 옅은 빛을 낸다.
Shader "Maengnori/Creature"
{
    Properties
    {
        _Glow ("빛", Float) = .6
        _Phase ("위상", Float) = 0
        _Bend ("흔들림", Float) = .18
        _Flap ("날갯짓", Float) = 0
        _Tint ("색", Color) = (1, 1, 1, 1)
        _Under ("물속", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Creature"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Glow, _Phase, _Bend, _Flap, _Under;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float3 n : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 color : TEXCOORD2; };

            Varyings Vert(Attributes a)
            {
                float3 p = a.pos;
                float t = SCREEN_TIME * 5 + _Phase;
                p.x += sin(p.z * 3.2 + t) * _Bend * saturate(.35 - p.z) * .8;
                p.y += sin(SCREEN_TIME * 7 + _Phase) * _Flap * abs(p.x) * abs(p.x);
                Varyings o;
                o.ws = TransformObjectToWorld(p);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(a.n);
                o.color = a.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_ReflectPass > .5 && _Under > .5) discard;
                ClipReflection(i.ws + _Under);
                float3 albedo = i.color.rgb * _Tint.rgb;
                float3 c = NightLight(albedo, SafeNormalize(i.n), i.ws, .6) + albedo * _Glow * (.4 + i.color.a);
                return half4(ApplyMist(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
