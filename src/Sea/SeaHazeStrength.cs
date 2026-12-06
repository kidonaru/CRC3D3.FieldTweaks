namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 時間帯ごとのかすみの濃さを、ゲームの時間帯の重みで混ぜる
    /// </summary>
    internal static class SeaHazeStrength
    {
        /// <summary>
        /// いまのかすみの濃さを返す。重みはゲームの昼・朝焼け・夕焼け・夜・深夜の重み。
        /// 朝焼けと夕焼けは朝夕の濃さを、夜と深夜は夜の濃さを使う。重みの合計が 0 以下なら昼の濃さを返す
        /// </summary>
        public static float Resolve(
            float dayWeight, float sunriseWeight, float sunsetWeight, float nightWeight, float midnightWeight,
            float day, float twilight, float night)
        {
            var twilightWeight = sunriseWeight + sunsetWeight;
            var darkWeight = nightWeight + midnightWeight;
            var total = dayWeight + twilightWeight + darkWeight;
            if (total <= 0f)
                return day;
            // 重みの合計で割らない形は採らない。ゲームの重みの合計が 1 からずれた時刻に、かすみが濃くも薄くもなる
            return (dayWeight * day + twilightWeight * twilight + darkWeight * night) / total;
        }
    }
}
