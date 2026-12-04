// 島の海面へ重ねる波。ゲームの海の描画の上に、同じメッシュをもう 1 回描いて陰影・空の映り込み・照り返し・白波・海底の光の網目を足す
Shader "CRC3D3/FieldTweaks/Sea"
{
    Properties
    {
        _SeaWaveScale ("Wave Scale (1/m)", Float) = 0.07
        _SeaWaveSpeed ("Wave Speed", Float) = 1
        _SeaWaveHeight ("Wave Normal Strength", Float) = 1.8
        // xy: 風の向き (正規化済み)、z: 波の峰を風と直角の向きへ伸ばす度合い (小さいほど長い)
        _SeaWind ("Wind", Vector) = (0.8, 0.6, 0.45, 0)
        _SeaShade ("Wave Shade", Range(0, 1)) = 0.28
        _SeaShadeFar ("Wave Shade Far", Range(0, 1)) = 0.45
        // この距離で陰影が Wave Shade Far の濃さになる
        _SeaShadeFarDistance ("Wave Shade Far Distance (m)", Float) = 400
        // 遠くの陰影を、細かい波ではなく長いうねりで付ける度合い
        _SeaSwell ("Far Swell", Range(0, 1)) = 0.7
        _SeaFresnelPower ("Fresnel Power", Float) = 4
        _SeaReflect ("Sky Reflection", Range(0, 1)) = 0.7
        // 真下を見下ろしたときに、下の海の色を何倍まで暗くするか
        _SeaDeep ("Depth Darkening", Range(0, 1)) = 0.52
        _SeaScatter ("Crest Scatter", Range(0, 1)) = 0.35
        _SeaScatterColor ("Crest Scatter Color", Color) = (0.1, 0.75, 0.6, 1)
        _SeaGlitter ("Sun Glitter", Float) = 1.6
        _SeaGlitterPower ("Sun Glitter Sharpness", Float) = 260
        _SeaFoam ("Whitecaps", Range(0, 1)) = 0.5
        _SeaFoamColor ("Whitecap Color", Color) = (0.92, 0.98, 1, 1)
        // 波の高さ (0〜1) がこの値を超えた所に白波を出す
        _SeaFoamCrest ("Whitecap Height Threshold", Range(0, 1)) = 0.7
        _SeaFoamFar ("Whitecap Fade Distance (m)", Float) = 500
        // 近くの海底に落ちる光の網目の明るさ。プラグインが設定の値で上書きする
        _SeaCaustic ("Caustics", Range(0, 1)) = 0.1
        // 光の網目が消える距離。プラグインが設定の値で上書きする
        _SeaCausticFar ("Caustics Fade Distance (m)", Float) = 60
        _SeaCausticColor ("Caustics Color", Color) = (0.8, 1, 0.9, 1)
        // 夜の海に足す光 (空の映り込みの下限・所々で光る波頭と網目) の明るさ。プラグインが設定の値で上書きする
        _SeaNightGlow ("Night Glow", Range(0, 1)) = 0.5
        _SeaNightGlowColor ("Night Glow Color", Color) = (0.25, 0.55, 0.9, 1)
        // 最も長い波の波数。大きいほど網目が細かい。プラグインが設定の値で上書きする
        _SeaCausticScale ("Caustics Scale (rad/m)", Float) = 3
        // 光を集める強さ。大きいほど網目の線が増えて細くなる。プラグインが設定の値で上書きする
        _SeaCausticFocus ("Caustics Focus", Float) = 0.8
        _SeaDetailFar ("Wave Fade Distance (m)", Float) = 1400
        // 遠くで細かい波を消したぶん、残った波の傾きを何倍まで強めるか
        _SeaFarBoostMax ("Far Wave Boost Max", Float) = 3
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            // 出力 = rgb + 下の色 * a。a で下の海を暗くし、rgb で光を足す
            Blend One SrcAlpha
            ZWrite Off
            ZTest LEqual
            // 深度の完全一致には頼らない。ゲームのシェーダーと頂点の計算順が違うと、同じメッシュでも深度が 1 段ずれて縞になる
            Offset -1, -1

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // ゲームの DayNightCycle が毎フレーム配る時間帯の重み
            float _BlendWeightDay;
            float _BlendWeightNight;
            float _BlendWeightMidnight;
            float _BlendWeightSunrise;
            float _BlendWeightSunset;

            // URP が配るメインライト (昼は太陽、夜は月)
            float4 _MainLightPosition;
            float4 _MainLightColor;

            // プラグインが毎フレーム配る。rgb: 水平線近くの空の色、a: フォグが有効なら 1
            float4 _FieldTweaksSeaSky;
            // プラグインが毎フレーム配る。rgb: 天頂の空の色
            float4 _FieldTweaksSeaSkyTop;

            float _SeaWaveScale;
            float _SeaWaveSpeed;
            float _SeaWaveHeight;
            float4 _SeaWind;
            float _SeaShade;
            float _SeaShadeFar;
            float _SeaShadeFarDistance;
            float _SeaSwell;
            float _SeaFresnelPower;
            float _SeaReflect;
            float _SeaDeep;
            float _SeaScatter;
            float4 _SeaScatterColor;
            float _SeaGlitter;
            float _SeaGlitterPower;
            float _SeaFoam;
            float4 _SeaFoamColor;
            float _SeaFoamCrest;
            float _SeaFoamFar;
            float _SeaCaustic;
            float _SeaCausticFar;
            float4 _SeaCausticColor;
            float _SeaNightGlow;
            float4 _SeaNightGlowColor;
            float _SeaCausticScale;
            float _SeaCausticFocus;
            float _SeaDetailFar;
            float _SeaFarBoostMax;

            // 波の高さに重ねるノイズの段数。後ろの段ほど細かく、近くでだけ見えるさざ波になる
            #define WAVE_BANDS 6
            // 各段の周波数 (_SeaWaveScale を 1 とする)
            static const float WAVE_FREQ[WAVE_BANDS] = { 1.0, 2.7, 6.9, 17.0, 41.0, 97.0 };
            #define WAVE_AMP_0 1.0
            #define WAVE_AMP_1 0.5
            #define WAVE_AMP_2 0.25
            #define WAVE_AMP_3 0.12
            #define WAVE_AMP_4 0.045
            #define WAVE_AMP_5 0.018
            static const float WAVE_AMP[WAVE_BANDS] = { WAVE_AMP_0, WAVE_AMP_1, WAVE_AMP_2, WAVE_AMP_3, WAVE_AMP_4, WAVE_AMP_5 };
            // 各段の流れる速さと向き
            static const float2 WAVE_DRIFT[WAVE_BANDS] = {
                float2(0.11, 0.05), float2(-0.19, 0.13), float2(0.27, -0.33),
                float2(-0.45, 0.52), float2(0.83, 0.61), float2(-1.3, -0.9) };
            // 振幅の和である高さの最大値
            #define WAVE_HEIGHT_MAX (WAVE_AMP_0 + WAVE_AMP_1 + WAVE_AMP_2 + WAVE_AMP_3 + WAVE_AMP_4 + WAVE_AMP_5)
            // 水面を真上から見たときの反射率
            #define FRESNEL_F0 0.02
            // 波の並びを歪めるノイズの周波数 (_SeaWaveScale を 1 とする)
            #define WAVE_WARP_FREQ 0.4
            // 波の並びを歪める量 (_SeaWaveScale の逆数、つまり最も長い帯のセル幅を 1 とする)
            #define WAVE_WARP_AMP 1.2
            // 値ノイズの傾きの二乗平均平方根 (1 セルあたり)
            #define NOISE_SLOPE_RMS 0.6
            // 画素が奥行き方向に伸びた範囲を、何点まで並べて平均するか
            #define ANISO_TAPS_MAX 12
            // うねりの周波数 (細かい波の最も長い帯を 1 とする)
            #define SWELL_FREQ 0.25
            // 遠くの照り返しの帯の明るさ (近くのきらめきを 1 とする)
            #define GLITTER_FAR_GAIN 0.5
            // 夜のきらめきの明るさ (昼を 1 とする)
            #define GLITTER_NIGHT_LEVEL 0.3
            // 夜の光で月の照り返しに足す明るさ (_SeaNightGlow が 1 のとき)
            #define GLITTER_NIGHT_GLOW 0.6
            // 夜に映す空の色の下限 (_SeaNightGlow が 1 のとき)
            #define NIGHT_SKY_FLOOR float3(0.04, 0.12, 0.32)
            // 夜に光る斑の中で、波頭を光らせる明るさ (_SeaNightGlow を 1 とする)
            #define NIGHT_CREST_GLOW 0.6
            // 波の高さ (0〜1) に掛ける係数。大きいほど低い波頭まで光る
            #define NIGHT_CREST_HEIGHT_GAIN 2.4
            // 夜に光る斑の流れる速さと向き
            #define NIGHT_PATCH_DRIFT float2(0.012, -0.008)
            // 夜に光る斑の中で、網目を光らせる明るさ (_SeaNightGlow を 1 とする)
            #define NIGHT_NET_GLOW 0.3
            // 夜の泡の明るさ (昼を 1 とする)
            #define FOAM_NIGHT_LEVEL 0.1
            // 光の網目を作る波の数。向きと波長の違う正弦波を重ねる
            #define CAUSTIC_WAVES 7
            // 各波の進む向き (正規化済み)
            static const float2 CAUSTIC_DIR[CAUSTIC_WAVES] = {
                float2(0.985, 0.174), float2(0.259, 0.966), float2(-0.643, 0.766), float2(-0.940, -0.342),
                float2(-0.259, -0.966), float2(0.766, -0.643), float2(0.530, 0.848) };
            // 各波の波数 (_SeaCausticScale を 1 とする)
            static const float CAUSTIC_WAVENUMBER[CAUSTIC_WAVES] = { 1.0, 1.37, 1.9, 2.6, 3.7, 5.1, 7.3 };
            // 各波が光を集める強さ (_SeaCausticFocus を 1 とする)
            static const float CAUSTIC_CURVATURE[CAUSTIC_WAVES] = { 1.0, 0.9, 0.8, 0.65, 0.5, 0.35, 0.25 };
            // 各波の位相の進む速さ (rad/s)
            static const float CAUSTIC_SPEED[CAUSTIC_WAVES] = { 0.7, 0.9, 1.1, 1.4, 1.8, 2.3, 2.9 };
            // 波の並びを歪める量 (最も長い波の波長に対する比)
            #define CAUSTIC_WARP 0.5
            // 各波の位相と強さを場所ごとに変えるノイズの周波数 (その波の波数を 1 とする)
            #define CAUSTIC_PATCH_FREQ 0.06
            // 各波の位相を場所ごとにずらす幅 (rad)
            #define CAUSTIC_PHASE_JITTER 9.0
            // 各波の強さを場所ごとに変える範囲の下限 (平均を 1 とする)
            #define CAUSTIC_STRENGTH_MIN 0.3
            // 光が集まった線のぼかし。小さいほど線が細く明るい。明るさの上限は 1 / この値
            #define CAUSTIC_SOFTNESS 0.3
            // 夜に波頭と網目が光る斑の大きさを決めるノイズの周波数 (1/m)
            #define NIGHT_PATCH_FREQ 0.09
            // 夜に波頭と網目が光る斑の境目。ノイズ (0〜1) が下限を超えた所から光り始め、上限で最も明るい
            #define NIGHT_PATCH_MIN 0.4
            #define NIGHT_PATCH_MAX 0.85
            // 光が散った所で、下の海の色を最大でどれだけ暗くするか
            #define CAUSTIC_SHADOW 0.35
            // 朝夕の泡の明るさ (昼を 1 とする)
            #define FOAM_TWILIGHT_LEVEL 0.6

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.worldPos = mul(unity_ObjectToWorld, vertex).xyz;
                return o;
            }

            uint HashBits(float2 cell)
            {
                // sin を使うハッシュは採らない。海の端 (±1000 m) で精度が落ちて縞が出る
                uint2 q = (uint2)(int2)cell;
                uint n = q.x * 1597334677u ^ q.y * 3812015801u;
                n = (n ^ (n >> 15)) * 2246822519u;
                return n ^ (n >> 13);
            }

            float Hash(float2 cell)
            {
                return (float)(HashBits(cell) >> 8) * (1.0 / 16777216.0);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = p - i;
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float a = Hash(i);
                float b = Hash(i + float2(1.0, 0.0));
                float c = Hash(i + float2(0.0, 1.0));
                float d = Hash(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Noise と同じ値と、その傾き。x: 値、yz: p の x・y で微分した傾き
            float3 NoiseGrad(float2 p)
            {
                float2 i = floor(p);
                float2 f = p - i;
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float2 du = 30.0 * f * f * (f * (f - 2.0) + 1.0);
                float a = Hash(i);
                float b = Hash(i + float2(1.0, 0.0));
                float c = Hash(i + float2(0.0, 1.0));
                float d = Hash(i + float2(1.0, 1.0));
                float k = a - b - c + d;
                return float3(
                    a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y,
                    du * float2(b - a + k * u.y, c - a + k * u.x));
            }

            // 画素 1 つが波長より大きくなる帯は消す (ちらつき防止)。footprint は画素 1 つが覆う水面の長さ (m)
            float BandWeight(float frequency, float footprint)
            {
                return saturate(1.5 - footprint * frequency * 3.0);
            }

            // 波の高さと、その水面の x・z 方向の傾き。x: 高さ、yz: 傾き
            float3 WaveHeightGrad(float2 p, float t, float footprint)
            {
                float s = _SeaWaveScale;
                float3 warpX = NoiseGrad(p * (s * WAVE_WARP_FREQ) + t * 0.021);
                float3 warpY = NoiseGrad(p * (s * WAVE_WARP_FREQ) + 31.7 - t * 0.017);
                p += (float2(warpX.x, warpY.x) - 0.5) * (WAVE_WARP_AMP / s);
                // 等方のノイズは採らない。上から見ると波ではなく大理石の模様に見える
                float2 across = float2(-_SeaWind.y, _SeaWind.x);
                p = float2(dot(p, _SeaWind.xy), dot(p, across) * _SeaWind.z);

                float3 h = 0.0;
                for (int band = 0; band < WAVE_BANDS; band++)
                {
                    float freq = s * WAVE_FREQ[band];
                    float weight = BandWeight(freq, footprint);
                    // 重みが 0 の帯以降も評価する形は採らない。帯は周波数の昇順なので、以降の重みもすべて 0 になる
                    if (weight <= 0.0)
                        break;
                    float3 n = NoiseGrad(p * freq + t * WAVE_DRIFT[band]);
                    h += float3(n.x, n.yz * freq) * (WAVE_AMP[band] * weight);
                }
                // 高さを少しずらして 3 回引き、差分で傾きを取る形は採らない。ノイズの計算が 3 倍になり、海を重ねた分の負荷の大半を占める
                float2 g = h.y * _SeaWind.xy + h.z * _SeaWind.z * across;
                float warpGain = WAVE_WARP_AMP * WAVE_WARP_FREQ;
                return float3(h.x,
                    g.x * (1.0 + warpGain * warpX.y) + g.y * warpGain * warpY.y,
                    g.x * warpGain * warpX.z + g.y * (1.0 + warpGain * warpY.z));
            }

            // 波の高さの傾きの分散 (高さの単位/m の二乗)。x: 残した帯の分、y: 消した帯の分
            float2 SlopeVariance(float footprint)
            {
                float kept = 0.0;
                float total = 0.0;
                for (int band = 0; band < WAVE_BANDS; band++)
                {
                    float freq = _SeaWaveScale * WAVE_FREQ[band];
                    float slope = WAVE_AMP[band] * freq * NOISE_SLOPE_RMS;
                    float weight = BandWeight(freq, footprint);
                    kept += slope * slope * weight * weight;
                    total += slope * slope;
                }
                return float2(kept, total - kept);
            }

            // 遠くの陰影に使う、波長の長いうねりの高さ (0〜1)
            float SwellHeight(float2 p, float t, float footprint)
            {
                float s = _SeaWaveScale * SWELL_FREQ;
                p = float2(dot(p, _SeaWind.xy), dot(p, float2(-_SeaWind.y, _SeaWind.x)) * _SeaWind.z * 0.5);
                float weight = BandWeight(s, footprint);
                return lerp(0.5, Noise(p * s + t * float2(0.03, 0.01)), weight);
            }

            // 画素が覆う水面を major の向きに taps 点並べて平均した値。x: 波の高さ、yz: 波の x・z 方向の傾き、w: うねりの高さ
            float4 FilteredWave(float2 p, float t, float2 major, int taps, float footprint)
            {
                float4 sum = 0.0;
                [loop]
                for (int k = 0; k < ANISO_TAPS_MAX; k++)
                {
                    if (k >= taps)
                        break;
                    float2 q = p + major * ((k + 0.5) / taps - 0.5);
                    sum.xyz += WaveHeightGrad(q, t, footprint);
                    sum.w += SwellHeight(q, t, footprint);
                }
                return sum / taps;
            }

            // 高い波頭にだけ出る、ちぎれた白波 (0〜1)。height は波の高さ (0〜1)
            float Whitecaps(float2 p, float t, float height, float footprint)
            {
                float crest = smoothstep(_SeaFoamCrest, _SeaFoamCrest + 0.12, height);
                // 波頭を一様に白くする形は採らない。白い帯になり、泡に見えない
                float breakup = Noise(p * 2.3 + t * float2(0.21, -0.13)) * Noise(p * 0.61 - t * float2(0.05, 0.08));
                float fine = lerp(0.25, breakup, BandWeight(2.3, footprint));
                return crest * smoothstep(0.1, 0.4, fine);
            }

            // 浅い海底に届く光の量。波の無い海底を 1 とし、光が散った所は 1 未満、集まった所は 1 / CAUSTIC_SOFTNESS まで。footprint は画素 1 つが覆う水面の長い方の幅 (m)
            float CausticLight(float2 p, float t, float footprint)
            {
                float s = _SeaCausticScale;
                // 正弦波をそのまま重ねる形は採らない。同じ模様が繰り返し、光の筋がまっすぐな格子になる
                float2 warp = float2(Noise(p * s * 0.11 + t * 0.03), Noise(p * s * 0.11 + 17.3 - t * 0.02)) - 0.5;
                float2 q = p + warp * (CAUSTIC_WARP * 6.2831853 / s);

                // ノイズの傾きを差分する形は採らない。格子の向きに沿った四角い網目になる
                float curvatureXX = 0.0;
                float curvatureYY = 0.0;
                float curvatureXY = 0.0;
                for (int wave = 0; wave < CAUSTIC_WAVES; wave++)
                {
                    float2 dir = CAUSTIC_DIR[wave];
                    float k = s * CAUSTIC_WAVENUMBER[wave];
                    // 全体を歪めるだけの形は採らない。各波の縞が等間隔のまま残り、同じ模様の繰り返しが見える
                    float2 patch = q * (k * CAUSTIC_PATCH_FREQ) + wave * 13.7;
                    float phase = Noise(patch + t * 0.02) * CAUSTIC_PHASE_JITTER;
                    float strength = lerp(CAUSTIC_STRENGTH_MIN, 2.0 - CAUSTIC_STRENGTH_MIN, Noise(patch * 0.6 + 41.3 - t * 0.015));
                    float bend = sin(dot(dir, q) * k + phase + t * CAUSTIC_SPEED[wave]) * CAUSTIC_CURVATURE[wave] * strength *
                        _SeaCausticFocus * BandWeight(k / 6.2831853, footprint);
                    curvatureXX += bend * dir.x * dir.x;
                    curvatureYY += bend * dir.y * dir.y;
                    curvatureXY += bend * dir.x * dir.y;
                }
                // 光の線を模様として描く形は採らない。波が光を集めた所が明るくなる形にならず、線の太さと明るさが一様になる
                float areaDet = (1.0 - curvatureXX) * (1.0 - curvatureYY) - curvatureXY * curvatureXY;
                float softness2 = CAUSTIC_SOFTNESS * CAUSTIC_SOFTNESS;
                // ぼかしを足しただけの逆数は採らない。波の無い所でも 1 を下回り、網目が消えた遠くに暗い膜が残る
                return min(sqrt((1.0 + softness2) / (areaDet * areaDet + softness2)), 1.0 / CAUSTIC_SOFTNESS);
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.worldPos.xz;
                float3 toCamera = _WorldSpaceCameraPos - i.worldPos;
                float dist = length(toCamera);
                float3 viewDir = toCamera / max(dist, 0.0001);
                float t = _Time.y * _SeaWaveSpeed;

                float2 dpx = ddx(p);
                float2 dpy = ddy(p);
                float lenX = length(dpx);
                float lenY = length(dpy);
                float2 major = lenX > lenY ? dpx : dpy;
                float majorLen = max(lenX, lenY);
                float minorLen = min(lenX, lenY);
                int taps = (int)clamp(ceil(majorLen / max(minorLen, 0.0001)), 1.0, ANISO_TAPS_MAX);
                // 長い方の幅だけで帯を消す形は採らない。水面をかすめて見る遠くでは画素が奥行き方向に何十 m も伸び、波がすべて消えて平らな板になる
                float footprint = max(minorLen, majorLen / taps);
                float detail = saturate(1.0 - dist / _SeaDetailFar);

                float4 wave = FilteredWave(p, t, major, taps, footprint);
                float h = wave.x;
                float slopeScale = _SeaWaveHeight / _SeaWaveScale * 0.07 * detail;
                float2 variance = SlopeVariance(footprint);
                // 残した帯の傾きをそのまま使う形は採らない。遠くほど傾きが弱まり、波があっても平らに見える
                float farBoost = min(sqrt((variance.x + variance.y) / max(variance.x, 1e-6)), _SeaFarBoostMax);
                float2 slope = wave.yz * slopeScale * farBoost;
                float3 normal = normalize(float3(-slope.x, 1.0, -slope.y));
                float lostVariance = max(variance.x + variance.y - variance.x * farBoost * farBoost, 0.0) * slopeScale * slopeScale;

                // 乗算で明るくする形は採らない。係数が 1 を超え、HDR でない描画先では切り捨てられる
                // 遠くも近くと同じ濃さにする形は採らない。空と海の色が近い昼は、遠くの波の明暗が見分けられない
                float far = saturate(dist / _SeaShadeFarDistance);
                float shade = lerp(_SeaShade, _SeaShadeFar, far);
                // 遠くも細かい波の高さで陰影を付ける形は採らない。画素の奥行きに波が何本も入って平均され、明暗が消える
                float shadeHeight = lerp(h / WAVE_HEIGHT_MAX, wave.w, far * _SeaSwell);
                float keep = 1.0 - shade * detail * saturate(1.0 - shadeHeight * 1.6);
                float3 add = 0.0;

                // 下の海の色をそのまま残す形は採らない。見下ろしても水平線と同じ明るさで、水の深さが出ない
                keep *= lerp(1.0, _SeaDeep, saturate(viewDir.y));

                float ndv = saturate(dot(viewDir, normal));
                float fresnel = (FRESNEL_F0 + (1.0 - FRESNEL_F0) * pow(1.0 - ndv, _SeaFresnelPower)) * _SeaReflect;
                float3 reflectDir = reflect(-viewDir, normal);
                // 水平線の色だけを映す形は採らない。波の傾きで映る空の高さが変わらず、面がのっぺりする
                float3 sky = lerp(_FieldTweaksSeaSky.rgb, _FieldTweaksSeaSkyTop.rgb, pow(saturate(abs(reflectDir.y)), 0.6));
                float nightGlow = saturate(_BlendWeightNight + _BlendWeightMidnight) * _SeaNightGlow;
                // 夜空の色をそのまま映す形は採らない。ほぼ黒なので、波の形がまったく見えなくなる
                sky = max(sky, NIGHT_SKY_FLOOR * nightGlow);
                add += sky * fresnel;
                keep *= 1.0 - fresnel;

                float3 lightDir = normalize(_MainLightPosition.xyz);
                float3 halfDir = normalize(lightDir + viewDir);
                float nh = saturate(dot(normal, halfDir));
                float sharpVariance = 2.0 / (_SeaGlitterPower + 2.0);
                float broadPower = 2.0 / (sharpVariance + lostVariance) - 2.0;
                float broad = pow(nh, broadPower) * (broadPower + 2.0) / (_SeaGlitterPower + 2.0) * GLITTER_FAR_GAIN;
                // 消した帯の傾きを捨てる形は採らない。遠くの海が鏡のようにのっぺりし、太陽の照り返しの帯も出ない
                // 2 値に切る形は採らない。照り返しが塗り分けた白い斑点になる
                float glitter = lerp(pow(nh, _SeaGlitterPower), broad, lostVariance / (sharpVariance + lostVariance));
                // 月にも太陽と同じ強さで出す形は採らない。暗い海に真っ白な筋が浮く
                float glitterLevel = lerp(GLITTER_NIGHT_LEVEL, 1.0, _BlendWeightDay);
                add += _MainLightColor.rgb * glitter * _SeaGlitter * (glitterLevel + GLITTER_NIGHT_GLOW * nightGlow) * detail;

                float towardSun = saturate(dot(viewDir.xz, -lightDir.xz) * 0.5 + 0.5);
                float scatter = saturate(h / WAVE_HEIGHT_MAX * 2.2 - 1.0) * towardSun * _BlendWeightDay * detail;
                add += _SeaScatterColor.rgb * _MainLightColor.rgb * scatter * _SeaScatter;

                float nightPatch = 0.0;
                // 夜の斑を常に計算する形は採らない。昼や、夜の光を切っているときにもノイズの計算が走る
                [branch]
                if (nightGlow > 0.0)
                {
                    nightPatch = smoothstep(NIGHT_PATCH_MIN, NIGHT_PATCH_MAX, Noise(p * NIGHT_PATCH_FREQ + t * NIGHT_PATCH_DRIFT));
                    // 夜に光らせるのを網目だけにする形は採らない。網目の届かない遠くの斑が真っ暗で、波が見えない
                    add += _SeaNightGlowColor.rgb * (saturate(h / WAVE_HEIGHT_MAX * NIGHT_CREST_HEIGHT_GAIN - 1.0) * nightPatch *
                        NIGHT_CREST_GLOW * nightGlow * detail * (1.0 - fresnel));
                }

                float causticFade = saturate(1.0 - dist / max(_SeaCausticFar, 0.0001));
                // 光の網目を常に計算する形は採らない。切っているときと遠くの画素でも、正弦波 7 本ぶんの計算が走る
                [branch]
                if ((_SeaCaustic + nightGlow) * causticFade > 0.0)
                {
                    // 水面の映り込みの上へそのまま足す形は採らない。水面をかすめて見る向きでも海底の光が透けて見える
                    float through = (1.0 - fresnel) * causticFade * causticFade;
                    // 波の平均に使う 1 点あたりの幅は渡さない。網目は 1 点でしか計算せず、かすめて見る画素に入る何本もの筋がちらつく
                    float light = CausticLight(p, t, majorLen);
                    float amount = through * _SeaCaustic;
                    float bright = saturate((light - 1.0) * CAUSTIC_SOFTNESS / (1.0 - CAUSTIC_SOFTNESS));
                    // 明るい筋を足すだけの形は採らない。筋の間が平らな色のままで、光が寄った分だけ周りが暗くなる海底の斑に見えない
                    keep *= 1.0 - CAUSTIC_SHADOW * saturate(1.0 - light) * amount;
                    add += _SeaCausticColor.rgb * _MainLightColor.rgb * (bright * amount * glitterLevel);

                    // 夜も月の光だけで網目を出す形は採らない。暗い海では見えず、明るくすると海全体が一様に光る
                    add += _SeaNightGlowColor.rgb *
                        (bright * nightPatch * through * NIGHT_NET_GLOW * nightGlow);
                }

                float foamFade = saturate(1.0 - dist / _SeaFoamFar);
                float foam = Whitecaps(p, t, h / WAVE_HEIGHT_MAX, majorLen) * foamFade;
                // 昼と同じ明るさで足す形は採らない。夜の海に白い泡が浮く
                float foamLevel = lerp(FOAM_NIGHT_LEVEL, 1.0, _BlendWeightDay) +
                    (FOAM_TWILIGHT_LEVEL - FOAM_NIGHT_LEVEL) * (_BlendWeightSunrise + _BlendWeightSunset);
                foam *= _SeaFoam;
                add = lerp(add, _SeaFoamColor.rgb * foamLevel, foam);
                keep *= 1.0 - foam;

                // フォグを無視して重ねる形は採らない。下の海には既にフォグが掛かっており、遠景で重ねた分だけが浮く
                float fogKeep = lerp(1.0, saturate(dist * unity_FogParams.z + unity_FogParams.w), _FieldTweaksSeaSky.a);
                return float4(add * fogKeep, lerp(1.0, keep, fogKeep));
            }
            ENDCG
        }
    }
}
