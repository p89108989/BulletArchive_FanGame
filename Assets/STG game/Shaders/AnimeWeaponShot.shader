// 玩家四把武器專屬「火光細線／光束彈」Shader (URP HLSL)：
// 完整相容 PlayerShotVolley 的 LineRenderer (uv.x = 0 尾端 -> 1 彈頭, uv.y = 0..1 寬度, vertex color = 藍/黃/綠極性色與尾淡 Alpha)！
// _WeaponStyle 對應四位角色武器個性：
// - 0 (Rio 手槍 HG)：纖細銳利電光針尖＋俐落高科技點脈曳光
// - 1 (Toki 突擊步槍 AR)：軍規雙軌電漿曳光＋鋒利菱形彈頭與高能火花尾
// - 2 (Arisu 光束步槍 Beam Rifle)：鋼彈風粗獷硬邊光束彈 (熾白長矛芯＋飽滿極性色外層＋深色賽璐珞輪廓＋脈動激波環!)
// - 3 (Wakamo 貫穿狙擊槍 Sniper)：保留標誌性翡翠綠貫穿主芯，邊緣纏繞暗玉＋緋紅櫻光微閃與妖狐尾絲！
Shader "STG/AnimeWeaponShot"
{
    Properties
    {
        _WeaponStyle ("0=RioHG, 1=TokiAR, 2=ArisuBeamRifle, 3=WakamoSniper", Float) = 0
        _Brightness ("HDR Brightness Boost", Range(0.5, 4.0)) = 1.65
        _CoreTightness ("White Core Width", Range(0.05, 0.8)) = 0.28
        _OutlineStrength ("Dark Cel Edge Contrast", Range(0, 1)) = 0.45
        [HDR] _AccentColor ("Special Accent Color (Wakamo Crimson Edge)", Color) = (2.4, 0.14, 0.36, 1)
        _AnimFps ("Stepped Anime FPS", Float) = 18
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+24" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "AnimeWeaponShot"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _WeaponStyle;
                half _Brightness;
                half _CoreTightness;
                half _OutlineStrength;
                half4 _AccentColor;
                float _AnimFps;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // LineRenderer UV: u = 0 (尾端) -> 1 (彈頭), v = 0..1 (橫向寬度)
                float u = saturate(input.uv.x);
                float cy = abs(input.uv.y * 2.0 - 1.0); // 0 = 中心線, 1 = 兩側邊緣
                float t = floor(_Time.y * _AnimFps) / max(_AnimFps, 1.0);

                // 將輸入極性色拉出高辨識度飽和主色與深色賽璐珞描邊色 (避免在亮青地板洗白!)
                half3 rawCol = input.color.rgb;
                half maxC = max(rawCol.r, max(rawCol.g, rawCol.b));
                half3 vividCol = rawCol / max(maxC, 0.001);
                // 提高飽和度對比 (讓淡藍/淡黃在亮青地上依然鮮明可辨!)
                half minC = min(vividCol.r, min(vividCol.g, vividCol.b));
                vividCol = saturate((vividCol - minC * 0.55) / max(1.0 - minC * 0.55, 0.25));
                half3 darkEdgeCol = vividCol * 0.24;
                half3 hotWhite = lerp(half3(1.0, 1.0, 1.0), vividCol, 0.14) * (_Brightness * 1.45);
                half3 bodyHdr = vividCol * _Brightness;

                // =============================================================
                // Style 0: RIO 手槍 (纖細銳利針尖火光細線 + 精密點脈尾跡，零鈍頭方塊!)
                // =============================================================
                if (_WeaponStyle < 0.5)
                {
                    // 前尖後細的俐落流線針尖曳光輪廓 (u=1 處收斂至 0，絕不出現白方塊頭!)
                    float frontPoint = smoothstep(1.0, 0.82, u);
                    float backTaper = smoothstep(0.0, 0.60, u);
                    float widthEnv = 0.80 * frontPoint * (0.14 + 0.86 * backTaper);
                    half body = smoothstep(widthEnv, widthEnv * 0.36, cy);
                    half core = smoothstep(widthEnv * _CoreTightness, widthEnv * 0.05, cy) * smoothstep(0.12, 0.88, u) * frontPoint;
                    // 槍口極速細點脈衝
                    float pulse = 0.84 + 0.16 * sin(u * 26.0 - t * 30.0);
                    half tipFlash = smoothstep(0.74, 0.90, u) * frontPoint * smoothstep(widthEnv * 0.72, 0.0, cy);

                    half3 col = lerp(darkEdgeCol, bodyHdr, smoothstep(widthEnv, widthEnv * 0.58, cy));
                    col = lerp(col, hotWhite, saturate(core * 0.92 + tipFlash * 0.85));

                    half tailFade = smoothstep(0.0, 0.50, u) * smoothstep(1.0, 0.94, u);
                    half alpha = saturate((body * pulse + tipFlash * 0.55) * tailFade);
                    return half4(col, alpha);
                }

                // =============================================================
                // Style 1: TOKI 突擊步槍 (雙軌軍規電漿曳光 + 鋒利菱形彈頭 + 尾段閃爍火花)
                // =============================================================
                if (_WeaponStyle < 1.5)
                {
                    float headShape = smoothstep(1.0, 0.80, u);
                    float tailShape = smoothstep(0.0, 0.42, u);
                    float env = lerp(0.22, 0.92, headShape * tailShape);

                    // 中心熾亮步槍火光主軸 + 兩側緊貼的軍規雙軌電漿細線!
                    half centerBeam = smoothstep(env * 0.62, env * 0.24, cy);
                    half twinRail = smoothstep(0.14, 0.03, abs(cy - env * 0.78)) * smoothstep(0.12, 0.75, u) * headShape;
                    half core = smoothstep(env * 0.30, env * 0.06, cy) * smoothstep(0.22, 0.92, u);
                    // 尾段高速火花斷續感
                    float sparkGap = smoothstep(-0.2, 0.5, sin(u * 38.0 - t * 36.0));
                    half tailFlicker = lerp(0.55 + 0.45 * sparkGap, 1.0, smoothstep(0.1, 0.65, u));

                    half3 col = lerp(darkEdgeCol, bodyHdr, saturate(centerBeam * 0.85 + twinRail));
                    col = lerp(col, hotWhite, saturate(core * 0.95 + twinRail * 0.45));

                    half alpha = saturate((centerBeam * 0.95 + twinRail * 0.80) * tailShape * tailFlicker * smoothstep(1.0, 0.95, u));
                    return half4(col, alpha);
                }

                // =============================================================
                // Style 2: ARISU 鋼彈光束步槍 (銳利流線鋼彈光束矛彈 + 熾白長矛芯 + 後掠激波電漿弧!)
                // =============================================================
                if (_WeaponStyle < 2.5)
                {
                    // 經典鋼彈光束步槍彈輪廓：尖銳流線高能矛頭 → 飽滿光束身 → 俐落收尖高能尾流
                    float frontCap = pow(saturate(1.0 - pow(saturate((u - 0.72) / 0.28), 2.0)), 0.65);
                    float backTaper = smoothstep(0.0, 0.52, u);
                    float beamW = 0.78 * frontCap * (0.18 + 0.82 * backTaper);

                    // 1) 精緻深色賽璐珞邊緣勾勒 (取代粗黑框，像高精鋼彈劇場版光束!)
                    half outerMask = smoothstep(beamW + 0.04, beamW - 0.03, cy);
                    half borderBand = outerMask * (1.0 - smoothstep(beamW - 0.04, beamW - 0.11, cy));
                    // 2) 飽滿極性色光束主體 (亮藍 / 亮金黃在青色地板依然高對比!)
                    half midBody = smoothstep(beamW - 0.04, beamW - 0.16, cy);
                    // 3) 中心熾白光束長矛芯 (前段較寬、向尾端自然拉細)
                    float coreEnv = beamW * lerp(0.28, 0.54, smoothstep(0.18, 0.86, u));
                    half whiteCore = smoothstep(coreEnv, coreEnv * 0.30, cy) * smoothstep(0.10, 0.82, u) * frontCap;
                    // 4) 後掠箭矢狀電漿激波波紋 (沿彈身後掠，取代平直白橫條!)
                    float sweptU = u + cy * cy * 0.22;
                    float chevron = sin(sweptU * 22.0 - t * 30.0);
                    half machArc = smoothstep(0.72, 0.94, chevron) * midBody * (1.0 - whiteCore) * smoothstep(0.18, 0.85, u);
                    // 兩側緊貼的微光電漿外氣流線
                    half sideHalo = smoothstep(beamW + 0.18, beamW + 0.02, cy) * (1.0 - outerMask) * smoothstep(0.22, 0.88, u) * frontCap;

                    half3 col = lerp(darkEdgeCol, bodyHdr * 1.18, midBody);
                    col = lerp(col, bodyHdr * 1.45, machArc * 0.55);
                    col = lerp(col, hotWhite * 1.06, saturate(whiteCore * 0.96 + machArc * 0.25));
                    col = lerp(col, darkEdgeCol, borderBand * (_OutlineStrength * 0.55));
                    col = lerp(col, bodyHdr * 1.10, sideHalo * 0.75);

                    half alpha = saturate((outerMask + sideHalo * 0.42) * smoothstep(0.0, 0.16, u) * smoothstep(1.0, 0.96, u));
                    return half4(col, alpha);
                }

                // =============================================================
                // Style 3: WAKAMO 貫穿狙擊槍 (纖細極長翡翠綠貫穿狙擊線＋微閃緋紅妖狐氣絲!)
                // =============================================================
                {
                    // 極長修長狙擊貫穿針線輪廓 (纖細銳利、絕不臃腫!)
                    float headNeedle = smoothstep(1.0, 0.84, u);
                    float tailLong = smoothstep(0.0, 0.40, u);
                    float env = 0.76 * headNeedle * (0.14 + 0.86 * tailLong);

                    // 中心極銳利翡翠白貫穿主線
                    half emeraldBody = smoothstep(env * 0.64, env * 0.24, cy);
                    half whiteCore = smoothstep(env * 0.26, env * 0.05, cy) * smoothstep(0.10, 0.92, u) * headNeedle;

                    // 兩側緊貼纏繞的若藻專屬「細膩緋紅妖狐波紋絲」(保留綠色絕對主角地位!)
                    float waveOffset = sin(u * 24.0 - t * 26.0) * 0.12;
                    float ribbonDist = abs(cy - (env * 0.72 + waveOffset));
                    half crimsonSilk = smoothstep(0.11, 0.02, ribbonDist) * smoothstep(0.12, 0.82, u) * headNeedle;
                    half darkJadeEdge = smoothstep(env * 0.84, env * 0.58, cy) * (1.0 - emeraldBody);

                    half3 emeraldHdr = half3(0.12, 2.05, 0.54) * _Brightness * 0.75;
                    half3 darkJade = half3(0.02, 0.30, 0.10);
                    half3 col = lerp(darkJade, emeraldHdr, emeraldBody);
                    col = lerp(col, _AccentColor.rgb, crimsonSilk * 0.85);
                    col = lerp(col, half3(2.4, 3.2, 2.6), whiteCore * 0.95);

                    half alpha = saturate((emeraldBody * 0.96 + darkJadeEdge * 0.65 + crimsonSilk * 0.82) * tailLong * smoothstep(1.0, 0.95, u));
                    return half4(col, alpha);
                }
            }
            ENDHLSL
        }
    }
}
