// 藍檔風格道具落地召喚煙塵 (STG/ToonDust)：
// 輕盈潔淨的多團蓬鬆動漫氣雲，帶高光亮邊、三階明亮奶油薄荷/暖白賽璐璐明暗，
// 消散時由內向外呈柔和月牙渦流侵蝕並綻放微亮細邊，與厚重沙塵/黑灰爆炸煙截然不同。
Shader "STG/ToonDust"
{
    Properties
    {
        _LightColor ("Light Color (高光亮白)", Color) = (1.0, 1.0, 1.0, 1)
        _MidColor ("Mid Color (輕盈主色)", Color) = (0.94, 0.98, 0.96, 1)
        _ShadeColor ("Shade Color (柔和淡影)", Color) = (0.76, 0.86, 0.85, 1)
        _RimColor ("Rim Color (亮邊光暈)", Color) = (0.92, 1.0, 0.96, 1)
        _Color ("Tint Color (粒子染色，腳本控制)", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha (透明度，腳本控制)", Range(0, 1)) = 1
        _Erode ("Erode (被吃掉的程度，腳本控制)", Range(0, 1)) = 0
        _Seed ("Seed (每團的形狀差異，腳本控制)", Float) = 0
        _Spin ("Spin (旋轉，弧度，腳本控制)", Float) = 0
        _Lumps ("Lumps (邊緣起伏的大小)", Range(0, 0.4)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+6" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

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
                half4 _MidColor;
                half4 _ShadeColor;
                half4 _RimColor;
                half4 _Color;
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

            // 6 顆圓潤子氣團組成的蓬鬆動漫雲朵
            float PuffSdf(float2 p, float seed)
            {
                float d = length(p) - 0.54;
                [unroll]
                for (int i = 0; i < 6; i++)
                {
                    float fi = (float)i;
                    float ang = fi * 1.047198 + seed * 1.9 + sin(seed * 3.1 + fi * 2.1) * 0.30;
                    float dist = 0.27 + 0.12 * sin(seed * 2.5 + fi * 3.7);
                    float rad = 0.32 + 0.08 * cos(seed * 4.9 + fi * 1.7);
                    float2 c = float2(cos(ang), sin(ang)) * dist;
                    d = min(d, length(p - c) - rad);
                }
                float theta = atan2(p.y, p.x);
                d -= _Lumps * 0.22 * (sin(theta * 5.0 + seed * 4.3) * 0.6 + sin(theta * 8.0 + seed * 7.1) * 0.4);
                return d;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;

                float sdf = PuffSdf(p, _Seed);
                half body = smoothstep(0.04, -0.055, sdf);

                // 有機月牙渦流侵蝕
                float2 holeCenter = float2(0.18, -0.15) * (0.35 + 0.65 * _Erode);
                float2 q = p - holeCenter;
                float holeTheta = atan2(q.y, q.x);
                float holeWobble = 1.0 + 0.22 * sin(holeTheta * 3.0 + _Seed * 5.9) + 0.14 * sin(holeTheta * 5.0 - _Seed * 3.1);
                float holeR = _Erode * 0.98 * holeWobble;
                float holeDist = length(q) - holeR;
                half kept = smoothstep(-0.045, 0.07, holeDist);

                // 輕盈外緣反光與侵蝕亮緣
                half outerRim = smoothstep(-0.16, 0.0, sdf) * body;
                half erodeRim = smoothstep(0.15, 0.0, abs(holeDist)) * step(0.04, _Erode);

                // 明亮三階賽璐璐明暗
                float2 lightDir = normalize(float2(-0.52, 0.85));
                float ndl = dot(p, lightDir);
                float puffHeight = saturate(-sdf * 1.7);
                float tone = ndl * 0.60 + puffHeight * 0.40;

                half midMask = smoothstep(-0.22, -0.04, tone);
                half hiMask = smoothstep(0.20, 0.36, tone);

                half3 col = lerp(_ShadeColor.rgb, _MidColor.rgb, midMask);
                col = lerp(col, _LightColor.rgb, saturate(hiMask + erodeRim * 0.55));
                col = lerp(col, _RimColor.rgb * 1.12, outerRim * 0.42);
                col *= _Color.rgb;

                // 中心略帶通透感，整體輕盈不厚重
                half airyAlpha = lerp(0.92, 0.80, saturate(puffHeight * 0.45));
                half outAlpha = body * kept * airyAlpha * _Alpha * _Color.a;
                clip(outAlpha - 0.005);
                return half4(col, outAlpha);
            }
            ENDHLSL
        }
    }
}
