// 卡通煙塵 (參考蔚藍檔案的落地煙)：米色、柔和、沒有黑色描邊的蓬鬆煙團，邊緣有起伏 (每團用 _Seed 錯開)；
// 亮部 / 暗部兩段色塊。消散時不是淡出，而是從內部被「吃掉」(_Erode 0 → 1)：
// 洞從偏中間的位置往外擴大、洞的邊緣也有起伏，最後只剩一圈捲曲的細邊再消失。永遠面向鏡頭
Shader "STG/ToonDust"
{
    Properties
    {
        _LightColor ("Light Color (亮部)", Color) = (0.95, 0.89, 0.79, 1)
        _ShadeColor ("Shade Color (暗部)", Color) = (0.80, 0.70, 0.58, 1)
        _Alpha ("Alpha (透明度，腳本控制)", Range(0, 1)) = 1
        _Erode ("Erode (被吃掉的程度，腳本控制)", Range(0, 1)) = 0
        _Seed ("Seed (每團的形狀差異，腳本控制)", Float) = 0
        _Spin ("Spin (旋轉，弧度，腳本控制)", Float) = 0
        _Lumps ("Lumps (邊緣起伏的大小)", Range(0, 0.4)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ToonDust"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _LightColor;
                half4 _ShadeColor;
                half _Alpha;
                half _Erode;
                float _Seed;
                float _Spin;
                half _Lumps;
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
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float sx = length(float3(UNITY_MATRIX_M[0].x, UNITY_MATRIX_M[1].x, UNITY_MATRIX_M[2].x));
                float sy = length(float3(UNITY_MATRIX_M[0].y, UNITY_MATRIX_M[1].y, UNITY_MATRIX_M[2].y));
                float s, c;
                sincos(_Spin, s, c);
                float2 local = float2(input.positionOS.x * c - input.positionOS.y * s, input.positionOS.x * s + input.positionOS.y * c);
                float3 positionWS = center + UNITY_MATRIX_V[0].xyz * local.x * sx + UNITY_MATRIX_V[1].xyz * local.y * sy;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                return output;
            }

            // 邊緣起伏：幾個不同頻率的正弦疊在一起，_Seed 讓每團長得不一樣
            float Wobble(float theta, float seed)
            {
                return sin(theta * 3 + seed * 5.1) * 0.5 + sin(theta * 5 + seed * 2.3) * 0.32 + sin(theta * 8 + seed * 7.7) * 0.18;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float r = length(p);
                float theta = atan2(p.y, p.x);

                float edge = 0.8 + _Lumps * Wobble(theta, _Seed);
                half body = smoothstep(edge, edge - 0.03, r);

                // 洞的中心偏一邊 (被吃成月牙狀)，邊緣也有起伏
                float2 holeCenter = float2(0.18, -0.12) * _Erode;
                float2 q = p - holeCenter;
                float holeTheta = atan2(q.y, q.x);
                float hole = _Erode * 1.05 * (1 + 0.22 * Wobble(holeTheta, _Seed + 3.7));
                half kept = smoothstep(hole - 0.02, hole + 0.02, length(q));

                // 左上亮、右下暗的兩段色塊
                half lit = step(0.0, dot(p, normalize(float2(-0.55, 0.85))) + 0.12);
                half3 color = lerp(_ShadeColor.rgb, _LightColor.rgb, lit);
                return half4(color, body * kept * _Alpha);
            }
            ENDHLSL
        }
    }
}
