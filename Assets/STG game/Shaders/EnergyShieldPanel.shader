// 盾兵科技感六邊形組裝能量盾 (STG/EnergyShieldPanel — URP HLSL)：
// - 精密互鎖六邊形蜂巢格 (HexGrid) + 單格微幅閃爍科技光 + 斜向全息掃描波
// - _Assemble (0→1)：由盾心向外逐塊六邊形「組裝成型」，邊緣綻放白熱雷射接縫閃光
// - _HitFlash (0→1)：反彈子彈時整個六邊形陣列向外擴散能量脈衝閃光
// - 保留 _Color 屬性由 EnergyShield.cs 控制藍 / 黃極性
Shader "STG/EnergyShieldPanel"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.18, 0.72, 1, 0.78)
        _Border ("Border (外框寬度)", Range(0, 0.25)) = 0.055
        _FillAlpha ("Fill Alpha (六角格內部透明度)", Range(0, 1)) = 0.36
        _HexScale ("Hex Grid Scale (六角格密度)", Float) = 6.8
        _HexLine ("Hex Line Width (六角接縫寬度)", Range(0.01, 0.25)) = 0.085
        _LineCount ("Scan Band Count", Float) = 3.0
        _LineSpeed ("Scan Speed", Float) = 0.85
        _Assemble ("Assemble Progress (0=未展開, 1=完全組裝)", Range(0, 1)) = 1.0
        _HitFlash ("Hit/Deflect Flash", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "EnergyShieldPanel"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Border;
                half _FillAlpha;
                float _HexScale;
                float _HexLine;
                float _LineCount;
                float _LineSpeed;
                float _Assemble;
                float _HitFlash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // 六邊形距離場：回傳 xy = 格內局部座標, zw = 六角格整數 ID
            float4 HexCoords(float2 uv)
            {
                float2 r = float2(1.0, 1.7320508);
                float2 h = r * 0.5;
                float2 a = fmod(uv, r) - h;
                float2 b = fmod(uv - h, r) - h;
                // 處理負數座標 fmod
                a = uv - r * floor(uv / r) - h;
                b = (uv - h) - r * floor((uv - h) / r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float2 id = uv - gv;
                return float4(gv.x, gv.y, id.x, id.y);
            }

            float HexEdgeDist(float2 p)
            {
                p = abs(p);
                float c = dot(p, normalize(float2(1.0, 1.7320508)));
                return max(c, p.x);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(posWS);
                output.uv = input.uv;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                // 保持長方形面板上六角形正比 (盾寬約 11m、高約 9.2m → 約 1.2:1)
                float2 hexUv = float2(uv.x * 1.22, uv.y) * _HexScale;
                float4 hc = HexCoords(hexUv);
                float2 gv = hc.xy;
                float2 id = hc.zw;

                float cellHash = Hash21(floor(id * 10.0 + 0.5));
                float hexD = HexEdgeDist(gv); // 0 = 格心, 0.5 = 六角邊線

                // 1. 逐塊六邊形「組裝成型」演出 (_Assemble 0 → 1)
                float2 cellUv = float2(id.x / (_HexScale * 1.22), id.y / _HexScale);
                float radial = length((cellUv - 0.5) * float2(1.0, 1.15)); // 0 盾心 → ~0.75 四角
                float cellThreshold = saturate(radial * 1.05 + cellHash * 0.22) * 0.85;
                float assembleProg = saturate((_Assemble - cellThreshold) / 0.16);
                // 尚未組裝到的六邊形完全隱藏
                clip(assembleProg - 0.01);

                // 正在組裝的那一圈格子：由縮小彈開至滿格，並綻放白熱雷射組裝邊光！
                float shrinkScale = lerp(0.55, 1.0, smoothstep(0.0, 0.85, assembleProg));
                float scaledHexD = hexD / max(shrinkScale, 0.01);
                clip(0.505 - scaledHexD);
                float assembleFlash = sin(assembleProg * 3.14159) * step(assembleProg, 0.99);

                // 2. 銳利科技六角蜂巢格接縫線 + 格內微光折射
                float aa = max(fwidth(scaledHexD) * 1.35, 0.010);
                float seam = smoothstep(0.5 - _HexLine - aa, 0.5 - _HexLine + aa, scaledHexD);
                float innerHex = 1.0 - smoothstep(0.32, 0.44, scaledHexD);

                // 單格緩慢呼吸閃爍 + 斜向能量掃描波
                float cellPulse = 0.5 + 0.5 * sin(_Time.y * (1.8 + cellHash * 2.4) + cellHash * 6.2831);
                float scanWave = pow(saturate(sin((uv.y * 1.25 - uv.x * 0.35) * _LineCount * 6.2831 - _Time.y * _LineSpeed * 4.0) * 0.5 + 0.5), 5.0);
                float activeTile = smoothstep(0.55, 0.95, cellPulse) * 0.22 + scanWave * 0.42;

                // 3. 外圍科技裝甲外框 + 四角斜切戰術護角
                float edgeX = min(uv.x, 1.0 - uv.x);
                float edgeY = min(uv.y, 1.0 - uv.y);
                float edge = min(edgeX, edgeY);
                float cornerDist = edgeX + edgeY;
                // 四角微小科技切角 (clip 掉最外極尖角，更有未來護盾感)
                clip(cornerDist - 0.065);
                half border = 1.0 - smoothstep(_Border * 0.55, _Border, edge);
                half cornerBracket = (1.0 - smoothstep(0.065, 0.115, cornerDist)) * 0.85;
                half frameMask = saturate(max(border, cornerBracket));

                // Fresnel 玻璃光澤 + 反彈受擊波紋
                float ndv = abs(dot(normalize(input.normalWS), normalize(input.viewDirWS)));
                float fresnel = pow(1.0 - saturate(ndv), 2.2) * 0.35;
                float deflectRing = _HitFlash * (0.45 + 0.55 * seam);

                // 合成高質感科技能量色
                half3 baseRgb = _Color.rgb;
                half3 hotWhite = lerp(baseRgb * 1.6, half3(1.0, 1.0, 1.0), 0.72);
                half3 col = baseRgb * (0.82 + innerHex * 0.14 + activeTile * 0.55);
                col = lerp(col, hotWhite, saturate(seam * 0.62 + frameMask * 0.68 + assembleFlash * 0.92 + deflectRing * 0.85));
                col += baseRgb * (fresnel + scanWave * 0.25);

                half cellAlpha = _FillAlpha + activeTile * 0.24 + seam * 0.52 + frameMask * 0.62 + assembleFlash * 0.55 + deflectRing * 0.45;
                half alpha = saturate(cellAlpha * _Color.a) * smoothstep(0.0, 0.25, assembleProg);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
