// 日系動漫水球 / 水滴 Shader (URP HLSL — Perorozilla 水球專用)：
// 完整保留 _Color / _RimColor / _RimPower / _HighlightColor / _HighlightDir / _HighlightSize 屬性相容所有測試，
// 升級為：有機液體表面波紋晃動 + 內部水波焦散折射紋 + 深色水緣折射外圈 + 雙層彎月動漫水珠高光 + 底部透射亮光！
Shader "STG/WaterDrop"
{
    Properties
    {
        _Color ("Color (水球透光主色，A = 中央透明度)", Color) = (0.94, 0.44, 0.72, 0.52)
        _RimColor ("Rim Color (輪廓液光色，A = 邊緣不透明度)", Color) = (1.0, 0.84, 0.95, 0.95)
        _RimPower ("Rim Power (越大亮邊越細)", Range(0.5, 8)) = 2.2
        _HighlightColor ("Highlight Color", Color) = (1, 1, 1, 1)
        _HighlightDir ("Highlight Direction (鏡頭空間)", Vector) = (-0.42, 0.55, 0.72, 0)
        _HighlightSize ("Highlight Size (越接近 1 越小)", Range(0.5, 0.999)) = 0.90
        _DeepTint ("Deep Edge Refraction Tint (水球外緣深色折射邊)", Color) = (0.68, 0.12, 0.44, 1)
        _WobbleAmp ("Liquid Surface Wobble", Range(0, 0.15)) = 0.055
        _WobbleSpeed ("Liquid Wobble Speed", Float) = 6.5
        _CausticStrength ("Internal Caustic Swirl", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+18" }

        Pass
        {
            Name "WaterDrop"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                half _RimPower;
                half4 _HighlightColor;
                float4 _HighlightDir;
                half _HighlightSize;
                half4 _DeepTint;
                float _WobbleAmp;
                float _WobbleSpeed;
                half _CausticStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;
                float3 n = normalize(input.normalOS);
                float t = _Time.y * _WobbleSpeed;
                // 雙頻液體波動：讓飛行的水球像真實動漫水球一樣晃動鼓動！
                float w1 = sin(pos.x * 5.2 + pos.y * 4.1 + t) * cos(pos.z * 4.8 - t * 0.85);
                float w2 = sin(pos.y * 8.5 - pos.z * 6.2 + t * 1.45) * 0.45;
                float disp = (w1 + w2) * _WobbleAmp;
                pos += n * disp;

                output.positionOS = pos;
                output.positionWS = TransformObjectToWorld(pos);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = normalize(TransformObjectToWorldNormal(n + float3(w2, w1, -w2) * 0.14));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half ndv = saturate(dot(normal, viewDir));
                half oneMinus = 1.0 - ndv;

                // 1. 內部動漫水波焦散與氣泡流紋 (讓水球有流動液體厚度，不再像塑膠球!)
                float t = floor(_Time.y * 16.0) / 16.0;
                float3 p = input.positionOS * 4.5;
                float swirl1 = sin(p.x * 1.7 + p.y * 2.1 - t * 4.2) * cos(p.z * 1.9 + p.y * 1.5 + t * 3.1);
                float swirl2 = sin(p.z * 3.1 - p.x * 2.4 + t * 5.4);
                half caustic = smoothstep(0.32, 0.72, (swirl1 * 0.65 + swirl2 * 0.35) * 0.5 + 0.5) * _CausticStrength;

                // 2. 分層液體折射菲涅耳：中心透亮粉水 → 中圈飽滿玫瑰水色 → 內亮邊 → 最外緣深色水膜輪廓
                half rim = pow(oneMinus, _RimPower);
                half innerGlowBand = smoothstep(0.45, 0.76, oneMinus) * (1.0 - smoothstep(0.82, 0.96, oneMinus));
                half outerEdgeLine = smoothstep(0.80, 0.95, oneMinus);

                half4 color = lerp(_Color, _RimColor, rim * 0.82);
                color.rgb = lerp(color.rgb, lerp(_Color.rgb, half3(1.0, 0.94, 0.98), 0.68), caustic * ndv);
                color.rgb = lerp(color.rgb, _RimColor.rgb * 1.15, innerGlowBand * 0.65);
                color.rgb = lerp(color.rgb, _DeepTint.rgb, outerEdgeLine * 0.78);

                // 3. 鏡頭空間雙層動漫水珠高光 + 底部折射透光月牙 (真實水滴反光特徵!)
                float3 normalVS = normalize(mul((float3x3)UNITY_MATRIX_V, normal));
                float3 hDir1 = normalize(_HighlightDir.xyz);
                float3 hDir2 = normalize(float3(hDir1.x + 0.24, hDir1.y - 0.16, hDir1.z));
                float3 bounceDir = normalize(float3(-hDir1.x * 0.7, -0.68, 0.55));

                half glintMain = smoothstep(_HighlightSize - 0.02, _HighlightSize + 0.015, dot(normalVS, hDir1));
                half glintSub = smoothstep(_HighlightSize + 0.045, _HighlightSize + 0.068, dot(normalVS, hDir2)) * 0.85;
                half bottomBounce = smoothstep(0.62, 0.92, dot(normalVS, bounceDir)) * smoothstep(0.25, 0.75, oneMinus) * 0.45;

                half glintTotal = saturate(glintMain + glintSub);
                color.rgb = lerp(color.rgb, _RimColor.rgb * 1.25, bottomBounce);
                color.rgb = lerp(color.rgb, _HighlightColor.rgb * 1.35, glintTotal * _HighlightColor.a);
                color.a = saturate(max(color.a, max(outerEdgeLine * _RimColor.a, glintTotal * _HighlightColor.a)));
                return color;
            }
            ENDHLSL
        }
    }
}
