// 角色腳底面向光圈：
// 1. 依玩家當前護盾極性顯示對應顏色（藍「脈衝」／黃「烈焰」／護盾失效時白銀中性）。
// 2. 衝刺 (Dash) 冷卻期間同步變暗，並自正前方 12 點鐘方向順時針掃回亮色，與滑鼠準心倒數風格統一。
Shader "STG/FacingRing"
{
    Properties
    {
        _BaseMap ("Ring Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.14, 0.72, 1.0, 0.68)
        _CooldownProgress ("Dash Recovery (0=Dim, 1=Ready)", Range(0, 1)) = 1.0
        _ReadyFlash ("Ready Flash", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FacingRing"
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
                half _CooldownProgress;
                half _ReadyFlash;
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

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alphaMask = tex.a;
                if (alphaMask <= 0.001h) discard;

                half3 baseRgb = tex.rgb * _BaseColor.rgb;
                half baseAlpha = alphaMask * _BaseColor.a;
                half t = saturate(_CooldownProgress);

                if (t >= 0.999h)
                {
                    // 冷卻完成瞬間帶出微亮白光收尾，平常維持乾淨護盾色
                    half3 readyRgb = lerp(baseRgb, half3(1.0h, 1.0h, 1.0h), _ReadyFlash * 0.55h);
                    half readyAlpha = saturate(baseAlpha + _ReadyFlash * 0.22h * alphaMask);
                    return half4(readyRgb, readyAlpha);
                }

                // 順時針角度：正前方尖角 (+v，12 點鐘) 為 0，順時針繞一圈回到 1（與準心冷卻方向一致）
                float2 centered = input.uv - 0.5;
                float clock01 = atan2(centered.x, centered.y) * 0.15915494309;
                if (clock01 < 0.0) clock01 += 1.0;

                // 已回復扇區明亮飽滿；尚未回復扇區壓暗降飽和，但保留半透明輪廓讓面向依然清楚
                float radialMask = smoothstep(t + 0.025, t - 0.025, clock01);
                half dimBright = lerp(0.26h, 0.44h, t);
                half dimSat = lerp(0.20h, 0.38h, t);
                half litBright = lerp(0.78h, 0.98h, t);
                half litSat = lerp(0.74h, 0.98h, t);

                half bright = lerp(dimBright, litBright, (half)radialMask);
                half sat = lerp(dimSat, litSat, (half)radialMask);

                half lum = dot(baseRgb, half3(0.299h, 0.587h, 0.114h));
                half3 shaded = lerp(lum.xxx, baseRgb, sat) * bright;

                // 順時針掃描前沿加一道細微亮緣，俯視角高速移動時也能一眼掌握冷卻進度
                float headDist = abs(clock01 - t);
                float sweepHead = exp(-pow(headDist / 0.022, 2.0)) * smoothstep(0.0, 0.03, t);
                shaded = lerp(shaded, lerp(baseRgb, half3(1.0h, 1.0h, 1.0h), 0.5h), (half)(sweepHead * 0.65));

                half sectorAlpha = lerp(0.58h, 1.0h, (half)radialMask);
                half finalAlpha = saturate(baseAlpha * sectorAlpha + (half)(sweepHead * 0.18) * alphaMask);
                return half4(shaded, finalAlpha);
            }
            ENDHLSL
        }
    }
}
