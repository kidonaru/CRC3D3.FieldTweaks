using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 雲のパスへ 1 フレームぶん渡す値。積む直前に作る
    /// </summary>
    internal struct CloudLayerFrame
    {
        /// <summary>光源へ向かう向き（ワールド座標、正規化済み）</summary>
        public Vector3 LightDirection;

        /// <summary>光の強さ（0〜1）</summary>
        public float LightStrength;

        /// <summary>真なら太陽、偽なら月で照らす</summary>
        public bool IsSun;

        /// <summary>光の色（スカイボックスの太陽か月の色）</summary>
        public Color LightColor;

        /// <summary>スカイボックスの雲の色</summary>
        public Color CloudColor;

        /// <summary>スカイボックスの真上の色</summary>
        public Color TopColor;

        /// <summary>スカイボックスの地平の色</summary>
        public Color EquatorColor;

        /// <summary>雲の量（0〜1。CloudCoverage.Resolve の値）</summary>
        public float Coverage;

        /// <summary>雲を流す時間（秒）</summary>
        public float Time;
    }
}
