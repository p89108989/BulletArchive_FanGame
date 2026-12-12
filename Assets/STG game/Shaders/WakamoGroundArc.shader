// Boss Wakamo 召喚符文腳下爆裂黑紅電弧專用 Shader (URP HLSL)：
// 參考 BA 原作泳裝若藻戰 (影片 1 第 5 秒)：腳下炸開濃黑筆觸暗影氣場 + 銳利緋紅閃電裂弧與衝擊波紋！
Shader "STG/WakamoGroundArc"
{
    Properties
    {
        _InkColor ("Pitch Ink Color (濃黑筆觸暗影)", Color) = (0.04, 0.01, 0.03, 1)
        [HDR] _CrimsonColor ("Crimson Lightning HDR (緋紅電弧)", Color) = (3.4, 0.18, 0.42, 1)
        [HDR] _CoreColor ("Hot Flash Core (白紅高光電芯)", Color) = (4.0, 1.4, 1.7, 1)
        _AnimFps ("Stepped Anime FPS", Float) = 16
        _Alpha ("Master Alpha", Range(0, 1)) = 0.96
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WakamoGroundArc"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                half4 _CrimsonColor;
                half4 _CoreColor;
                float _AnimFps;
                half _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centered = input.uv * 2.0 - 1.0;
                float r = length(centered);
                if (r > 1.0) discard;

                float ang = atan2(centered.y, centered.x); // -PI..PI
                float ang01 = (ang + 3.14159265) / 6.2831853;
                float t = floor(_Time.y * _AnimFps) / max(_AnimFps, 1.0);

                // 使用 2D 圓周方向向量 (cos, sin) 取樣噪聲，確保 360° 零接縫！
                float2 radialDir = centered / max(r, 0.001);
                float rotAng = r * 2.6 - t * 2.2;
                float cs = cos(rotAng), sn = sin(rotAng);
                float2 swirlCoord = float2(radialDir.x * cs - radialDir.y * sn, radialDir.x * sn + radialDir.y * cs);
                float inkNoise = Noise2D(swirlCoord * 3.2 + float2(r * 3.5, -t * 2.5));
                float inkCore = smoothstep(0.54, 0.18, r) * 0.88;
                float inkBand1 = smoothstep(0.18, 0.36, r) * smoothstep(0.92, 0.50, r) * smoothstep(0.24, 0.48, inkNoise);
                float inkWhip = smoothstep(0.45, 0.78, r) * smoothstep(0.98, 0.82, r) * smoothstep(0.30, 0.56, sin(ang * 3.0 + r * 8.0 - t * 10.0) * 0.5 + 0.5);
                half inkMask = saturate(inkCore + inkBand1 * 0.98 + inkWhip * 0.95);

                // 360° 無接縫鋸齒緋紅閃電裂弧
                float jagged = Noise2D(radialDir * 4.5 + float2(r * 9.0 - t * 14.0, t * 7.0));
                float boltWave = abs(sin(ang * 6.0 + (jagged - 0.5) * 5.0 + t * 5.0));
                half radialBolt = smoothstep(0.20, 0.03, boltWave) * smoothstep(0.08, 0.24, r) * smoothstep(0.99, 0.74, r);

                // 外圈急促電弧環 (無接縫圓周擾動)
                float ringJitter = (Noise2D(radialDir * 5.5 + float2(t * 11.0, -t * 9.0)) - 0.5) * 0.16;
                float ringDist = abs(r - (0.72 + ringJitter));
                half electricRing = smoothstep(0.075, 0.012, ringDist);

                // 中心深紅蓄能暗光
                half centerGlow = smoothstep(0.46, 0.06, r) * 0.55;

                half lightning = saturate(radialBolt + electricRing);
                half coreMask = saturate(smoothstep(0.62, 0.94, radialBolt) + smoothstep(0.72, 0.96, electricRing) * 0.65);

                half3 col = _InkColor.rgb;
                col = lerp(col, _CrimsonColor.rgb, saturate(lightning * 0.96 + centerGlow * 0.55));
                col = lerp(col, _CoreColor.rgb, coreMask);

                half edgeFade = smoothstep(1.0, 0.86, r);
                half alpha = saturate(inkMask * 0.96 + lightning * 0.99) * edgeFade * _Alpha;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
