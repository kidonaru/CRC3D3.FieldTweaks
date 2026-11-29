// 光とほぼ平行な面で、ゲームが掛けたメインライトの影を全影へ滑らかに寄せる全画面パス
Shader "Hidden/CRC3D3/FieldTweaks/GrazingShadowFade"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"

        Texture2D _CameraDepthTexture;
        // キャラクターの見えている画素が 1 のマスク
        Texture2D _FieldTweaksCharacterMask;
        Texture2D _MainLightShadowmapTexture;
        SamplerComparisonState sampler_LinearClampCompare;

        float4x4 _MainLightWorldToShadow[5];
        float4 _CascadeShadowSplitSpheres0;
        float4 _CascadeShadowSplitSpheres1;
        float4 _CascadeShadowSplitSpheres2;
        float4 _CascadeShadowSplitSpheres3;
        float4 _CascadeShadowSplitSphereRadii;
        float4 _MainLightShadowParams;
        float4 _MainLightShadowOffset0;
        float4 _MainLightShadowOffset1;
        float4 _MainLightPosition;

        float4x4 _FieldTweaksInvViewProj;
        float4 _FieldTweaksCameraPos;
        float4 _FieldTweaksScreenSize;
        // x: フェード開始の NdotL、y: フェード終了の NdotL
        float4 _FieldTweaksFadeRange;
        float _FieldTweaksCascadeCount;

        struct v2f
        {
            float4 pos : SV_POSITION;
        };

        v2f vert(uint id : SV_VertexID)
        {
            v2f o;
            float2 uv = float2((id << 1) & 2, id & 2);
            o.pos = float4(uv * 2.0 - 1.0, 0.5, 1.0);
            return o;
        }

        float RawDepth(int2 px)
        {
            px = clamp(px, int2(0, 0), int2(_FieldTweaksScreenSize.xy) - 1);
            return _CameraDepthTexture.Load(int3(px, 0)).r;
        }

        bool IsBackground(float raw)
        {
        #if defined(UNITY_REVERSED_Z)
            return raw <= 0.0;
        #else
            return raw >= 1.0;
        #endif
        }

        float3 WorldPosition(int2 px, float raw)
        {
            float2 uv = (float2(px) + 0.5) / _FieldTweaksScreenSize.xy;
            float4 clip = float4(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0, raw, 1.0);
            float4 world = mul(_FieldTweaksInvViewProj, clip);
            return world.xyz / world.w;
        }

        float3 WorldPositionAt(int2 px)
        {
            return WorldPosition(px, RawDepth(px));
        }

        // 片側だけの差分は採らない。輪郭で前景と背景を結ぶ斜めの面ができる
        float3 NearerDelta(float3 center, float3 minus, float3 plus)
        {
            float3 forward = plus - center;
            float3 backward = center - minus;
            return dot(forward, forward) < dot(backward, backward) ? forward : backward;
        }

        float3 GeometricNormal(int2 px, float3 p)
        {
            float3 dx = NearerDelta(p, WorldPositionAt(px - int2(1, 0)), WorldPositionAt(px + int2(1, 0)));
            float3 dy = NearerDelta(p, WorldPositionAt(px - int2(0, 1)), WorldPositionAt(px + int2(0, 1)));
            float3 n = normalize(cross(dx, dy));
            return dot(n, p - _FieldTweaksCameraPos.xyz) > 0.0 ? -n : n;
        }

        float CascadeIndex(float3 p)
        {
            float3 c0 = p - _CascadeShadowSplitSpheres0.xyz;
            float3 c1 = p - _CascadeShadowSplitSpheres1.xyz;
            float3 c2 = p - _CascadeShadowSplitSpheres2.xyz;
            float3 c3 = p - _CascadeShadowSplitSpheres3.xyz;
            float4 d2 = float4(dot(c0, c0), dot(c1, c1), dot(c2, c2), dot(c3, c3));
            float4 w = float4(d2 < _CascadeShadowSplitSphereRadii);
            w.yzw = saturate(w.yzw - w.xyz);
            return 4.0 - dot(w, float4(4.0, 3.0, 2.0, 1.0));
        }

        float ShadowTap(float3 coord, float2 offset)
        {
            return _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, coord.xy + offset, coord.z);
        }

        // 影の強さと距離フェードを掛ける前の、0 (影) 〜 1 (光) の値
        float RawAttenuation(float3 p)
        {
            // カスケード 1 枚でも分割球で選ぶ形は採らない。URP はそのとき分割球を更新せず、古い値や初期値で行列を選んでしまう
            int cascade = _FieldTweaksCascadeCount > 1.5 ? (int)CascadeIndex(p) : 0;
            float3 coord = mul(_MainLightWorldToShadow[cascade], float4(p, 1.0)).xyz;
            if (coord.z <= 0.0 || coord.z >= 1.0)
            {
                return 1.0;
            }
            // ソフトシャドウの「中」「高」の読み方は採らない。ゲームは「低」で、中・高も 4 回読みで近似できる
            if (_MainLightShadowParams.y > 0.0)
            {
                float4 taps = float4(
                    ShadowTap(coord, _MainLightShadowOffset0.xy),
                    ShadowTap(coord, _MainLightShadowOffset0.zw),
                    ShadowTap(coord, _MainLightShadowOffset1.xy),
                    ShadowTap(coord, _MainLightShadowOffset1.zw));
                return dot(taps, 0.25);
            }
            return ShadowTap(coord, float2(0.0, 0.0));
        }

        float DistanceFade(float3 p)
        {
            float3 toCamera = p - _FieldTweaksCameraPos.xyz;
            return saturate(dot(toCamera, toCamera) * _MainLightShadowParams.z + _MainLightShadowParams.w);
        }

        // ゲームが色に掛けている係数 (1 = 影なし)
        float ShadowFactor(float attenuation, float fade)
        {
            float shadowed = 1.0 - _MainLightShadowParams.x * (1.0 - attenuation);
            return lerp(shadowed, 1.0, fade);
        }

        float CorrectionFactor(v2f i)
        {
            int2 px = int2(i.pos.xy);
            float raw = RawDepth(px);
            if (IsBackground(raw) || _FieldTweaksCharacterMask.Load(int3(px, 0)).r > 0.5)
            {
                return 1.0;
            }
            float3 p = WorldPosition(px, raw);
            float3 n = GeometricNormal(px, p);
            float ndl = dot(n, normalize(_MainLightPosition.xyz));
            float attenuation = RawAttenuation(p);
            float fade = DistanceFade(p);
            float fixedAttenuation = attenuation * smoothstep(_FieldTweaksFadeRange.x, _FieldTweaksFadeRange.y, ndl);
            float original = ShadowFactor(attenuation, fade);
            // 小さな値での割り算は採らない。影の強さ 1 の全影では元の色が黒で、係数が発散する
            if (original < 0.0001)
            {
                return 1.0;
            }
            return ShadowFactor(fixedAttenuation, fade) / original;
        }
        ENDCG

        // 0: 補正
        Pass
        {
            Blend DstColor Zero
            ColorMask RGB

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 frag(v2f i) : SV_Target
            {
                float factor = CorrectionFactor(i);
                return float4(factor, factor, factor, 1.0);
            }
            ENDCG
        }

        // 1: キャラクターのマスク。キャラクターの面が一番手前にある画素だけを含める
        Pass
        {
            // 裏面を省く形は採らない。髪や布の裏面だけが見える画素がマスクから抜ける
            Cull Off
            ZWrite Off
            ZTest Always

            CGPROGRAM
            #pragma vertex maskVert
            #pragma fragment maskFrag

            // 遮蔽を判定する奥行きの許容幅 (m)
            #define MASK_DEPTH_TOLERANCE 0.05

            float4 maskVert(float4 vertex : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(vertex);
            }

            float4 maskFrag(float4 pos : SV_POSITION) : SV_Target
            {
                // 深度バッファで遮蔽する形は採らない。マスクの描画先はカメラの深度と MSAA の設定が合わず、同じ深度を割り当てられない
                float scene = LinearEyeDepth(RawDepth(int2(pos.xy)));
                float self = LinearEyeDepth(pos.z);
                // 手前側だけの比較は採らない。髪や衣装の切り抜きの穴から見える背景までマスクに入り、そこで補正が抜ける
                clip(MASK_DEPTH_TOLERANCE - abs(scene - self));
                return float4(1.0, 1.0, 1.0, 1.0);
            }
            ENDCG
        }
    }
}
