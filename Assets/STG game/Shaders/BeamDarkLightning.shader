// 光束外圍的日系動畫漆黑雷電 (Binah 光炮，純 URP HLSL 硬邊作畫版)：
// 強調「水墨手繪黑雷」：極銳利 fwidth 反鋸齒硬邊漆黑電弧 + 細銳熾紅橘／紫紅賽璐珞鑲邊 + 15fps 抽幀作畫跳動。
// 保留既有材質屬性相容性 (Title_CannonDarkLightning / Battle_CannonDarkLightning 皆可直接使用)。
Shader "STG/BeamDarkLightning"
{
    Properties
    {
        _BoltColor ("Bolt Color (純黑墨筆主色)", Color) = (0.01, 0.003, 0.01, 1.0)
        [HDR] _RimColor ("Rim Color (銳利熾紅橘鑲邊)", Color) = (2.4, 0.35, 0.05, 1.0)
        [HDR] _AccentColor ("Accent Color (銳利紫紅電漿點綴)", Color) = (2.2, 0.15, 2.0, 1.0)
        _BoltCount ("Bolt Count (主電弧條數)", Range(1, 6)) = 3
        _Thickness ("Thickness (主電弧線寬)", Range(0.002, 0.12)) = 0.042
        _RimWidth ("Rim Width (鑲邊寬度倍數)", Range(1, 3)) = 1.48
        _SegmentLength ("Segment Length (鋸齒每段長度，公尺)", Float) = 20
        _Jitter ("Jitter (鋸齒擺動幅度)", Range(0, 0.35)) = 0.13
        _Twist ("Twist (每公尺螺旋圈數)", Float) = 0.0055
        _Speed ("Speed (沿光束流動，公尺/秒)", Float) = 75
        _FlickerRate ("Flicker Rate (每秒抽幀換形次數)", Float) = 15
        _Visible ("Visible (電弧出現機率)", Range(0, 1)) = 0.92
        _SubBoltStrength ("Sub-Branch Strength (分岔細雷強度)", Range(0, 1)) = 0.6
        _DisplaceAmp ("3D Radial Crackling Displace", Range(0, 0.35)) = 0.12
        [Toggle] _UseCustomTime ("Use Custom Time (開始畫面慢動作用)", Float) = 0
        _CustomTime ("Custom Time", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+24" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "BeamDarkLightning"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BoltColor;
                half4 _RimColor;
                half4 _AccentColor;
                float _BoltCount;
                float _Thickness;
                float _RimWidth;
                float _SegmentLength;
                float _Jitter;
                float _Twist;
                float _Speed;
                float _FlickerRate;
                float _Visible;
                half _SubBoltStrength;
                float _DisplaceAmp;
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
                float meters : TEXCOORD1;
            };

            float Hash(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453123);
            }

            float AngleDistance(float a, float b)
            {
                return abs(frac(a - b + 0.5) - 0.5);
            }

            half SharpStroke(float d, float width)
            {
                float aa = max(fwidth(d) * 1.25, 0.0018);
                return 1.0 - smoothstep(max(width - aa, 0.0), width + aa, d);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float time = _UseCustomTime > 0.5 ? _CustomTime : _Time.y;
                float metersPerUnit = length(mul((float3x3)UNITY_MATRIX_M, float3(0.0, 1.0, 0.0)));
                float meters = input.uv.y * 2.0 * metersPerUnit;

                float3 pos = input.positionOS.xyz;
                float flicker = floor(time * _FlickerRate);
                float wave = sin(meters * 0.22 - time * 16.0 + input.uv.x * 12.56637 + flicker * 1.7);
                float radialBump = (wave * 0.5 + 0.5) * _DisplaceAmp * smoothstep(0.0, 0.06, input.uv.y) * smoothstep(1.0, 0.94, input.uv.y);
                float3 radialDir = normalize(float3(pos.x, 0.0, pos.z) + 1e-5);
                pos += radialDir * radialBump;

                output.positionCS = TransformObjectToHClip(pos);
                output.uv = input.uv;
                output.meters = meters;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _UseCustomTime > 0.5 ? _CustomTime : _Time.y;
                float flicker = floor(time * _FlickerRate);
                float steppedTime = flicker / max(_FlickerRate, 1.0);
                float along = input.meters - steppedTime * _Speed;

                float segLen = max(_SegmentLength, 0.5);
                float segment = along / segLen;
                float segIdx = floor(segment);
                float segT = frac(segment);

                float subSeg = (along * 1.75) / segLen;
                float subIdx = floor(subSeg);
                float subT = frac(subSeg);

                half core = 0.0;
                half rim = 0.0;
                half accent = 0.0;

                for (int k = 0; k < 6; k++)
                {
                    if (k >= (int)_BoltCount) break;

                    float seed = k * 19.37 + flicker * 4.13;
                    if (Hash(seed) > _Visible) continue;

                    // 銳利折線主幹 (動畫手繪閃電感)
                    float a0 = (Hash(seed + segIdx * 1.73) - 0.5) * 2.0 * _Jitter;
                    float a1 = (Hash(seed + (segIdx + 1.0) * 1.73) - 0.5) * 2.0 * _Jitter;
                    float jagOffset = lerp(a0, a1, segT);

                    float dirSign = (k % 2 == 0) ? 1.0 : -1.0;
                    float baseAngle = (float)k / max(_BoltCount, 1.0) + Hash(seed + 0.5) * 0.18 + input.meters * _Twist * dirSign;
                    float boltAngle = baseAngle + jagOffset;
                    float d = AngleDistance(input.uv.x, boltAngle);

                    float taperWave = 0.52 + 0.78 * sin(segT * 3.14159) * lerp(0.65, 1.25, Hash(seed + segIdx * 3.17));
                    float thickness = _Thickness * lerp(0.65, 1.25, Hash(seed + 9.1)) * taperWave;

                    half cMain = SharpStroke(d, thickness);
                    half rMain = SharpStroke(d, thickness * _RimWidth);
                    core = max(core, cMain);
                    rim = max(rim, rMain);

                    if (Hash(seed + segIdx * 7.9) > 0.65)
                    {
                        accent = max(accent, rMain * (1.0 - cMain));
                    }

                    // 銳利分岔細雷
                    if (_SubBoltStrength > 0.01 && Hash(seed + subIdx * 2.91) < 0.42)
                    {
                        float branchDir = (Hash(seed + subIdx * 4.3) > 0.5) ? 1.0 : -1.0;
                        float branchEnvelope = sin(subT * 3.14159);
                        float branchOffset = branchDir * (0.02 + 0.11 * subT) * (0.65 + 0.5 * Hash(seed + subIdx * 6.7));
                        float subAngle = boltAngle + branchOffset;
                        float dSub = AngleDistance(input.uv.x, subAngle);
                        float subThick = _Thickness * 0.36 * branchEnvelope * _SubBoltStrength;

                        half cSub = SharpStroke(dSub, subThick) * step(0.0025, subThick);
                        half rSub = SharpStroke(dSub, subThick * _RimWidth) * step(0.0025, subThick);
                        core = max(core, cSub);
                        rim = max(rim, rSub);
                    }
                }

                float ends = smoothstep(0.0, 0.03, input.uv.y) * smoothstep(1.0, 0.97, input.uv.y);
                half3 rimFinal = lerp(_RimColor.rgb, _AccentColor.rgb, saturate(accent));
                half3 finalRgb = lerp(rimFinal, _BoltColor.rgb, core);
                half finalAlpha = saturate(max(core * _BoltColor.a, rim * _RimColor.a)) * ends;

                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
