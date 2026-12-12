// 道具箱場上地板光圈（淡淡綠光）：
// 保留蔚藍檔案風格的清爽戰術感：內層柔霧淡綠底暈 + 俐落細外圈 + 緩慢旋轉的三段式戰術細弧。
// 使用一般半透明混合 (SrcAlpha OneMinusSrcAlpha)，在明亮的白天主場地地板上依然能維持清透柔和的淡綠色而不泛白。
Shader "STG/ItemGroundHalo"
{
    Properties
    {
        [HDR] _Color ("Main Color", Color) = (0.28, 0.96, 0.56, 1)
        [HDR] _CoreColor ("Highlight Color", Color) = (0.82, 1.0, 0.90, 1)
        _Alpha ("Overall Alpha", Range(0, 1)) = 0.42
        _RingRadius ("Main Ring Radius", Range(0.3, 0.95)) = 0.78
        _RingWidth ("Main Ring Width", Range(0.01, 0.15)) = 0.042
        _OuterArcRadius ("Outer Arc Radius", Range(0.5, 0.98)) = 0.90
        _SpinSpeed ("Spin Speed (rad/s)", Float) = 0.55
        _PulseSpeed ("Pulse Speed", Float) = 2.4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ItemGroundHalo"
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
                half4 _CoreColor;
                half _Alpha;
                float _RingRadius;
                float _RingWidth;
                float _OuterArcRadius;
                float _SpinSpeed;
                float _PulseSpeed;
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
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                if (r > 1.0) discard;

                float pulse = 0.88 + 0.12 * sin(_Time.y * _PulseSpeed);
                float angle = atan2(p.y, p.x);

                // 1. 淡淡柔霧內底光暈（保持清透淡雅，不遮擋道具與陰影）
                float softDisk = smoothstep(_RingRadius + 0.05, 0.08, r) * 0.22;
                float rimGlow = exp(-pow((r - _RingRadius) / 0.14, 2.0)) * 0.44;

                // 2. 俐落清爽的細外圈（低藍高綠，在亮藍白甲板上也能清楚辨識）
                float mainRing = smoothstep(_RingWidth, _RingWidth * 0.25, abs(r - _RingRadius));

                // 3. 緩慢旋轉的三段式蔚藍檔案戰術細弧
                float rotAngle = angle + _Time.y * _SpinSpeed;
                float triWave = cos(rotAngle * 3.0);
                float arcMask = smoothstep(0.12, 0.34, triWave);
                float outerArc = smoothstep(0.030, 0.008, abs(r - _OuterArcRadius)) * arcMask * 0.85;

                // 4. 淡淡的微光擴散漣漪（緩緩由內向外淡出）
                float rippleT = frac(_Time.y * 0.48);
                float rippleR = lerp(0.18, _RingRadius, rippleT);
                float ripple = smoothstep(0.060, 0.0, abs(r - rippleR)) * (1.0 - rippleT) * smoothstep(0.0, 0.15, rippleT) * 0.48;

                float edgeFade = smoothstep(1.0, 0.94, r);
                float alphaMask = saturate((softDisk + rimGlow + mainRing * 0.96 + outerArc + ripple) * edgeFade);
                float highlight = saturate(mainRing * 0.35 + outerArc * 0.28 + ripple * 0.30);

                half3 color = lerp(_Color.rgb, _CoreColor.rgb, highlight);
                half finalAlpha = saturate(alphaMask * _Alpha * _Color.a * pulse);
                return half4(color, finalAlpha);
            }
            ENDHLSL
        }
    }
}
