// 氣墊船電漿雷射電網連線專用 (STG/AnimeElectricArc)：
// 雙層高速竄動動漫電弧：中央炙白高壓閃電絲＋飽和高亮赤紅電漿光鞘＋沿線奔流的電流脈衝，
// 採 Alpha 混合兼顧 HDR 光澤與日間明亮地板上的清晰危險辨識度。
Shader "STG/AnimeElectricArc"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color (電弧白熾核心)", Color) = (3.2, 2.4, 2.5, 1)
        [HDR] _OuterColor ("Outer Color (電漿赤紅光鞘)", Color) = (2.4, 0.10, 0.14, 1)
        _ScrollSpeed ("Scroll Speed (電流奔流速度)", Float) = 6.5
        _BoltFrequency ("Bolt Frequency (電弧扭曲頻率)", Float) = 10.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+15" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeElectricArc"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _OuterColor;
                float _ScrollSpeed;
                float _BoltFrequency;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float u = input.uv.x;
                float v = input.uv.y * 2.0 - 1.0; // -1..+1

                // 兩道交錯扭動的動漫閃電絲
                float wobbleA = sin(u * _BoltFrequency - t * _ScrollSpeed * 2.2) * 0.22
                              + sin(u * _BoltFrequency * 2.3 + t * _ScrollSpeed * 3.5) * 0.12;
                float wobbleB = cos(u * _BoltFrequency * 1.4 + t * _ScrollSpeed * 2.8) * 0.28
                              - sin(u * _BoltFrequency * 3.1 - t * _ScrollSpeed * 4.1) * 0.10;

                float dMain = abs(v - wobbleA);
                float dSub = abs(v - wobbleB);

                // 炙白高壓核心電弧 + 細副電弧
                float mainCore = smoothstep(0.24, 0.04, dMain);
                float subCore = smoothstep(0.14, 0.02, dSub) * 0.75;
                float coreMask = saturate(mainCore + subCore);

                // 飽和赤紅外層電漿光鞘 (邊緣乾淨柔順)
                float sheath = smoothstep(0.95, 0.20, abs(v - wobbleA * 0.45));

                // 沿著電線奔流的高壓能量節點脈衝
                float surge = 0.85 + 0.35 * sin(u * 14.0 - t * _ScrollSpeed * 2.6);
                float flicker = 0.90 + 0.12 * sin(t * 42.0 + u * 5.0);

                // 兩端接點微亮
                float endBoost = 1.0 + 0.35 * (smoothstep(0.12, 0.0, u) + smoothstep(0.88, 1.0, u));

                half3 col = lerp(_OuterColor.rgb, _CoreColor.rgb, coreMask);
                col *= surge * flicker * endBoost;

                half alpha = saturate(max(sheath * 0.88, coreMask)) * input.color.a;
                clip(alpha - 0.01);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
