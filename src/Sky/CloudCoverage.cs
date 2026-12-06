using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 設定の雲の量と曇りの重みから、シェーダーへ渡す雲の量を決める
    /// </summary>
    internal static class CloudCoverage
    {
        /// <summary>曇りきったときの雲の量。設定がこれより多ければ設定のまま</summary>
        public const float OvercastCoverage = 0.8f;

        /// <summary>
        /// シェーダーへ渡す雲の量（0〜1）を返す。cloudyWeight は 0（晴れ）〜1（曇り）で、範囲外は切り詰める。
        /// 曇るほど雲が減ることはない
        /// </summary>
        public static float Resolve(float coverage, float cloudyWeight)
        {
            var overcast = Math.Max(coverage, OvercastCoverage);
            var weight = Math.Max(0f, Math.Min(1f, cloudyWeight));
            return coverage + (overcast - coverage) * weight;
        }
    }
}
