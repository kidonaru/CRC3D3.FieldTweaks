using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// ライトマップの掛け色の彩度と明るさを変える。色はマテリアルに入っている値のまま（0〜1 を超えてもよい）扱う
    /// </summary>
    internal static class LightmapColorAdjust
    {
        /// <summary>輝度の重み（Rec. 709）</summary>
        public const float LuminanceR = 0.2126f;
        public const float LuminanceG = 0.7152f;
        public const float LuminanceB = 0.0722f;

        /// <summary>
        /// 元の輝度を基準に彩度を saturation 倍にし、全チャンネルに brightness を掛けた色を返す。
        /// saturation は 1 で元のまま・0 で無彩色、brightness は 1 で元のまま。結果の負の値は 0 に丸める
        /// </summary>
        public static (float R, float G, float B) Adjust(float r, float g, float b, float saturation, float brightness)
        {
            var luminance = LuminanceR * r + LuminanceG * g + LuminanceB * b;
            return (
                Scale(r, luminance, saturation, brightness),
                Scale(g, luminance, saturation, brightness),
                Scale(b, luminance, saturation, brightness));
        }

        /// <summary>青が赤より強い色なら true を返す。白や無彩色、橙や黄などの暖色は false になる</summary>
        public static bool IsBluish(float r, float b)
        {
            return b > r;
        }

        private static float Scale(float channel, float luminance, float saturation, float brightness)
        {
            return Math.Max(0f, (luminance + (channel - luminance) * saturation) * brightness);
        }
    }
}
