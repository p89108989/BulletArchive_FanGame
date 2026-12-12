// 稜鏡轉場 (UI 全螢幕 Image 用，蔚藍檔案水晶玻璃質感升級版)，兩種模式：
// _Mode 0「碎開」(先壓黑再用)：_Progress 0.5 時瞬間出現藍白頁面 (淺青底 + 白色菱形)，
//   接著頁面裂成帶切面高光的半透明水晶玻璃三角形，邊緣僅留極細冰白折光線 (不再有粗深藍網格線)，由中心往外飛散放大。
// _Mode 1「波浪」：0 ~ 0.5 水晶三角形從左上往右下掃過並漸白蓋滿 (蓋滿時切縫自然淡出，無生硬格線)；
//   0.5 ~ 1 變回通透冰藍水晶玻璃並掃開露出新場景。
Shader "STG/PrismTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Mode ("Mode (0 = 碎開, 1 = 波浪)", Float) = 0
        _CellSize ("Cell Size (三角形邊長，畫面高度的比例)", Float) = 0.246
        _Angle ("Angle (格子傾斜角度)", Float) = -14
        _PageColor ("Page Color (藍白頁面的底色)", Color) = (0.72, 0.94, 1, 1)
        _PageLight ("Page Light (頁面上的白色菱形)", Color) = (1, 1, 1, 1)
        _ColorA ("Triangle Cyan", Color) = (0.58, 0.88, 1, 1)
        _ColorB ("Triangle Light", Color) = (0.90, 0.98, 1, 1)
        _GlowColor ("Glow (亮白塊)", Color) = (1, 1, 1, 1)
        _EdgeColor ("Edge Specular (極細水晶高光邊)", Color) = (0.94, 0.99, 1, 0.40)
        _EdgeWidth ("Edge Width (三角形內的比例)", Range(0, 0.15)) = 0.016
        _FacetContrast ("Facet Light Contrast (玻璃切面明暗層次)", Range(0, 0.4)) = 0.16
        _GlassAlpha ("Glass Alpha (玻璃碎片的不透明度)", Range(0, 1)) = 0.46
        _Spread ("Spread (碎開：由中心往外的延遲)", Range(0, 1)) = 0.48
        _Zoom ("Zoom (碎開：碎片放大的倍數)", Float) = 0.75
        _SweepDir ("Sweep Direction (波浪的方向)", Vector) = (1, -0.5, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 screen : TEXCOORD0;
                fixed4 color : COLOR;
            };

            float _Progress;
            float _Mode;
            float _CellSize;
            float _Angle;
            fixed4 _PageColor;
            fixed4 _PageLight;
            fixed4 _ColorA;
            fixed4 _ColorB;
            fixed4 _GlowColor;
            fixed4 _EdgeColor;
            float _EdgeWidth;
            float _FacetContrast;
            float _GlassAlpha;
            float _Spread;
            float _Zoom;
            float4 _SweepDir;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.vertex);
                o.color = v.color;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // 菱形 (中心 c、半寬 w、半高 h) 的柔和遮罩：1 = 裡面、0 = 外面
            float Diamond(float2 p, float2 c, float w, float h, float softness)
            {
                float d = abs(p.x - c.x) / w + abs(p.y - c.y) / h;
                return 1 - smoothstep(1 - softness, 1 + softness, d);
            }

            // 碎開前的藍白頁面：淺青底 + 中間兩塊白色大菱形 (錯開成 Z 字) + 外圍淡淡的菱形
            fixed3 Page(float2 p)
            {
                float2x2 tilt = float2x2(cos(0.45), -sin(0.45), sin(0.45), cos(0.45));
                float2 r = mul(tilt, p);
                float light = max(Diamond(r, float2(-0.12, 0.02), 0.2, 0.42, 0.02), Diamond(r, float2(0.16, -0.06), 0.2, 0.42, 0.02));
                float haze = max(Diamond(r, float2(-0.55, 0.15), 0.35, 0.7, 0.15), Diamond(r, float2(0.6, -0.2), 0.35, 0.7, 0.15)) * 0.35;
                return lerp(_PageColor.rgb, _PageLight.rgb, saturate(max(light, haze)));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                bool wave = _Mode > 0.5;
                if (_Progress <= 0 || (!wave && _Progress < 0.5)) return fixed4(0, 0, 0, 0);

                float2 uv = i.screen.xy / i.screen.w;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = (uv - 0.5) * float2(aspect, 1);

                // 碎開的時間 (0 ~ 1)
                float s = saturate(_Progress * 2 - 1);
                float crack = smoothstep(0.0, 0.14, s);
                float glass = smoothstep(0.06, 0.28, s);
                float scatter = saturate((s - 0.10) / 0.90);
                float zoom = wave ? 1 : 1 + _Zoom * pow(scatter, 1.5);

                float angle = radians(_Angle);
                float2x2 rotation = float2x2(cos(angle), -sin(angle), sin(angle), cos(angle));
                float2 q = mul(rotation, p) / (_CellSize * zoom);

                // 正三角形格子：斜座標 (x - y/√3, 2y/√3) 的每個單位菱形切成上下兩個三角形
                float2 skew = float2(q.x - q.y * 0.57735, q.y * 1.1547);
                float2 cell = floor(skew);
                float2 f = frac(skew);
                bool upper = f.x + f.y > 1;
                float3 bary = upper ? float3(1 - f.x, 1 - f.y, f.x + f.y - 1) : float3(f.x, f.y, 1 - f.x - f.y);
                float inner = min(bary.x, min(bary.y, bary.z)) * 3;

                float random = Hash(cell * 2 + (upper ? 1 : 0));
                float random2 = Hash(cell * 3.17 + (upper ? 5.3 : 1.7));
                float2 centerSkew = cell + (upper ? float2(0.6667, 0.6667) : float2(0.3333, 0.3333));
                float2 center = float2(centerSkew.x + centerSkew.y * 0.5, centerSkew.y * 0.866) * _CellSize * zoom;
                float reach = 0.5 * aspect + 0.5;

                // 水晶切面光澤：保留鮮明蔚藍檔案天青／冰藍色彩，只在高光面微幅提亮，避免整體偏白
                float facetGrad = (bary.x - bary.y) * (upper ? 0.5 : -0.5);
                float sheen = saturate(0.5 + facetGrad * 0.9 + (random2 - 0.5) * 0.45);
                fixed3 baseTint = random > 0.90 ? _GlowColor.rgb : lerp(_ColorA.rgb, _ColorB.rgb, random);
                fixed3 tint = lerp(baseTint * (1.0 - _FacetContrast * 0.55), _GlowColor.rgb, saturate(sheen * _FacetContrast * 1.15));
                // 依每片隨機透明度做出水晶疊層空氣感
                float glassAlphaLocal = _GlassAlpha * lerp(0.72, 1.18, random2);

                float size;
                fixed3 fill;
                float alpha;
                float edgeStrength;
                if (wave)
                {
                    float a = saturate(dot(center, normalize(_SweepDir.xy)) / (reach * 2) + 0.5);
                    if (_Progress < 0.5)
                    {
                        float c = _Progress * 2;
                        size = saturate((c * 1.6 - a - random * 0.15) / 0.3);
                        float whiten = smoothstep(0.55, 1.0, c);
                        fill = lerp(tint, lerp(_GlowColor.rgb, tint, step(0.35, random) * 0.72), whiten);
                        alpha = lerp(glassAlphaLocal, 1.0, whiten);
                        // 蓋滿時把折光細線淡掉，呈現乾淨無格線的藍白水晶頁面
                        edgeStrength = 1.0 - whiten * 0.85;
                    }
                    else
                    {
                        float r = _Progress * 2 - 1;
                        size = 1.0 - saturate((r * 1.6 - a - random * 0.15) / 0.3);
                        float clear = smoothstep(0.0, 0.32, r);
                        fill = lerp(lerp(_GlowColor.rgb, tint, step(0.35, random) * 0.72), tint, clear);
                        alpha = lerp(1.0, glassAlphaLocal, clear);
                        edgeStrength = clear * 0.85;
                    }
                }
                else
                {
                    float delay = saturate(length(center) / reach) * _Spread + random * 0.12;
                    float span = max(0.05, 1.0 - _Spread - 0.12);
                    size = 1.0 - saturate((scatter - delay) / span);
                    fill = lerp(Page(p), tint, crack);
                    alpha = lerp(1.0, glassAlphaLocal, glass);
                    // 只有碎開變成獨立碎片時才浮現極細冰白折射邊，且碎片越分散越柔和
                    edgeStrength = crack * smoothstep(0.0, 0.25, size);
                }

                float threshold = 1.0 - size;
                if (size <= 0.001) return fixed4(0, 0, 0, 0);

                // 螢幕空間反鋸齒裁切：相鄰碎片緊貼 (threshold ≈ 0) 時完全密合不露 1px 底色縫，分離縮小後才啟用平滑抗鋸齒
                float aa = max(fwidth(inner) * 1.15, 0.003);
                float edgeAA = smoothstep(threshold - aa, threshold + aa, inner);
                float triMask = lerp(1.0, edgeAA, smoothstep(0.0, 0.015, threshold));
                if (triMask <= 0.001) return fixed4(0, 0, 0, 0);

                // 極細冰白玻璃折射高光邊 (取代原本厚重不透明的深藍格線)
                if (_EdgeWidth > 0.0005)
                {
                    float edgeMask = (1.0 - smoothstep(threshold + _EdgeWidth * 0.35, threshold + _EdgeWidth + aa, inner)) * edgeStrength * _EdgeColor.a;
                    fill = lerp(fill, _EdgeColor.rgb, edgeMask);
                    alpha = saturate(alpha + edgeMask * 0.22);
                }

                return fixed4(fill, alpha * triMask * i.color.a);
            }
            ENDCG
        }
    }
}
