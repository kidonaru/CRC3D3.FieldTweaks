namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 設定の夜の彩度と雲を照らす光源から、いまの雲の色へ掛ける彩度を決める
    /// </summary>
    internal static class CloudNightSaturation
    {
        /// <summary>
        /// 雲の色へ掛ける彩度（0 で無彩色、1 でゲームの色のまま）を返す。
        /// 太陽の光が強さ 1 の間は 1 で、太陽の光が弱まるほど設定の値へ近づき、月が照らす間は設定の値になる
        /// </summary>
        public static float Resolve(float nightSaturation, CloudLight light)
        {
            // 月の光の強さを夜の重みにする形は採らない。ゲームの雲の色は月の光が強まる前に夜の青になり、日没の直後だけ青い雲が出る
            var night = light.IsSun ? 1f - light.Strength : 1f;
            return 1f + (nightSaturation - 1f) * night;
        }
    }
}
