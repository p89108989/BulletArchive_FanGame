// 佩洛洛吉拉水球落地「粉色動漫水波 (Pink Splash Water Wave)」專用 Shader (URP HLSL)：
// 完整相容 WaterRipple.cs 的 _BaseColor 淡出控制！
// - _Mode = 0 (水平水波圓盤 PolarDiscMesh)：層疊玫瑰粉／櫻花粉波浪環＋浪頭白色泡沫＋水紋波紋＋深玫瑰紅外緣描邊 (在亮青地板極度清晰!)
// - _Mode = 1 (立體粉色水花牆 PlasmaWallMesh)：向上翻騰的動漫粉色液體水花浪冠＋浪頂白沫！
Shader "STG/AnimeWaterWave"
{
    Properties
    {
        [HDR] _BaseColor ("Water Pink Color (WaterRipple 淡出控制)", Color) = (1.0, 0.34, 0.68, 0.95)
        [HDR] _FoamColor ("Wave Crest Foam White-Pink", Color) = (1.65, 1.35, 1.52, 1)
        _DeepColor ("Deep Rose Water Contour", Color) = (0.64, 0.08, 0.36, 1)
        _Mode ("0=Ground Water Ripple Disc, 1=Rising Splash Crown Wall", Float) = 0
        _WaveFreq ("Radial Wave Ripples", Float) = 14.0
        _AnimFps ("Stepped Anime FPS", Float) = 18
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeWaterWave"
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
                half4 _FoamColor;
                half4 _DeepColor;
                float _Mode;
                float _WaveFreq;
                float _AnimFps;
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

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float ang = input.uv.x * 6.2831853;
                float r = input.uv.y;
                float t = floor(_Time.y * _AnimFps) / max(_AnimFps, 1.0);
                half masterAlpha = _BaseColor.a;

                // 液體外緣不規則有機波浪起伏 (讓水波像炸開的水花，不是死板幾何圓!)
                float wave1 = sin(ang * _WaveFreq + t * 7.5) * 0.022;
                float wave2 = cos(ang * (_WaveFreq * 2.0) - t * 11.0) * 0.012;
                float splashWobble = wave1 + wave2;

                if (_Mode < 0.5)
                {
                    // --- Mode 0: 地面擴散粉色水波環 ---
                    float outerEdge = 0.96 + splashWobble;
                    float innerEdge = 0.64 + splashWobble * 1.4;

                    // 主水浪外環
                    half mainRing = smoothstep(innerEdge, innerEdge + 0.08, r) * smoothstep(outerEdge + 0.02, outerEdge - 0.02, r);
                    // 最外緣深玫瑰紅水線描邊 (對抗亮青色地板，瞬間看清變雞危險波前!)
                    half outerContour = smoothstep(outerEdge - 0.06, outerEdge - 0.015, r) * smoothstep(outerEdge + 0.02, outerEdge - 0.005, r);
                    // 浪頭白色動漫泡沫紋 (帶浪花缺口)
                    float foamNoise = sin(ang * 20.0 - t * 9.0) * 0.5 + 0.5;
                    half foamCrest = smoothstep(outerEdge - 0.13, outerEdge - 0.05, r) * (1.0 - outerContour) * smoothstep(0.28, 0.62, foamNoise + 0.25);

                    // 內層次級粉色漣漪 (雙重水波質感!)
                    float ripple2R = 0.52 + wave1 * 1.6;
                    half innerRipple = smoothstep(0.06, 0.015, abs(r - ripple2R)) * 0.72;
                    float ripple3R = 0.34 - wave2 * 2.0;
                    half innerRipple2 = smoothstep(0.045, 0.012, abs(r - ripple3R)) * 0.42;

                    // 水面閃爍高光點紋
                    float shimmer = sin(ang * 16.0 + r * 28.0 - t * 10.0) * cos(ang * 9.0 - r * 18.0 + t * 6.0);
                    half waterGlint = smoothstep(0.45, 0.82, shimmer) * mainRing;

                    half3 col = lerp(_BaseColor.rgb, _FoamColor.rgb, saturate(foamCrest * 0.85 + waterGlint * 0.55));
                    col = lerp(col, _DeepColor.rgb, outerContour * 0.88);
                    col = lerp(col, lerp(_BaseColor.rgb, _FoamColor.rgb, 0.45), saturate(innerRipple * 0.6 + innerRipple2 * 0.5));

                    half alpha = saturate(mainRing * 0.90 + outerContour * 0.96 + innerRipple * 0.70 + innerRipple2 * 0.45) * masterAlpha;
                    return half4(col, alpha);
                }
                else
                {
                    // --- Mode 1: 沿波前向上濺起的 3D 粉色水花冠牆 ---
                    float crestHeight = 0.72 + sin(ang * _WaveFreq + t * 8.0) * 0.16 + cos(ang * (_WaveFreq * 2.0 - 2.0) - t * 12.0) * 0.10;
                    half wallMask = smoothstep(0.0, 0.10, r) * smoothstep(crestHeight + 0.06, crestHeight - 0.06, r);
                    // 浪頂白色泡沫邊
                    half topFoam = smoothstep(crestHeight - 0.22, crestHeight - 0.04, r) * wallMask;
                    // 水牆內條紋水花絲
                    float streak = sin(ang * 24.0 + r * 6.0 - t * 9.0) * 0.5 + 0.5;
                    half splashCut = smoothstep(0.18, 0.55, streak + (1.0 - r) * 0.55);

                    half3 col = lerp(_DeepColor.rgb, _BaseColor.rgb, smoothstep(0.0, 0.42, r));
                    col = lerp(col, _FoamColor.rgb, saturate(topFoam * 0.92 + smoothstep(0.75, 0.95, streak) * 0.35));

                    half alpha = wallMask * splashCut * (0.86 - r * 0.22) * masterAlpha;
                    return half4(col, saturate(alpha));
                }
            }
            ENDHLSL
        }
    }
}
