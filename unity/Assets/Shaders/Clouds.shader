// 空に雲の層をレイマーチで描く。縦横半分の解像度へ描いてから、空の画素へ重ねる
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
        // スカイボックスの真上の色
        float4 _FieldTweaksCloudsTopColor;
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
        #define CLOUD_SCALE 2.7
        // 地面の丸みの半径 (雲の底までの高さを 1 とする)。小さいほど地平の近くで雲が詰まって見える
        #define PLANET_RADIUS 7.0
        // 雲の層の厚み (雲の底までの高さを 1 とする)
        #define SLAB_THICKNESS 0.55
        // 雲の濃さの、高さに対する立ち上がりの終わりと、上へ向けて薄れ始める・消える高さの割合
        #define PROFILE_RISE 0.12
        #define PROFILE_FALL_START 0.35
        #define PROFILE_FALL_END 1.0
        // 層の上ほどしきい値へ足す量。底を平らに、頭を丸くする
        #define TOP_THRESHOLD_RISE 0.22
        // しきい値を引いた後の濃さに掛ける係数
        #define DENSITY_GAIN 2.2
        // 雲の量が 0 と 1 のときの、ノイズのしきい値
        #define THRESHOLD_AT_NO_COVER 0.78
        #define THRESHOLD_AT_FULL_COVER 0.30
        // かたまりのノイズがしきい値をこれだけ下回る点は、細部を読まずに空とする
        #define SHAPE_SKIP_MARGIN 0.25
        // 細部のノイズを混ぜる割合
        #define DETAIL_WEIGHT 0.4
        // 細部を混ぜるときの、かたまりと細部の比
        #define DETAIL_MIX_SHAPE 0.55
        #define DETAIL_MIX_DETAIL 0.45
        // 細部のノイズを読む座標の拡大とずらし
        #define DETAIL_FREQUENCY 3.1
        #define DETAIL_OFFSET 4.7
        // 高さの向きのノイズを、水平よりこの倍率で細かくする
        #define VERTICAL_NOISE_STRETCH 1.3
        // 風で模様が流れる速さ (xy: 水平、z: 模様の移り変わり)。1 秒あたりのノイズの座標
        #define WIND float3(0.012, 0.004, 0.01)

        // 3D テクスチャに焼くノイズの繰り返しの周期 (ノイズの座標)
        #define SHAPE_PERIOD_XZ 32.0
        #define SHAPE_PERIOD_Y 8.0
        #define DETAIL_PERIOD 8.0
        // 細部のノイズを焼くときに重ねる数
        #define DETAIL_OCTAVES 4

        // レイマーチの歩数
        #define MARCH_STEPS 24
        // 光の向きへ濃さを読む数
        #define LIGHT_SAMPLES 3
        // 光の向きへ濃さを読む間隔 (層の厚みに対する割合)
        #define LIGHT_STEP_RATIO 0.22
        // 雲の消光係数
        #define EXTINCTION 9.0
        // 光が雲の中で吸われる強さ
        #define LIGHT_ABSORB 3.0
        // 透過率がこれを下回ったら歩みを止める
        #define MIN_TRANSMITTANCE 0.02

        // アニメ調の明るさの段の数 (0 で段を付けない)
        #define TOON_BANDS 3.0
        // 段の境目のぼかし
        #define TOON_BAND_SOFTNESS 0.12
        // 雲の底を暗くする強さ
        #define UNDERSIDE_DARKENING 0.2
        // 影の色へ空の色を混ぜる割合と、影の暗さ
        #define SHADOW_SKY_MIX 0.35
        #define SHADOW_DARKNESS 0.95
        // 影に混ぜる空の色の、地平から真上への位置
        #define SHADOW_SKY_TOP_SHARE 0.6
        // 光源を向いたときの縁の光の強さと鋭さ
        #define RIM_STRENGTH 0.6
        #define RIM_POWER 10.0
        // 太陽が低いときに雲の日なたへ足す光の色の割合
        #define LOW_SUN_LIGHT_ADD 0.1
        // 太陽の高さ (向きの y) がこれより上では、太陽が低いときの色づけをしない
        #define LOW_SUN_END 0.35
        // 太陽が低いときの影の色味
        #define DUSK_SHADOW_TINT float3(0.62, 0.62, 0.86)
        // 雲の縁の硬さ。小さいほど縁がくっきりする
        #define EDGE_SOFTNESS 0.3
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

        // 視点から、高さ h (雲の底の高さを 1 とする) の球殻までの距離
        float ShellT(float y, float h)
        {
            float R = PLANET_RADIUS;
            return -R * y + sqrt(R * R * y * y + 2.0 * R * h + h * h);
        }

        float SoftPosterize(float x)
        {
            if (TOON_BANDS < 0.5)
                return x;
            float v = x * TOON_BANDS;
            float i = floor(v);
            float f = v - i;
            return saturate((i + smoothstep(0.5 - TOON_BAND_SOFTNESS, 0.5 + TOON_BAND_SOFTNESS, f)) / TOON_BANDS);
        }

        float Threshold()
        {
            return lerp(THRESHOLD_AT_NO_COVER, THRESHOLD_AT_FULL_COVER, _FieldTweaksCloudsCoverage);
        }

        // 太陽が低いときだけ 1 へ寄る。月のときは 0
        float LowSun()
        {
            return (1.0 - smoothstep(0.0, LOW_SUN_END, _FieldTweaksCloudsLightDir.y)) * _FieldTweaksCloudsLightDir.w * _FieldTweaksCloudsLightColor.a;
        }

        float3 LitColor()
        {
            return _FieldTweaksCloudsCloudColor.rgb + _FieldTweaksCloudsLightColor.rgb * (LOW_SUN_LIGHT_ADD * LowSun());
        }

        float3 ShadowColor()
        {
            float3 sky = lerp(_FieldTweaksCloudsEquatorColor.rgb, _FieldTweaksCloudsTopColor.rgb, SHADOW_SKY_TOP_SHARE);
            return lerp(_FieldTweaksCloudsCloudColor.rgb, sky, SHADOW_SKY_MIX) * SHADOW_DARKNESS * lerp(1.0, DUSK_SHADOW_TINT, LowSun());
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

        float DetailNoise(float3 q)
        {
            return tex3Dlod(_FieldTweaksCloudsDetailTex, float4((q * DETAIL_FREQUENCY + DETAIL_OFFSET) / DETAIL_PERIOD, 0.0)).r;
        }

        // p は視点を原点とし、雲の底の高さを 1 とする座標。層の中の高さの割合 (0〜1) を返す
        float HeightFrac(float3 p)
        {
            float R = PLANET_RADIUS;
            float h = length(p + float3(0.0, R, 0.0)) - R;
            return (h - 1.0) / SLAB_THICKNESS;
        }

        float Profile(float hf)
        {
            return smoothstep(0.0, PROFILE_RISE, hf) * (1.0 - smoothstep(PROFILE_FALL_START, PROFILE_FALL_END, hf));
        }

        // ノイズの座標。x と z が水平、y が高さ
        float3 NoisePos(float3 p)
        {
            float3 wind = WIND;
            float2 horizontal = p.xz * CLOUD_SCALE + wind.xy * _FieldTweaksCloudsTime;
            float vertical = p.y * CLOUD_SCALE * VERTICAL_NOISE_STRETCH + _FieldTweaksCloudsTime * wind.z;
            return float3(horizontal.x, vertical, horizontal.y);
        }

        // 光の向きの遮りを見積もる、細部を読まない濃さ
        float DensityCheap(float3 p)
        {
            float hf = HeightFrac(p);
            if (hf <= 0.0 || hf >= 1.0)
                return 0.0;
            float t = Threshold();
            float shape = ShapeNoise(NoisePos(p));
            return saturate((shape - t - TOP_THRESHOLD_RISE * hf) / (1.0 - t)) * Profile(hf) * DENSITY_GAIN;
        }

        float Density(float3 p)
        {
            float hf = HeightFrac(p);
            if (hf <= 0.0 || hf >= 1.0)
                return 0.0;
            float t = Threshold();
            float3 q = NoisePos(p);
            float shape = ShapeNoise(q);
            if (shape < t - SHAPE_SKIP_MARGIN)
                return 0.0;
            float detail = DetailNoise(q);
            float field = lerp(shape, shape * DETAIL_MIX_SHAPE + detail * DETAIL_MIX_DETAIL, DETAIL_WEIGHT);
            return saturate((field - t - TOP_THRESHOLD_RISE * hf) / (1.0 - t)) * Profile(hf) * DENSITY_GAIN;
        }

        // 画素ごとに歩みの始点をずらす値 (0〜1)
        float Ign(float2 px)
        {
            return frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
        }

        // 乗算済みアルファの雲の色
        float4 March(v2f i)
        {
            float3 w = ViewDir(i);
            float fadeH = HorizonAlpha(w.y);
            // 地平より下でも歩む形は採らない。画面の大半が地面や海の構図で、使わない計算が走る
            [branch]
            if (fadeH <= 0.0)
                return 0.0;

            float t0 = ShellT(w.y, 1.0);
            float t1 = ShellT(w.y, 1.0 + SLAB_THICKNESS);
            float dt = (t1 - t0) / MARCH_STEPS;
            float t = t0 + dt * Ign(i.pos.xy);

            float3 L = _FieldTweaksCloudsLightDir.xyz;
            float lightStep = SLAB_THICKNESS * LIGHT_STEP_RATIO;
            float3 lit = LitColor();
            float3 shadow = ShadowColor();
            float toward = saturate(dot(w, L));

            float trans = 1.0;
            float3 col = 0.0;
            // 歩みを展開させる形は採らない。試作は歩数を実行時の値で回しており、展開すると負荷を測り直すことになる
            [loop]
            for (int s = 0; s < MARCH_STEPS; s++)
            {
                float3 p = w * t;
                float d = Density(p);
                if (d > 0.001)
                {
                    float od = 0.0;
                    for (int j = 0; j < LIGHT_SAMPLES; j++)
                        od += DensityCheap(p + L * (lightStep * (j + 0.6)));
                    float light = exp(-od * lightStep * EXTINCTION * LIGHT_ABSORB * 0.5);
                    float hf = saturate(HeightFrac(p));
                    light *= 1.0 - UNDERSIDE_DARKENING * (1.0 - hf);
                    light = SoftPosterize(light) * _FieldTweaksCloudsLightDir.w;
                    float3 c = lerp(shadow, lit, light);
                    c += _FieldTweaksCloudsLightColor.rgb * (RIM_STRENGTH * _FieldTweaksCloudsLightDir.w * pow(toward, RIM_POWER) * exp(-od * lightStep * EXTINCTION));

                    float a = 1.0 - exp(-d * dt * EXTINCTION);
                    col += trans * a * c;
                    trans *= 1.0 - a;
                    if (trans < MIN_TRANSMITTANCE)
                        break;
                }
                t += dt;
            }

            float alpha = 1.0 - trans;
            [branch]
            if (alpha <= 0.0)
                return 0.0;
            col /= alpha;
            alpha = smoothstep(0.0, EDGE_SOFTNESS, alpha);
            col = ApplyHaze(col, w.y);
            alpha *= fadeH;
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
            float4 frag(v2f i) : SV_Target { return March(i); }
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
                return tex2D(_FieldTweaksCloudsLowTex, uv);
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
                    sum += amp * (1.0 - abs(2.0 * Noise3P(d * freq + k * float3(9, 3, 5), DETAIL_PERIOD * freq) - 1.0));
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
