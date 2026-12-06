using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 空のグラデーションの元のキーへ、昼・夕方・夜の色と朝夕の中間キーを順に掛ける
    /// </summary>
    internal static class SkyGradientKeys
    {
        /// <summary>
        /// 元のキーへ時間帯の色、朝夕の中間キーの順に掛けた列を返す。何も変わらなければ null を返す。
        /// bands の色が 1 つも無ければ時間帯の色を掛けない。dayMid と duskMid は 2 つとも渡すか 2 つとも null にし、null なら中間キーを足さない。
        /// original は書き換えない。original は時刻の昇順であること
        /// </summary>
        public static IReadOnlyList<SkyKey> Compose(IReadOnlyList<SkyKey> original, SkyBandColors bands, float strength, SkyKey? dayMid, SkyKey? duskMid)
        {
            var keys = original;
            if (bands.Any)
                keys = SkyBandKeys.Tint(keys, bands, strength);
            if (dayMid.HasValue && duskMid.HasValue)
            {
                // 中間キーを先に足して時間帯の色を後から掛ける形は採らない。緑の判定が、実際に混ざる書き換えた色ではなく元の色で行われ、足したキーが夕方や昼のキーと取り違えられる
                var withMidKeys = TwilightSkyKeys.InsertMidKeys(keys, dayMid.Value, duskMid.Value);
                if (withMidKeys != null)
                    keys = withMidKeys;
            }
            return SameKeys(keys, original) ? null : keys;
        }

        private static bool SameKeys(IReadOnlyList<SkyKey> a, IReadOnlyList<SkyKey> b)
        {
            if (a == null || b == null)
                return a == b;
            if (a.Count != b.Count)
                return false;
            for (var i = 0; i < a.Count; i++)
            {
                if (a[i].Time != b[i].Time || a[i].R != b[i].R || a[i].G != b[i].G || a[i].B != b[i].B)
                    return false;
            }
            return true;
        }
    }
}
