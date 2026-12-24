// 화면의 글과 선을 탁본 자국으로 바꾸는 필터. 가장자리를 흔들고, 먹이 닿은 자리를 군데군데 닳게 한다.
Shader "Maengnori/UiRub"
{
    Properties
    {
        [HideInInspector] _MainTex ("", 2D) = "black" {}
        [NoScaleOffset] _Noise ("결", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always Blend One Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUIEFilter.cginc"

            sampler2D _MainTex, _Noise;
            float4 _MainTex_TexelSize;
            float _Scale;                 // 화면의 한 점이 몇 화소인가
            float _Slow, _Fine;           // 느린 휘어짐과 잔 떨림의 크기(점)
            float _Gain, _Cut, _Patch;    // 닳는 세기. 결 × Gain − Cut 만큼만 남는다. Patch는 넓게 바랜 자리의 몫
            float _Keep;                  // 획의 가장자리를 닳지 않게 지키는 몫. 작은 글자는 점 하나로도 다른 글자가 된다
            float _Bite;                  // 옅은 자리를 결과 견주어 알갱이로 끊는 세기. 먹방망이가 지나간 젖은 종이에 쓴다
            float _Seed;

            // 네 꼭짓점이 같은 값을 낸다. 웹에서는 flat이 느리므로 그냥 이어 붙인다
            #if defined(SHADER_API_GLES3)
            #define FLAT
            #else
            #define FLAT nointerpolation
            #endif

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                FLAT float4 rect : TEXCOORD1;
            };

            v2f vert(FilterVertexInput v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.rect = GetFilterUVRect(GetFilterRectIndex(v));
                return o;
            }

            // 밝기와 투명도. 흰 칸의 검은 글씨는 밝기로, 바탕 없이 놓인 먹 글씨는 투명도로 가장자리를 찾는다
            half2 Look(half4 c) { return half2(max(c.r, max(c.g, c.b)), c.a); }

            half Edge(half2 l, float2 uv, float2 lo, float2 hi)
            {
                half2 d = abs(l - Look(tex2D(_MainTex, clamp(uv, lo, hi))));
                return max(d.x, d.y);
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 texel = _MainTex_TexelSize.xy;
                float scale = max(_Scale, 0.25);
                // 결은 요소의 왼쪽 위에 붙들어 둔다. 요소가 아래로 자라도 이미 있던 자국은 그대로다
                float2 at = (i.uv - i.rect.xy) / texel;
                at.y = i.rect.w / texel.y - at.y;
                at = at / scale / 512 + float2(_Seed * 0.371, _Seed * 0.617);

                float4 n = tex2D(_Noise, at);
                float slow = tex2D(_Noise, at + float2(0.37, 0.61)).a;
                float2 d = (n.rg - 0.5) * _Fine + (float2(n.a, slow) - 0.5) * _Slow;

                float2 lo = i.rect.xy + texel * 0.5, hi = i.rect.xy + i.rect.zw - texel * 0.5;
                float2 uv = i.uv + d * scale * texel;
                half4 c = tex2D(_MainTex, clamp(uv, lo, hi));

                float wide = tex2D(_Noise, at * 0.25 + 0.13).a;
                half wear = saturate(lerp(n.b, wide, _Patch) * _Gain - _Cut);
                if (_Keep > 0)
                {
                    half2 l = Look(c);
                    float2 r = texel * scale * 2.6;
                    half edge = max(Edge(l, uv + float2(r.x, 0), lo, hi), Edge(l, uv - float2(r.x, 0), lo, hi));
                    edge = max(edge, max(Edge(l, uv + float2(0, r.y), lo, hi), Edge(l, uv - float2(0, r.y), lo, hi)));
                    wear = lerp(wear, 1, _Keep * saturate(edge * 3));
                }
                c *= wear;
                if (_Bite > 0)
                {
                    // 결보다 짙게 남은 알갱이만 남긴다. 가장 짙은 자리에도 아래에 눌린 자국이 조금 비친다
                    half left = c.a, grain = saturate((lerp(n.b, wide, 0.3) - 0.5) * 2.4 + 0.5);
                    c *= saturate((left - grain) * _Bite + left) * 0.9 / max(left, 0.004);
                    // 물 먹은 종이는 두께가 고르지 않다
                    c.rgb *= 0.90 + 0.20 * wide;
                }
                return c;
            }
            ENDCG
        }
    }
}
