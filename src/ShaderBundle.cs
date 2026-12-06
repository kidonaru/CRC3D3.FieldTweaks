using System;
using System.IO;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>各機能で共有するシェーダーバンドルを所有する。</summary>
    internal sealed class ShaderBundle : IDisposable
    {
        private const string FeatureNames = "かすめ角の影の補正・海面の波・水平線のかすみ・夜のライトマップのテクスチャの彩度調整・星・雲";

        private AssetBundle _bundle;

        private ShaderBundle() { }

        public bool IsLoaded => _bundle != null;

        /// <summary>バンドルを読み込む。失敗時はログを1回出し、空のインスタンスを返す。</summary>
        public static ShaderBundle Load(string path)
        {
            var result = new ShaderBundle();
            try
            {
                if (!File.Exists(path))
                {
                    Plugin.Log.LogError($"シェーダーバンドルが無いため、シェーダーを使う機能（{FeatureNames}）を止めます: {path}");
                    return result;
                }
                result._bundle = AssetBundle.LoadFromFile(path);
                if (result._bundle == null)
                    Plugin.Log.LogError($"シェーダーバンドルを読めないため、シェーダーを使う機能（{FeatureNames}）を止めます: {path}");
            }
            catch (Exception e)
            {
                // 例外を外へ出す形は採らない。Plugin.Awake が止まり、テクスチャの差し替えまで動かなくなる
                Plugin.Log.LogError($"シェーダーバンドルの読み込みで例外が出たため、シェーダーを使う機能（{FeatureNames}）を止めます: {path} ({e})");
            }
            return result;
        }

        /// <summary>名前が一致する対応済みのシェーダーを返す。見つからなければ null を返す。</summary>
        public Shader Find(string shaderName)
        {
            if (!IsLoaded)
                return null;
            foreach (var shader in _bundle.LoadAllAssets<Shader>())
            {
                if (shader != null && shader.name == shaderName && shader.isSupported)
                    return shader;
            }
            return null;
        }

        /// <summary>バンドルと読み込んだアセットを解放する。複数回呼び出してよい。</summary>
        public void Dispose()
        {
            var bundle = _bundle;
            _bundle = null;
            if (bundle != null)
                bundle.Unload(true);
        }
    }
}
