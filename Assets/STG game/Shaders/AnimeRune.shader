// Boss Wakamo 溢傷機制符文專用日系動畫賽璐珞發光 Shader (URP HLSL)：
// 完整相容 OverflowRune.ApplyTint() 與 EnemyHitFlash (透過 MaterialPropertyBlock 寫入 _BaseColor / _Color / _EmissionColor)！
// 擺脫原本 Simple Lit 廉價單色塑膠感：保留原始符文貼圖深淺浮雕、加上日系暗墨賽璐珞受光分階、
// 流動能量刻紋掃描與高質感菲涅耳發光輪廓！
Shader "STG/AnimeRune"
{
    Properties
    {
        _BaseMap ("Rune Texture", 2D) = "white" {}
        _BaseColor ("Base Tint Color", Color) = (1, 1, 1, 1)
        _Color ("Legacy Tint Alias", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor ("Rune Glow Emission", Color) = (0.2, 0.6, 1.5, 1)
        _ShadowTint ("Cel Shadow Darkening", Range(0.15, 0.85)) = 0.42
        _RimPower ("Mystical Rim Power", Range(1.0, 5.0)) = 2.4
        _RimStrength ("Mystical Rim Strength", Range(0, 2.5)) = 1.15
        _ScanSpeed ("Rune Energy Scan Speed", Float) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _Color;
                half4 _EmissionColor;
                half _ShadowTint;
                half _RimPower;
                half _RimStrength;
                float _ScanSpeed;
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
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 nWS = normalize(input.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight();

                // 擷取貼圖亮度浮雕：暗處保留深石板／墨玉質感，亮處(符文刻紋與裝飾邊)化為強烈極性發光！
                half texLuma = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half glyphMask = smoothstep(0.42, 0.82, texLuma);

                // 二階日系動畫賽璐珞受光
                half ndl = dot(nWS, normalize(mainLight.direction));
                half celLit = smoothstep(-0.08, 0.14, ndl);
                half shade = lerp(_ShadowTint, 1.0, celLit);

                // 壓制過曝底色，讓符文本體呈質感深色玉石／琺瑯而非整塊死白螢光
                half3 tintNorm = _BaseColor.rgb / max(1.0, max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)) * 0.72);
                half3 slateBody = lerp(half3(0.14, 0.15, 0.20), tex.rgb * tintNorm * 0.88, 0.58) * shade;

                // 16fps 抽幀向上流動的神秘符文光脈
                float animT = floor(_Time.y * 16.0) / 16.0;
                float scan = smoothstep(0.55, 0.95, sin(input.positionWS.y * 0.85 - animT * _ScanSpeed * 6.28318));

                // 菲涅耳神秘靈光外框 + 亮部刻紋自發光
                half ndv = saturate(dot(nWS, vWS));
                half rim = pow(1.0 - ndv, _RimPower);
                half3 emCol = _EmissionColor.rgb;
                half emLuma = max(emCol.r, max(emCol.g, emCol.b));
                half3 glowColor = emLuma > 0.01 ? emCol : (tintNorm * 0.9);

                half3 glyphGlow = glowColor * (glyphMask * (0.65 + 0.45 * scan) + rim * _RimStrength * (0.65 + 0.35 * scan));
                // 受擊閃白相容：若 _BaseColor 瞬間拉到超高亮(OnBossShotHit brightness=2 / EnemyHitFlash)，柔和增亮
                half flashBoost = saturate((max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)) - 2.2) * 0.45);
                half3 finalCol = slateBody + glyphGlow + half3(flashBoost, flashBoost, flashBoost) * 0.55;
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }
            half DepthFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings DNVert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                return o;
            }
            half4 DNFrag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0.0); }
            ENDHLSL
        }
    }
}
