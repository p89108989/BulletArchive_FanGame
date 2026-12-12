// Boss Wakamo 召喚符文 3D 黑紅狐火爆氣專用 Shader (URP HLSL)：
// 還原蔚藍檔案泳裝若藻 4 幀爆氣演出：
// - _Mode = 0: 3D 爆發玻璃衝擊半圓球罩 (BurstDome — 頂端銳利純白反光緣 + 透紅內暈 + 暗紅黑墨氣紋)
// - _Mode = 1: 3D 捲曲向上飛舞的緋紅／濃黑狐火鞭帶 (CrimsonWhips / InkWhips — 隨 _Progress 從根部往尖端噴射再收尾消散!)
// - _Mode = 2: 地面非對稱濃黑水墨潑濺環 (GroundInkSplash — 不規則有機墨跡潑濺＋銳利細鬚，絕非死板旋轉幾何圖!)
// - _Mode = 3: 地面白色半透明氣壓衝擊波 (GroundWindWave — 橫掃地面的柔白風壓環)
Shader "STG/WakamoInkWhip"
{
    Properties
    {
        [HDR] _MainColor ("Main Color", Color) = (2.6, 0.12, 0.28, 1)
        [HDR] _RimColor ("Highlight / Rim Color", Color) = (3.4, 3.2, 3.3, 1)
        _DarkColor ("Ink Shadow Color", Color) = (0.03, 0.008, 0.02, 1)
        _Mode ("0=Dome, 1=3DWhip, 2=InkPool, 3=WindWave", Float) = 1
        _Progress ("Burst Progress (0..1)", Range(0, 1)) = 0.25
        _Alpha ("Master Alpha", Range(0, 1)) = 1.0
        _AnimFps ("Stepped Anime FPS", Float) = 16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+22" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WakamoInkWhip"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _MainColor;
                half4 _RimColor;
                half4 _DarkColor;
                float _Mode;
                float _Progress;
                half _Alpha;
                float _AnimFps;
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
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                v += 0.55 * Noise2D(p);
                v += 0.30 * Noise2D(p * 2.1 + 3.7);
                v += 0.15 * Noise2D(p * 4.3 + 7.1);
                return v;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz;

                // Mode 1 (3D 狐火鞭帶): 隨時間與 uv.y 輕微擺動，呈現流體能量鞭感
                if (_Mode > 0.5 && _Mode < 1.5)
                {
                    float t = floor(_Time.y * _AnimFps) / max(_AnimFps, 1.0);
                    float flutter = sin(input.uv.y * 8.0 - t * 14.0) * 0.18 * input.uv.y;
                    pos += input.normalOS * flutter;
                }

                output.positionWS = TransformObjectToWorld(pos);
                output.normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float t = floor(_Time.y * _AnimFps) / max(_AnimFps, 1.0);

                // --- Mode 0: 3D 爆發玻璃衝擊半圓球罩 (圖 1：中央晶瑩清透露出若藻與四角星芒，僅球殼外緣呈現銳利白紅玻璃反光!) ---
                if (_Mode < 0.5)
                {
                    float3 nWS = normalize(input.normalWS);
                    if (!isFrontFace) nWS = -nWS;
                    float3 vWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                    half ndv = saturate(dot(nWS, vWS));
                    half oneMinus = 1.0 - ndv;

                    // 背面極輕淡 (0.14x)，避免雙層疊加把球罩變成實心白蛋!
                    half sideW = isFrontFace ? 1.0 : 0.14;
                    half rim = pow(oneMinus, 3.0);
                    half sharpRim = smoothstep(0.74, 0.94, oneMinus);
                    // 頂端左側亮白月牙反光弧 (還原圖 1 球罩頂部那條經典白光!)
                    half topArc = smoothstep(0.28, 0.78, nWS.y) * smoothstep(0.62, 0.90, oneMinus);
                    // 球面下方與邊緣帶透紅粉紅光暈
                    half lowerTint = smoothstep(0.55, 0.0, nWS.y) * (0.20 + 0.60 * rim);

                    half3 col = lerp(_MainColor.rgb, _RimColor.rgb, saturate(sharpRim * 0.55 + topArc * 0.95));
                    half alpha = (0.03 + rim * 0.42 + sharpRim * 0.45 + topArc * 0.65 + lowerTint * 0.18) * sideW * _Alpha;
                    return half4(col, clamp(alpha, 0.0, 0.78));
                }

                // --- Mode 1: 3D 捲曲狐火／濃黑鞭帶 (uv.x = 寬 0..1, uv.y = 根部 0 -> 尖端 1) ---
                if (_Mode < 1.5)
                {
                    float u = input.uv.x;
                    float v = input.uv.y;
                    float centerDist = abs(u - 0.5) * 2.0; // 0 = 中軸, 1 = 邊緣

                    // 隨 _Progress (0..1) 鞭帶先高速射出(head)再從根部抽離(tail)，產生極強日系作畫動態!
                    float head = smoothstep(0.0, 0.35, _Progress);
                    float tail = smoothstep(0.32, 1.0, _Progress);
                    float alongMask = smoothstep(head + 0.06, head - 0.10, v) * smoothstep(tail - 0.08, tail + 0.14, v);

                    // 沿鞭帶方向的有機書法飛白變寬變細
                    float wave = Fbm(float2(v * 4.5 - t * 2.5, u * 2.0 + 1.3));
                    float widthProfile = (1.0 - v * 0.72) * (0.65 + 0.45 * wave);
                    half edgeMask = smoothstep(widthProfile, widthProfile - 0.22, centerDist);

                    // 鞭帶收尾處加上日系繪畫感侵蝕缺口
                    half dissolve = smoothstep(tail * 0.85, tail * 0.85 + 0.25, wave + (1.0 - centerDist) * 0.35);

                    half coreLine = smoothstep(0.45, 0.0, centerDist) * (1.0 - v * 0.5);
                    half3 col = lerp(_DarkColor.rgb, _MainColor.rgb, saturate(0.55 + coreLine * 0.65));
                    col = lerp(col, _RimColor.rgb, saturate(coreLine * 0.42 * (1.0 - _Progress)));

                    half alpha = alongMask * edgeMask * dissolve * _Alpha;
                    return half4(col, saturate(alpha));
                }

                // --- Mode 2: 地面非對稱濃黑水墨潑濺環 (圖 1~3 漆黑張狂不規則墨跡，絕非對稱旋轉盤!) ---
                if (_Mode < 2.5)
                {
                    float2 p = input.uv * 2.0 - 1.0;
                    float r = length(p);
                    if (r > 1.0) discard;

                    // 用域扭曲 (Domain Warping) 打造真正有機手繪感的不規則濃黑水墨濺開形狀!
                    float2 dir = p / max(r, 0.001);
                    float2 warp = float2(Fbm(p * 2.4 + float2(1.7, 3.2)), Fbm(p * 2.4 + float2(5.1, 1.4))) - 0.5;
                    float2 wp = p + warp * 0.38;
                    float wr = length(wp);

                    // 非對稱厚薄墨環：靠前側較厚、兩側拉出尖銳墨鬚 (高度還原圖 2 & 圖 3!)
                    float asymThickness = 0.14 + 0.11 * smoothstep(-0.6, 0.7, -p.y + warp.x * 0.8);
                    float ringRadius = 0.64 + (Fbm(dir * 2.2 + float2(2.3, 4.1)) - 0.5) * 0.24;
                    float ringDist = abs(wr - ringRadius);
                    half mainInk = smoothstep(asymThickness, asymThickness * 0.35, ringDist);

                    // 細銳的二次飛濺墨絲與外圍甩出的弧線
                    float fineRingDist = abs(wr - (ringRadius + 0.16 + warp.y * 0.12));
                    half fineInk = smoothstep(0.032, 0.008, fineRingDist) * smoothstep(0.35, 0.65, Fbm(dir * 4.5 + 1.1));

                    // 內側沾染一點深緋紅墨邊
                    half crimsonEdge = smoothstep(asymThickness * 1.45, asymThickness * 0.6, ringDist) * (1.0 - mainInk) * 0.55;

                    // 隨 _Progress 後段逐步斷裂消散
                    float breakNoise = Fbm(wp * 3.8 + float2(0.0, _Progress * 0.8));
                    float dissolveMask = smoothstep(_Progress * 0.88 - 0.15, _Progress * 0.88 + 0.12, breakNoise);

                    half3 col = lerp(_MainColor.rgb, _DarkColor.rgb, saturate(mainInk * 0.96 + fineInk * 0.95));
                    half alpha = saturate(mainInk * 0.96 + fineInk * 0.92 + crimsonEdge * 0.72) * dissolveMask * smoothstep(1.0, 0.88, r) * _Alpha;
                    return half4(col, alpha);
                }

                // --- Mode 3: 地面柔白氣壓衝擊波 (圖 2 & 圖 3 橫掃地磚的白色半透明氣浪環) ---
                {
                    float2 p = input.uv * 2.0 - 1.0;
                    float r = length(p);
                    if (r > 1.0) discard;
                    float2 dir = p / max(r, 0.001);
                    float wisp = Fbm(dir * 4.0 + float2(r * 3.0, 2.1));
                    float band = smoothstep(0.62, 0.84, r) * smoothstep(1.0, 0.88, r);
                    half alpha = band * (0.45 + 0.55 * wisp) * _Alpha * 0.72;
                    return half4(_RimColor.rgb, saturate(alpha));
                }
            }
            ENDHLSL
        }
    }
}
