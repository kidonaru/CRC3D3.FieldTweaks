using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 夜の深さ・曇り・設定の明るさから、星の明るさに掛ける係数を決める
    /// </summary>
    internal static class StarVisibility
    {
        /// <summary>夜の重みがこの値以下の間（薄明の前半）は星を出さない</summary>
        public const float FadeStart = 0.3f;

        /// <summary>
        /// 星の明るさに掛ける係数を返す。0 以下ならそのフレームは星を描かない。
        /// nightWeight は夜と深夜の重みの和（0〜1）、cloudyWeight は 0（晴れ）〜1（曇り）
        /// </summary>
        public static float Resolve(float nightWeight, float cloudyWeight, float brightness)
        {
            var clear = 1f - Clamp01(cloudyWeight);
            return SmoothStep(FadeStart, 1f, nightWeight) * clear * Math.Max(brightness, 0f);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            var t = Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
