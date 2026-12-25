// 지금 보이는 호수를 탁본으로 뜬다. 둘레보다 밝은 자리만 종이로 남기고 나머지는 먹으로 두드린다. 색은 연꽃의 것만 엷게 물들인다.
Shader "Maengnori/Print"
{
    Properties
    {
        [HideInInspector] _MainTex ("", 2D) = "black" {}
        [NoScaleOffset] _Noise ("결", 2D) = "gray" {}
        [NoScaleOffset] _Ground ("먹을 두드린 바탕", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Noise, _Ground;
            float4 _MainTex_TexelSize;
            float4 _Crop;                 // 찍은 그림에서 떠낼 자리. 크기와 어긋남
            float4 _Size;                 // 뜬 그림의 칸 수
            float _Seed;

            // 눈에 보이는 밝기로 견준다. 선형으로 견주면 어두운 자리의 결이 모두 먹에 묻힌다
            float3 Seen(float2 uv, float lod) { return LinearToGammaSpace(tex2Dlod(_MainTex, float4(uv, 0, lod)).rgb); }
            float Light(float3 c) { return .55 * max(c.r, max(c.g, c.b)) + .45 * dot(c, float3(.3, .5, .2)); }

            // 작은 그림을 늘려 읽으면 네모가 드러나므로 다섯 곳을 섞는다
            float Around(float2 uv, float lod)
            {
                float2 r = _MainTex_TexelSize.xy * exp2(lod) * .8;
                float l = Light(Seen(uv, lod));
                l += Light(Seen(uv + r * float2(1, .45), lod)) + Light(Seen(uv + r * float2(-.45, 1), lod));
                l += Light(Seen(uv - r * float2(1, .45), lod)) + Light(Seen(uv - r * float2(-.45, 1), lod));
                return l * .2;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 px = i.uv * _Size.xy;
                float4 n = tex2D(_Noise, px / 1024 + _Seed);
                float4 wide = tex2D(_Noise, px / 4096 + _Seed * 1.7);
                float2 uv = (i.uv + (n.rg - .5) * 3.2 / _Size.xy) * _Crop.xy + _Crop.zw;

                float3 c = Seen(uv, .6);
                float l = Light(c);
                float relief = (l - Around(uv, 4.2)) + (l - Around(uv, 6.4)) * .55;
                float bare = smoothstep(.02, .15, relief + (n.b - .5) * .10);

                // 다섯 음의 색. 회색에 가까운 것은 종이빛으로 남긴다
                float top = max(c.r, max(c.g, c.b)), low = min(c.r, min(c.g, c.b));
                float hue = smoothstep(.10, .36, (top - low) / max(top, .01));
                float3 paper = float3(.925, .918, .894);
                float3 tint = lerp(paper, pow(c / max(top, .01), 1.5) * .98, hue * .88);

                float3 ink = LinearToGammaSpace(tex2D(_Ground, px / 1900 + _Seed).rgb);
                // 먹방망이가 덜 닿은 자리
                ink = lerp(ink, paper, smoothstep(.60, .86, wide.a * .72 + n.b * .30) * .17);
                float3 o = lerp(ink, tint, bare);

                // 먹을 두드린 둘레는 자로 자른 듯 곧지 않다
                float2 e = min(px, _Size.xy - px);
                float edge = min(e.x, e.y) - 4 - wide.a * 26 - (n.b - .3) * 12;
                return float4(GammaToLinearSpace(o), 1) * smoothstep(0, 5, edge);
            }
            ENDCG
        }
    }
}
