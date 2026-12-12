// Arisu 機甲背包與腿部推進器「鋼彈式賽璐珞電漿噴射火焰」Shader (URP HLSL)：
// 參考蔚藍檔案臨戰愛麗絲實機動畫 (00:00~00:34)：
// 噴口處純白青高熱核心 → 電光冰青電漿主體 → 深天藍外緣尾焰，帶 18fps 高速噴射流紋與馬赫激波脈動！
Shader "STG/AnimeThrusterFlame"
{
    Properties
    {
        [HDR] _CoreColor ("White-Hot Core (純白高熱噴心)", Color) = (3.4, 3.8, 4.2, 1)
        [HDR] _MidColor ("Cyan Plasma Body (電光冰青電漿)", Color) = (0.30, 1.85, 3.6, 1)
        [HDR] _EdgeColor ("Deep Sky Outer Edge (天藍尾焰外緣)", Color) = (0.06, 0.68, 2.8, 1)
        _ScrollSpeed ("Jet Flow Speed", Float) = 14.0
        _AnimFps ("Stepped Anime FPS", Range(0, 60)) = 18
        _CoreLength ("Hot Core Length", Range(0.1, 1.0)) = 0.58
        _Alpha ("Alpha", Range(0, 1)) = 0.96
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
        [Toggle] _UseCustomTime ("Use Custom Time (Title Slow-Mo)", Float) = 0
        _CustomTime ("Custom Time", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+25" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeThrusterFlame"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _MidColor;
                half4 _EdgeColor;
                float _ScrollSpeed;
                float _AnimFps;
                half _CoreLength;
                half _Alpha;
                float _UseCustomTime;
                float _CustomTime;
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
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            float AnimTime()
            {
                float t = _UseCustomTime > 0.5 ? _CustomTime : _Time.y;
                return _AnimFps > 0.5 ? floor(t * _AnimFps) / _AnimFps : t;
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
                float t = AnimTime();
                // 噴尾高速微顫抖動 (uv.y=0 噴口根部完全固定不脫離噴嘴！)
                float flutter = sin(t * 42.0 + pos.z * 14.0) * 0.06 * input.uv.y;
                pos.xy *= (1.0 + flutter);
                pos.z *= (1.0 + sin(t * 36.0) * 0.05 * input.uv.y);

                output.positionWS = TransformObjectToWorld(pos);
                output.normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv; // uv.x = 圓周 0..1，uv.y = 0 噴口 → 1 焰尖
                float t = AnimTime() * _ScrollSpeed;

                float3 nWS = normalize(input.normalWS);
                float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half facing = abs(dot(nWS, vWS));

                // 整數圓周週期噪訊 (確保 uv.x=0 與 1 零接縫！)
                float ang = uv.x * 6.2831853;
                float2 cyc = float2(cos(ang), sin(ang));
                float jetNoise = Noise2D(float2(cyc.x * 2.5 + 3.1, uv.y * 5.0 - t)) * 0.6
                               + Noise2D(float2(cyc.y * 3.5 + 7.4, uv.y * 9.0 - t * 1.45)) * 0.4;

                // 馬赫激波節點脈動 (鋼彈推進器特有的明亮等距光節！)
                float machWave = 0.5 + 0.5 * sin(uv.y * 18.85 - t * 2.2);
                half machBoost = smoothstep(0.68, 0.95, machWave) * (1.0 - uv.y) * 0.45;

                // 鋸齒狀焰尖收束 (靠尾端切出躍動火舌尖刺)
                float tipCut = 1.0 - uv.y + (jetNoise - 0.5) * 0.34;
                half tipMask = smoothstep(0.02, 0.24, tipCut);

                // 中心純白高熱芯 → 中段冰青電漿 → 外緣深天藍
                float coreHeat = facing * (1.0 - saturate(uv.y / max(_CoreLength, 0.1))) + machBoost;
                half coreBand = smoothstep(0.36, 0.54, coreHeat);
                half midBand = smoothstep(0.14, 0.34, facing * (1.0 - uv.y * 0.55) + jetNoise * 0.22);

                half3 col = lerp(_EdgeColor.rgb, _MidColor.rgb, midBand);
                col = lerp(col, _CoreColor.rgb, coreBand);

                // 噴口起點微柔化接入噴嘴，尾端銳利收尖
                half rootFade = smoothstep(0.0, 0.06, uv.y);
                half alpha = tipMask * rootFade * saturate(0.45 + facing * 0.65 + machBoost) * _Alpha;
                if (alpha <= 0.01) discard;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
