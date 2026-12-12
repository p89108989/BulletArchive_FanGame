// 日系動畫賽璐珞光球 / 衝擊波環 / 尖刺爆炎 / 漆黑彎月弧 Shader (URP HLSL)：
// _ShapeMode = 0: 硬邊賽璐珞能量球 / 過曝雙眼 / Toki 鋸齒能量罩 (3 段硬切色塊 + 抽幀鋸齒外焰)
// _ShapeMode = 1: 銳利鋼彈雙重衝擊環 / 動畫星芒 / 尖刺爆炎皇冠 (_SpikyCrown > 0 變成漫畫尖刺爆裂!)
// _ShapeMode = 2: Binah 銳利水墨漆黑彎月弧 / 暗黑尖刺環 (硬邊純黑墨筆 + 銳利熾紅/紫紅邊)
Shader "STG/AnimeOrbFlare"
{
    Properties
    {
        _ShapeMode ("Shape Mode (0=CelOrb, 1=AnimeRing/Crown, 2=InkDarkCrescent)", Float) = 0
        [HDR] _CoreColor ("Core Color", Color) = (2.8, 2.8, 3.2, 1)
        [HDR] _RimColor ("Rim / Band Color", Color) = (0.12, 1.85, 3.0, 1)
        [HDR] _AccentColor ("Accent Color (Pink / Violet / Gold)", Color) = (2.4, 0.10, 1.8, 1)
        _CoreRadius ("Core Radius / Ring Radius", Range(0.05, 0.95)) = 0.56
        _RingWidth ("Ring Width (Mode 1 & 2)", Range(0.01, 0.45)) = 0.08
        _EdgeFade ("Cel Edge Softness", Range(0.005, 0.6)) = 0.03
        _NoiseScale ("Noise Scale", Float) = 6.0
        _NoiseSpeed ("Spin / Flow Speed", Float) = 4.0
        _NoiseStrength ("Jagged Deformation Strength", Range(0, 1)) = 0.35
        _RayCount ("Star Ray / Spike Count", Range(0, 16)) = 8
        _RayStrength ("Star Ray / Spike Strength", Range(0, 2)) = 0.85
        _SpikyCrown ("Spiky Anime Impact Crown (Mode 1)", Range(0, 1)) = 0.0
        _AnimFps ("Stepped Anime FPS (0=Smooth, 15~18=Sakuga)", Range(0, 60)) = 16
        _Alpha ("Alpha", Range(0, 2)) = 1.0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        [Toggle] _ZWrite ("ZWrite", Float) = 0
        [Toggle] _UseCustomTime ("Use Custom Time (Title Slow-Mo)", Float) = 0
        _CustomTime ("Custom Time", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+25" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Cull [_Cull]

        Pass
        {
            Name "AnimeOrbFlare"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ShapeMode;
                half4 _CoreColor;
                half4 _RimColor;
                half4 _AccentColor;
                half _CoreRadius;
                half _RingWidth;
                half _EdgeFade;
                float _NoiseScale;
                float _NoiseSpeed;
                half _NoiseStrength;
                float _RayCount;
                half _RayStrength;
                half _SpikyCrown;
                float _AnimFps;
                half _Alpha;
                float _UseCustomTime;
                float _CustomTime;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half4 color : COLOR;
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

            half CelStep(half edge, half x, half softness)
            {
                half w = max(fwidth(x) * 1.25, softness);
                return smoothstep(edge - w, edge + w, x);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = AnimTime() * _NoiseSpeed;

                if (_ShapeMode < 0.5)
                {
                    // Mode 0: 硬邊賽璐珞能量球 / Toki 鋸齒能量罩 / Perorozilla 動畫過曝眼
                    float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                    half facing = saturate(abs(dot(normalize(input.normalWS), viewDir)));

                    float2 p = input.uv * _NoiseScale;
                    float n = Noise2D(p + float2(t * 0.8, -t * 1.2)) * 0.65 + Noise2D(p * 2.2 - float2(t * 1.5, t * 0.7)) * 0.35;
                    half dynFacing = saturate(facing + (n - 0.45) * _NoiseStrength * (1.0 - facing * 0.4));

                    // 三層硬切賽璐珞球：白熱芯 → 鮮明主色 → 鋸齒電漿外殼
                    half coreMask = CelStep(1.0 - _CoreRadius, dynFacing, max(_EdgeFade, 0.02));
                    half accentMask = CelStep(0.55, n, 0.04) * (1.0 - coreMask);
                    half outerMask = CelStep(0.18, dynFacing, max(_EdgeFade * 1.8, 0.035));

                    half3 col = lerp(_RimColor.rgb, _AccentColor.rgb, accentMask * 0.85);
                    col = lerp(col, _CoreColor.rgb, coreMask);
                    half alpha = saturate(outerMask * _Alpha * input.color.a);
                    return half4(col * input.color.rgb, alpha);
                }
                else if (_ShapeMode < 1.5)
                {
                    // Mode 1: 銳利鋼彈衝擊波環 OR 動畫尖刺爆炎皇冠 (_SpikyCrown > 0)
                    float2 centered = input.uv * 2.0 - 1.0;
                    float r = length(centered);
                    float ang = atan2(centered.y, centered.x);

                    if (_SpikyCrown > 0.5)
                    {
                        // 漫畫尖刺爆裂皇冠 (Binah 前端爆炎 / 炮口星爆：硬邊三色尖刺，絕不霧糊！)
                        float spikeA = pow(abs(cos(ang * _RayCount * 0.5 + t * 0.6)), 3.0);
                        float spikeB = pow(abs(sin(ang * (_RayCount * 0.5 + 2.0) - t * 0.9)), 5.0);
                        float n = Noise2D(float2(ang * 3.0, t * 1.2));
                        float maxR = _CoreRadius + (spikeA * 0.34 + spikeB * 0.24 + (n - 0.5) * 0.14) * _RayStrength;

                        half outerSpike = 1.0 - CelStep(maxR, r, 0.02);
                        half midSpike = 1.0 - CelStep(maxR * 0.74, r, 0.02);
                        half innerSpike = 1.0 - CelStep(maxR * 0.46, r, 0.02);
                        half clipCircle = 1.0 - smoothstep(0.92, 1.0, r);

                        half3 col = lerp(_AccentColor.rgb, _RimColor.rgb, midSpike);
                        col = lerp(col, _CoreColor.rgb, innerSpike);
                        half alpha = saturate(outerSpike * clipCircle * _Alpha * input.color.a);
                        return half4(col * input.color.rgb, alpha);
                    }
                    else
                    {
                        // 鋼彈雙重硬邊賽璐珞衝擊環 (銳利科技光環 + 乾淨角切星芒)
                        float jag = (Noise2D(float2(ang * 3.0 + t, r * _NoiseScale)) - 0.5) * _NoiseStrength * 0.07;
                        float dOuter = abs(r - (_CoreRadius + jag));
                        float dInner = abs(r - (_CoreRadius * 0.76 - jag * 0.5));

                        // 硬邊雙環 (外環粗、內環細，帶輕微科技斷口變化)
                        float arcMod = 0.65 + 0.35 * sin(ang * 3.0 + t * 1.4);
                        half ring1 = 1.0 - CelStep(_RingWidth * arcMod, dOuter, 0.014);
                        half ring2 = 1.0 - CelStep(_RingWidth * 0.42, dInner, 0.012);

                        // 銳利尖星芒線 (僅 _RayCount > 0 時繪製)
                        half rays = 0.0;
                        if (_RayCount > 0.5)
                        {
                            float starVal = pow(abs(cos(ang * _RayCount * 0.5 + t * 0.25)), 18.0);
                            float starReach = 0.92 * saturate(_RayStrength);
                            rays = (1.0 - CelStep(starReach * starVal, r, 0.025)) * step(0.08, starVal);
                        }

                        half coreStar = _RayStrength > 0.1 ? (1.0 - CelStep(0.18 * saturate(_RayStrength), r, 0.025)) : 0.0;
                        half radialClip = 1.0 - smoothstep(0.90, 1.0, r);

                        half mask = saturate(max(max(ring1, ring2 * 0.9), max(rays, coreStar))) * radialClip;
                        // 外環純白青核 + 內環鮮明洋紅/紫電點綴
                        half3 col = lerp(_RimColor.rgb, _CoreColor.rgb, saturate(ring1 * 0.85 + coreStar + rays * 0.8));
                        col = lerp(col, _AccentColor.rgb, saturate(ring2 * (1.0 - ring1)));
                        // 給硬邊環極薄一層外光線，保持銳利不模糊
                        half rimLine = (1.0 - CelStep(_RingWidth * 1.7, dOuter, 0.02)) * (1.0 - ring1) * 0.65 * radialClip;
                        col = lerp(_RimColor.rgb, col, saturate(mask));
                        half alpha = saturate(max(mask, rimLine) * _Alpha * input.color.a);
                        return half4(col * input.color.rgb, alpha);
                    }
                }
                else
                {
                    // Mode 2: Binah 銳利水墨漆黑彎月弧 / 日系暗黑作畫衝擊環 (零霧化純黑筆觸 + 硬邊熾紅/紫電鑲邊)
                    float2 centered = input.uv * 2.0 - 1.0;
                    float r = length(centered);
                    float ang = atan2(centered.y, centered.x);

                    float rotAng = ang + t * 1.25;
                    // 兩道不對稱彎月筆觸 (頭尾極尖、中段飽滿，像手繪刀光黑弧)
                    float arc1 = smoothstep(-0.15, 0.55, sin(rotAng));
                    float arc2 = smoothstep(0.10, 0.78, sin(rotAng * 2.0 - 1.8));
                    float jag = (Noise2D(float2(rotAng * 5.0, t)) - 0.5) * _NoiseStrength * 0.18;

                    float w1 = _RingWidth * (0.04 + 1.15 * arc1);
                    float d1 = abs(r - (_CoreRadius + jag));
                    half core1 = (1.0 - CelStep(w1 * 0.72, d1, 0.012)) * step(0.05, arc1);
                    half rim1 = (1.0 - CelStep(w1 * 1.18, d1, 0.015)) * step(0.05, arc1);

                    float w2 = _RingWidth * 0.78 * (0.04 + 1.05 * arc2);
                    float d2 = abs(r - (_CoreRadius * 0.74 - jag * 0.8));
                    half core2 = (1.0 - CelStep(w2 * 0.70, d2, 0.012)) * step(0.05, arc2);
                    half rim2 = (1.0 - CelStep(w2 * 1.18, d2, 0.015)) * step(0.05, arc2);

                    half clipMask = 1.0 - smoothstep(0.90, 1.0, r);
                    half blackCore = saturate(max(core1, core2)) * clipMask;
                    half fireRim = saturate(max(rim1, rim2)) * clipMask;

                    float accentN = Noise2D(float2(rotAng * 3.5, t * 0.9));
                    half3 rimCol = lerp(_RimColor.rgb, _AccentColor.rgb, CelStep(0.62, accentN, 0.05) * 0.85);

                    half3 col = lerp(rimCol, _CoreColor.rgb, blackCore);
                    half alpha = saturate(max(blackCore, fireRim * 0.92) * _Alpha * input.color.a);
                    return half4(col, alpha);
                }
            }
            ENDHLSL
        }
    }
}
