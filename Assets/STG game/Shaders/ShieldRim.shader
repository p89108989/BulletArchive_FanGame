// 護盾外皮：貼在角色身上的一層發光外殼 (複製角色的蒙皮網格，頂點沿法線往外推一點)。
// 正對鏡頭的地方幾乎透明，越靠近輪廓越不透明 (菲涅耳)，看起來像一圈貼在角色外的光框；亮度會微微脈動。
// 用一般的半透明混合而不是加亮：場地地板很亮，加亮的顏色 (尤其是深藍) 會被洗掉看不出來
Shader "STG/ShieldRim"
{
    Properties
    {
        _Color ("Color (外框顏色)", Color) = (0.05, 0.3, 0.95, 1)
        _RimPower ("Rim Power (越大光邊越細)", Range(0.5, 8)) = 2.5
        _Intensity ("Intensity (光邊亮度)", Range(0, 4)) = 1.6
        _BaseAlpha ("Base Alpha (正面也帶一點顏色)", Range(0, 0.5)) = 0.06
        _Inflate ("Inflate (往外推的距離，公尺)", Range(0, 1)) = 0.2
        _PulseSpeed ("Pulse Speed (脈動速度)", Float) = 3
        _PulseAmount ("Pulse Amount (脈動幅度)", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ShieldRim"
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
                half _RimPower;
                half _Intensity;
                half _BaseAlpha;
                float _Inflate;
                float _PulseSpeed;
                half _PulseAmount;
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

            // 外推距離以世界公尺計算：角色縮放 (×10) 不會讓外框變粗
            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + normalWS * _Inflate;
                output.positionWS = positionWS;
                output.normalWS = normalWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = saturate(dot(normalize(input.normalWS), viewDir));
                half rim = pow(1 - facing, _RimPower);
                half pulse = 1 + sin(_Time.y * _PulseSpeed) * _PulseAmount;
                half alpha = saturate(rim * _Intensity * pulse + _BaseAlpha);
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
