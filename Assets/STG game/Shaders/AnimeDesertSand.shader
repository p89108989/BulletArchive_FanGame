// 日系動畫賽璐珞沙漠沙地／沙丘專用 Shader (URP HLSL)：
// 參考蔚藍檔案阿拜多斯沙漠背景作畫風格：乾淨明亮的暖金沙底色 + 柔和寬幅風紋亮脊 + 溫暖賽璐珞三段受光。
// 完整包含 Forward / ShadowCaster / DepthOnly / DepthNormals 四個 URP Pass，與專案的 SSAO 完美相容無黑塊。
// 支援 _BaseColor 屬性，相容 BinahDune 的 RendererFlash 受擊閃白。
Shader "STG/AnimeDesertSand"
{
    Properties
    {
        _BaseColor ("Tint / Hit Flash Color", Color) = (1, 1, 1, 1)
        _HighlightColor ("Sunlit Sand Highlight (向光亮沙)", Color) = (0.96, 0.84, 0.56, 1)
        _MidColor ("Main Desert Sand (主沙色)", Color) = (0.76, 0.56, 0.31, 1)
        _ShadowColor ("Cel Shadow Sand (暖赭陰影)", Color) = (0.46, 0.31, 0.16, 1)
        _RippleColor ("Wind Ripple Crests (柔亮風紋)", Color) = (0.98, 0.89, 0.65, 1)
        _RippleScale ("Wind Ripple Scale (X, Z)", Vector) = (0.04, 0.13, 0, 0)
        _RippleStrength ("Wind Ripple Strength", Range(0, 1)) = 0.22
        _WindSpeed ("Blowing Sand Streak Speed", Float) = 1.4
        _WindStreakStrength ("Blowing Sand Streak Strength", Range(0, 1)) = 0.14
        _RimStrength ("Crest Rim Highlight", Range(0, 1)) = 0.24
        _LightInfluence ("Directional Light Influence", Range(0, 1)) = 0.16
        _ShadowThreshold ("Cel Shadow Threshold", Range(0, 1)) = 0.42
        _HighlightThreshold ("Cel Highlight Threshold", Range(0, 1)) = 0.78
        _BaseContactStrength ("Dune Base Contact Shadow (沙堆基座對比暗緣)", Range(0, 1)) = 0.0
        _BaseContactHeight ("Base Contact Height", Range(0.1, 4.0)) = 1.6
        _CrestBoostHeight ("Crest Sunset Glow Height", Range(0.5, 10.0)) = 4.2
        _CrestBoostStrength ("Crest Sunset Glow Strength", Range(0, 1)) = 0.0
        _OutlineDarken ("Silhouette Contour Contrast (輪廓深色描邊)", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "AnimeDesertSandForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HighlightColor;
                half4 _MidColor;
                half4 _ShadowColor;
                half4 _RippleColor;
                float4 _RippleScale;
                half _RippleStrength;
                float _WindSpeed;
                half _WindStreakStrength;
                half _RimStrength;
                half _LightInfluence;
                half _ShadowThreshold;
                half _HighlightThreshold;
                half _BaseContactStrength;
                float _BaseContactHeight;
                float _CrestBoostHeight;
                half _CrestBoostStrength;
                half _OutlineDarken;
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
                float4 shadowCoord : TEXCOORD2;
                float localY : TEXCOORD3;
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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.shadowCoord = GetShadowCoord(posInputs);
                output.localY = input.positionOS.y;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 nWS = normalize(input.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight(input.shadowCoord);
                // 斜前上方主受光角 (+X, +Y, +Z)，從玩家俯視鏡頭看沙丘時向光面飽滿明亮、側背坡切出俐落暖赭賽璐珞陰影！
                float3 sunDir = normalize(float3(0.56, 0.74, 0.37));

                float ndl = dot(nWS, sunDir);
                half castShadow = lerp(0.86, 1.0, mainLight.shadowAttenuation);

                float2 wp = input.positionWS.xz;
                float macro = Noise2D(wp * 0.015 + float2(1.7, 5.2));
                float celSignal = ndl + (macro - 0.5) * 0.06;

                // 三段乾淨日系賽璐珞受光：背光暖赭 → 主沙漠金 → 向光亮沙
                half shadowBand = smoothstep(_ShadowThreshold - 0.06, _ShadowThreshold + 0.06, celSignal);
                half hiBand = smoothstep(_HighlightThreshold - 0.06, _HighlightThreshold + 0.06, celSignal);

                half3 col = lerp(_ShadowColor.rgb, _MidColor.rgb, shadowBand);
                col = lerp(col, _HighlightColor.rgb, hiBand);

                // 優雅寬幅風蝕沙紋 (柔和亮紋，不切出刺眼斑馬條紋)
                float warp = Noise2D(wp * 0.032) * 2.2 + Noise2D(wp * 0.08 + 4.1) * 0.7;
                float ripplePhase = wp.x * _RippleScale.x + wp.y * _RippleScale.y + warp;
                float rippleWave = sin(ripplePhase * 6.28318);
                half rippleLight = smoothstep(0.25, 0.85, rippleWave) * _RippleStrength;
                half rippleShade = smoothstep(0.35, 0.90, -rippleWave) * (_RippleStrength * 0.28);
                col = lerp(col, _ShadowColor.rgb, rippleShade * 0.38);
                col = lerp(col, _RippleColor.rgb, rippleLight * (0.42 + 0.58 * shadowBand));

                // 沙丘脊線與邊緣柔和落日金邊 + 輪廓深色賽璐珞描邊 (大幅提升沙堆在彈幕中的瞬間辨識度！)
                half ndv = saturate(dot(nWS, vWS));
                half fresnel = pow(saturate(1.0 - ndv), 3.0);
                col = lerp(col, _RippleColor.rgb, fresnel * _RimStrength * shadowBand);

                // 沙堆高脊段承接落日強光 (頂部比地面明顯更亮暖，低處基座壓深成清晰暗緣，一眼就能認出掩體！)
                if (_CrestBoostStrength > 0.001)
                {
                    half crestMask = smoothstep(_CrestBoostHeight * 0.45, _CrestBoostHeight, input.localY);
                    col = lerp(col, _RippleColor.rgb * 1.12, crestMask * _CrestBoostStrength * (0.45 + 0.55 * shadowBand));
                }
                if (_BaseContactStrength > 0.001)
                {
                    half baseMask = 1.0 - smoothstep(0.0, _BaseContactHeight, max(0.0, input.localY));
                    col = lerp(col, _ShadowColor.rgb * 0.78, baseMask * _BaseContactStrength);
                }
                if (_OutlineDarken > 0.001)
                {
                    // 只在高於地面的沙丘脊坡加輪廓對比，貼地邊緣保持自然融入落日沙地、不畫出圓盤黑框！
                    half slopeHeightMask = smoothstep(0.7, 2.4, input.localY);
                    half rimOutline = smoothstep(0.36, 0.14, ndv) * slopeHeightMask;
                    col = lerp(col, _ShadowColor.rgb * 0.56, rimOutline * _OutlineDarken);
                }

                // 細微流沙風絲
                if (_WindStreakStrength > 0.001)
                {
                    float t = floor(_Time.y * 16.0) / 16.0 * _WindSpeed;
                    float2 windUV = float2(wp.x * 0.018 - t * 0.6, wp.y * 0.075 - t * 1.1);
                    float streak = Noise2D(windUV) * Noise2D(windUV * 2.0 + float2(3.7, 1.9));
                    half streakMask = smoothstep(0.45, 0.62, streak) * _WindStreakStrength;
                    col = lerp(col, _RippleColor.rgb, streakMask);
                }

                col *= castShadow;
                half3 lightTint = lerp(half3(1.0, 1.0, 1.0), clamp(mainLight.color, 0.80, 1.15), _LightInfluence);
                col *= lightTint * _BaseColor.rgb;
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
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

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings DNVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DNFrag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
