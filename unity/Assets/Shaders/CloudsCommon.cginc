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
sampler2D _FieldTweaksCloudsLowTex;

// 遠方面のクリップ座標の z
#if defined(UNITY_REVERSED_Z)
#define FAR_CLIP_Z 0.0
#else
#define FAR_CLIP_Z 1.0
#endif

// 地面の丸みの半径 (雲の底までの高さを 1 とする)。小さいほど地平の近くで雲が詰まって見える
#define PLANET_RADIUS 7.0
// 細部のノイズを読む座標のずらし
#define DETAIL_OFFSET 4.7
// 高さの向きのノイズを、水平よりこの倍率で細かくする
#define VERTICAL_NOISE_STRETCH 1.3
// 風で模様が流れる速さ (xy: 水平、z: 模様の移り変わり)。1 秒あたりのノイズの座標
#define WIND float3(0.012, 0.004, 0.01)

// 3D テクスチャに焼くノイズの繰り返しの周期 (ノイズの座標)
#define SHAPE_PERIOD_XZ 32.0
#define SHAPE_PERIOD_Y 8.0
#define DETAIL_PERIOD 8.0

// レイマーチの歩数
#define MARCH_STEPS 24

// 影に混ぜる空の色の、地平から真上への位置
#define SHADOW_SKY_TOP_SHARE 0.6
// 光源を向いたときの縁の光の鋭さ
#define RIM_POWER 10.0
// 太陽が低いときに雲の日なたへ足す光の色の割合
#define LOW_SUN_LIGHT_ADD 0.1
// 太陽の高さ (向きの y) がこれより上では、太陽が低いときの色づけをしない
#define LOW_SUN_END 0.35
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

float SunStrength()
{
    return _FieldTweaksCloudsLightDir.w * _FieldTweaksCloudsLightColor.a;
}

// 太陽が低いときだけ 1 へ寄る。月のときは 0
float LowSun()
{
    return (1.0 - smoothstep(0.0, LOW_SUN_END, _FieldTweaksCloudsLightDir.y)) * SunStrength();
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

float4 SampleLow(v2f i)
{
    #if UNITY_UV_STARTS_AT_TOP
    float2 uv = float2(i.clipXY.x * 0.5 + 0.5, 0.5 - i.clipXY.y * 0.5);
    #else
    float2 uv = i.clipXY * 0.5 + 0.5;
    #endif
    return tex2D(_FieldTweaksCloudsLowTex, uv);
}

float4 BakeShape(v2f i)
{
    float2 uv = i.clipXY * 0.5 + 0.5;
    float3 q = float3(uv.x * SHAPE_PERIOD_XZ, _FieldTweaksCloudsBakeW * SHAPE_PERIOD_Y, uv.y * SHAPE_PERIOD_XZ);
    float3 per = float3(SHAPE_PERIOD_XZ, SHAPE_PERIOD_Y, SHAPE_PERIOD_XZ);
    return Noise3P(q, per) * 0.65 + Noise3P(q * 2.0 + float3(17, 5, 9), per * 2.0) * 0.35;
}
