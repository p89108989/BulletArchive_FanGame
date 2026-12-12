// 地面警示區流光著色器（蔚藍檔案戰術投影質感）：
// 保留原本所有警示區（圓形、環形、扇形、長條與極性紅／藍／黃變色）的清晰外型與 _BaseColor / _BaseMap 介面，
// 透過世界空間 (positionWS.xz) 疊加斜向流動的柔光掃描光帶與細緻微斜紋，讓警示區呈現高科技戰術流光層次，
// 同時保持清透不刺眼、完全不干擾子彈與角色辨識。
Shader "STG/TacticalWarningFlow"
{
    Properties
    {
        _BaseMap ("Base Map (Optional)", 2D) = "white" {}
        [HDR] _BaseColor ("Base Color", Color) = (1, 0.1, 0.05, 0.45)
        _SheenStrength ("Sheen Strength (流光亮度)", Range(0, 1.5)) = 0.55
        _SheenSpeed ("Sheen Speed (流光速度)", Float) = 2.6
        _SheenScale ("Sheen Scale (流光密度)", Float) = 0.18
        _StripeStrength ("Stripe Strength (細緻斜紋)", Range(0, 0.6)) = 0.16
        _StripeScale ("Stripe Scale (斜紋密度)", Float) = 1.6
        _StripeSpeed ("Stripe Speed (斜紋流速)", Float) = 1.8
        _PulseAmp ("Pulse Amplitude (微呼吸脈動)", Range(0, 0.3)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "TacticalWarningFlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _SheenStrength;
                float _SheenSpeed;
                float _SheenScale;
                half _StripeStrength;
                float _StripeScale;
                float _StripeSpeed;
                half _PulseAmp;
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

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 baseCol = tex * _BaseColor;
                if (baseCol.a <= 0.001h) discard;

                // 世界空間斜向座標（任何長寬比、扇形、圓環都不會拉伸變形）
                float diag = input.positionWS.x * 0.72 + input.positionWS.z * 0.69;

                // 1. 寬幅柔和流光波 + 細銳高亮流光帶（雙層交錯斜向滑動，呈現明顯且優雅的戰術流光質感）
                float wave1 = sin(diag * _SheenScale - _Time.y * _SheenSpeed) * 0.5 + 0.5;
                float broadSheen = pow(wave1, 2.6);
                float wave2 = sin(diag * (_SheenScale * 1.9) - _Time.y * (_SheenSpeed * 1.45) + 1.4) * 0.5 + 0.5;
                float sharpFilament = pow(wave2, 7.0) * 0.95;
                half sheen = saturate(broadSheen * 0.72 + sharpFilament) * _SheenStrength;

                // 2. 細緻 45° 戰術全息掃描斜紋（清透俐落，一眼看出科技感而非平塗紅塊）
                float stripePhase = frac(diag * _StripeScale * 0.42 - _Time.y * _StripeSpeed * 0.28);
                float stripe = smoothstep(0.16, 0.24, stripePhase) * smoothstep(0.54, 0.46, stripePhase);
                half stripeBoost = stripe * _StripeStrength;

                // 3. 輕微能量呼吸脈動
                half pulse = 1.0h + sin(_Time.y * 4.2) * _PulseAmp;

                // 保留原本極性色相（紅／藍／黃），流光峰頂柔和提亮為高光亮白光暈，兼顧華麗與清晰度
                half3 peakTint = lerp(baseCol.rgb * 1.65h, half3(1.0h, 0.97h, 0.94h), 0.72h);
                half3 finalRgb = lerp(baseCol.rgb, peakTint, saturate(sheen * 0.78h + stripeBoost * 0.45h));
                half finalAlpha = saturate(baseCol.a * (0.94h + sheen * 0.65h + stripeBoost * 0.42h) * pulse);

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
