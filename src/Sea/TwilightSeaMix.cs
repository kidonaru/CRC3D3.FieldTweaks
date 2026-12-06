using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 朝夕の海の色を寄せる強さを、ゲームの時間帯の重みから決める
    /// </summary>
    internal static class TwilightSeaMix
    {
        /// <summary>昼の色味を設定の色へ寄せる強さ。朝焼けと夕焼けの重みの和（0〜1）</summary>
        public static float DayTint(float sunriseWeight, float sunsetWeight)
            => Clamp01(sunriseWeight + sunsetWeight);

        /// <summary>
        /// テクスチャの色を補正の色へ寄せる強さ。昼と朝夕が半々に混ざる時刻で 1、どちらかだけなら 0
        /// </summary>
        public static float Albedo(float dayWeight, float sunriseWeight, float sunsetWeight)
        {
            // 朝夕の重みだけで寄せる形は採らない。夕焼けだけの時刻（17:12 ごろ）の橙の海まで赤紫にくすむ
            return Clamp01(4f * dayWeight * (sunriseWeight + sunsetWeight));
        }

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
