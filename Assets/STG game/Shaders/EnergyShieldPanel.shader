// 盾兵的能量盾面板：半透明的顏色面 (藍 / 黃由 EnergyShield 用 _Color 設定)，邊框較亮，
// 面上有往上捲動的細橫紋，看起來像能量在流動。兩面都畫 (從背後看也看得到)
Shader "STG/EnergyShieldPanel"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.25, 0.6, 1, 0.55)
        _Border ("Border (邊框寬度，佔面板比例)", Range(0, 0.3)) = 0.06
        _FillAlpha ("Fill Alpha (中間的透明度倍率)", Range(0, 1)) = 0.45
        _LineCount ("Line Count (橫紋數量)", Float) = 14
        _LineSpeed ("Line Speed (橫紋往上捲的速度)", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "EnergyShieldPanel"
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
                half _Border;
                half _FillAlpha;
                float _LineCount;
                float _LineSpeed;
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
                float2 uv = input.uv;
                float edge = min(min(uv.x, 1 - uv.x), min(uv.y, 1 - uv.y));
                half border = 1 - smoothstep(_Border * 0.7, _Border, edge);
                half lines = step(0.75, frac(uv.y * _LineCount - _Time.y * _LineSpeed)) * 0.35;
                half alpha = saturate(border + (_FillAlpha + lines * _FillAlpha) * (1 - border)) * _Color.a;
                half3 color = lerp(_Color.rgb, max(_Color.rgb, 1), border * 0.5);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
