// 氣墊船 Boss 戰專用的藍檔風格「潮汐海岸水場」(STG/AnimeTidalWater)：
// 覆蓋場地上半區 (玩家被限制在 Z >= 49 下方時，Z < 49 化作波光粼粼的蔚藍潮汐海面)，
// 在岸線處有週期性湧上／退去的雙層動漫白色浪花、清透淺灘藍綠漸層、焦散水紋與陽光亮點。
Shader "STG/AnimeTidalWater"
{
    Properties
    {
        _ShallowColor ("Shallow Aqua (淺灘藍綠)", Color) = (0.32, 0.86, 0.96, 0.62)
        _MidColor ("Mid Cerulean (中層蔚藍)", Color) = (0.12, 0.62, 0.92, 0.80)
        _DeepColor ("Deep Ocean (深海藍)", Color) = (0.07, 0.42, 0.78, 0.90)
        _FoamColor ("Foam Color (浪花白)", Color) = (1.0, 1.0, 1.0, 0.96)
        _CausticColor ("Caustic Color (焦散亮紋)", Color) = (0.78, 0.97, 1.0, 1.0)
        _ShoreZ ("Shore Line Z (潮汐岸線 Z)", Float) = 48.5
        _TideAmplitude ("Tide Surge Amplitude (漲退幅度 m)", Float) = 3.2
        _TideSpeed ("Tide Speed (潮汐節奏)", Float) = 1.15
        _FloodProgress ("Flood Progress (湧水進度 0-1)", Range(0, 1)) = 1.0
        _ShallowMode ("Shallow Mode (退潮清透度 0-1)", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeTidalWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _CausticColor;
                float _ShoreZ;
                float _TideAmplitude;
                float _TideSpeed;
                half _FloodProgress;
                half _ShallowMode;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                // 輕微海面波浪起伏 (只往上隆起，絕不低於地板 0.31m 造成穿幫!)
                float shoreMask = saturate((_ShoreZ - ws.z) * 0.06);
                float swell = (0.5 + 0.25 * sin(ws.x * 0.14 + _Time.y * 1.8) + 0.25 * cos(ws.z * 0.16 - _Time.y * 2.2)) * 0.22 * shoreMask * _FloodProgress;
                ws.y += swell;
                output.positionWS = ws;
                output.positionCS = TransformWorldToHClip(ws);
                output.uv = input.uv;
                return output;
            }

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

            // 動漫水波焦散網格
            float CausticPattern(float2 p, float t)
            {
                float2 uv1 = p * 0.13 + float2(t * 0.18, t * 0.25);
                float2 uv2 = p * 0.17 + float2(-t * 0.22, t * 0.16);
                float n1 = Noise2D(uv1 + sin(uv1.yx * 1.4 + t * 0.6) * 0.35);
                float n2 = Noise2D(uv2 + cos(uv2.yx * 1.3 - t * 0.5) * 0.35);
                float ridge = 1.0 - abs(n1 - n2) * 2.4;
                return smoothstep(0.68, 0.94, ridge);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 xz = input.positionWS.xz;

                // 1. 潮汐湧升與週期性漲退岸線
                float tideCycle = sin(t * _TideSpeed);
                float waveCurve = sin(xz.x * 0.085 + t * 1.35) * 1.85
                                + sin(xz.x * 0.19 - t * 2.05) * 0.80
                                + cos(xz.x * 0.33 + t * 0.90) * 0.35;
                float effectiveShore = lerp(-24.0, _ShoreZ, _FloodProgress)
                                     - _ShallowMode * 3.5
                                     + tideCycle * _TideAmplitude
                                     + waveCurve;

                float distIn = effectiveShore - xz.y; // > 0 在水內，< 0 在乾地上
                // 岸線前方留一條細微濕潤反光帶
                float wetEdge = smoothstep(-2.4, 0.2, distIn) * (1.0 - smoothstep(0.0, 1.0, distIn));
                float waterMask = smoothstep(-0.35, 0.65, distIn);

                if (waterMask <= 0.005 && wetEdge <= 0.005) discard;

                // 2. 水深漸層 (淺灘青綠 → 中層蔚藍 → 深海藍)
                float depth01 = saturate(distIn / 48.0);
                float deep01 = saturate((distIn - 24.0) / 70.0);
                half3 waterCol = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.55, depth01));
                waterCol = lerp(waterCol, _DeepColor.rgb, deep01);

                // 3. 動漫焦散水紋與平行推進海浪帶
                float caustics = CausticPattern(xz, t);
                float causticWeight = lerp(0.45, 0.22, deep01);
                waterCol = lerp(waterCol, _CausticColor.rgb, caustics * causticWeight);

                // 推進波峰線 (往 +Z 岸邊滾動的亮青細浪)
                float rollingWave = sin(xz.y * 0.32 - t * 2.4 + sin(xz.x * 0.11 + t) * 1.4);
                float waveCrest = smoothstep(0.84, 0.98, rollingWave) * smoothstep(3.5, 16.0, distIn);
                waterCol = lerp(waterCol, _FoamColor.rgb, waveCrest * 0.42);

                // 陽光閃爍點 (微亮動漫水花星光)
                float sparkleNoise = Noise2D(xz * 0.65 + float2(t * 0.4, -t * 0.55));
                float sparkle = smoothstep(0.89, 0.97, sparkleNoise) * (0.5 + 0.5 * sin(t * 5.0 + xz.x * 0.9 + xz.y * 0.7));
                waterCol += half3(0.45, 0.52, 0.55) * sparkle * smoothstep(2.0, 14.0, distIn);

                // 4. 岸線雙層動漫白色潮汐浪花 (第一道主浪花 + 第二道退潮泡沫帶)
                float lace = Noise2D(xz * 0.55 + float2(t * 0.3, -t * 0.7));
                // 主浪花 (貼岸 0~2.6m)
                float mainFoamBand = smoothstep(0.0, 0.45, distIn) * (1.0 - smoothstep(1.4, 3.2 + lace * 1.4, distIn));
                float mainFoam = smoothstep(0.28, 0.52, mainFoamBand + lace * 0.35) * smoothstep(-0.1, 0.35, distIn);

                // 第二道浪花 (隨潮汐律動在 4.2~8.5m 處起伏)
                float secondPhase = frac(t * 0.32);
                float secondCenter = lerp(11.5, 2.5, secondPhase) + sin(xz.x * 0.14 + t * 1.2) * 1.1;
                float secondDist = abs(distIn - secondCenter);
                float secondFoam = smoothstep(1.35 + lace * 0.6, 0.25, secondDist) * sin(secondPhase * 3.14159) * smoothstep(0.8, 3.0, distIn);

                half foamMask = saturate(mainFoam * 0.95 + secondFoam * 0.65);

                half3 finalCol = lerp(waterCol, _FoamColor.rgb, foamMask);

                // 透明度：靠岸清透、深處較飽滿；ShallowMode (Ex03 開放全場時) 稍微更清透方便看清地面警示
                half baseAlpha = lerp(_ShallowColor.a, _MidColor.a, smoothstep(0.0, 0.5, depth01));
                baseAlpha = lerp(baseAlpha, _DeepColor.a, deep01);
                baseAlpha *= lerp(1.0, 0.68, _ShallowMode);
                half alpha = max(waterMask * max(baseAlpha, foamMask * 0.94), wetEdge * 0.24);
                alpha *= saturate(_FloodProgress * 1.4);

                // 濕潤岸邊微偏青白反光
                finalCol = lerp(half3(0.75, 0.94, 1.0), finalCol, saturate(waterMask * 1.5));

                return half4(finalCol, alpha);
            }
            ENDHLSL
        }
    }
}
