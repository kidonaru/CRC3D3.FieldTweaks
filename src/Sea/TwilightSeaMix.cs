using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 朝夕の海の色を寄せる強さを、ゲームの時間帯の重みから決める
    /// </summary>
    internal static class TwilightSeaMix
    {
        private const float SunriseAlbedoScale = 0.5f;

        /// <summary>昼の色味を設定の色へ寄せる強さ。朝焼けと夕焼けの重みの和（0〜1）</summary>
        public static float DayTint(float sunriseWeight, float sunsetWeight)
            => Clamp01(sunriseWeight + sunsetWeight);

        /// <summary>テクスチャの色を補正の色へ寄せる強さ。夕焼けの重みに、朝焼けの重みの半分を足す（0〜1）</summary>
        public static float Albedo(float sunriseWeight, float sunsetWeight)
        {
            // 昼と朝夕が混ざる間だけ寄せる形は採らない。昼が 1 割残る 17:06 ごろも、昼が消えて夜が混ざる 17:30 ごろも海は緑に濁る
            // 朝焼けも夕焼けと同じ強さで寄せる形は採らない。ゲームの朝焼けの色は元から薄紫で、海が濃い紫になる
            return Clamp01(SunriseAlbedoScale * sunriseWeight + sunsetWeight);
        }

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
