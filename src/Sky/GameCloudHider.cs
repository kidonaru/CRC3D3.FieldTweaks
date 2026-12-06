using System;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// スカイボックスの雲のテクスチャを透明なテクスチャへ差し替えてゲームの雲を隠し、元へ戻す
    /// </summary>
    internal sealed class GameCloudHider : IDisposable
    {
        private static readonly int CloudTexId = Shader.PropertyToID("_CloudTex");

        private Texture2D _clearTexture;
        private Material _target;
        private Texture _original;

        /// <summary>いま雲を隠しているスカイボックスのマテリアル。隠していなければ null</summary>
        public Material Target => _target;

        /// <summary>
        /// skybox の雲を隠す。何度呼んでも同じ結果になる。対象が前と違えば前の対象を戻してから隠し、
        /// 対象の雲のテクスチャがほかの誰かに差し替えられていれば、それを元のテクスチャとして覚え直して隠す
        /// </summary>
        public void Hide(Material skybox)
        {
            if (_target != skybox)
                Restore();
            if (_clearTexture == null)
                _clearTexture = CreateClearTexture();

            var current = skybox.GetTexture(CloudTexId);
            if (_target == skybox && current == _clearTexture)
                return;
            _target = skybox;
            _original = current;
            skybox.SetTexture(CloudTexId, _clearTexture);
        }

        /// <summary>
        /// 隠した雲を元のテクスチャへ戻す。何度呼んでもよい。
        /// 対象が破棄されたか、雲のテクスチャがほかの誰かに差し替えられた後なら、対象には触らない
        /// </summary>
        public void Restore()
        {
            if (_target != null && _target.GetTexture(CloudTexId) == _clearTexture)
                _target.SetTexture(CloudTexId, _original);
            _target = null;
            _original = null;
        }

        /// <summary>雲を戻し、透明なテクスチャを破棄する。複数回呼び出してよい</summary>
        public void Dispose()
        {
            Restore();
            if (_clearTexture != null)
            {
                UnityEngine.Object.Destroy(_clearTexture);
                _clearTexture = null;
            }
        }

        private static Texture2D CreateClearTexture()
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "FieldTweaks.ClearCloud",
                hideFlags = HideFlags.HideAndDontSave,
            };
            // rgb を 0 にする形は採らない。曇りの日はゲームがアルファ 0 の所にも雲の色を乗せ、その色にテクスチャの rgb を掛けるので、雲の切れ間が黒くなる
            texture.SetPixel(0, 0, new Color(1f, 1f, 1f, 0f));
            texture.Apply(false, true);
            return texture;
        }
    }
}
