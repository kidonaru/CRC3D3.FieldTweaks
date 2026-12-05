using System;
using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 空のグラデーションの夜のキーを、指定の色へ寄せる
    /// </summary>
    internal static class NightSkyKeys
    {
        /// <summary>
        /// 時刻が一番小さいキー（先頭）の色だけを night へ strength の割合で寄せた新しい列を返す。
        /// strength は 0〜1 に丸め、時刻は変えない。keys は書き換えない。keys が null か空ならそのまま返す。keys は時刻の昇順であること
        /// </summary>
        public static IReadOnlyList<SkyKey> Tint(IReadOnlyList<SkyKey> keys, SkyKey night, float strength)
        {
            if (keys == null || keys.Count == 0)
                return keys;

            var t = Math.Max(0f, Math.Min(1f, strength));
            var result = new SkyKey[keys.Count];
            for (var i = 0; i < keys.Count; i++)
                result[i] = keys[i];
            var first = keys[0];
            result[0] = new SkyKey(first.Time, Lerp(first.R, night.R, t), Lerp(first.G, night.G, t), Lerp(first.B, night.B, t));
            return result;
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }
    }
}
