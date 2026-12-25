Shader "Maengnori/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Background" "Queue"="Background" }
        Pass
        {
            Name "Sky"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            float4 _Zenith, _Horizon, _CloudColor;
            float4 _SkyInfo;   // x 별, y 구름, z 은하수, w 극광
            float4 _SunDir;
            float4 _DawnTop, _DawnLow;

            struct Varyings { float4 cs : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(float3 pos : POSITION)
            {
                Varyings o;
                float3 ws = pos * 420;
                o.dir = pos;
                o.cs = TransformWorldToHClip(ws);
                return o;
            }

            float Stars(float3 d, float scale, float cut)
            {
                float3 p = d * scale, c = floor(p);
                float3 h = Hash33(c + 11.1);
                float3 at = c + .2 + .6 * h;
                float on = step(cut, Hash11(dot(c, float3(1.7, 9.2, 5.3)) + 3.1));
                float dist = length(p - at);
                float tw = .65 + .35 * sin(SCREEN_TIME * (1 + h.x * 2.5) + h.y * 40);
                return on * exp(-dist * dist * 90) * tw * (.25 + h.z * h.z * 1.6);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = max(d.y, 0);
                float3 c = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(up * 1.25), .55));

                // 은하수는 먹이 번진 띠
                float3 axis = normalize(float3(.62, .45, -.64));
                float band = 1 - abs(dot(d, axis));
                float dustN = Fbm(d.xz * 3.1 + d.y * 2.3, 5);
                float milky = pow(saturate(band), 9) * smoothstep(.28, .75, dustN) * _SkyInfo.z;
                c += float3(.16, .19, .28) * milky;

                float star = Stars(d, 62, .965) + Stars(d.zxy, 120, .955) * .55;
                c += star * _SkyInfo.x * float3(.95, .97, 1.1) * smoothstep(.02, .30, up) * (1 + milky * 1.5);

                // 옛 기록의 적기(赤氣). 겨울 하늘에 드리운 옅은 극광
                if (_SkyInfo.w > .001)
                {
                    float az = atan2(d.x, d.z);
                    float fold = Fbm(float2(az * 3.2 + SCREEN_TIME * .03, SCREEN_TIME * .05), 3);
                    float curtain = exp(-pow((up - .26 - fold * .22) / .16, 2));
                    float ray = .55 + .45 * ValueNoise(float2(az * 34 + fold * 8, SCREEN_TIME * .25));
                    c += (float3(.10, .36, .30) * curtain + float3(.34, .08, .16) * exp(-pow((up - .52 - fold * .2) / .18, 2)) * .7) * ray * _SkyInfo.w;
                }

                // 달과 달무리
                float m = dot(d, _MoonDir.xyz);
                float ang = acos(clamp(m, -1, 1));
                float R = .058;
                // 물에 비친 달은 가장자리가 번지고 한결 어둡다. 내려다볼 때 오려 붙인 듯 보이지 않게 한다
                float disc = _ReflectPass > .5 ? smoothstep(R * 1.10, R * .62, ang) * .82 : smoothstep(R, R * .965, ang);
                float3 mr = normalize(cross(_MoonDir.xyz, float3(0, 1, 0))), mu = cross(mr, _MoonDir.xyz);
                float2 q = float2(dot(d, mr), dot(d, mu)) / R;
                float sea = Fbm(q * 1.7 + 3.7, 5);
                float face = lerp(.66, 1.0, smoothstep(.30, .68, sea)) * (1 - .22 * dot(q, q));
                float night = 1 - _Dawn;
                float halo = exp(-ang * 11) * .26 + exp(-ang * 3.6) * .055;
                c += _MoonColor.rgb * halo * night;
                c = lerp(c, _MoonColor.rgb * face * (_ReflectPass > .5 ? .92 : 1.55) + .05, disc * lerp(1, .35, _Dawn));

                // 가로로 흐르는 구름. 붓으로 스친 듯 끝이 마른다
                float2 cu = float2(atan2(d.x, d.z) * 1.6 + SCREEN_TIME * .004, up * 7);
                float cl = Fbm(cu * float2(1, 1.6) + Fbm(cu * 2.3, 3) * .8, 4);
                float veil = smoothstep(.50, .82, cl) * _SkyInfo.y * smoothstep(.0, .12, up) * smoothstep(.85, .25, up);
                float3 cloudLit = _CloudColor.rgb * (1 + exp(-ang * 4) * 2.2 * night);
                c = lerp(c, cloudLit, veil * .72);

                // 해돋이
                if (_Dawn > .001)
                {
                    float s = saturate(dot(d, _SunDir.xyz));
                    float sa = acos(clamp(dot(d, _SunDir.xyz), -1, 1));
                    float3 day = lerp(_DawnLow.rgb, _DawnTop.rgb, pow(saturate(up * 1.5), .5));
                    day += (float3(1.2, .52, .16) * pow(s, 7) * .8 + float3(1.4, .8, .34) * pow(s, 60) * .9) * lerp(1, .18, _Noon);
                    // 한낮의 구름은 붓이 스친 옅은 먹이다
                    day = lerp(day, day * lerp(float3(1.25, .82, .66), float3(.80, .82, .85), _Noon), veil * .8);
                    day += smoothstep(.052, .046, sa) * float3(4.2, 2.5, 1.1);
                    c = lerp(c, day, _Dawn);
                }

                c = lerp(_MistColor.rgb, c, smoothstep(-.02, .11, d.y));
                // 수평선 아래는 물속의 어둠이다. 비치는 물 아래로 가라앉은 누각이 떠 보이지 않게 한다
                c = lerp(c, _AmbientBottom.rgb * .10, smoothstep(-.05, -.10, d.y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
