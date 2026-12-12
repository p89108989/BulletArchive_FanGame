// 特效用的發光圖形，在四邊形上用程式畫形狀，不需要貼圖。
// 用一般的半透明混合而不是加亮：場地地板很亮，加亮會把粉紅、黃色都洗成白色。
// 0 柔光圓、1 星星、2 十字閃光 (火花)、3 圓環、4 加號 (補血)、5 光柱 (橫向中間白、兩側粉)、
// 6 火舌 (槍口火光：從槍口的細尖往前越噴越寬，邊緣帶起伏，槍口那端淡黃、外圍是 _Color 的橘色)。
// 朝向：0 = 照物件本身 (例如平放在地上的圓環)、1 = 完全面向鏡頭、2 = 只繞垂直軸面向鏡頭 (直立的光柱)、
// 3 = 沿物件前方 (forward) 延伸、繞這條軸轉向鏡頭 (槍口火光：底部在物件中心，往開火方向噴出)。
// 每個面片的顏色、透明度、旋轉由 FxSpriteBurst / FxBeamDrop 用 MaterialPropertyBlock 設定
Shader "STG/FxSprite"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha (透明度，腳本控制)", Range(0, 1)) = 1
        _Spin ("Spin (旋轉，弧度，腳本控制)", Float) = 0
        [Enum(Glow,0,Star,1,Spark,2,Ring,3,Cross,4,Beam,5,Flame,6)] _Shape ("Shape", Float) = 0
        [Enum(Object,0,Billboard,1,Axial,2,Forward,3)] _Billboard ("Facing", Float) = 1
        _RingWidth ("Ring Width (圓環粗細，佔半徑比例)", Range(0.01, 1)) = 0.18
        _WhiteCore ("White Core (中心變白的程度)", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FxSprite"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Alpha;
                float _Spin;
                float _Shape;
                float _Billboard;
                half _RingWidth;
                half _WhiteCore;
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
                // 火舌的 _Spin 只拿來讓邊緣起伏每片不同，不旋轉面片
                sincos(_Shape > 5.5 ? 0 : _Spin, s, c);
                float2 local = float2(input.positionOS.x * c - input.positionOS.y * s, input.positionOS.x * s + input.positionOS.y * c);

                float3 positionWS;
                if (_Billboard > 2.5)
                {
                    // 沿物件 forward 延伸 (四邊形的 y 從 -0.5 → 0.5 對應火舌的底 → 尖，底部在物件中心)，繞這條軸轉向鏡頭
                    float3 axis = normalize(float3(UNITY_MATRIX_M[0].z, UNITY_MATRIX_M[1].z, UNITY_MATRIX_M[2].z));
                    float3 toCamera = _WorldSpaceCameraPos - center;
                    float3 right = cross(axis, toCamera);
                    right = dot(right, right) > 1e-6 ? normalize(right) : float3(1, 0, 0);
                    positionWS = center + right * input.positionOS.x * sx + axis * (input.positionOS.y + 0.5) * sy;
                }
                else if (_Billboard > 1.5)
                {
                    float3 toCamera = _WorldSpaceCameraPos - center;
                    toCamera.y = 0;
                    float3 right = normalize(cross(float3(0, 1, 0), normalize(toCamera + float3(0.0001, 0, 0))));
                    positionWS = center + right * input.positionOS.x * sx + float3(0, 1, 0) * input.positionOS.y * sy;
                }
                else if (_Billboard > 0.5)
                {
                    float3 right = UNITY_MATRIX_V[0].xyz;
                    float3 up = UNITY_MATRIX_V[1].xyz;
                    positionWS = center + right * local.x * sx + up * local.y * sy;
                }
                else
                {
                    positionWS = TransformObjectToWorld(float3(local, input.positionOS.z));
                }

                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float r = length(p);
                half a = 0;
                half core = 0;

                if (_Shape < 0.5)
                {
                    a = saturate(1 - r);
                    a *= a;
                    core = a * a;
                }
                else if (_Shape < 1.5)
                {
                    float theta = atan2(p.y, p.x);
                    float spikes = pow(abs(cos(theta * 2.5 + 1.5708)), 3);
                    float edge = lerp(0.42, 0.98, spikes);
                    a = smoothstep(edge, edge - 0.08, r);
                    core = smoothstep(0.45, 0.1, r);
                }
                else if (_Shape < 2.5)
                {
                    float rays = exp(-abs(p.y) * 18) * saturate(1 - abs(p.x)) + exp(-abs(p.x) * 18) * saturate(1 - abs(p.y));
                    float glow = saturate(1 - r * 2.2);
                    a = saturate(rays + glow);
                    core = saturate(glow * 2);
                }
                else if (_Shape < 3.5)
                {
                    float inner = 1 - _RingWidth;
                    a = smoothstep(inner - 0.04, inner + 0.02, r) * smoothstep(1.0, 0.94, r);
                    core = a * 0.3;
                }
                else if (_Shape < 4.5)
                {
                    float2 q = abs(p);
                    float bar = max(step(q.x, 0.28) * step(q.y, 0.82), step(q.y, 0.28) * step(q.x, 0.82));
                    a = bar;
                    core = bar * smoothstep(0.6, 0.0, r);
                }
                else if (_Shape < 5.5)
                {
                    // 保留原本「純白細核 + 飽和彩色外暈」的招牌光柱特色，加入高速下墜動畫光絲、底部接觸光暈與柔和頂端漸隱
                    float t = input.uv.y; // 0 = 底部觸地端, 1 = 頂端高空
                    float ax = abs(p.x);

                    // 輕微高頻能量脈動的核心寬度（俐落的白熱光芯）
                    float pulse = 1.0 + 0.08 * sin(_Time.y * 30.0 + t * 14.0);
                    float coreLine = exp(-pow(p.x / (0.155 * pulse), 2.0));
                    float crispInner = smoothstep(0.26, 0.12, ax) * 0.65;

                    // 俐落的動漫風格中層能量帶 + 柔和外暈
                    float midBand = smoothstep(0.46, 0.20, ax) * 0.56;
                    float glowLine = exp(-pow(p.x / 0.60, 2.0));

                    // 沿光柱高速往下流動的細緻動畫光絲（兩條對稱外側光絲 + 細碎能量流）
                    float lane1 = exp(-pow((ax - 0.34) / 0.055, 2.0));
                    float lane2 = exp(-pow((ax - 0.52) / 0.045, 2.0));
                    float flow1 = saturate(sin(t * 20.0 + _Time.y * 22.0) * 0.5 + 0.5);
                    float flow2 = saturate(sin(t * 34.0 + _Time.y * 34.0 + 1.8) * 0.5 + 0.5);
                    float streaks = (lane1 * pow(flow1, 1.8) * 0.72 + lane2 * pow(flow2, 2.2) * 0.55);

                    // 底部接觸亮點 + 頂端柔和收尾
                    float bottomFlare = exp(-t * 13.0) * exp(-pow(p.x / 0.54, 2.0)) * 0.55;
                    float endFade = smoothstep(0.0, 0.016, t) * smoothstep(1.0, 0.88, t);

                    a = saturate((coreLine + crispInner * 0.45 + midBand * 0.52 + glowLine * 0.58 + streaks + bottomFlare) * endFade);
                    core = saturate((coreLine + crispInner * 0.55 + streaks * 0.65 + bottomFlare * 0.85) * endFade);
                }
                else
                {
                    // 火舌：t = 0 槍口 → 1 前端；從槍口的細尖往前越噴越寬，前端圓鈍淡出，邊緣加一點起伏；淡黃核心在槍口那端
                    float t = (p.y + 1) * 0.5;
                    float s = 1 - t;
                    float width = 0.55 * pow(saturate(1 - s), 0.7) * saturate(s * 5 + 0.35);
                    width *= 1 + 0.18 * sin(t * 17 + _Spin * 3);
                    a = smoothstep(width, width * 0.55, abs(p.x)) * smoothstep(1.0, 0.85, t);
                    core = smoothstep(width * 0.85, 0, abs(p.x)) * saturate(1.15 - t * 1.1);
                }

                // 火舌的中心是淡黃色 (不是純白)，其他形狀的中心變白
                half3 coreColor = _Shape > 5.5 ? half3(1, 0.93, 0.55) : max(_Color.rgb, half3(1, 1, 1));
                half3 color = lerp(_Color.rgb, coreColor, core * _WhiteCore);
                return half4(color, saturate(a * _Alpha * _Color.a));
            }
            ENDHLSL
        }
    }
}
