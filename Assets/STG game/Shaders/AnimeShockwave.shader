// 日系動畫「光束能量衝擊波」專用 Shader (URP HLSL)：
// 完整相容 ShockwaveRing 的 _BaseColor 淡出 (MaterialPropertyBlock)：
// - _Mode = 0 (水平擴散圓盤)：外緣純白高能光束波前 + 深色賽璐珞描邊 + 18fps 放射狀電漿能量條紋 + 內圈淡透科技波紋。
// - _Mode = 1 (垂直電漿能量牆)：沿擴散圓周豎起的立體電漿光牆，底部熾亮、向上化為電漿火舌，俯視視角立體感倍增！
Shader "STG/AnimeShockwave"
{
    Properties
    {
        [HDR] _BaseColor ("Base / Main Energy Color (含淡出 Alpha)", Color) = (0.35, 2.6, 0.75, 1)
        [HDR] _CoreColor ("Wavefront Core Color (最亮波前芯色)", Color) = (2.8, 3.6, 3.0, 1)
        _EdgeOutline ("Cel Edge Outline (最外緣深色描邊)", Color) = (0.04, 0.32, 0.12, 1)
        _Mode ("0 = Radial Disc, 1 = Vertical Wall", Float) = 0
        _AnimFps ("Stepped Anime FPS", Float) = 18
        _StreakCount ("Radial Energy Streak Count", Float) = 24
        _RingThickness ("Wavefront Ring Thickness", Range(0.05, 0.5)) = 0.22
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+22" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeShockwave"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _EdgeOutline;
                float _Mode;
                float _AnimFps;
                float _StreakCount;
                float _RingThickness;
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
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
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
                float t = floor(_Time.y * _AnimFps) / max(_AnimFps, 1.0);
                half fadeA = saturate(_BaseColor.a);

                if (_Mode > 0.5)
                {
                    // Mode 1: 垂直電漿能量牆 (uv.x = 圓周 0..1, uv.y = 底部 0 -> 頂端 1)
                    float u = input.uv.x;
                    float h = input.uv.y;
                    float n1 = Noise2D(float2(u * _StreakCount, h * 3.0 - t * 6.5));
                    float n2 = Noise2D(float2(u * (_StreakCount * 0.5) + 4.3, h * 5.0 - t * 9.0));
                    float flameTop = 0.52 + 0.44 * (n1 * 0.65 + n2 * 0.35);

                    half bodyMask = smoothstep(flameTop + 0.08, flameTop - 0.14, h);
                    half baseCore = smoothstep(0.32, 0.0, h);
                    half streak = smoothstep(0.45, 0.82, n1) * (1.0 - h * 0.55);

                    half3 col = lerp(_EdgeOutline.rgb, _BaseColor.rgb, saturate(0.45 + streak * 0.75 + baseCore));
                    col = lerp(col, _CoreColor.rgb, saturate(baseCore * 0.92 + streak * 0.35));

                    half alpha = bodyMask * (0.28 + 0.52 * baseCore + 0.35 * streak) * fadeA;
                    return half4(col, saturate(alpha));
                }

                // Mode 0: 水平放射光束圓盤 (uv.x = 角度 0..1, uv.y = 徑向半徑 0 圓心 -> 1 外緣)
                float ang = input.uv.x;
                float r = input.uv.y;

                // 放射狀光束能量條紋 (從圓心往外衝射的 18fps 抽幀電漿紋)
                float radialNoise = Noise2D(float2(ang * _StreakCount, r * 4.0 - t * 7.5));
                float fineNoise = Noise2D(float2(ang * (_StreakCount * 2.0) + 2.1, r * 7.0 - t * 11.0));
                float energyStreak = smoothstep(0.36, 0.78, radialNoise * 0.7 + fineNoise * 0.3);

                // 1) 最外緣俐落深翡翠描邊 (r = 0.955..1.0)
                half outerBorder = smoothstep(0.948, 0.972, r) * smoothstep(1.0, 0.985, r);
                // 2) 銳利白綠光束波前細線 (r = 0.91..0.965 — 收細白芯，讓鮮明翠綠主帶成為視覺主角!)
                half waveCore = smoothstep(0.895, 0.940, r) * smoothstep(0.980, 0.955, r);
                // 3) 寬闊飽滿翠綠電漿光束主帶 + 放射能量條紋
                float bandStart = 1.0 - _RingThickness - energyStreak * 0.22;
                half waveTail = smoothstep(bandStart, 0.91, r) * smoothstep(0.996, 0.972, r);
                // 4) 第二道內圈銳利翠綠衝擊環
                half innerRing = smoothstep(0.62, 0.675, r) * smoothstep(0.73, 0.675, r) * (0.55 + 0.45 * energyStreak);
                // 5) 內場極輕透翠綠光膜
                half innerFill = smoothstep(0.05, 0.85, r) * 0.14 * (0.65 + 0.35 * energyStreak);

                half3 col = _BaseColor.rgb;
                col = lerp(col, _CoreColor.rgb, saturate(waveCore * 0.78 + innerRing * 0.32 + energyStreak * waveTail * 0.22));
                col = lerp(col, _EdgeOutline.rgb, saturate(outerBorder * 0.92));

                half alpha = saturate(outerBorder * 0.96 + waveCore * 0.95 + waveTail * (0.62 + 0.34 * energyStreak) + innerRing * 0.72 + innerFill);
                alpha *= fadeA;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
