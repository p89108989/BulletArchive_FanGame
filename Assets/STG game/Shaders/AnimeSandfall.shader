// 日系動畫「引力流沙瀑布 (Sandfall)」Shader (URP HLSL)：
// 掛載在懸空場地四邊開放邊緣的拋物線垂墜網格上 (uv.x = 沿邊緣位置，uv.y = 0 平台頂緣 → 1 向下墜落至深淵)。
// 以 16fps 動畫抽幀呈現細密、連續的重力下瀉流沙絲與沙瀑束 (絕無圓洞起司感)，頂端銜接落日沙面、底端漸散消融。
Shader "STG/AnimeSandfall"
{
    Properties
    {
        _HighlightColor ("Sunset Sand Highlight (落日亮金流沙)", Color) = (1.0, 0.85, 0.58, 1)
        _MidColor ("Main Sunset Sand (主落日橘金沙)", Color) = (0.92, 0.67, 0.40, 1)
        _ShadowColor ("Dusk Sand Shadow (黃昏暖赭影)", Color) = (0.56, 0.34, 0.24, 1)
        _FallSpeed ("Gravity Fall Speed", Float) = 2.8
        _StreamTiling ("Stream Tiling (FineStrands, Vertical)", Vector) = (68.0, 1.5, 0, 0)
        _AnimFps ("Stepped Anime FPS", Range(0, 60)) = 16
        _Alpha ("Alpha", Range(0, 1)) = 0.94
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+4" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "AnimeSandfall"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HighlightColor;
                half4 _MidColor;
                half4 _ShadowColor;
                float _FallSpeed;
                float4 _StreamTiling;
                float _AnimFps;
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
                float2 uv : TEXCOORD0;
            };

            float AnimTime()
            {
                return _AnimFps > 0.5 ? floor(_Time.y * _AnimFps) / _AnimFps : _Time.y;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;
                // 細微風吹飄動，頂端 uv.y=0 固定貼合平台邊緣
                float sway = sin(input.uv.x * 18.0 + _Time.y * 2.6) * 0.35 * input.uv.y * input.uv.y;
                pos += input.normalOS * sway;
                output.positionCS = TransformObjectToHClip(pos);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = AnimTime() * _FallSpeed;

                // 1. 沿邊緣分成數道有機的「溢沙流束」(寬度不均、有主有副，像真實流沙從高低不平的邊緣滑落)
                float cluster = Noise2D(float2(uv.x * 11.0, 0.5)) * 0.65 + Noise2D(float2(uv.x * 23.0 + 3.7, 1.2)) * 0.35;

                // 2. 重力加速拉伸的細密垂直流沙絲 (高頻 X、低頻 Y，呈現絲滑直墜的重力沙流，完全無起司圓洞！)
                float fallY = uv.y * uv.y * 0.65 + uv.y * 0.55;
                float fine1 = Noise2D(float2(uv.x * _StreamTiling.x, fallY * _StreamTiling.y - t));
                float fine2 = Noise2D(float2(uv.x * _StreamTiling.x * 1.85 + 7.3, fallY * _StreamTiling.y * 1.4 - t * 1.35));
                float strands = fine1 * 0.58 + fine2 * 0.42;

                // 3. 頂端連貫流出 (uv.y < 0.12)，中下段依流束強弱分成一束束細絲並受重力拉散漸薄
                float density = saturate(cluster * 0.60 + strands * 0.65);
                float fallCut = lerp(0.18, 0.84, pow(uv.y, 0.78));
                half streamAlpha = smoothstep(fallCut - 0.14, fallCut + 0.10, density);

                // 最頂端 (uv.y < 0.08) 補一層柔和溢沙唇邊，無縫銜接場地沙層
                half lipMask = (1.0 - smoothstep(0.02, 0.14, uv.y)) * smoothstep(0.18, 0.52, cluster + strands * 0.3);
                half bodyMask = max(streamAlpha, lipMask * 0.85);

                half edgeFade = smoothstep(0.0, 0.04, uv.x) * smoothstep(1.0, 0.96, uv.x);
                half bottomFade = smoothstep(1.0, 0.58, uv.y);
                half alpha = bodyMask * edgeFade * bottomFade * _Alpha;
                if (alpha <= 0.01) discard;

                // 三段落日流沙分色：頂端及高速亮沙絲泛落日杏金 → 中段橘金沙 → 下墜暗部融入黃昏暖赭
                half hiMask = smoothstep(0.58, 0.76, strands - uv.y * 0.22);
                half midMask = smoothstep(0.28, 0.52, density - uv.y * 0.28);
                half3 col = lerp(_ShadowColor.rgb, _MidColor.rgb, midMask);
                col = lerp(col, _HighlightColor.rgb, hiMask);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
