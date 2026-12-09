// 水滴 / 水泡 (Perorozilla 的水球)：中間微微透光，越靠輪廓越亮、越不透明 (菲涅耳)，再加一塊硬邊高光，
// 看起來像一顆有厚度的水滴。不吃場景光源 (高光方向固定在鏡頭空間)，不管 Boss 從哪個角度丟都一樣好看。
// 半透明：一般混合、不寫深度、透明佇列
Shader "STG/WaterDrop"
{
    Properties
    {
        _Color ("Color (中間的顏色，A = 中間的不透明度)", Color) = (0.35, 0.8, 1, 0.45)
        _RimColor ("Rim Color (輪廓的顏色，A = 輪廓的不透明度)", Color) = (0.8, 0.97, 1, 0.95)
        _RimPower ("Rim Power (越大亮邊越細)", Range(0.5, 8)) = 2.5
        _HighlightColor ("Highlight Color", Color) = (1, 1, 1, 1)
        _HighlightDir ("Highlight Direction (鏡頭空間：x 右、y 上、z 朝鏡頭)", Vector) = (-0.45, 0.55, 0.7, 0)
        _HighlightSize ("Highlight Size (越接近 1 越小)", Range(0.5, 0.999)) = 0.93
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "WaterDrop"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                half _RimPower;
                half4 _HighlightColor;
                float4 _HighlightDir;
                half _HighlightSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(1 - saturate(dot(normal, viewDir)), _RimPower);
                half4 color = lerp(_Color, _RimColor, rim);

                // 高光：法線轉到鏡頭空間，和固定方向夠接近的地方硬切成一塊亮斑 (卡通水滴的反光)
                // 鏡頭空間朝向鏡頭的是 +z
                float3 normalVS = normalize(mul((float3x3)UNITY_MATRIX_V, normal));
                half glint = step(_HighlightSize, dot(normalVS, normalize(_HighlightDir.xyz)));
                color.rgb = lerp(color.rgb, _HighlightColor.rgb, glint * _HighlightColor.a);
                color.a = max(color.a, glint * _HighlightColor.a);
                return color;
            }
            ENDHLSL
        }
    }
}
