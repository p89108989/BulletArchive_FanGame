// 日系動畫賽璐珞「沙浪」Shader (URP HLSL)：
// 套在 Binah 龍車兩側的弧形捲浪網格上 (uv.x = 沿船首往後方 0→1，uv.y = 從沙面根部往上捲到浪尖 0→1)。
// 以 16fps 動畫抽幀呈現翻騰向後奔湧的沙漠波浪：浪尖白金沙沫 → 亮沙中段 → 深赭陰影浪底，帶鋸齒浪花切口與立體波紋起伏。
Shader "STG/AnimeSandWave"
{
    Properties
    {
        _CrestColor ("Crest Foam Color (浪尖日照亮沙)", Color) = (1.0, 0.94, 0.78, 1)
        _MidColor ("Mid Sand Color (沙浪主色)", Color) = (0.87, 0.72, 0.46, 1)
        _ShadowColor ("Shadow Sand Color (浪底深赭陰影)", Color) = (0.56, 0.40, 0.22, 1)
        _ScrollSpeed ("Wave Roll Speed", Float) = 3.8
        _NoiseScale ("Wave Crest Noise Scale", Vector) = (6.0, 2.5, 0, 0)
        _WaveHeight ("Vertex Wave Undulation", Range(0, 1.5)) = 0.45
        _AnimFps ("Stepped Anime FPS", Range(0, 60)) = 16
        _LightInfluence ("Directional Light Influence", Range(0, 1)) = 0.42
        _Alpha ("Alpha", Range(0, 1)) = 0.96
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+15" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "AnimeSandWave"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CrestColor;
                half4 _MidColor;
                half4 _ShadowColor;
                float _ScrollSpeed;
                float4 _NoiseScale;
                float _WaveHeight;
                float _AnimFps;
                half _LightInfluence;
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

            half CelStep(half edge, half x, half soft)
            {
                half w = max(fwidth(x) * 1.25, soft);
                return smoothstep(edge - w, edge + w, x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;
                float t = _Time.y * _ScrollSpeed;
                // 浪峰沿船首向後方翻湧鼓起 (越靠近浪尖 uv.y=1 起伏越明顯)
                float ripple = sin(input.uv.x * 16.0 - t * 5.0) * 0.6 + sin(input.uv.x * 29.0 - t * 8.5) * 0.4;
                pos += input.normalOS * (ripple * _WaveHeight * input.uv.y);
                output.positionCS = TransformObjectToHClip(pos);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = AnimTime() * _ScrollSpeed;
                float2 uv = input.uv;

                // 兩層高速往後奔湧的沙浪紋理
                float n1 = Noise2D(float2(uv.x * _NoiseScale.x - t, uv.y * _NoiseScale.y - t * 0.35));
                float n2 = Noise2D(float2(uv.x * _NoiseScale.x * 2.1 - t * 1.65, uv.y * _NoiseScale.y * 2.0 + 3.1));
                float waveN = n1 * 0.65 + n2 * 0.35;

                // 頭尾收尖 (uv.x=0 船首破浪起點，uv.x=1 後方消散) + 浪尖鋸齒切口
                float lengthEnvelope = smoothstep(0.0, 0.16, uv.x) * smoothstep(1.0, 0.58, uv.x);
                float maxHeight = lengthEnvelope * (0.58 + 0.52 * waveN);
                half silhouette = 1.0 - CelStep(maxHeight, uv.y, 0.025);
                if (silhouette <= 0.01) discard;

                // 三段賽璐珞沙浪分色：浪尖暖金沙沫 → 主沙漠金 → 柔和暖赭浪底
                float relH = uv.y / max(maxHeight, 0.05);
                half foamMask = CelStep(0.62, relH + (waveN - 0.5) * 0.28, 0.03);
                half midMask = CelStep(0.20, relH + (n2 - 0.5) * 0.18, 0.03);

                // 浪中拉出幾道高速流沙高光絲
                half streakMask = CelStep(0.68, n2, 0.04) * midMask;

                half3 col = lerp(_ShadowColor.rgb, _MidColor.rgb, midMask);
                col = lerp(col, _CrestColor.rgb, saturate(max(foamMask, streakMask * 0.72)));

                // 僅微幅沾染日光色溫 (與沙地、沙塵粒子 100% 維持同色系！)
                Light mainLight = GetMainLight();
                half3 lightTint = lerp(half3(1.0, 1.0, 1.0), clamp(mainLight.color, 0.78, 1.15), _LightInfluence);
                col *= lightTint;

                // 貼地根部與鼻尖微柔化進沙漠地面，完全消除黑線與接縫
                half baseBlend = smoothstep(0.0, 0.18, uv.y) * smoothstep(0.0, 0.07, uv.x);
                return half4(col, silhouette * baseBlend * _Alpha);
            }
            ENDHLSL
        }
    }
}
