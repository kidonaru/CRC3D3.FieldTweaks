// 夜空に星を足す全画面パス。スカイボックスの直後に、空の画素へだけ加算する
Shader "Hidden/CRC3D3/FieldTweaks/Stars"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One One
            ColorMask RGB

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // クリップ座標 (xy、遠方面の z、w = 1) から、カメラを原点とするワールドの点への行列。点の向きが視線の向き
            float4x4 _FieldTweaksStarsClipToWorld;
            // ワールドの向きを、星が止まって見える天球の向きへ回す行列 (回転だけ)
            float4x4 _FieldTweaksStarsWorldToCelestial;
            // 月の向き (ワールド座標、正規化済み)
            float4 _FieldTweaksStarsMoonDir;
            // 画面の中央での 1 画素の角度 (rad)
            float _FieldTweaksStarsPixelAngle;
            // 星の明るさに掛ける係数 (夜の深さ・曇り・設定の明るさ)
            float _FieldTweaksStarsVisibility;
            // 星の量 (0〜1)
            float _FieldTweaksStarsDensity;
            // 星の色づきの強さ (0〜1)。0 で白だけ
            float _FieldTweaksStarsColorSpread;
            // スカイボックスの雲のテクスチャ。雲の濃さはアルファに入っている
            sampler2D _FieldTweaksStarsCloudTex;
            // 雲のテクスチャのスケール (xy) とオフセット (zw)
            float4 _FieldTweaksStarsCloudST;
            // xy: 雲の濃さが出始めるアルファと 1 になるアルファ、zw: 雲が出始める視線の高さ (向きの y) と出きる高さ
            float4 _FieldTweaksStarsCloudRange;
            // 星を描く三角形のクリップ座標の z。スカイボックスが書いた深度より、わずかに手前
            float _FieldTweaksStarsClipZ;

            // 遠方面のクリップ座標の z
            #if defined(UNITY_REVERSED_Z)
            #define FAR_CLIP_Z 0.0
            #else
            #define FAR_CLIP_Z 1.0
            #endif

            // 細かく暗い層の、天球の 1 rad あたりのセルの数
            #define FINE_SCALE 150.0
            // 細かい層で、量が 1 のときにセルへ星を置く確率
            #define FINE_PROBABILITY 1.0
            // 細かい層の星の明るさの下限と上限
            #define FINE_BRIGHTNESS_MIN 0.1
            #define FINE_BRIGHTNESS_MAX 0.8
            // 細かい層の明るさの偏り。大きいほど暗い星が多く、明るい星が少ない
            #define FINE_BRIGHTNESS_POWER 2.5
            // 細かい層の星の半径 (rad)
            #define FINE_RADIUS 0.0005
            // 層ごとにハッシュをずらす値
            #define FINE_SEED 0u

            // 粗く明るい層の、天球の 1 rad あたりのセルの数
            #define COARSE_SCALE 55.0
            // 粗い層で、量が 1 のときにセルへ星を置く確率
            #define COARSE_PROBABILITY 1.0
            // 粗い層の星の明るさの下限と上限
            #define COARSE_BRIGHTNESS_MIN 0.4
            #define COARSE_BRIGHTNESS_MAX 1.4
            // 粗い層の明るさの偏り。大きいほど暗い星が多く、明るい星が少ない
            #define COARSE_BRIGHTNESS_POWER 2.0
            // 粗い層の星の半径 (rad)
            #define COARSE_RADIUS 0.0015
            #define COARSE_SEED 7919u

            // 星の中心をセルの端からこの割合だけ内側に置き、星の半径もこの余白で頭打ちにする (セル幅を 1 とする)
            #define CELL_MARGIN 0.2
            // 星の半径の下限 (画素)
            #define STAR_MIN_RADIUS_PIXELS 1.2
            // 色づきの強さが 1 のときに、白からもっとも離れる青い星と橙の星の色
            #define STAR_COLOR_BLUE float3(0.3, 0.5, 1.0)
            #define STAR_COLOR_ORANGE float3(1.0, 0.55, 0.2)
            // 青へ色づく星の割合。残りは橙へ色づく
            #define STAR_COLOR_BLUE_SHARE 0.65
            // 色の偏り。大きいほど白に近い星が多い
            #define STAR_COLOR_POWER 1.5

            // 視線の高さ (向きの y) がこの範囲で、星が 0 から元の明るさになる
            #define HORIZON_FADE_START 0.0
            #define HORIZON_FADE_END 0.15
            // 月の中心からこの角度 (度) の内側は星を消し、外側の角度で元の明るさに戻す
            #define MOON_CLEAR_INNER_DEG 4.0
            #define MOON_CLEAR_OUTER_DEG 7.0
            // またたきで明るさを落とす最大の割合。真上と地平
            #define TWINKLE_ZENITH 0.1
            #define TWINKLE_HORIZON 0.45
            // またたきの速さの範囲 (rad/s)
            #define TWINKLE_SPEED_MIN 1.5
            #define TWINKLE_SPEED_MAX 4.0

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 clipXY : TEXCOORD0;
            };

            v2f vert(uint id : SV_VertexID)
            {
                v2f o;
                float2 clipXY = float2((id << 1) & 2, id & 2) * 2.0 - 1.0;
                o.pos = float4(clipXY, _FieldTweaksStarsClipZ, 1.0);
                // 画素の座標から uv を作り直す形は採らない。描画先が上下反転しているかで Y の向きを手で合わせることになる
                o.clipXY = clipXY;
                return o;
            }

            uint3 Pcg3d(uint3 v)
            {
                // sin を使うハッシュは採らない。セルの番号が大きいと精度が落ちて、星の並びに縞が出る
                v = v * 1664525u + 1013904223u;
                v.x += v.y * v.z;
                v.y += v.z * v.x;
                v.z += v.x * v.y;
                v ^= v >> 16u;
                v.x += v.y * v.z;
                v.y += v.z * v.x;
                v.z += v.x * v.y;
                return v;
            }

            // 0〜1 の一様な値 3 つ
            float3 ToUnit(uint3 bits)
            {
                return float3(bits >> 8u) * (1.0 / 16777216.0);
            }

            float SmoothRange(float2 range, float x)
            {
                // smoothstep をそのまま使う形は採らない。範囲の幅が 0 のとき 0 で割り、NaN を加算する
                float t = saturate((x - range.x) / max(range.y - range.x, 1e-5));
                return t * t * (3.0 - 2.0 * t);
            }

            // ゲームのスカイボックスと同じ式で求めた雲の濃さ (0〜1)。w はワールドの視線の向き (正規化済み)
            float CloudDensity(float3 w)
            {
                float2 uv = float2(atan2(w.x, w.z) / 6.2831853 + 0.25, asin(clamp(w.y, -1.0, 1.0)) / 1.5707963);
                uv = uv * _FieldTweaksStarsCloudST.xy + _FieldTweaksStarsCloudST.zw;
                // tex2D は採らない。atan2 の継ぎ目で uv の微分が跳ね、ミップのあるテクスチャでは線が出る
                float alpha = tex2Dlod(_FieldTweaksStarsCloudTex, float4(uv, 0.0, 0.0)).a;
                return SmoothRange(_FieldTweaksStarsCloudRange.xy, alpha) * SmoothRange(_FieldTweaksStarsCloudRange.zw, w.y);
            }

            // 1 層ぶんの星の色。c は天球の向き (正規化済み)、brightness は明るさの下限・上限・偏り
            float3 StarLayer(float3 c, float scale, float probability, float3 brightness, float radius, uint seed, float twinkle)
            {
                float3 cell = floor(c * scale);
                // 隣のセルも読む形は採らない。1 層あたりのハッシュが 27 倍になる。星をセルの内側に収めて、自分のセルだけで足りるようにする
                uint3 bitsA = Pcg3d(uint3(int3(cell)) + seed);
                uint3 bitsB = Pcg3d(bitsA);
                float3 offset = ToUnit(bitsA);
                float3 rand = ToUnit(bitsB);
                if (rand.x >= _FieldTweaksStarsDensity * probability)
                    return 0.0;

                float3 p = cell + offset;
                float r = length(p);
                // 半径 scale の球に掛かるセルすべてに置く形は採らない。球を斜めに切るセルが多い向きほど星が密になる
                if (abs(r - scale) > 0.5)
                    return 0.0;
                float3 starDir = p / r;
                // 3D の点 p をそのまま中心とする形は採らない。p の向きの画素が引くのは半径 scale の球の上の点で、隣のセルに入ると星が欠ける
                float3 local = starDir * scale - cell;
                if (any(abs(local - 0.5) > 0.5 - CELL_MARGIN))
                    return 0.0;

                float size = min(max(radius, STAR_MIN_RADIUS_PIXELS * _FieldTweaksStarsPixelAngle), CELL_MARGIN / scale);
                float x = length(c - starDir) / size;
                if (x >= 1.0)
                    return 0.0;
                // 中心で切り立つ形は採らない。動かしたときに画素の境目で明るさが跳ねてちらつく
                float falloff = 1.0 - smoothstep(0.0, 1.0, x);

                float level = lerp(brightness.x, brightness.y, pow(rand.y, brightness.z));
                bool isBlue = rand.z < STAR_COLOR_BLUE_SHARE;
                float tint = isBlue ? rand.z / STAR_COLOR_BLUE_SHARE : (rand.z - STAR_COLOR_BLUE_SHARE) / (1.0 - STAR_COLOR_BLUE_SHARE);
                float3 color = lerp(1.0, isBlue ? STAR_COLOR_BLUE : STAR_COLOR_ORANGE, _FieldTweaksStarsColorSpread * pow(tint, STAR_COLOR_POWER));
                // 色を掛けるだけの形は採らない。色づいた星ほど暗くなり、青い星が青い空に沈んで見えなくなる
                color /= dot(color, float3(0.2126, 0.7152, 0.0722));
                float3 wobble = ToUnit(Pcg3d(bitsB));
                float speed = lerp(TWINKLE_SPEED_MIN, TWINKLE_SPEED_MAX, wobble.x);
                float flicker = 1.0 - twinkle * (0.5 + 0.5 * sin(_Time.y * speed + wobble.y * 6.2831853));
                return color * (level * falloff * flicker);
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 p = mul(_FieldTweaksStarsClipToWorld, float4(i.clipXY, FAR_CLIP_Z, 1.0));
                float3 w = normalize(p.xyz / p.w);

                float moon = dot(w, _FieldTweaksStarsMoonDir.xyz);
                float fade = smoothstep(HORIZON_FADE_START, HORIZON_FADE_END, w.y) *
                    (1.0 - smoothstep(cos(radians(MOON_CLEAR_OUTER_DEG)), cos(radians(MOON_CLEAR_INNER_DEG)), moon));
                // 地平より下と月の上でも星とテクスチャを読む形は採らない。画面の大半が地面や海の構図で、使わない計算が走る
                [branch]
                if (fade <= 0.0)
                    return 0.0;
                fade *= 1.0 - CloudDensity(w);
                [branch]
                if (fade <= 0.0)
                    return 0.0;

                float3 c = mul((float3x3)_FieldTweaksStarsWorldToCelestial, w);
                float twinkle = lerp(TWINKLE_HORIZON, TWINKLE_ZENITH, saturate(w.y));
                float3 stars =
                    StarLayer(c, FINE_SCALE, FINE_PROBABILITY,
                        float3(FINE_BRIGHTNESS_MIN, FINE_BRIGHTNESS_MAX, FINE_BRIGHTNESS_POWER), FINE_RADIUS, FINE_SEED, twinkle) +
                    StarLayer(c, COARSE_SCALE, COARSE_PROBABILITY,
                        float3(COARSE_BRIGHTNESS_MIN, COARSE_BRIGHTNESS_MAX, COARSE_BRIGHTNESS_POWER), COARSE_RADIUS, COARSE_SEED, twinkle);
                return float4(stars * (fade * _FieldTweaksStarsVisibility), 0.0);
            }
            ENDCG
        }
    }
}
