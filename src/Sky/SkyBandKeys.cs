using System;
using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>空の色を寄せる先の、昼・夕方・夜の色。null の時間帯は変えない</summary>
    internal readonly struct SkyBandColors
    {
        public readonly SkyKey? Day;
        public readonly SkyKey? Sunset;
        public readonly SkyKey? Night;

        public SkyBandColors(SkyKey? day, SkyKey? sunset, SkyKey? night)
        {
            Day = day;
            Sunset = sunset;
            Night = night;
        }

        /// <summary>どれか 1 つでも色があるか</summary>
        public bool Any => Day.HasValue || Sunset.HasValue || Night.HasValue;
    }

    /// <summary>
    /// 空のグラデーションの昼・夕方・夜のキーを、指定の色へ寄せる
    /// </summary>
    internal static class SkyBandKeys
    {
        /// <summary>ゲームの空のグラデーションで、太陽が地平にあるときの時刻（太陽の高さの内積を 0〜1 へ写した値）</summary>
        public const float HorizonTime = 0.5f;

        /// <summary>
        /// 各時間帯のキーの色を strength の割合で寄せた新しい列を返す。
        /// 夜は先頭のキー、夕方は 2 番目以降で時刻が HorizonTime に一番近いキー、昼は夕方より後ろのキー。
        /// 昼のキーが複数あるときは、夕方の次のキーを寄せたのと同じだけ後ろのキーも動かし、色は 0〜1 に丸める。
        /// strength は 0〜1 に丸め、時刻は変えない。keys は書き換えない。keys が null か空ならそのまま返す。keys は時刻の昇順であること
        /// </summary>
        public static IReadOnlyList<SkyKey> Tint(IReadOnlyList<SkyKey> keys, SkyBandColors bands, float strength)
        {
            if (keys == null || keys.Count == 0)
                return keys;

            var t = Math.Max(0f, Math.Min(1f, strength));
            var result = new SkyKey[keys.Count];
            for (var i = 0; i < keys.Count; i++)
                result[i] = keys[i];

            if (bands.Night.HasValue)
                result[0] = Lerp(keys[0], bands.Night.Value, t);
            if (keys.Count < 2)
                return result;

            var sunset = SunsetIndex(keys);
            if (bands.Sunset.HasValue)
                result[sunset] = Lerp(keys[sunset], bands.Sunset.Value, t);

            var firstDay = sunset + 1;
            if (bands.Day.HasValue && firstDay < keys.Count)
            {
                // 昼のキーをすべて同じ色へ寄せる形は採らない。ゲームの色のままの既定でも、日が高いときのキーの色が変わる
                var moved = Lerp(keys[firstDay], bands.Day.Value, t);
                var dr = moved.R - keys[firstDay].R;
                var dg = moved.G - keys[firstDay].G;
                var db = moved.B - keys[firstDay].B;
                for (var i = firstDay; i < keys.Count; i++)
                    result[i] = new SkyKey(keys[i].Time, Clamp01(keys[i].R + dr), Clamp01(keys[i].G + dg), Clamp01(keys[i].B + db));
            }
            return result;
        }

        private static int SunsetIndex(IReadOnlyList<SkyKey> keys)
        {
            var best = 1;
            for (var i = 2; i < keys.Count; i++)
            {
                if (Math.Abs(keys[i].Time - HorizonTime) < Math.Abs(keys[best].Time - HorizonTime))
                    best = i;
            }
            return best;
        }

        private static SkyKey Lerp(SkyKey from, SkyKey to, float t)
        {
            return new SkyKey(from.Time, from.R + (to.R - from.R) * t, from.G + (to.G - from.G) * t, from.B + (to.B - from.B) * t);
        }

        private static float Clamp01(float v)
        {
            return Math.Max(0f, Math.Min(1f, v));
        }
    }
}
