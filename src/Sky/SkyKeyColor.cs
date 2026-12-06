using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 設定の色（Color）と、空の色の計算に使う SkyKey を相互に変換する
    /// </summary>
    internal static class SkyKeyColor
    {
        /// <summary>色を、Time が 0 の SkyKey にする。アルファは捨てる</summary>
        public static SkyKey ToKey(Color color)
        {
            return new SkyKey(0f, color.r, color.g, color.b);
        }

        /// <summary>SkyKey の色を、不透明な Color にする</summary>
        public static Color ToColor(SkyKey key)
        {
            return new Color(key.R, key.G, key.B, 1f);
        }
    }
}
