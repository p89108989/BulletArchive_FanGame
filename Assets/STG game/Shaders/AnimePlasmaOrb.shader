// 氣墊船電漿球與落地節點專用 (STG/AnimePlasmaOrb)：
// 炙熱白粉電漿核心 + 高速捲動赤紅電弧紋理 + 銳利菲涅爾高壓外殼光暈，
// 在明亮藍白戰場與潮汐水面上皆具備極高辨識度與動漫科幻質感。
Shader "STG/AnimePlasmaOrb"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color (核心炙白)", Color) = (2.8, 1.9, 2.0, 1)
        [HDR] _PlasmaColor ("Plasma Color (電漿深紅)", Color) = (2.4, 0.16, 0.22, 1)
        [HDR] _RimColor ("Rim Color (外緣電光紅)", Color) = (3.0, 0.35, 0.42, 1)
        _PulseSpeed ("Pulse Speed (脈動速度)", Float) = 6.5
        _ArcSpeed ("Arc Scroll Speed (電紋捲動)", Float) = 3.8
        _Alpha ("Opacity (透明度)", Range(0, 1)) = 0.95
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+14" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimePlasmaOrb"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _PlasmaColor;
                half4 _RimColor;
                float _PulseSpeed;
                float _ArcSpeed;
                half _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float3 posOS : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float t = _Time.y;
                // 表面微弱高壓電漿膨脹跳動
                float wobble = sin(input.positionOS.y * 9.0 + t * _PulseSpeed) * cos(input.positionOS.x * 8.0 - t * _PulseSpeed * 0.8);
                float3 pos = input.positionOS.xyz * (1.0 + wobble * 0.045);
                float3 ws = TransformObjectToWorld(pos);
                output.positionCS = TransformWorldToHClip(ws);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(ws);
                output.posOS = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);
                float ndv = saturate(dot(N, V));

                // 球面捲動電漿條紋與閃電裂紋
                float3 p = normalize(input.posOS);
                float wave1 = sin(p.x * 11.0 + p.y * 7.0 + t * _ArcSpeed) * cos(p.z * 9.0 - t * _ArcSpeed * 1.3);
                float wave2 = sin(p.y * 15.0 - p.z * 12.0 - t * _ArcSpeed * 1.7) * sin(p.x * 10.0 + t * _ArcSpeed * 0.9);
                float arcCrack = 1.0 - abs(wave1 + wave2 * 0.65);
                float arcBolt = smoothstep(0.76, 0.96, arcCrack);

                // 核心白熾亮心 + 飽和高壓赤紅外殼 + 銳利電光描邊
                float coreMask = smoothstep(0.42, 0.90, ndv);
                float rim = pow(1.0 - ndv, 2.2);
                float outerEdge = smoothstep(0.45, 0.85, rim);

                float pulse = 0.90 + 0.14 * sin(t * _PulseSpeed);
                half3 col = lerp(_PlasmaColor.rgb, _CoreColor.rgb, saturate(coreMask * 0.78 + arcBolt * 0.85));
                col = lerp(col, _RimColor.rgb * 1.25, outerEdge * 0.85);
                col *= pulse;

                half alpha = saturate(_Alpha * (0.76 + rim * 0.24 + arcBolt * 0.2));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
