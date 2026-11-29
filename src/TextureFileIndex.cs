using System;
using System.Collections.Generic;
using System.IO;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 差し替え用の画像ファイルを、対象のマテリアル名から引けるようにする
    /// </summary>
    public static class TextureFileIndex
    {
        private const string TextureExtension = ".png";

        /// <summary>
        /// ファイルパスの一覧から「マテリアル名 → ファイルパス」の対応を作る。
        /// マテリアル名は拡張子を除いたファイル名で、大文字と小文字を区別する。PNG 以外は無視する
        /// </summary>
        public static Dictionary<string, string> Build(IEnumerable<string> filePaths)
        {
            var index = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in filePaths)
            {
                if (!string.Equals(Path.GetExtension(path), TextureExtension, StringComparison.OrdinalIgnoreCase))
                    continue;
                var materialName = Path.GetFileNameWithoutExtension(path);
                if (materialName.Length == 0)
                    continue;
                index[materialName] = path;
            }
            return index;
        }
    }
}
