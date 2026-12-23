// 계절의 공기: 반딧불, 단풍, 눈, 벚꽃, 비. 자리와 움직임을 모두 번호와 시각에서 계산한다.
Shader "Maengnori/Ambience"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Ambience"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Maengnori.hlsl"

            float4 _AirInfo;   // x 종류(0 반딧불, 1 단풍, 2 눈, 3 벚꽃, 4 비, 5 재), y 진하기, z 바람, w 크기
            float4 _AirBox;    // xyz 상자의 크기
            float4 _AirA, _AirB;

            struct Varyings
            {
                float4 cs : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 ws : TEXCOORD1;
                nointerpolation float4 color : TEXCOORD2; // rgb, a 진하기
                nointerpolation float2 info : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION, uint id : SV_InstanceID)
            {
                float3 h = Hash33(float3(id * .731, id * 1.37, id * 2.91) + 1);
                float3 h2 = Hash33(h.zxy * 91 + 7);
                float t = SCREEN_TIME;
                int kind = (int)_AirInfo.x;
                float wind = _AirInfo.z;
                float3 box = _AirBox.xyz, vel = 0, sway = 0;
                float size = _AirInfo.w * (.6 + h2.x * .8);
                if (kind == 0) { vel = float3(.05, .02, .03) * (h2 - .5) * 2; sway = float3(sin(t * .5 + h.x * 40), sin(t * .7 + h.y * 40) * .4, cos(t * .43 + h.z * 40)) * 1.1; }
                else if (kind == 1) { vel = float3(wind, -.55 - h2.y * .4, wind * .3); sway = float3(sin(t * 1.1 + h.x * 40) * .7, 0, cos(t * .9 + h.y * 40) * .7); }
                else if (kind == 2) { vel = float3(wind * .6, -.62 - h2.y * .5, wind * .2); sway = float3(sin(t * .8 + h.x * 40) * .4, 0, cos(t * .7 + h.y * 40) * .4); }
                else if (kind == 3) { vel = float3(wind * 1.1, -.42 - h2.y * .3, wind * .4); sway = float3(sin(t * 1.3 + h.x * 40) * .5, sin(t * 2 + h.z * 30) * .1, cos(t * 1.0 + h.y * 40) * .5); }
                else if (kind == 4) { vel = float3(wind * 1.6, -15 - h2.y * 4, 0); }
                else { vel = float3(wind * .2, .5 + h2.y * .6, 0); sway = float3(sin(t * .8 + h.x * 40) * .4, 0, cos(t * .7 + h.y * 40) * .4); }

                float3 p = frac(h + vel * t / box) * box;
                p.xz -= box.xz * .5;
                float yFrac = p.y / box.y;
                p += sway;
                p.y = max(p.y, .03);

                float3 toCam = normalize(_WorldSpaceCameraPos - p);
                float3 right = normalize(cross(float3(0, 1, 0), toCam)), up = cross(toCam, right);
                float2 q = pos.xy * size;
                float alpha = _AirInfo.y;
                float3 col = lerp(_AirA.rgb, _AirB.rgb, h2.z);
                float3 ws;
                if (kind == 1 || kind == 3)
                {
                    // 팔랑이며 뒤집힌다
                    float a1 = t * (1 + h2.x * 1.6) + h.x * 20, a2 = t * (.7 + h2.y) + h.y * 20;
                    float3 ax = float3(cos(a1), sin(a2) * .6, sin(a1)), ay = normalize(cross(ax, float3(sin(a2), cos(a1) * .5 + .8, cos(a2))));
                    ax = normalize(ax);
                    ws = p + ax * q.x + ay * q.y;
                    alpha *= smoothstep(0, .06, yFrac) * smoothstep(1, .85, yFrac);
                    col *= .55 + .45 * saturate(dot(cross(ax, ay), _MoonDir.xyz) * .5 + .5);
                }
                else if (kind == 4)
                {
                    float3 dir = normalize(vel);
                    float3 side = normalize(cross(dir, toCam));
                    ws = p + side * q.x * .10 - dir * q.y * 4.5;
                    alpha *= .5;
                }
                else
                {
                    ws = p + right * q.x + up * q.y;
                    if (kind == 0)
                    {
                        float blink = pow(saturate(sin(t * (.6 + h2.x) + h.y * 50) * .5 + .55), 3);
                        col *= blink * 2.4;
                        alpha *= blink;
                    }
                    else alpha *= smoothstep(1, .85, yFrac);
                }
                Varyings o;
                o.ws = ws;
                o.cs = TransformWorldToHClip(ws);
                o.uv = pos.xy;
                float dist = length(_WorldSpaceCameraPos - ws);
                alpha *= _ReflectPass > .5 ? .35 : 1;
                o.color = float4(col * (_ReflectPass > .5 && kind == 0 ? .35 : 1), alpha * smoothstep(2.5, 6, dist));
                o.info = float2(kind, h.x);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipReflection(i.ws);
                float r = length(i.uv), a = atan2(i.uv.x, i.uv.y);
                int kind = (int)i.info.x;
                float m = 0, add = 0;
                if (kind == 0 || kind == 5) { m = exp(-r * r * 18) + exp(-r * r * 3.5) * .16 * saturate(1 - r); add = 1; }
                else if (kind == 1)
                {
                    // 다섯 갈래 단풍잎
                    float k = abs(cos(a * 2.5)), lobes = .34 + .62 * pow(k, .7) * (.72 + .28 * cos(a));
                    float teeth = .05 * abs(frac(a * 9) - .5);
                    m = smoothstep(lobes, lobes - .08, r + teeth);
                    m *= .75 + .25 * smoothstep(.0, .05, abs(frac(a * 2.5 / 3.14159) - .5));
                }
                else if (kind == 2) m = exp(-r * r * 4) * saturate(1.05 - r);
                else if (kind == 3)
                {
                    float2 q = float2(i.uv.x * 1.5, i.uv.y);
                    float body = length(q - float2(0, -.05)) + .28 * smoothstep(.2, 1, i.uv.y) * (1 - abs(i.uv.x) * 2.4);
                    m = smoothstep(.82, .70, body);
                }
                else m = smoothstep(1, 0, abs(i.uv.x)) * smoothstep(1, .2, abs(i.uv.y)) * .35;
                float alpha = saturate(m * i.color.a) * (1 - MistAmount(i.ws) * .8);
                return half4(i.color.rgb * alpha, alpha * (1 - add));
            }
            ENDHLSL
        }
    }
}
