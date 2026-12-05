// ライトマップのテクスチャの彩度を変えて、複製の RenderTexture へ写す Blit 用のパス
Shader "Hidden/CRC3D3/FieldTweaks/LightmapSaturation"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        // 1 で元のまま、0 で無彩色
        _Saturation ("Saturation", Float) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Saturation;

            float4 frag(v2f_img i) : SV_Target
            {
                float4 color = tex2D(_MainTex, i.uv);
                float l = dot(color.rgb, float3(0.2126, 0.7152, 0.0722));
                color.rgb = max(0.0, l + (color.rgb - l) * _Saturation);
                return color;
            }
            ENDCG
        }
    }
}
