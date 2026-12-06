using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 星のパスへ 1 フレームぶん渡す値。積む直前に作る
    /// </summary>
    internal struct StarFieldFrame
    {
        /// <summary>星の明るさに掛ける係数（StarVisibility.Resolve の値。0 より大きい）</summary>
        public float Visibility;

        /// <summary>星の量（0〜1）</summary>
        public float Density;

        /// <summary>星の色づきの強さ（0〜1）。0 で白だけ</summary>
        public float ColorSpread;

        /// <summary>ワールドの向きを、星が止まって見える天球の向きへ回す回転</summary>
        public Quaternion WorldToCelestial;

        /// <summary>月の向き（ワールド座標）</summary>
        public Vector3 MoonDirection;

        /// <summary>スカイボックスの雲のテクスチャ。濃さはアルファに入っている。雲なしのときは白</summary>
        public Texture CloudTexture;

        /// <summary>雲のテクスチャのスケール (xy) とオフセット (zw)</summary>
        public Vector4 CloudScaleOffset;

        /// <summary>雲の濃さが出始めるアルファと、濃さが 1 になるアルファ。雲なしのときはアルファが届かない範囲</summary>
        public Vector2 CloudAlphaRange;

        /// <summary>雲が出始める視線の高さ（向きの y）と、出きる高さ</summary>
        public Vector2 CloudHeightRange;
    }
}
