// 日系動畫焦黑燃燒地面 Shader (URP HLSL)：
// 供 Binah_FireZone 使用，支援長條雷射路徑與圓形彈著範圍 (完全去除原本生硬的 90 度直角矩形貼片感)。
// 呈現：不規則爆裂灰燼外圈 → 深度炭黑焦土核心 → 內部微脈動的 HDR 熔岩龜裂餘燼裂縫。
Shader "STG/ScorchedGround"
{
    Properties
    {
        _CharColor ("Charred Core Color (焦黑炭土)", Color) = (0.045, 0.024, 0.020, 0.94)
        _AshColor ("Outer Ash Color (外圍焦灰)", Color) = (0.24, 0.14, 0.09, 0.72)
        [HDR] _EmberColor ("Molten Crack Ember (餘燼裂縫發光)", Color) = (2.8, 0.72, 0.06, 1.0)
        [HDR] _HotCoreColor ("Hot Crack Center (裂縫高熱芯)", Color) = (3.4, 2.2, 0.45, 1.0)
        _NoiseScale ("Scorch Noise Scale (Across, Along)", Vector) = (3.5, 14.0, 0, 0)
        _CrackScale ("Ember Crack Scale (Across, Along)", Vector) = (6.0, 26.0, 0, 0)
        _PulseSpeed ("Ember Pulse Speed", Float) = 3.2
        _Alpha ("Alpha", Range(0, 1)) = 1.0
        _CircleMode ("Circle Mode (0=Lane, 1=Circle)", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ScorchedGround"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CharColor;
                half4 _AshColor;
                half4 _EmberColor;
                half4 _HotCoreColor;
                float4 _NoiseScale;
                float4 _CrackScale;
                float _PulseSpeed;
                half _Alpha;
                half _CircleMode;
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
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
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

            // 銳利龜裂餘燼紋理 (兩層錯位山脊噪訊，呈現被高熱燒裂的炭土裂紋)
            float RidgeCracks(float2 p)
            {
                float n1 = abs(Noise2D(p) * 2.0 - 1.0);
                float n2 = abs(Noise2D(p * 1.9 + float2(7.3, 13.1)) * 2.0 - 1.0);
                float r1 = pow(saturate(1.0 - n1), 7.5);
                float r2 = pow(saturate(1.0 - n2), 9.0) * 0.75;
                return saturate(max(r1, r2));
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
                float2 uv = input.uv;
                // 依照實際縮放比例調整噪訊，長條光束不會把焦黑紋理拉成細麵條
                float scaleX = length(mul((float3x3)UNITY_MATRIX_M, float3(1, 0, 0)));
                float scaleY = length(mul((float3x3)UNITY_MATRIX_M, float3(0, 1, 0)));
                float aspectRatio = clamp(scaleY / max(scaleX, 0.1), 1.0, 14.0);

                float2 noiseUV = float2(uv.x * _NoiseScale.x, uv.y * _NoiseScale.x * aspectRatio * 0.75);
                float n1 = Noise2D(noiseUV);
                float n2 = Noise2D(noiseUV * 2.4 + float2(4.2, 9.7));
                float edgeNoise = (n1 * 0.65 + n2 * 0.35 - 0.5) * 0.34;

                // 不規則焦黑輪廓：長條模式 (0) 左右起伏頭尾收尖；圓形模式 (1) 呈飽滿有機放射焦黑彈坑！
                float distX = abs(uv.x - 0.5) * 2.0;
                float endTaper = smoothstep(0.0, 0.12, uv.y) * smoothstep(1.0, 0.88, uv.y);
                float endHardCut = lerp(smoothstep(0.0, 0.05, uv.y) * smoothstep(1.0, 0.95, uv.y), 1.0, _CircleMode);
                float laneDist = distX + edgeNoise + (1.0 - endTaper) * 1.15;
                // 圓形模式下稍微擴大焦黑半徑，讓深黑炭土與熔岩裂縫完整鋪滿火焰圓盤底下
                float circleDist = length((uv - 0.5) * 2.0) * 0.86 + edgeNoise * 0.72;
                float shapeDist = lerp(laneDist, circleDist, _CircleMode);

                // 外圈灰燼 → 內層深黑焦炭
                half outerMask = (1.0 - smoothstep(0.66, 0.94, shapeDist)) * endHardCut;
                if (outerMask <= 0.01) discard;
                half charMask = (1.0 - smoothstep(lerp(0.30, 0.48, _CircleMode), lerp(0.64, 0.76, _CircleMode), shapeDist)) * endHardCut;

                // 高熱龜裂餘燼 (集中在焦黑中心，隨時間自然明暗呼吸)
                float2 crackUV = float2(uv.x * _CrackScale.x, uv.y * _CrackScale.x * aspectRatio * 0.75);
                float cracks = RidgeCracks(crackUV);
                float pulse = 0.72 + 0.28 * sin(_Time.y * _PulseSpeed + n1 * 6.283);
                float emberSignal = cracks * charMask * pulse;

                half3 groundCol = lerp(_AshColor.rgb, _CharColor.rgb, charMask);
                half emberMask = smoothstep(0.28, 0.62, emberSignal);
                half hotMask = smoothstep(0.62, 0.88, emberSignal);

                half3 col = lerp(groundCol, _EmberColor.rgb, emberMask);
                col = lerp(col, _HotCoreColor.rgb, hotMask);

                half groundAlpha = lerp(_AshColor.a, _CharColor.a, charMask) * outerMask;
                half finalAlpha = saturate(max(groundAlpha, emberMask * 0.95) * _Alpha);
                return half4(col, finalAlpha);
            }
            ENDHLSL
        }
    }
}
