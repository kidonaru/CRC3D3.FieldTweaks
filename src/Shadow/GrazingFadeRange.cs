using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 面の法線と光の向きの内積について、これ以下なら全影にする値（Start）と、これより大きければ補正しない値（End）の組。
    /// <see cref="Resolve"/> で作った値は必ず有限で、[-1, 1] に収まり、End - Start が <see cref="MinWidth"/> 以上になる
    /// </summary>
    public readonly struct GrazingFadeRange
    {
        public const float DefaultStart = 0f;
        public const float DefaultEnd = 0.15f;
        public const float MinWidth = 0.01f;

        public readonly float Start;
        public readonly float End;

        private GrazingFadeRange(float start, float end)
        {
            Start = start;
            End = end;
        }

        /// <summary>
        /// 設定値をシェーダーの smoothstep に渡せる範囲へ直す。NaN・無限大は、その側だけ既定値に置き換える
        /// </summary>
        public static GrazingFadeRange Resolve(float start, float end)
        {
            if (!float.IsFinite(start)) start = DefaultStart;
            if (!float.IsFinite(end)) end = DefaultEnd;

            start = Math.Clamp(start, -1f, 1f - MinWidth);
            end = Math.Clamp(end, start + MinWidth, 1f);
            return new GrazingFadeRange(start, end);
        }
    }
}
