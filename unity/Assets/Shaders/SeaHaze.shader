// 島の海面の、見えている端に近い所を地平の空の色へかすませる
Shader "CRC3D3/FieldTweaks/SeaHaze"
{
    Properties
    {
        // 海の端でのかすみの濃さ。プラグインが設定の値で上書きする
        _SeaHaze ("Haze", Range(0, 1)) = 0.9
        // かすみの帯の幅 (見下ろす角度の正弦)。プラグインが設定の値で上書きする
        _SeaHazeBand ("Haze Band (sin)", Float) = 0.07
        // 海のメッシュのワールドでの範囲 (xMin, zMin, xMax, zMax)。プラグインが上書きする
        _SeaHazeBounds ("Sea Bounds", Vector) = (-1020, -720, 1020, 720)
    }

    SubShader
    {
        // 不透明のキューは採らない。不透明物の直後に走る距離フォグが、かすみごと海をフォグの色へ沈める
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            // 深度の完全一致には頼らない。ゲームのシェーダーと頂点の計算順が違うと、同じメッシュでも深度が 1 段ずれて縞になる
            Offset -1, -1

            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // プラグインが毎フレーム配る。rgb: 水平線近くの空の色
            float4 _FieldTweaksSeaSky;

            float _SeaHaze;
            float _SeaHazeBand;
            float4 _SeaHazeBounds;

            // かすみが帯の中で薄れる速さ。大きいほど、濃い所が海の端へ寄る
            #define HAZE_FALLOFF 2.0
            // 視線が軸と平行なときに、範囲との交点の計算で 0 で割らないための下限
            #define RAY_DIR_MIN 1e-5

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

            // カメラから水平の向き rayDir に見たとき、海が見えなくなる所 (メッシュの端か遠方面) を見下ろす角度の正弦
            float SeaEndSin(float2 rayDir, float camHeight)
            {
                float2 safeDir = float2(
                    abs(rayDir.x) < RAY_DIR_MIN ? RAY_DIR_MIN : rayDir.x,
                    abs(rayDir.y) < RAY_DIR_MIN ? RAY_DIR_MIN : rayDir.y);
                float2 exitBoundary = lerp(_SeaHazeBounds.xy, _SeaHazeBounds.zw, step(0.0, safeDir));
                float2 boundaryDist = (exitBoundary - _WorldSpaceCameraPos.xz) / safeDir;
                float endDist = min(boundaryDist.x, boundaryDist.y);

                float3 camForward = -UNITY_MATRIX_V[2].xyz;
                float forwardRate = dot(float3(rayDir.x, 0.0, rayDir.y), camForward);
                if (forwardRate > RAY_DIR_MIN)
                {
                    float farPlaneDist = (_ProjectionParams.z + camHeight * camForward.y) / forwardRate;
                    endDist = min(endDist, farPlaneDist);
                }

                return camHeight / sqrt(endDist * endDist + camHeight * camHeight);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 toCamera = _WorldSpaceCameraPos - i.worldPos;
                float camHeight = max(toCamera.y, 0.0001);
                // 距離で濃くする形は採らない。高い所から見下ろすと、海の全体が白く濁る
                // 真の水平線を基準にする形は採らない。海のメッシュは水平線の手前で終わり、高い所から見るほど端にかすみが届かず、端が硬い線で残る
                float endSin = SeaEndSin(normalize(-toCamera.xz), camHeight);
                float below = saturate((toCamera.y / length(toCamera) - endSin) / _SeaHazeBand);
                return float4(_FieldTweaksSeaSky.rgb, _SeaHaze * pow(1.0 - below, HAZE_FALLOFF));
            }
            ENDCG
        }
    }
}
