Shader "Hidden/CRC3D3/FieldTweaks/Clouds"
{
    SubShader
    {
        CGINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"

        // クリップ座標 (xy、遠方面の z、w = 1) から、カメラを原点とするワールドの点への行列。点の向きが視線の向き
        float4x4 _FieldTweaksCloudsClipToWorld;
        // 全画面の三角形のクリップ座標の z。スカイボックスが書いた深度より、わずかに手前
        float _FieldTweaksCloudsClipZ;
        // xyz: 光源へ向かう向き (ワールド、正規化済み)、w: 光の強さ (0〜1)
        float4 _FieldTweaksCloudsLightDir;
        // スカイボックスの雲の色
        float4 _FieldTweaksCloudsCloudColor;
        float4 _FieldTweaksCloudsVisibleTopColor;
        // スカイボックスの地平の色
        float4 _FieldTweaksCloudsEquatorColor;
        // rgb: 光の色、a: 太陽なら 1、月なら 0
        float4 _FieldTweaksCloudsLightColor;
        // 雲の量 (0〜1)
        float _FieldTweaksCloudsCoverage;
        // 雲を流す時間 (秒)
        float _FieldTweaksCloudsTime;
        // 大きなかたまりのノイズ (x と z が水平、y が高さ)。0〜1
        sampler3D _FieldTweaksCloudsShapeTex;
        // もこもこした細部のノイズ。0〜1
        sampler3D _FieldTweaksCloudsDetailTex;
        // ノイズを焼く 3D テクスチャの、いま描いている 1 枚の奥行きの位置 (0〜1)
        float _FieldTweaksCloudsBakeW;

        // 遠方面のクリップ座標の z
        #if defined(UNITY_REVERSED_Z)
        #define FAR_CLIP_Z 0.0
        #else
        #define FAR_CLIP_Z 1.0
        #endif

        // 雲の模様の細かさ。視点から雲の底までの高さを 1 とした座標に掛ける
        #define CLOUD_SCALE 2.2
        // 地面の丸みの半径 (雲の底までの高さを 1 とする)。小さいほど地平の近くで雲が詰まって見える
        #define PLANET_RADIUS 7.0
        // 雲の層の厚み (雲の底までの高さを 1 とする)
        #define SLAB_THICKNESS 0.9
        // 雲の量が 0 と 1 のときの、ノイズのしきい値
        #define THRESHOLD_AT_NO_COVER 1.02
        #define THRESHOLD_AT_FULL_COVER 0.25
        #define TOP_THRESHOLD_RISE 0.30
        #define BASE_THRESHOLD_RISE 0.10
        #define BASE_HEIGHT 0.12
        #define CLUSTER_FREQUENCY 0.3
        #define CLUSTER_HEIGHT 2.5
        #define CLUSTER_STRENGTH 0.6
        #define PUFF_FREQUENCY 2.3
        #define PUFF_STRENGTH 0.36
        #define FRAY_FREQUENCY 7.9
        #define FRAY_STRENGTH 0.13
        #define DETAIL_OFFSET 4.7
        #define DETAIL_REACH ((PUFF_STRENGTH + FRAY_STRENGTH) * 0.5)
        // 高さの向きのノイズを、水平よりこの倍率で細かくする
        #define VERTICAL_NOISE_STRETCH 1.3
        #define NOISE_AXIS_X float2(0.8, 0.6)
        #define NOISE_AXIS_Z float2(-0.6, 0.8)
        #define NOISE_SHEAR float2(0.7, 0.45)
        // 風で模様が流れる速さ (xy: 水平、z: 模様の移り変わり)。1 秒あたりのノイズの座標
        #define WIND float3(0.012, 0.004, 0.01)

        // 3D テクスチャに焼くノイズの繰り返しの周期 (ノイズの座標)
        #define SHAPE_PERIOD_XZ 32.0
        #define SHAPE_PERIOD_Y 8.0
        #define DETAIL_PERIOD 8.0
        // 細部のノイズを焼くときに重ねる数
        #define DETAIL_OCTAVES 3

        #define MARCH_STEPS 24
        #define EMPTY_INSIDENESS -1.0
        #define EMPTY_LIGHT 1.0
        #define SHADE_MIN_INSIDENESS -0.1

        #define LIGHT_SAMPLES 4
        #define LIGHT_REACH 0.24
        #define LIGHT_FRAY 0.7
        #define SCREEN_UP_LIGHT 0.9
        #define LIGHT_MIN_LENGTH 0.2
        #define SHADE_SLOPE 0.3
        #define SHADE_SLOPE_COVER 1.6
        #define SHADE_BIAS 0.01

        #define BRUSH_FREQUENCY 0.9
        #define BRUSH_START 0.02
        #define BRUSH_END 0.22
        #define EDGE_PIXELS 1.5
        #define EDGE_MIN 0.0005
        #define EDGE_MAX 0.06
        #define SOFT_EDGE 0.10
        #define WIDEST_EDGE max(EDGE_MAX, SOFT_EDGE)
        #define TONE_DEEP 0.38
        #define TONE_LIT 0.72
        #define MID_TONE 0.36
        #define TONE_SOFTNESS 0.035
        #define SOFT_TONE 0.22

        #define DAY_WHITEN 0.7
        #define DAY_LIT_SCALE 0.94
        #define SHADOW_SKY_MIX 0.40
        #define SHADOW_TINT float3(0.79, 0.79, 0.82)
        // 影に混ぜる空の色の、地平から真上への位置
        #define SHADOW_SKY_TOP_SHARE 0.6
        #define RIM_STRENGTH 0.3
        #define RIM_POWER 10.0
        // 太陽が低いときに雲の日なたへ足す光の色の割合
        #define LOW_SUN_LIGHT_ADD 0.1
        // 太陽の高さ (向きの y) がこれより上では、太陽が低いときの色づけをしない
        #define LOW_SUN_END 0.35
        #define DUSK_SHADOW_TINT float3(0.56, 0.56, 0.77)
        // 視線の高さ (向きの y) が 0 からこの値までで、雲が現れる
        #define HORIZON_FADE_END 0.07
        // 地平の近くで雲を地平の色へ寄せる強さと、寄せ終える視線の高さ
        #define HORIZON_HAZE 0.75
        #define HORIZON_HAZE_END 0.3

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 clipXY : TEXCOORD0;
        };

        v2f vert(uint id : SV_VertexID)
        {
            v2f o;
            float2 clipXY = float2((id << 1) & 2, id & 2) * 2.0 - 1.0;
            o.pos = float4(clipXY, _FieldTweaksCloudsClipZ, 1.0);
            // 画素の座標から uv を作り直す形は採らない。描画先が上下反転しているかで Y の向きを手で合わせることになる
            o.clipXY = clipXY;
            return o;
        }

        float3 ViewDir(v2f i)
        {
            float4 p = mul(_FieldTweaksCloudsClipToWorld, float4(i.clipXY, FAR_CLIP_Z, 1.0));
            return normalize(p.xyz / p.w);
        }

        float Hash13(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.zyx + 31.32);
            return frac((p.x + p.y) * p.z);
        }

        // 格子を per で折り返す、継ぎ目のないノイズ。p は 0 以上
        float Noise3P(float3 p, float3 per)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = lerp(Hash13(fmod(i, per)), Hash13(fmod(i + float3(1, 0, 0), per)), f.x);
            float b = lerp(Hash13(fmod(i + float3(0, 1, 0), per)), Hash13(fmod(i + float3(1, 1, 0), per)), f.x);
            float c = lerp(Hash13(fmod(i + float3(0, 0, 1), per)), Hash13(fmod(i + float3(1, 0, 1), per)), f.x);
            float d = lerp(Hash13(fmod(i + float3(0, 1, 1), per)), Hash13(fmod(i + float3(1, 1, 1), per)), f.x);
            return lerp(lerp(a, b, f.y), lerp(c, d, f.y), f.z);
        }

        float3 Hash33(float3 p)
        {
            return float3(Hash13(p), Hash13(p + 57.31), Hash13(p + 113.7));
        }

        float Worley3P(float3 p, float per)
        {
            float3 cell = floor(p);
            float3 f = p - cell;
            float nearest = 1.0;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        float3 o = float3(x, y, z);
                        float3 d = o + Hash33(fmod(cell + o + per, per)) - f;
                        nearest = min(nearest, dot(d, d));
                    }
            return sqrt(nearest);
        }

        // 視点から、高さ h (雲の底の高さを 1 とする) の球殻までの距離
        float ShellT(float y, float h)
        {
            float R = PLANET_RADIUS;
            return -R * y + sqrt(R * R * y * y + 2.0 * R * h + h * h);
        }

        float SunStrength()
        {
            return _FieldTweaksCloudsLightDir.w * _FieldTweaksCloudsLightColor.a;
        }

        // 太陽が低いときだけ 1 へ寄る。月のときは 0
        float LowSun()
        {
            return (1.0 - smoothstep(0.0, LOW_SUN_END, _FieldTweaksCloudsLightDir.y)) * SunStrength();
        }

        float3 LitColor()
        {
            float3 cloud = _FieldTweaksCloudsCloudColor.rgb;
            float lowSun = LowSun();
            float day = (1.0 - lowSun) * SunStrength();
            cloud = lerp(cloud, max(cloud.r, max(cloud.g, cloud.b)), DAY_WHITEN * day) * lerp(1.0, DAY_LIT_SCALE, day);
            return cloud + _FieldTweaksCloudsLightColor.rgb * (LOW_SUN_LIGHT_ADD * lowSun);
        }

        float3 ShadowColor()
        {
            float3 sky = lerp(_FieldTweaksCloudsEquatorColor.rgb, _FieldTweaksCloudsVisibleTopColor.rgb, SHADOW_SKY_TOP_SHARE);
            return lerp(_FieldTweaksCloudsCloudColor.rgb, sky, SHADOW_SKY_MIX) * lerp(SHADOW_TINT, DUSK_SHADOW_TINT, LowSun());
        }

        float HorizonAlpha(float y)
        {
            return smoothstep(0.0, HORIZON_FADE_END, y);
        }

        float3 ApplyHaze(float3 col, float y)
        {
            return lerp(col, _FieldTweaksCloudsEquatorColor.rgb, HORIZON_HAZE * (1.0 - smoothstep(0.0, HORIZON_HAZE_END, y)));
        }

        float ShapeNoise(float3 q)
        {
            return tex3Dlod(_FieldTweaksCloudsShapeTex, float4(q.x / SHAPE_PERIOD_XZ, q.z / SHAPE_PERIOD_XZ, q.y / SHAPE_PERIOD_Y, 0.0)).r;
        }

        float DetailNoise(float3 q, float frequency)
        {
            return tex3Dlod(_FieldTweaksCloudsDetailTex, float4((q * frequency + DETAIL_OFFSET) / DETAIL_PERIOD, 0.0)).r - 0.5;
        }

        float HeightFrac(float3 p)
        {
            float R = PLANET_RADIUS;
            float h = length(p + float3(0.0, R, 0.0)) - R;
            return (h - 1.0) / SLAB_THICKNESS;
        }

        // ノイズの座標。x と z が水平、y が高さ
        float3 NoisePos(float3 p)
        {
            float3 wind = WIND;
            float2 horizontal = float2(dot(p.xz, NOISE_AXIS_X), dot(p.xz, NOISE_AXIS_Z)) * CLOUD_SCALE + wind.xy * _FieldTweaksCloudsTime + p.y * NOISE_SHEAR;
            float vertical = p.y * CLOUD_SCALE * VERTICAL_NOISE_STRETCH + _FieldTweaksCloudsTime * wind.z;
            return float3(horizontal.x, vertical, horizontal.y);
        }

        float ThresholdAtEntry(float3 p)
        {
            float3 q = NoisePos(p);
            float cluster = ShapeNoise(float3(q.x * CLUSTER_FREQUENCY, CLUSTER_HEIGHT, q.z * CLUSTER_FREQUENCY));
            return lerp(THRESHOLD_AT_NO_COVER, THRESHOLD_AT_FULL_COVER, _FieldTweaksCloudsCoverage) + (0.5 - cluster) * CLUSTER_STRENGTH;
        }

        float Insideness(float3 p, float threshold, float fray)
        {
            float hf = HeightFrac(p);
            float3 q = NoisePos(p);
            float top = max(hf, 0.0);
            float base = saturate(1.0 - hf / BASE_HEIGHT);
            float body = ShapeNoise(q) - threshold - TOP_THRESHOLD_RISE * top * top - BASE_THRESHOLD_RISE * base * base;
            if (body < -DETAIL_REACH)
                return body;
            return body + DetailNoise(q, PUFF_FREQUENCY) * PUFF_STRENGTH + DetailNoise(q, FRAY_FREQUENCY) * fray;
        }

        float3 LightDirAcrossView(float3 w)
        {
            float3 L = _FieldTweaksCloudsLightDir.xyz;
            float3 lightAcross = L - w * dot(L, w);
            float3 screenUp = float3(0.0, 1.0, 0.0) - w * w.y;
            float3 across = lightAcross + screenUp * SCREEN_UP_LIGHT;
            return across / max(length(across), LIGHT_MIN_LENGTH);
        }

        float Brightness(float3 p, float3 w, float threshold)
        {
            float3 across = LightDirAcrossView(w);
            float slope = SHADE_SLOPE + SHADE_SLOPE_COVER * _FieldTweaksCloudsCoverage * _FieldTweaksCloudsCoverage;
            float shade = 0.0;
            for (int j = 1; j <= LIGHT_SAMPLES; j++)
            {
                float reach = LIGHT_REACH * j * j / (LIGHT_SAMPLES * LIGHT_SAMPLES);
                shade += saturate(Insideness(p + across * reach, threshold, FRAY_STRENGTH * LIGHT_FRAY) / (reach * slope + SHADE_BIAS));
            }
            return 1.0 - shade / LIGHT_SAMPLES;
        }

        struct CloudSample
        {
            float insideness;
            float light;
            float brush;
        };

        CloudSample MakeSample(float insideness, float light, float brush)
        {
            CloudSample o;
            o.insideness = insideness;
            o.light = light;
            o.brush = brush;
            return o;
        }

        CloudSample March(v2f i)
        {
            float3 w = ViewDir(i);
            // 地平より下でも歩む形は採らない。画面の大半が地面や海の構図で、使わない計算が走る
            [branch]
            if (HorizonAlpha(w.y) <= 0.0)
                return MakeSample(EMPTY_INSIDENESS, EMPTY_LIGHT, 0.0);

            float t0 = ShellT(w.y, 1.0);
            float t1 = ShellT(w.y, 1.0 + SLAB_THICKNESS);
            float dt = (t1 - t0) / MARCH_STEPS;
            float threshold = ThresholdAtEntry(w * t0);

            float peak = EMPTY_INSIDENESS;
            float previous = EMPTY_INSIDENESS;
            float tShade = t0;
            [loop]
            for (int s = 0; s < MARCH_STEPS; s++)
            {
                float t = t0 + dt * s;
                float f = Insideness(w * t, threshold, FRAY_STRENGTH);
                if (peak <= 0.0 && f > peak)
                    tShade = f > 0.0 && s > 0 ? t - dt * f / (f - previous) : t;
                peak = max(peak, f);
                previous = f;
                if (peak > WIDEST_EDGE)
                    break;
            }
            [branch]
            if (peak < SHADE_MIN_INSIDENESS)
                return MakeSample(peak, EMPTY_LIGHT, 0.0);

            float3 p = w * tShade;
            float brush = smoothstep(BRUSH_START, BRUSH_END, DetailNoise(NoisePos(p), BRUSH_FREQUENCY));
            return MakeSample(peak, Brightness(p, w, threshold), brush);
        }

        float ToneStep(float x, float softness)
        {
            float width = max(fwidth(x), softness);
            return smoothstep(-width, width, x);
        }

        float4 Paint(v2f i, CloudSample cloud)
        {
            float3 w = ViewDir(i);
            float hardEdge = clamp(fwidth(cloud.insideness) * EDGE_PIXELS, EDGE_MIN, EDGE_MAX);
            float alpha = smoothstep(0.0, max(hardEdge, SOFT_EDGE * cloud.brush), cloud.insideness) * HorizonAlpha(w.y);

            float softness = lerp(TONE_SOFTNESS, SOFT_TONE, cloud.brush);
            float tone = lerp(ToneStep(cloud.light - TONE_LIT, softness), ToneStep(cloud.light - TONE_DEEP, softness), MID_TONE) * _FieldTweaksCloudsLightDir.w;
            float toward = saturate(dot(w, _FieldTweaksCloudsLightDir.xyz));
            float3 col = lerp(ShadowColor(), LitColor(), tone);
            col += _FieldTweaksCloudsLightColor.rgb * (RIM_STRENGTH * pow(toward, RIM_POWER) * tone);
            col = ApplyHaze(col, w.y);
            return float4(col * alpha, alpha);
        }
        ENDCG

        Pass
        {
            Name "March"
            Cull Off ZWrite Off ZTest Always
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                CloudSample cloud = March(i);
                return float4(cloud.insideness, cloud.light, cloud.brush, 0.0);
            }
            ENDCG
        }

        Pass
        {
            Name "Composite"
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _FieldTweaksCloudsLowTex;
            float4 frag(v2f i) : SV_Target
            {
                #if UNITY_UV_STARTS_AT_TOP
                float2 uv = float2(i.clipXY.x * 0.5 + 0.5, 0.5 - i.clipXY.y * 0.5);
                #else
                float2 uv = i.clipXY * 0.5 + 0.5;
                #endif
                float4 low = tex2D(_FieldTweaksCloudsLowTex, uv);
                return Paint(i, MakeSample(low.x, low.y, low.z));
            }
            ENDCG
        }

        Pass
        {
            Name "BakeShape"
            Cull Off ZWrite Off ZTest Always
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.clipXY * 0.5 + 0.5;
                float3 q = float3(uv.x * SHAPE_PERIOD_XZ, _FieldTweaksCloudsBakeW * SHAPE_PERIOD_Y, uv.y * SHAPE_PERIOD_XZ);
                float3 per = float3(SHAPE_PERIOD_XZ, SHAPE_PERIOD_Y, SHAPE_PERIOD_XZ);
                return Noise3P(q, per) * 0.65 + Noise3P(q * 2.0 + float3(17, 5, 9), per * 2.0) * 0.35;
            }
            ENDCG
        }

        Pass
        {
            Name "BakeDetail"
            Cull Off ZWrite Off ZTest Always
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.clipXY * 0.5 + 0.5;
                float3 d = float3(uv, _FieldTweaksCloudsBakeW) * DETAIL_PERIOD;
                float sum = 0.0, amp = 0.5, norm = 0.0, freq = 1.0;
                for (int k = 0; k < DETAIL_OCTAVES; k++)
                {
                    sum += amp * (1.0 - Worley3P(d * freq, DETAIL_PERIOD * freq));
                    norm += amp;
                    freq *= 2.0;
                    amp *= 0.5;
                }
                return sum / norm;
            }
            ENDCG
        }
    }
}
