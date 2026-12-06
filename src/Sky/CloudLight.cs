using System;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 雲を照らす光源（太陽か月か）と、その光の強さ
    /// </summary>
    internal readonly struct CloudLight
    {
        /// <summary>太陽の高さ（向きの y）がこれより上なら太陽で照らし、以下なら月で照らす</summary>
        public const float SwitchHeight = -0.12f;

        /// <summary>太陽の光が強さ 1 になる太陽の高さ</summary>
        public const float SunFullHeight = -0.02f;

        /// <summary>月の光が強さ 1 になる太陽の高さ</summary>
        public const float MoonFullHeight = -0.22f;

        /// <summary>真なら太陽、偽なら月で照らす</summary>
        public readonly bool IsSun;

        /// <summary>光の強さ（0〜1）。太陽と月が切り替わる高さでは 0</summary>
        public readonly float Strength;

        private CloudLight(bool isSun, float strength)
        {
            IsSun = isSun;
            Strength = strength;
        }

        /// <summary>
        /// 太陽の高さ（光源へ向かう向きの y）から、雲を照らす光源と強さを決める
        /// </summary>
        public static CloudLight Resolve(float sunHeight)
        {
            return sunHeight > SwitchHeight
                ? new CloudLight(true, SmoothStep(SwitchHeight, SunFullHeight, sunHeight))
                : new CloudLight(false, SmoothStep(SwitchHeight, MoonFullHeight, sunHeight));
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            var t = Math.Max(0f, Math.Min(1f, (x - edge0) / (edge1 - edge0)));
            return t * t * (3f - 2f * t);
        }
    }
}
