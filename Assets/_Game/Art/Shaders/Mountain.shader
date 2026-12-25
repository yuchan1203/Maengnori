// 안개에 잠긴 산. 능선은 짙고 아래로 갈수록 여백으로 사라진다.
Shader "Maengnori/Mountain"
{
    Properties
    {
        _Ink ("먹빛", Color) = (.03, .04, .07, 1)
        _Far ("멀어진 정도", Range(0, 1)) = 0
        _Low ("발치의 안개", Range(0, 2)) = 1
        _Tree ("나무의 키", Range(0, 2)) = .6
        _Foot ("발치가 풀리는 높이", Range(0, 2)) = 0
        _Rim ("달빛 테두리", Range(0, 1)) = 1
        [ToggleUI] _ZW ("깊이 쓰기", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
        Pass
        {
            Name "Mountain"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite [_ZW]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Ink;
            float _Far, _Low, _Tree, _Foot, _Rim;
            CBUFFER_END

            // 능선에 선 나무들. 칸마다 키가 다른 뾰족한 삼각형을 겹친다
            float Trees(float s, float cell)
            {
                float best = 0;
                float k = floor(s / cell);
                for (int i = -1; i <= 1; i++)
                {
                    float2 h = Hash22(float2(k + i, cell * 37));
                    float x = (k + i + .2 + .6 * h.x) * cell;
                    float w = cell * (.38 + .42 * h.y);
                    float d = abs(s - x) / w;
                    float jag = .10 * abs(frac(d * 4) - .5);
                    best = max(best, (.35 + .65 * h.y) * saturate(1 - pow(saturate(d + jag), .82)));
                }
                return best;
            }

            struct Varyings { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 uv : TEXCOORD1; };

            // uv: 둘레 거리, 0 바닥~1 능선, 능선의 높이
            Varyings Vert(float3 pos : POSITION, float3 uv : TEXCOORD0)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(pos);
                o.cs = TransformWorldToHClip(o.ws);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float s = i.uv.x, v = i.uv.y, H = i.uv.z;
                float below = (1 - v) * H;                      // 능선에서 내려온 거리
                float grove = smoothstep(.34, .66, ValueNoise(float2(s * .11, 5)));
                float tree = max(Trees(s, .62), Trees(s + 40, 1.05) * .9) * lerp(.35, 1, grove);
                float carve = _Tree * (1 - tree) + (ValueNoise(float2(s * 1.4, 3)) - .5) * .12 * _Tree;
                float soft = lerp(.035, .10, _Far);
                float a = smoothstep(carve - soft, carve + soft, below);
                clip(a - .02);

                float2 q = float2(s * .22, below * .30);
                float wash = Fbm(q + Fbm(q * 2.1, 3) * 1.1, 4);
                float cun = Fbm(float2(s * 1.1 + below * .5, below * .22) * 1.3, 4); // 준법: 바위 결
                float ridge = exp(-below * .20);
                float ink = saturate(ridge * .85 + (cun - .5) * .75 * exp(-below * .07) + (wash - .5) * .5);
                float3 mist = _MistColor.rgb;
                float3 c = lerp(mist, _Ink.rgb, ink * lerp(1, .42, _Far) * lerp(1, 1.12, _Noon * (1 - _Far)));
                // 달빛을 받는 능선
                float3 toMoon = normalize(float3(_MoonDir.x, 0, _MoonDir.z));
                float facing = saturate(dot(normalize(float3(i.ws.x, 0, i.ws.z)), toMoon) * .5 + .5);
                c += _MoonColor.rgb * exp(-below * 2.2) * .085 * facing * (1 - _Far * .5) * _Rim;
                c = lerp(c, c * lerp(float3(1.7, 1.05, .8), 1, _Noon) + lerp(float3(.16, .06, .02), .035, _Noon), _Dawn * .6);

                float low = exp(-max(i.ws.y, 0) * lerp(.20, .115, _Far)) * _Low * lerp(1, .62, _Noon);
                float drift = Fbm(float2(s * .10 + SCREEN_TIME * .02, i.ws.y * .16), 3);
                c = lerp(c, mist, saturate(low * 1.1 + smoothstep(.50, .80, drift) * lerp(.62, .34, _Noon) * _Low));
                if (_Foot > 0)
                {
                    a *= smoothstep(0, _Foot, i.ws.y + (drift - .5) * _Foot * .8);
                    // 섬은 세워 둔 그림이라, 위에서 내려다볼수록 안개에 지운다
                    a *= 1 - smoothstep(.70, .84, normalize(_WorldSpaceCameraPos - i.ws).y);
                }
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
