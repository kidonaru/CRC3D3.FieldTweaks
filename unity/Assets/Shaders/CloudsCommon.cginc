#include "UnityCG.cginc"

float4x4 _FieldTweaksCloudsClipToWorld;
float _FieldTweaksCloudsClipZ;
float4 _FieldTweaksCloudsLightDir;
float4 _FieldTweaksCloudsCloudColor;
float4 _FieldTweaksCloudsVisibleTopColor;
float4 _FieldTweaksCloudsEquatorColor;
float4 _FieldTweaksCloudsLightColor;
float _FieldTweaksCloudsCoverage;
float _FieldTweaksCloudsTime;
sampler3D _FieldTweaksCloudsShapeTex;
sampler3D _FieldTweaksCloudsDetailTex;
float _FieldTweaksCloudsBakeW;
sampler2D _FieldTweaksCloudsLowTex;

#if defined(UNITY_REVERSED_Z)
#define FAR_CLIP_Z 0.0
#else
#define FAR_CLIP_Z 1.0
#endif

#define PLANET_RADIUS 7.0
#define DETAIL_OFFSET 4.7
#define VERTICAL_NOISE_STRETCH 1.3
#define WIND float3(0.012, 0.004, 0.01)

#define SHAPE_PERIOD_XZ 32.0
#define SHAPE_PERIOD_Y 8.0
#define DETAIL_PERIOD 8.0

#define MARCH_STEPS 24

#define SHADOW_SKY_TOP_SHARE 0.6
#define RIM_POWER 10.0
#define LOW_SUN_LIGHT_ADD 0.1
#define LOW_SUN_END 0.35
#define HORIZON_FADE_END 0.07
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

float ShellT(float y, float h)
{
    float R = PLANET_RADIUS;
    return -R * y + sqrt(R * R * y * y + 2.0 * R * h + h * h);
}

float SunStrength()
{
    return _FieldTweaksCloudsLightDir.w * _FieldTweaksCloudsLightColor.a;
}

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
