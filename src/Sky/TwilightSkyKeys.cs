using System;
using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>グラデーションの色キー 1 つ。色は sRGB（0〜1）</summary>
    internal readonly struct SkyKey
    {
        public readonly float Time;
        public readonly float R;
        public readonly float G;
        public readonly float B;

        public SkyKey(float time, float r, float g, float b)
        {
            Time = time;
            R = r;
            G = g;
            B = b;
        }
    }

    /// <summary>
    /// 空のグラデーションで、隣り合うキーの間を直線で混ぜると緑に濁る区間を見つけ、間にキーを足す
    /// </summary>
    internal static class TwilightSkyKeys
    {
        /// <summary>Unity の Gradient が持てる色キーの上限</summary>
        public const int MaxKeys = 8;

        /// <summary>緑とみなす Oklch の色相の範囲（度）</summary>
        public const float GreenHueMin = 115f;
        public const float GreenHueMax = 175f;

        /// <summary>暗いと緑がかって見える黄色（オリーブ）の、Oklch の色相の下限（度）。上限は GreenHueMin</summary>
        public const float OliveHueMin = 70f;

        /// <summary>黄色の色相でも、Oklab の明度がこれ未満ならオリーブとみなし、緑に数える</summary>
        public const float OliveLightnessMax = 0.65f;

        /// <summary>両端の暗い方の Oklab の明度がこれ未満の区間は、夜側の区間とみなす</summary>
        public const float NightLightnessMax = 0.35f;

        /// <summary>これ未満の彩度は無彩色とみなし、緑に数えない</summary>
        public const float MinChroma = 0.03f;

        /// <summary>
        /// 区間の中点が緑になるところへ、その中点の時刻でキーを足した列を返す。
        /// 足す色は、夜側の区間なら duskMid、それ以外は dayMid。
        /// 足す区間が無いか、足すとキーが MaxKeys を超えるなら null を返す。keys は時刻の昇順であること
        /// </summary>
        public static List<SkyKey> InsertMidKeys(IReadOnlyList<SkyKey> keys, SkyKey dayMid, SkyKey duskMid)
        {
            if (keys == null || keys.Count < 2)
                return null;

            var result = new List<SkyKey>(keys.Count + 1);
            var inserted = 0;
            for (var i = 0; i < keys.Count; i++)
            {
                result.Add(keys[i]);
                if (i + 1 >= keys.Count)
                    break;
                var a = keys[i];
                var b = keys[i + 1];
                if (!IsGreenish((a.R + b.R) * 0.5f, (a.G + b.G) * 0.5f, (a.B + b.B) * 0.5f))
                    continue;
                var mid = Math.Min(Lightness(a), Lightness(b)) < NightLightnessMax ? duskMid : dayMid;
                result.Add(new SkyKey((a.Time + b.Time) * 0.5f, mid.R, mid.G, mid.B));
                inserted++;
            }

            if (inserted == 0 || result.Count > MaxKeys)
                return null;
            return result;
        }

        /// <summary>sRGB の色が、彩度を持った緑か、暗い黄色（オリーブ）に見えるかを返す</summary>
        public static bool IsGreenish(float r, float g, float b)
        {
            ToOklab(r, g, b, out var lightness, out var a, out var bb);
            var chroma = Math.Sqrt(a * a + bb * bb);
            if (chroma < MinChroma)
                return false;
            var hue = Math.Atan2(bb, a) * 180.0 / Math.PI;
            if (hue < 0)
                hue += 360.0;
            if (hue >= GreenHueMin && hue <= GreenHueMax)
                return true;
            return hue >= OliveHueMin && hue < GreenHueMin && lightness < OliveLightnessMax;
        }

        private static double Lightness(SkyKey key)
        {
            ToOklab(key.R, key.G, key.B, out var lightness, out _, out _);
            return lightness;
        }

        private static void ToOklab(float r, float g, float b, out double lightness, out double a, out double bb)
        {
            // sRGB のまま色相を測る形は採らない。HSV の色相は明るさで偏り、橙と水色の中間の黄緑と緑を分けられない
            var lr = ToLinear(r);
            var lg = ToLinear(g);
            var lb = ToLinear(b);
            var l = Math.Pow(0.4122214708 * lr + 0.5363325363 * lg + 0.0514459929 * lb, 1.0 / 3.0);
            var m = Math.Pow(0.2119034982 * lr + 0.6806995451 * lg + 0.1073969566 * lb, 1.0 / 3.0);
            var s = Math.Pow(0.0883024619 * lr + 0.2817188376 * lg + 0.6299787005 * lb, 1.0 / 3.0);
            lightness = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
            a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
            bb = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;
        }

        private static double ToLinear(float c)
        {
            var v = Math.Max(0.0, Math.Min(1.0, c));
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }
}
