// 角色／敵人貼身護盾外皮 Shader (URP HLSL)：
// 保留 "STG/ShieldRim" 與 "_Color" 屬性完全相容既有機制與測試。
// 升級為高辨識度日系動畫能量護盾外殼：
// 1. 雙層賽璐珞菲涅耳光框 (高飽和極性外圈 + 白熾 HDR 能量內緣)，在亮青地、落日沙漠與黑夜皆極度清晰！
// 2. 16fps 抽幀動態垂直能量掃描波與微光覆蓋，正面也能一眼辨認當前極性顏色卻不遮擋角色五官！
Shader "STG/ShieldRim"
{
    Properties
    {
        [HDR] _Color ("Color (外框極性主色)", Color) = (0.22, 0.62, 1.25, 1)
        [HDR] _CoreColor ("Core Highlight (輪廓柔和亮邊色)", Color) = (0.68, 1.05, 1.55, 1)
        _RimPower ("Rim Power (光邊收束度)", Range(0.5, 6)) = 2.9
        _Intensity ("Intensity (光邊不透明度)", Range(0, 5)) = 0.92
        _BaseAlpha ("Base Alpha (正面微透光膜)", Range(0, 0.5)) = 0.0
        _Inflate ("Inflate (往外推的距離，公尺)", Range(0, 1)) = 0.14
        _PulseSpeed ("Pulse Speed (脈動速度)", Float) = 3.2
        _PulseAmount ("Pulse Amount (脈動幅度)", Range(0, 1)) = 0.14
        _ScanSpeed ("Energy Scan Speed", Float) = 2.0
        _ScanDensity ("Energy Scan Density", Float) = 2.2
        _ScanStrength ("Energy Scan Strength", Range(0, 1)) = 0.14
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+18" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ShieldRim"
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
                half4 _CoreColor;
                half _RimPower;
                half _Intensity;
                half _BaseAlpha;
                float _Inflate;
                float _PulseSpeed;
                half _PulseAmount;
                float _ScanSpeed;
                float _ScanDensity;
                half _ScanStrength;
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
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + normalWS * _Inflate;
                output.positionWS = positionWS;
                output.normalWS = normalWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = saturate(dot(normalize(input.normalWS), viewDir));
                half oneMinus = 1.0 - facing;

                // 通透薄光膜輪廓：僅在模型邊緣勾勒清晰的極性光框，正面保留 100% 原始角色材質與五官！
                half softRim = pow(oneMinus, _RimPower);
                half sharpRim = smoothstep(0.66, 0.93, oneMinus);
                half pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;

                // 16fps 抽幀能量微掃波：只沿著邊緣流動，絕不在角色正臉與衣服上刷出色帶
                float animT = floor(_Time.y * 16.0) / 16.0;
                float scanWave = sin(input.positionWS.y * _ScanDensity - animT * _ScanSpeed * 6.28318);
                half scanLine = smoothstep(0.62, 0.94, scanWave) * _ScanStrength * (0.15 + 0.85 * softRim);

                // 柔和雙色漸層：外暈採極性主色、最外緣線帶一點輕透亮白
                half3 coreCol = max(_CoreColor.rgb, _Color.rgb * 1.18 + half3(0.22, 0.22, 0.22));
                half3 finalCol = lerp(_Color.rgb, coreCol, saturate(sharpRim * 0.55 + scanLine * 0.40));

                // 最高透明度柔和封頂於 0.72，始終保持輕透能量外框而非實色塗層
                half alpha = ((softRim * _Intensity + sharpRim * 0.24) * pulse + _BaseAlpha + scanLine * 0.25);
                alpha = clamp(alpha, 0.0, 0.72);
                return half4(finalCol, alpha);
            }
            ENDHLSL
        }
    }
}
