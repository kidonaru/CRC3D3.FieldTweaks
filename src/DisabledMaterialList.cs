using System;
using System.Collections.Generic;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 差し替えを止めているマテリアル名の一覧を、設定ファイルの 1 つの値として読み書きする
    /// </summary>
    public static class DisabledMaterialList
    {
        /// <summary>
        /// 名前の区切り。Windows のファイル名に使えない文字なので、ファイル名から決まるマテリアル名とは重ならない
        /// </summary>
        public const char Separator = '|';

        /// <summary>
        /// 設定の値を名前の集合にする。null と空文字は空の集合になり、空の要素は捨てる。名前は大文字と小文字を区別する
        /// </summary>
        public static HashSet<string> Parse(string text)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text))
                return names;
            foreach (var name in text.Split(Separator))
            {
                if (name.Length > 0)
                    names.Add(name);
            }
            return names;
        }

        /// <summary>
        /// 名前の集まりを設定の値にする。同じ集合からはいつも同じ文字列になる
        /// </summary>
        public static string Format(IEnumerable<string> names)
        {
            var sorted = new SortedSet<string>(names, StringComparer.Ordinal);
            return string.Join(Separator.ToString(), sorted);
        }
    }
}
