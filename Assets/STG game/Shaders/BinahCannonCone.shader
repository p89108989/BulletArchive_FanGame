// Binah 全場地終極光錐 Shader (URP HLSL 日系賽璐珞硬邊版)：
// 搭配 BinahCannonMechanic 的細分四稜錐網格 (uv.y = 0 嘴部 → uv.y = 1 場地底面)。
// 側面採用嘴口白金集束高熱核 + 高速流體賽璐珞烈焰流 + 節制細絲水墨黑紅閃電；
// 底面 (uv.y ≈ 1) 自動切換為世界座標放射狀烈焰衝擊波，完全消除四角 UV 內插斜條紋！
Shader "STG/BinahCannonCone"
{
    Properties
    {
        _BaseColor ("Base Color (Alpha Controls Runtime Brightness)", Color) = (1, 1, 1, 1)
        [HDR] _CoreColor ("Mouth Core Color", Color) = (3.4, 3.05, 1.90, 1)
        [HDR] _BeamColor ("Main Blast Color", Color) = (2.85, 1.25, 0.12, 1)
        [HDR] _EdgeColor ("Outer Fire Color", Color) = (2.15, 0.28, 0.04, 1)
        _DarkBoltColor ("Dark Lightning Color", Color) = (0.012, 0.004, 0.004, 1)
        [HDR] _AccentColor ("Crimson Fire Rim", Color) = (2.65, 0.48, 0.05, 1)
        _StreamSpeed ("Fire Stream Speed", Float) = 6.8
        _StreamTiling ("Fire Stream Tiling (Around, Along)", Vector) = (12, 3.6, 0, 0)
        _BoltCount ("Dark Lightning Count", Range(0, 6)) = 3
        _FlickerRate ("Lightning Flicker Rate", Float) = 16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+22" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "BinahCannonCone"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _BeamColor;
                half4 _EdgeColor;
                half4 _DarkBoltColor;
                half4 _AccentColor;
                float _StreamSpeed;
                float4 _StreamTiling;
                float _BoltCount;
                float _FlickerRate;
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
                float3 positionWS : TEXCOORD1;
            };

            float Hash(float n) { return frac(sin(n * 127.1 + 311.7) * 43758.5453123); }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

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

            float AngleDistance(float a, float b) { return abs(frac(a - b + 0.5) - 0.5); }

            half CelStep(half edge, half x, half soft)
            {
                half w = max(fwidth(x) * 1.2, soft);
                return smoothstep(edge - w, edge + w, x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float along = saturate(input.uv.y);
                float around = input.uv.x;
                float flicker = floor(_Time.y * _FlickerRate);
                float t = flicker / max(_FlickerRate, 1.0);

                // 區分光錐側面 (along < 0.992) 與場地底面四邊形 (uv.y == 1.0)
                float isFloor = smoothstep(0.985, 0.998, along);

                // 1. 光錐側面：高速流體能量束 + 有機放射絲帶
                float periodX = max(6.0, round(_StreamTiling.x));
                float n1 = SeamlessNoise(float2(around, along * _StreamTiling.y - t * _StreamSpeed), periodX);
                float n2 = SeamlessNoise(float2(around * 2.0 + 0.17, along * (_StreamTiling.y * 1.85) - t * (_StreamSpeed * 1.55)), periodX * 2.0);
                float sideRay = SeamlessNoise(float2(around * 1.5 + n1 * 0.08, along * 1.2 - t * (_StreamSpeed * 0.85)), periodX * 1.5);
                half sideRaw = (half)saturate(n1 * 0.48 + n2 * 0.30 + sideRay * 0.32);

                // 2. 場地底面：以 Binah 嘴口投影 (-50, -10) 為原點的世界座標放射高熱衝擊波 (零斜條紋！)
                float2 rel = input.positionWS.xz - float2(-50.0, -10.0);
                float dist = length(rel);
                float ang = atan2(rel.y, rel.x); // 放射角度
                float floorStream1 = ValueNoise(float2(ang * 8.5 + 12.0, dist * 0.055 - t * (_StreamSpeed * 1.15)));
                float floorStream2 = ValueNoise(float2(ang * 16.0 - 4.3, dist * 0.11 - t * (_StreamSpeed * 1.7)));
                float shockRing = sin(dist * 0.20 - t * 14.0) * 0.5 + 0.5;
                half floorRaw = (half)saturate(floorStream1 * 0.48 + floorStream2 * 0.30 + shockRing * 0.22);
                half floorNearMouth = exp(-dist * 0.032);

                // 混合側面與底面能量訊號 (保留鮮明金橘烈焰層次，避免大面積過曝泛白)
                half mouthHot = lerp(exp(-along * 4.4), floorNearMouth, isFloor);
                half raw = lerp(sideRaw, floorRaw, isFloor);
                half signal = saturate(raw * lerp(0.96 - along * 0.26, 0.84, isFloor) + mouthHot * 0.72);

                // 三段硬切賽璐珞烈焰能量流 (熾烈橘紅邊 → 太陽金橘主光 → 白金高熱核心)
                half midBand = CelStep(lerp(0.38, 0.42, isFloor), signal, 0.03);
                half coreBand = CelStep(lerp(0.74, 0.78, isFloor), signal, 0.03);

                half3 col = lerp(_EdgeColor.rgb, _BeamColor.rgb, midBand);
                col = lerp(col, _CoreColor.rgb, coreBand);

                // 嘴口集束純白金核心
                half apexWhite = CelStep(0.58, mouthHot + raw * 0.16, 0.03) * (1.0 - isFloor * 0.65);
                col = lerp(col, _CoreColor.rgb * 1.12, apexWhite);

                // 節制銳利的水墨漆黑閃電 (只出現在光錐側面，底面保持乾淨能量衝擊波)
                float seg = (along * 9.0 - t * 8.5);
                float segIdx = floor(seg);
                float segT = frac(seg);
                half boltCore = 0.0;
                half boltRim = 0.0;
                for (int k = 0; k < 6; k++)
                {
                    if (k >= (int)_BoltCount) break;
                    float seed = k * 23.17 + flicker * 3.91;
                    float a0 = (Hash(seed + segIdx * 1.7) - 0.5) * 0.11;
                    float a1 = (Hash(seed + (segIdx + 1.0) * 1.7) - 0.5) * 0.11;
                    float baseA = (float)k / max(_BoltCount, 1.0) + Hash(seed + 0.3) * 0.16 + along * 0.08 * ((k % 2 == 0) ? 1.0 : -1.0);
                    float d = AngleDistance(around, baseA + lerp(a0, a1, segT));
                    float w = 0.0052 * (0.50 + 0.85 * sin(segT * 3.14159));
                    float aa = max(fwidth(d) * 1.2, 0.0012);
                    boltCore = max(boltCore, 1.0 - smoothstep(max(w - aa, 0.0), w + aa, d));
                    boltRim = max(boltRim, 1.0 - smoothstep(max(w * 1.75 - aa, 0.0), w * 1.75 + aa, d));
                }
                half boltMask = smoothstep(0.05, 0.14, along) * smoothstep(0.96, 0.84, along) * (1.0 - isFloor);
                boltCore *= boltMask;
                boltRim *= boltMask;

                col = lerp(col, _AccentColor.rgb, saturate(boltRim * (1.0 - boltCore)));
                col = lerp(col, _DarkBoltColor.rgb, boltCore);
                col *= _BaseColor.rgb;

                half sideAlpha = lerp(0.52, 0.90, saturate(midBand * 0.55 + coreBand * 0.45 + apexWhite * 0.25));
                half floorAlpha = lerp(0.40, 0.78, saturate(midBand * 0.50 + coreBand * 0.50));
                half baseAlpha = lerp(sideAlpha, floorAlpha, isFloor);
                half finalAlpha = saturate(max(baseAlpha, boltCore * 0.98) * _BaseColor.a);
                return half4(col, finalAlpha);
            }
            ENDHLSL
        }
    }
}
