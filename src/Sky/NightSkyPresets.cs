using System;
using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 夜空の真上と地平の色の組に、選ぶための名前を付けたもの。色の Time は使わない
    /// </summary>
    internal readonly struct NightSkyPreset
    {
        public readonly string Name;
        public readonly SkyKey Top;
        public readonly SkyKey Horizon;

        public NightSkyPreset(string name, SkyKey top, SkyKey horizon)
        {
            Name = name;
            Top = top;
            Horizon = horizon;
        }
    }

    /// <summary>
    /// 夜空の色のプリセットの一覧と、いまの色がどのプリセットかの判定
    /// </summary>
    internal static class NightSkyPresets
    {
        /// <summary>同じ色とみなす差の上限。設定ファイルは色を 8 ビットで保存するので、読み直した色はプリセットからこの半分までずれる</summary>
        public const float MatchTolerance = 1f / 255f;

        /// <summary>先頭が設定の既定の色</summary>
        public static readonly IReadOnlyList<NightSkyPreset> All = new[]
        {
            new NightSkyPreset("紫", new SkyKey(0f, 0.08f, 0.14f, 0.21f), new SkyKey(0f, 0.33f, 0.32f, 0.38f)),
            new NightSkyPreset("青", new SkyKey(0f, 0.025f, 0.055f, 0.17f), new SkyKey(0f, 0.095f, 0.19f, 0.385f)),
        };

        public static NightSkyPreset Default => All[0];

        /// <summary>真上と地平の両方が一致するプリセットの位置を返す。どれとも一致しなければ -1</summary>
        public static int IndexOf(SkyKey top, SkyKey horizon)
        {
            for (var i = 0; i < All.Count; i++)
            {
                if (Matches(All[i].Top, top) && Matches(All[i].Horizon, horizon))
                    return i;
            }
            return -1;
        }

        private static bool Matches(SkyKey a, SkyKey b)
        {
            return Math.Abs(a.R - b.R) < MatchTolerance
                && Math.Abs(a.G - b.G) < MatchTolerance
                && Math.Abs(a.B - b.B) < MatchTolerance;
        }
    }
}
