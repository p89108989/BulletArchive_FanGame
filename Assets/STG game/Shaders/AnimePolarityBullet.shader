// 實體雙色戰術金屬彈頭＋極性能量鍍層 Shader (STG/AnimePolarityBullet)：
// 在實體 3D 子彈上融入「消光黑曜戰術彈殼＋高飽和藍／黃／紅極性發光彈頭＋嵌入式能量環帶」，
// 兼顧金屬實體光澤、酷炫黑化敵軍武裝辨識度，以及明亮日間場地上的極性三色清晰度！
Shader "STG/AnimePolarityBullet"
{
    Properties
    {
        _BaseMap ("Bullet Albedo (實體彈頭貼圖)", 2D) = "white" {}
        [HideInInspector] _BaseColor ("Compat Base Color", Color) = (1.0, 0.14, 0.10, 1)
        _TintColor ("Polarity Metallic Tint (極性彈頭主色)", Color) = (0.12, 0.50, 1.0, 1)
        _ShadowColor ("Shadow Tint (彈頭暗面色調)", Color) = (0.03, 0.12, 0.36, 1)
        _BlackMetalColor ("Black Casing Lit (黑曜彈殼受光面)", Color) = (0.13, 0.15, 0.19, 1)
        _BlackShadowColor ("Black Casing Shadow (黑曜彈殼暗面)", Color) = (0.03, 0.04, 0.06, 1)
        [HDR] _RimColor ("Polarity Rim Glow (邊緣極性流光)", Color) = (0.45, 1.35, 2.60, 1)
        [HDR] _EmissionColor ("Polarity Energy Band (極性能量環發光)", Color) = (0.18, 0.65, 1.85, 1)
        _GlossPower ("Metallic Specular Power (金屬銳利高光)", Range(8, 128)) = 46.0
        _GlossStrength ("Specular Strength (高光強度)", Range(0, 2.5)) = 1.35
        _RimPower ("Rim Sharpness (邊緣光收束度)", Range(1.2, 5.0)) = 2.4
        _AxisHalfLength ("Mesh Half Length Along Y (彈身半長)", Float) = 0.055
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "TacticalPhysicalPolarityBullet"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _TintColor;
                half4 _ShadowColor;
                half4 _BlackMetalColor;
                half4 _BlackShadowColor;
                half4 _RimColor;
                half4 _EmissionColor;
                float _GlossPower;
                float _GlossStrength;
                float _RimPower;
                float _AxisHalfLength;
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
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float axisT : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(ws);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(ws);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                // 0 = 彈尾 (-Y), 1 = 彈頭尖端 (+Y)
                float halfLen = max(0.01, _AxisHalfLength);
                output.axisT = saturate((input.positionOS.y + halfLen) / (2.0 * halfLen));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                half3 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half texLuma = dot(texCol, half3(0.299, 0.587, 0.114));
                half detailMask = lerp(0.65, 1.15, saturate(texLuma * 1.15));

                float ndl = dot(N, L) * 0.5 + 0.5;
                float litRamp = smoothstep(0.26, 0.72, ndl);

                // 雙色戰術塗裝配置：
                // - 後半段彈殼 (axisT < 0.48) 為黑曜消光戰術鋼 (帶極細發光能量溝槽環)
                // - 前半段彈頭 (axisT >= 0.48) 為高飽和藍／黃／紅極性金屬彈頭
                // - 彈頭中段額外加一條俐落黑色戰術環紋 (axisT ≈ 0.64)，強化「黑＋極性色」層次感!
                float warheadMask = smoothstep(0.46, 0.50, input.axisT);
                float blackStripe = smoothstep(0.055, 0.025, abs(input.axisT - 0.66));
                float blackZone = saturate((1.0 - warheadMask) + blackStripe * 0.92);

                // 嵌入黑曜彈殼的發光極性能量環 (axisT ≈ 0.24 與 0.46 交界處)
                float energyCollar = smoothstep(0.045, 0.015, abs(input.axisT - 0.24))
                                   + smoothstep(0.038, 0.012, abs(input.axisT - 0.46)) * 0.85;
                energyCollar = saturate(energyCollar);

                half3 polarityLit = lerp(_ShadowColor.rgb, _TintColor.rgb, litRamp) * detailMask;
                half3 blackLit = lerp(_BlackShadowColor.rgb, _BlackMetalColor.rgb, litRamp) * lerp(0.85, 1.15, detailMask);
                half3 baseBody = lerp(polarityLit, blackLit, blackZone);

                // 金屬銳利高光 (黑曜鋼面反射偏冷銀白，彈頭反射偏極性色)
                float spec = pow(saturate(dot(N, H)), _GlossPower) * _GlossStrength;
                float topGloss = pow(saturate(dot(N, normalize(float3(0.15, 0.95, 0.25)))), 22.0) * 0.50;
                half3 specTint = lerp(lerp(_TintColor.rgb, half3(1, 1, 1), 0.72), half3(0.75, 0.82, 0.92), blackZone);
                half3 specCol = specTint * (spec + topGloss);

                // 菲涅爾極性邊緣鍍層 (讓黑曜彈殼外緣泛起鮮明的藍／黃／紅光暈，質感超強且絕不與玩家混肴)
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                half3 rimGlow = _RimColor.rgb * fresnel * lerp(0.88, 0.62, blackZone);

                // 發光能量溝槽環 + 彈頭微自發光
                half3 emission = _EmissionColor.rgb * (energyCollar * 1.35 + (1.0 - blackZone) * 0.28);

                half3 finalCol = baseBody + specCol + rimGlow + emission;
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
