// 日系動畫賽璐珞風格 HDR 光束 Shader (URP HLSL)：
// 強調「作畫感」而非模糊 3D CG 霧氣：
// 1. 硬邊賽璐珞色階 (fwidth 反鋸齒硬切：純白亮芯 → 高飽和主色 → 鮮明邊緣色)
// 2. 可選動畫抽幀 (_AnimFps，例如 15~18 fps) 讓電漿裂紋、鋸齒外緣呈現日系作畫張力
// 3. 外層支援「硬邊電漿切割條紋 (_CutoutThreshold)」，呈現銳利的動畫能量絲帶與火焰舌，而不是半透明霧管
// 4. 支援無縫整數螺旋雙頻波動 (Perorozilla 波狀雷射) 與起訖端漸擴 (Arisu / Toki / Binah)
Shader "STG/AnimeBeamCore"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color (中心純白亮芯)", Color) = (2.8, 2.7, 3.0, 1)
        [HDR] _MidColor ("Mid Color (賽璐珞主色)", Color) = (2.3, 0.08, 1.55, 1)
        [HDR] _OuterColor ("Outer Color (鮮明外緣色)", Color) = (0.08, 1.55, 2.6, 1)
        _CoreSize ("Core Size (亮芯寬度 0~1)", Range(0.05, 0.95)) = 0.48
        _CoreSoftness ("Cel Edge Softness (越低越硬邊)", Range(0.005, 0.25)) = 0.025
        _MidPos ("Mid Band Split (主色/外緣硬切位置)", Range(0.05, 0.9)) = 0.34
        _EdgePower ("Outer Edge Falloff", Range(0.1, 4.0)) = 0.55
        _Alpha ("Alpha", Range(0, 2)) = 1.0

        [Header(Anime Cel Cutout and Stepped FPS)]
        _CutoutThreshold ("Cutout Threshold (0=實心管, >0=硬邊電漿絲帶切割)", Range(0, 0.9)) = 0.0
        _AnimFps ("Stepped Anime FPS (0=連續, 15~18=作畫抽幀)", Range(0, 60)) = 18

        [Header(Geometry Axis and Taper)]
        _AxisMode ("Axis Mode (0=Z BossBeam, 1=Y Cylinder)", Float) = 0
        _StartFlare ("Start Flare (起點膨脹)", Range(-0.5, 2.0)) = 0.0
        _EndFlare ("End Flare (終點擴張)", Range(-0.5, 2.5)) = 0.0

        [Header(Dual Frequency Wave)]
        _WaveAmp1 ("Primary Wave Amp", Range(0, 1.0)) = 0.0
        _WaveLen1 ("Primary Wave Length (m)", Float) = 26.0
        _WaveSpeed1 ("Primary Wave Speed (m/s)", Float) = 85.0
        _WaveAmp2 ("Secondary Wave Amp", Range(0, 0.6)) = 0.0
        _WaveLen2 ("Secondary Wave Length (m)", Float) = 11.0
        _WaveSpeed2 ("Secondary Wave Speed (m/s)", Float) = 135.0
        _WaveTwist ("Integer Spiral Twist", Range(0, 6)) = 0.0
        _WaveCoreBoost ("Wave Crest Core Boost", Range(0, 0.5)) = 0.16

        [Header(Anime Speed Lines and Plasma Ribbons)]
        _StreakTiling ("Streak Tiling (Around, PerMeter)", Vector) = (6, 0.045, 0, 0)
        _StreakSpeed ("Streak Scroll Speed", Float) = 6.0
        _StreakStrength ("Streak Contrast", Range(0, 1.5)) = 0.6
        _StreakSharpness ("Streak Sharpness", Range(1, 6)) = 2.4

        [Header(End Fades and Blend)]
        _StartFade ("Start Fade Length (0~0.5)", Range(0, 0.5)) = 0.02
        _EndFade ("End Fade Length (0~0.5)", Range(0, 0.5)) = 0.03
        _BeamLength ("Beam Length (Runtime)", Float) = 50
        _Intensity ("Intensity (Runtime)", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Toggle] _ZWrite ("ZWrite", Float) = 0
        [Toggle] _UseCustomTime ("Use Custom Time (Title Slow-Mo)", Float) = 0
        _CustomTime ("Custom Time", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Cull [_Cull]

        Pass
        {
            Name "AnimeBeamCore"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _MidColor;
                half4 _OuterColor;
                half _CoreSize;
                half _CoreSoftness;
                half _MidPos;
                half _EdgePower;
                half _Alpha;
                half _CutoutThreshold;
                float _AnimFps;
                float _AxisMode;
                float _StartFlare;
                float _EndFlare;
                float _WaveAmp1;
                float _WaveLen1;
                float _WaveSpeed1;
                float _WaveAmp2;
                float _WaveLen2;
                float _WaveSpeed2;
                float _WaveTwist;
                half _WaveCoreBoost;
                float4 _StreakTiling;
                float _StreakSpeed;
                half _StreakStrength;
                half _StreakSharpness;
                half _StartFade;
                half _EndFade;
                float _BeamLength;
                half _Intensity;
                float _UseCustomTime;
                float _CustomTime;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half wave : TEXCOORD3;
                float meters : TEXCOORD4;
            };

            float RawTime()
            {
                return _UseCustomTime > 0.5 ? _CustomTime : _Time.y;
            }

            float AnimTime()
            {
                float t = RawTime();
                return _AnimFps > 0.5 ? floor(t * _AnimFps) / _AnimFps : t;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // 沿圓周無縫重複的 2D 雜訊
            float SeamlessNoise(float2 uv, float periodX)
            {
                float2 p = float2(uv.x * periodX, uv.y);
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float x0 = fmod(i.x + periodX * 16.0, periodX);
                float x1 = fmod(i.x + 1.0 + periodX * 16.0, periodX);
                float a = Hash21(float2(x0, i.y));
                float b = Hash21(float2(x1, i.y));
                float c = Hash21(float2(x0, i.y + 1.0));
                float d = Hash21(float2(x1, i.y + 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // 硬邊反鋸齒賽璐珞階梯函數
            half CelStep(half edge, half x, half softness)
            {
                half w = max(fwidth(x) * 1.25, softness);
                return smoothstep(edge - w, edge + w, x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;
                float along01;
                float meters;
                float3 radial;
                float3 axisVec;

                if (_AxisMode > 0.5)
                {
                    axisVec = float3(0.0, 1.0, 0.0);
                    along01 = saturate(pos.y * 0.5 + 0.5);
                    float scaleY = length(mul((float3x3)UNITY_MATRIX_M, axisVec));
                    meters = along01 * 2.0 * scaleY;
                    radial = float3(pos.x, 0.0, pos.z);
                }
                else
                {
                    axisVec = float3(0.0, 0.0, 1.0);
                    along01 = saturate(pos.z);
                    float scaleZ = length(mul((float3x3)UNITY_MATRIX_M, axisVec));
                    meters = along01 * scaleZ;
                    radial = float3(pos.x, pos.y, 0.0);
                }

                float t = RawTime();
                float angle = input.uv.x * 6.2831853;
                float endsMask = smoothstep(0.0, 0.04, along01) * smoothstep(1.0, 0.94, along01);

                // 整數螺旋扭轉確保圓周 uv.x = 0/1 100% 無縫閉合
                float twistInt = round(_WaveTwist);
                float phase1 = (meters - t * _WaveSpeed1) / max(_WaveLen1, 0.1) * 6.2831853 + angle * twistInt;
                float phase2 = (meters - t * _WaveSpeed2) / max(_WaveLen2, 0.1) * 6.2831853 - angle * twistInt;
                float w1 = sin(phase1) * 0.5 + 0.5;
                float w2 = sin(phase2) * 0.5 + 0.5;
                float waveOffset = (_WaveAmp1 * w1 + _WaveAmp2 * w2) * endsMask;

                float startExpand = _StartFlare * exp(-along01 * 11.0);
                float endExpand = _EndFlare * pow(along01, 2.0);
                float radialScale = max(0.05, 1.0 + waveOffset + startExpand + endExpand);

                float3 axisPart = pos - radial;
                pos = axisPart + radial * radialScale;

                output.positionWS = TransformObjectToWorld(pos);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = float2(input.uv.x, along01);
                output.wave = (half)(w1 * 0.7 + w2 * 0.3);
                output.meters = meters;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = saturate(abs(dot(normalize(input.normalWS), viewDir)));

                // 抽幀動畫時間：讓電漿紋理與尖銳邊緣呈現日系作畫張力
                float t = AnimTime();
                float periodX = max(2.0, round(_StreakTiling.x));
                float scroll = t * _StreakSpeed;

                float2 uv1 = float2(input.uv.x + input.uv.y * 0.06, input.meters * _StreakTiling.y - scroll);
                float2 uv2 = float2(input.uv.x * 2.0 - input.uv.y * 0.09, input.meters * (_StreakTiling.y * 2.1) - scroll * 1.65);
                float n1 = SeamlessNoise(uv1, periodX);
                float n2 = SeamlessNoise(uv2, periodX * 2.0);
                float rawRibbon = saturate(n1 * 0.62 + n2 * 0.38);
                float streak = pow(rawRibbon, _StreakSharpness);

                // 日系作畫邊緣抖動：讓色塊分界線呈現高速竄動的銳利鋸齒，而不是死板直線
                half jitter = (rawRibbon - 0.5) * 0.22 * _StreakStrength;
                half dynCore = saturate(_CoreSize + _WaveCoreBoost * input.wave + jitter * 0.7);

                // 三段硬邊賽璐珞色階 (Core / Mid / Outer)
                half coreMask = CelStep(1.0 - dynCore, facing, _CoreSoftness);
                half midMask = CelStep(_MidPos + jitter * 0.55, facing, _CoreSoftness * 1.4);

                half3 col = lerp(_OuterColor.rgb, _MidColor.rgb, midMask);
                // 亮色速度線高光 (硬邊切出動畫速度感亮絲)
                half highlightLine = CelStep(0.62, streak, 0.04) * _StreakStrength * (1.0 - coreMask);
                col = lerp(col, lerp(_MidColor.rgb, _CoreColor.rgb, 0.65), saturate(highlightLine * 0.75));
                col = lerp(col, _CoreColor.rgb, coreMask);

                // 透明度模式：
                // _CutoutThreshold <= 0：硬邊賽璐珞實心光束 (邊緣微抗鋸齒，不霧糊)
                // _CutoutThreshold > 0 ：硬邊電漿絲帶切割 (像手繪動畫能量條紋纏繞在外圍，非霧氣!)
                half bodyAlpha;
                if (_CutoutThreshold > 0.01)
                {
                    half ribbonSignal = rawRibbon * lerp(0.55, 1.25, pow(facing, _EdgePower));
                    bodyAlpha = CelStep(_CutoutThreshold, ribbonSignal, _CoreSoftness * 1.6);
                }
                else
                {
                    half silhouette = CelStep(0.06, facing + jitter * 0.15, max(_CoreSoftness * 1.5, 0.03));
                    bodyAlpha = max(coreMask, silhouette);
                }

                half startFade = _StartFade > 0.001 ? smoothstep(0.0, _StartFade, input.uv.y) : 1.0;
                half endFade = _EndFade > 0.001 ? smoothstep(1.0, 1.0 - _EndFade, input.uv.y) : 1.0;
                half alpha = saturate(bodyAlpha * startFade * endFade * _Alpha * _Intensity);

                return half4(col * _Intensity, alpha);
            }
            ENDHLSL
        }
    }
}
