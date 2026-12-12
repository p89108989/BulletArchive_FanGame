// 蔚藍檔案 (Blue Archive) 風格日系卡通角色 Shader (URP HLSL)：
// 1. 取代寫實 PBR (glTF-pbrMetallicRoughness)，徹底消除臉部/身體的灰暗泥濘陰影，還原 BA 清透紅潤氣色！
// 2. 分區光照 (_SurfaceRole)：
//    - 0 = Body/服裝：乾淨雙階賽璐珞 + 暖薰衣草粉陰影色偏 + 柔和暖白邊緣光
//    - 1 = Face/臉部：高明度防黑影柔光 + 暖蜜桃紅潤氣色提亮
//    - 2 = Hair/頭髮：雙階賽璐珞 + 日系頭髮光澤高光帶 + 柔和邊緣光
//    - 3 = EyeMouth/眼口：原版 BA 8×8 共用嘴型圖集即時切換 (_MouthTile)，支援說話對嘴與微笑表情！
//    - 4 = Weapon/武器：俐落雙階硬高光金屬賽璐珞
// 3. Pass 2 跟色細描邊 (Colored Inverted-Hull Outline)：隨貼圖主色自然變深 (非死黑)，眼/眉/口自動關閉描邊
// 4. 完整相容 SelectableCharacter 上鎖壓暗 (_BaseColor MPB) 與 URP 陰影
Shader "STG/BAAnimeCharacter"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color (Also Lock Tint)", Color) = (1, 1, 1, 1)
        _SurfaceRole ("0=Body, 1=Face, 2=Hair, 3=EyeMouth, 4=Weapon", Float) = 0

        [Header(BA Rosy Tone and Cel Shading)]
        _Brightness ("Albedo Brightness", Range(0.7, 1.5)) = 1.06
        _Saturation ("Color Saturation", Range(0.5, 1.6)) = 1.10
        _SkinWarmth ("Warm Rosy Lift", Range(0, 0.25)) = 0.04
        _ShadowThreshold ("Cel Shadow Threshold", Range(-0.5, 0.8)) = 0.12
        _ShadowFeather ("Cel Shadow Feather", Range(0.01, 0.5)) = 0.08
        _ShadowStrength ("Shadow Weight (Low on Face)", Range(0, 1)) = 0.65
        _ShadowColor ("Colored Shadow Tint", Color) = (0.84, 0.77, 0.86, 1)

        [Header(Rim Light and Hair Specular)]
        _RimColor ("Rim Light Color", Color) = (1.0, 0.98, 0.96, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.4
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.22
        _SpecColor ("Anime Specular Color", Color) = (1.0, 0.98, 0.96, 1)
        _SpecStrength ("Specular Strength (Hair/Weapon)", Range(0, 1)) = 0.0
        _SpecPower ("Specular Sharpness", Range(4, 96)) = 24.0

        [Header(Colored Anime Outline)]
        _OutlineWidth ("Outline Width (0 = Off)", Range(0, 0.02)) = 0.0022
        _OutlineColor ("Outline Tint Multiplier", Color) = (0.44, 0.35, 0.40, 1)

        [Header(Dynamic BA Mouth Atlas (Role 3 EyeMouth))]
        _MouthAtlasTex ("Mouth Atlas 8x8 (Character_Mouth)", 2D) = "clear" {}
        _MouthTile ("Mouth Tile Code (col*100+row, <0=Baked)", Float) = -1
        _MouthSkinColor ("Mouth Backing Skin Color", Color) = (1.0, 0.88, 0.84, 1)
        _MouthUvSize ("Mouth Quadrant UV Size", Float) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        // =====================================================================
        // PASS 1: BA Cel-Shaded Character Surface + Dynamic 8x8 Mouth Atlas
        // =====================================================================
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MouthAtlasTex);
            SAMPLER(sampler_MouthAtlasTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _SurfaceRole;
                half _Brightness;
                half _Saturation;
                half _SkinWarmth;
                half _ShadowThreshold;
                half _ShadowFeather;
                half _ShadowStrength;
                half4 _ShadowColor;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half4 _SpecColor;
                half _SpecStrength;
                half _SpecPower;
                float _OutlineWidth;
                half4 _OutlineColor;
                float _MouthTile;
                half4 _MouthSkinColor;
                float _MouthUvSize;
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
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = normInputs.normalWS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half3 AdjustSaturation(half3 col, half sat)
            {
                half lum = dot(col, half3(0.2126, 0.7152, 0.0722));
                return max(0.0, lerp(half3(lum, lum, lum), col, sat));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = tex.rgb;

                // EyeMouth (Role 3)：即時從 BA 8×8 共用嘴型圖集疊合指定嘴型到左下角嘴巴區 (UV 0..0.25)!
                if (_SurfaceRole > 2.5 && _SurfaceRole < 3.5 && _MouthTile >= 0.0)
                {
                    if (input.uv.x < _MouthUvSize && input.uv.y < _MouthUvSize)
                    {
                        float code = floor(_MouthTile + 0.5);
                        float colIdx = clamp(floor(code * 0.01), 0.0, 7.0);
                        float rowFromTop = clamp(code - colIdx * 100.0, 0.0, 7.0);
                        float rowFromBottom = 7.0 - rowFromTop;

                        // 稍微內縮 1.5% 避免鄰格線條溢色
                        float2 localUv = clamp(input.uv / max(_MouthUvSize, 0.001), 0.015, 0.985);
                        float2 atlasUv = (float2(colIdx, rowFromBottom) + localUv) * 0.125;
                        half4 mouth = SAMPLE_TEXTURE2D(_MouthAtlasTex, sampler_MouthAtlasTex, atlasUv);
                        albedo = lerp(_MouthSkinColor.rgb, mouth.rgb, mouth.a);
                    }
                }

                // 提亮飽和與清透紅潤感 (對抗 Linear PBR 偏暗發灰)
                albedo = AdjustSaturation(albedo, _Saturation) * _Brightness;
                // 暖蜜桃紅潤提色：只微幅加強中亮部與膚色暖意，絕不把黑衣染紅
                half lum = dot(albedo, half3(0.2126, 0.7152, 0.0722));
                half warmMask = smoothstep(0.20, 0.78, lum);
                albedo *= lerp(half3(1.0, 1.0, 1.0), half3(1.0 + _SkinWarmth * 1.15, 1.0 + _SkinWarmth * 0.25, 1.0 - _SkinWarmth * 0.35), warmMask);

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 L = normalize(mainLight.direction);

                // 方向光色溫正規化並限制上限 <= 1.0，避免強光或疊加環境光把白衣與膚色洗到過曝！
                half3 lightCol = lerp(half3(1.0, 0.99, 0.98), clamp(mainLight.color, 0.72, 1.02), 0.35);
                half ndotl = dot(N, L);

                // 臉部 (Role 1) 與眼口 (Role 3)：極柔和防黑影光照，避免臉頰下緣與鼻下變髒灰!
                half celLit;
                if (_SurfaceRole > 0.5 && _SurfaceRole < 1.5 || (_SurfaceRole > 2.5 && _SurfaceRole < 3.5))
                {
                    // 用面向相機與主光混合的柔光因子，正面乾淨紅潤、僅極側緣帶溫柔粉紅陰影
                    half faceLight = lerp(ndotl, dot(N, normalize(L + V * 0.75)), 0.55);
                    celLit = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, faceLight);
                }
                else
                {
                    celLit = smoothstep(_ShadowThreshold - _ShadowFeather, _ShadowThreshold + _ShadowFeather, ndotl);
                }

                // 帶色相偏移的賽璐珞陰影色 (暗部微提飽和＋暖粉/淡薰衣草偏色，保留白衣折痕細節、絕不髒灰!)
                half3 shadowAlbedo = AdjustSaturation(albedo, 1.10) * _ShadowColor.rgb;
                half3 shaded = lerp(albedo, lerp(shadowAlbedo, albedo, celLit), _ShadowStrength);
                shaded *= lightCol;

                // 環境亮度只做柔和微調且絕不向上疊加過曝
                half3 ambientSH = SampleSH(N);
                half ambLum = clamp(dot(ambientSH, half3(0.2126, 0.7152, 0.0722)), 0.82, 1.0);
                shaded *= lerp(1.0, ambLum, 0.20);

                // 頭髮 / 武器賽璐珞高光 (柔和不過曝)
                if (_SpecStrength > 0.001)
                {
                    float3 H = normalize(L + V);
                    half ndoth = saturate(dot(N, H));
                    half specRaw = pow(ndoth, _SpecPower);
                    half specMask = _SurfaceRole > 3.5
                        ? smoothstep(0.45, 0.55, specRaw)
                        : smoothstep(0.28, 0.52, specRaw) * (0.45 + 0.55 * celLit);
                    shaded += _SpecColor.rgb * (specMask * _SpecStrength * (0.35 + 0.65 * lum));
                }

                // 柔和暖白邊緣光：對原本就很亮的白色衣服自動衰減，避免白衣邊緣過曝死白！
                if (_RimStrength > 0.001)
                {
                    half fresnel = pow(saturate(1.0 - saturate(dot(N, V))), _RimPower);
                    half rimStep = smoothstep(0.24, 0.64, fresnel) * (0.35 + 0.65 * saturate(ndotl * 0.5 + 0.5));
                    half whiteGuard = lerp(1.0, 0.25, smoothstep(0.62, 0.94, lum));
                    shaded += _RimColor.rgb * (rimStep * _RimStrength * whiteGuard);
                }

                // 絲滑高光柔壓 (Soft Shoulder)：壓制 >0.94 的過曝溢出，讓白衣清澈純白且保有折痕層次、絕不灰暗也不死白！
                half3 excess = max(half3(0.0, 0.0, 0.0), shaded - 0.94);
                shaded = min(shaded, half3(0.94, 0.94, 0.94)) + excess / (1.0 + excess * 3.0);

                // 套用 _BaseColor (正常為白色；SelectableCharacter 上鎖角色時以暗色壓暗剪影!)
                half3 finalCol = shaded * _BaseColor.rgb;
                finalCol = MixFog(finalCol, input.fogCoord);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 2: BA Colored Inverted-Hull Anime Outline (跟隨貼圖主色的細緻描邊)
        // =====================================================================
        Pass
        {
            Name "AnimeOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex VertOutline
            #pragma fragment FragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _SurfaceRole;
                half _Brightness;
                half _Saturation;
                half _SkinWarmth;
                half _ShadowThreshold;
                half _ShadowFeather;
                half _ShadowStrength;
                half4 _ShadowColor;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half4 _SpecColor;
                half _SpecStrength;
                half _SpecPower;
                float _OutlineWidth;
                half4 _OutlineColor;
                float _MouthTile;
                half4 _MouthSkinColor;
                float _MouthUvSize;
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
                float2 uv : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

            Varyings VertOutline(Attributes input)
            {
                Varyings o;
                if (_OutlineWidth <= 0.00001)
                {
                    o.positionCS = float4(0, 0, 0, 1);
                    o.uv = input.uv;
                    o.fogCoord = 0;
                    return o;
                }

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                // 距離自適應外推：選角近拍 (約 6~8m) 纖細如原版 BA，戰鬥遠俯視 (約 40m) 仍柔和清晰不過粗!
                float camDist = distance(_WorldSpaceCameraPos, posWS);
                float distScale = clamp(camDist * 0.16, 0.75, 4.2);
                posWS += normWS * (_OutlineWidth * distScale);

                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogCoord = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 FragOutline(Varyings input) : SV_Target
            {
                if (_OutlineWidth <= 0.00001) discard;
                half3 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                // 貼圖色乘上柔和暗暖棕紫：皮膚邊呈溫柔暖棕、白衣邊呈淡藍灰、黑髮呈深墨藍!
                half3 outlineCol = baseTex * _OutlineColor.rgb * _BaseColor.rgb;
                outlineCol = MixFog(outlineCol, input.fogCoord);
                return half4(outlineCol, 1.0);
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 3: ShadowCaster (保留戰鬥場景角色投影)
        // =====================================================================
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
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return o;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // =====================================================================
        // PASS 4: DepthOnly
        // =====================================================================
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

            half4 DepthFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
