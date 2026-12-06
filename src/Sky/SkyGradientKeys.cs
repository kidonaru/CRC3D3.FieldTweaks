using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 空のグラデーションの元のキーへ、夜の色と朝夕の中間キーを順に掛ける
    /// </summary>
    internal static class SkyGradientKeys
    {
        /// <summary>
        /// 元のキーへ夜の色、朝夕の中間キーの順に掛けた列を返す。何も変わらなければ null を返す。
        /// night が null なら夜の色を掛けない。dayMid と duskMid は 2 つとも渡すか 2 つとも null にし、null なら中間キーを足さない。
        /// original は書き換えない。original は時刻の昇順であること
        /// </summary>
        public static IReadOnlyList<SkyKey> Compose(IReadOnlyList<SkyKey> original, SkyKey? night, float nightStrength, SkyKey? dayMid, SkyKey? duskMid)
        {
            var keys = original;
            if (night.HasValue)
                keys = NightSkyKeys.Tint(keys, night.Value, nightStrength);
            if (dayMid.HasValue && duskMid.HasValue)
            {
                // 中間キーを先に足して夜の色を後から掛ける形は採らない。緑の判定が、実際に混ざる書き換えた夜の色ではなく元の夜の色で行われる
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
