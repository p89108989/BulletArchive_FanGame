// 日系動畫科幻「四色球型能量護盾 (藍/黃/綠/紅)」專用 Shader (URP HLSL)：
// 搭配高密度二十面體測地線多面能量球網格 (AnimeShieldSphereMesh)：
// - uv.xy = 三角形重心座標 (barycentric) 用於繪製零極點變形的銳利測地線晶格線！
// - uv2.x = 赤道科技光環標記 (uv2.y = 0 主球體, 1 外環能量圈)
// 採高對比半透明混合 + HDR 能量晶格，無論在亮青場地、落日沙漠或黑夜場景下都能瞬間看清藍／黃／綠／紅四色！
Shader "STG/AnimeShieldSphere"
{
    Properties
    {
        _BaseColor ("Barrier Fill Color (護盾輕透底色)", Color) = (0.18, 0.48, 0.88, 1)
        [HDR] _RimColor ("Rim HDR Glow (外框柔和亮邊色)", Color) = (0.42, 0.88, 1.55, 1)
        [HDR] _GridColor ("Hex/Geodesic Grid HDR (能量細網格色)", Color) = (0.32, 0.72, 1.30, 1)
        _FillAlpha ("Core Fill Opacity (中央透明度)", Range(0, 0.7)) = 0.045
        _RimPower ("Rim Power (外框收束度)", Range(0.8, 5.0)) = 2.75
        _RimAlpha ("Rim Opacity", Range(0, 1)) = 0.56
        _GridWidth ("Geodesic Line Width", Range(0.01, 0.14)) = 0.028
        _GridStrength ("Geodesic Grid Visibility", Range(0, 2)) = 0.46
        _ScanSpeed ("Energy Scan Wave Speed", Float) = 1.6
        _PulseSpeed ("Pulse Speed", Float) = 2.8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeShieldSphere"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half4 _GridColor;
                half _FillAlpha;
                half _RimPower;
                half _RimAlpha;
                half _GridWidth;
                half _GridStrength;
                float _ScanSpeed;
                float _PulseSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 bary : TEXCOORD3;
                float2 ringInfo : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;
                // 輕微呼吸脈動 (外環微旋感)
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * 0.012;
                pos *= pulse;
                output.positionOS = pos;
                output.positionWS = TransformObjectToWorld(pos);
                output.normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.bary = input.uv;
                output.ringInfo = input.uv2;
                return output;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 nWS = normalize(input.normalWS);
                if (!isFrontFace) nWS = -nWS;
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half ndv = saturate(dot(nWS, vWS));
                half oneMinus = 1.0 - ndv;

                // 16fps 動畫抽幀能量掃描波 (沿模型 Y 軸由下往上掃過球面)
                float animT = floor(_Time.y * 16.0) / 16.0;
                float normY = saturate(input.positionOS.y + 0.5);
                float scanPhase = frac(normY * 1.4 - animT * _ScanSpeed);
                half scanBand = smoothstep(0.0, 0.14, scanPhase) * smoothstep(0.38, 0.14, scanPhase);

                // 外掛科幻赤道光環 (ringInfo.y > 0.5)：日間亮場地依然清晰醒目的屬性指示圈！
                if (input.ringInfo.y > 0.5)
                {
                    float dash = sin(input.ringInfo.x * 37.699 + animT * 4.0);
                    half dashMask = smoothstep(-0.25, 0.25, dash);
                    half3 darkAccent = _BaseColor.rgb * 0.42;
                    half3 ringCol = lerp(darkAccent, lerp(_GridColor.rgb, _RimColor.rgb, 0.50), 0.55 + 0.45 * dashMask);
                    half ringAlpha = (0.58 + 0.30 * dashMask) * saturate(_RimAlpha + 0.15);
                    return half4(ringCol, clamp(ringAlpha, 0.0, 0.88));
                }

                // 細緻測地線三角晶格線 (抗鋸齒細線，中央透明、中段至外緣清晰辨色)
                float b1 = input.bary.x;
                float b2 = input.bary.y;
                float b3 = 1.0 - b1 - b2;
                float minEdge = min(b1, min(b2, b3));
                float aa = max(fwidth(minEdge) * 1.4, 0.008);
                half gridLine = 1.0 - smoothstep(_GridWidth - aa, _GridWidth + aa, minEdge);

                // 輕微晶格切面微光 (提供科幻能量感不遮擋內部敵人)
                float cellId = floor(input.positionOS.x * 7.0) * 13.7 + floor(input.positionOS.y * 7.0) * 29.3 + floor(input.positionOS.z * 7.0) * 41.1;
                float cellPulse = 0.5 + 0.5 * sin(cellId + animT * 3.5);
                half facetGleam = smoothstep(0.80, 0.98, cellPulse) * 0.11;

                // 日間高對比菲涅耳輪廓：中央清澈見底、內層高飽和發光環、最外緣深色賽璐珞描邊(在亮青白天也能一眼辨色!)
                half rimSoft = pow(oneMinus, _RimPower);
                half rimCrisp = smoothstep(0.62, 0.90, oneMinus);
                half outerCelContour = smoothstep(0.82, 0.96, oneMinus);

                // 背面內壁維持柔淡 (0.34x)，避免遮住小雞本體同時增加立體感
                half sideWeight = isFrontFace ? 1.0 : 0.34;

                half gridVis = gridLine * _GridStrength * (0.26 + 0.74 * rimSoft + 0.50 * scanBand);
                half3 deepEdgeCol = _BaseColor.rgb * 0.45;
                half3 col = _BaseColor.rgb;
                col = lerp(col, _GridColor.rgb, saturate(gridVis + scanBand * 0.32 + facetGleam));
                col = lerp(col, _RimColor.rgb, saturate(rimSoft * 0.62 + rimCrisp * 0.78));
                // 最外圈深色飽和賽璐珞輪廓線，徹底解決亮青/白色白天背景護盾發淡看不清的問題！
                col = lerp(col, deepEdgeCol, outerCelContour * 0.68);

                half alpha = _FillAlpha + rimSoft * _RimAlpha + rimCrisp * 0.34 + outerCelContour * 0.40 + gridVis * 0.48 + scanBand * 0.11 + facetGleam * 0.14;
                alpha = clamp(alpha * sideWeight, 0.0, 0.86);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
