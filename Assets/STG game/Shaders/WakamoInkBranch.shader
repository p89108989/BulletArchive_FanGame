// Wakamo Q 施放「亂れ散る花吹雪」專屬水墨櫻樹枝 Shader (URP HLSL)：
// 還原蔚藍檔案若藻 EX 施放動畫：漆黑水墨樹幹本體 + 俐落暖金米白書法鑲邊 + 枝梢綻放緋紅微光 + 動態由下往上生長與水墨消散！
Shader "STG/WakamoInkBranch"
{
    Properties
    {
        _InkColor ("Pitch Ink Core (漆黑水墨主色)", Color) = (0.04, 0.02, 0.03, 1)
        [HDR] _TrimColor ("Cream-Gold Calligraphy Rim (米白金書法鑲邊)", Color) = (1.35, 1.24, 0.96, 1)
        [HDR] _TipGlow ("Sakura Tip Glow (枝梢粉紅靈光)", Color) = (2.2, 0.52, 0.72, 1)
        _TrimWidth ("Calligraphy Rim Width", Range(0.02, 0.35)) = 0.14
        _Grow ("Growth Progress (0..1)", Range(0, 1)) = 1.0
        _Alpha ("Master Alpha", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+21" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WakamoInkBranch"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                half4 _TrimColor;
                half4 _TipGlow;
                half _TrimWidth;
                float _Grow;
                half _Alpha;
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

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float u = input.uv.x; // 0..1 寬度方向
                float v = input.uv.y; // 0 = 樹根, 1 = 枝梢

                // 由樹根向上快速長出 (_Grow 0 -> 1)
                half growMask = smoothstep(_Grow + 0.03, _Grow - 0.05, v);
                if (growMask <= 0.001) discard;

                float edgeDist = min(u, 1.0 - u);
                // 雙線和風書法金白鑲邊：外黑細線 + 內暖金米白線 + 中心濃黑水墨!
                half outerBorder = smoothstep(0.05, 0.015, edgeDist);
                half goldLine = smoothstep(_TrimWidth + 0.03, _TrimWidth - 0.01, edgeDist) * smoothstep(0.02, 0.06, edgeDist);
                half tipMask = smoothstep(0.68, 0.98, v);

                half3 col = _InkColor.rgb;
                col = lerp(col, _TrimColor.rgb, goldLine * 0.92);
                col = lerp(col, _InkColor.rgb, outerBorder * 0.85);
                col = lerp(col, _TipGlow.rgb, tipMask * 0.48);

                half alpha = growMask * _Alpha;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
