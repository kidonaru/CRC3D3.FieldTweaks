using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 背景のマテリアルが読む夜用に焼かれたライトマップのテクスチャのうち、設定で名前を挙げたものを、彩度を変えた複製へ差し替える
    /// </summary>
    internal sealed class NightLightmapTextureFeature : IDisposable
    {
        internal const string ShaderName = "Hidden/CRC3D3/FieldTweaks/LightmapSaturation";
        private const string LightMapKeyword = "_USE_LIGHT_MAP_TEX";
        private const string CopyNameSuffix = "_adjusted";
        private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        // 無印の _LightMap* は採らない。背景のシェーダーが実際に読むのは _Hide_ 側で、無印を書き換えても画面は変わらない
        private static readonly int[] SlotIds =
        {
            Shader.PropertyToID("_Hide_LightMap"),
            Shader.PropertyToID("_Hide_LightMapNight"),
            Shader.PropertyToID("_Hide_LightMapSunrise"),
            Shader.PropertyToID("_Hide_LightMapSunset"),
            Shader.PropertyToID("_Hide_LightMapMidnight"),
        };

        private readonly Settings _settings;
        private readonly ScanSchedule _schedule = new ScanSchedule();
        private readonly Dictionary<Texture, RenderTexture> _adjusted = new Dictionary<Texture, RenderTexture>();
        private readonly Dictionary<Material, Texture[]> _originals = new Dictionary<Material, Texture[]>();
        private Material _blit;
        private float? _blitSaturation;
        private string _targetText;

        /// <summary>shader が null なら何もせず、ログも出さない。シェーダーの所有権は呼び出し元に残る</summary>
        public NightLightmapTextureFeature(Settings settings, Shader shader)
        {
            _settings = settings;
            if (shader == null)
                return;
            _blit = new Material(shader)
            {
                name = "FieldTweaksLightmapSaturation",
                hideFlags = HideFlags.HideAndDontSave,
            };
        }

        /// <summary>毎フレーム呼び出す。now は起点を共通にした経過秒</summary>
        public void Tick(float now)
        {
            if (_blit == null)
                return;
            if (!_settings.LightmapNightEnabled.Value)
            {
                Restore();
                return;
            }

            var targetText = _settings.LightmapNightTextures.Value;
            if (targetText != _targetText)
            {
                // 増えた名前だけを足す形は採らない。一覧から外した名前の複製がスロットに残る
                Restore();
                _targetText = targetText;
            }

            var saturation = _settings.LightmapNightTextureSaturation.Value;
            if (_blitSaturation != saturation)
            {
                foreach (var pair in _adjusted)
                {
                    if (pair.Key != null)
                        Blit(pair.Key, pair.Value, saturation);
                }
                _blitSaturation = saturation;
            }
            RecreateLost(saturation);

            if (_schedule.TryBeginCheck(now, _settings.ScanInterval.Value))
            {
                RemoveDestroyedAndReleaseUnusedCopies();
                if (_schedule.ShouldScan(now, _originals.Count == 0, _settings.RescanInterval.Value))
                    FindSlots(DisabledMaterialList.Parse(targetText), saturation);
            }
        }

        /// <summary>次の Tick で、間隔を待たずに対象のマテリアルを探し直す</summary>
        public void RequestScan()
        {
            _schedule.RequestScan();
        }

        /// <summary>スロットを元のテクスチャへ戻し、複製と Blit 用のマテリアルを破棄する。複数回呼び出してよい</summary>
        public void Dispose()
        {
            Restore();
            if (_blit != null)
            {
                UnityEngine.Object.Destroy(_blit);
                _blit = null;
            }
        }

        private void FindSlots(HashSet<string> targetNames, float saturation)
        {
            if (targetNames.Count == 0)
                return;
            var sourceOf = SourceByCopy();
            // スロットごとに名前を読む形は採らない。Texture.name は呼ぶたびに文字列を確保し、1 回の走査で約 1 万回になる
            var isTarget = new Dictionary<Texture, bool>();
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                // キーワードを見ずにスロットだけで選ぶ形は採らない。ライトマップを使わないマテリアルにも _Hide_ のスロットが残っている
                if (material == null || !material.IsKeywordEnabled(LightMapKeyword))
                    continue;
                _originals.TryGetValue(material, out var originals);
                for (var i = 0; i < SlotIds.Length; i++)
                {
                    if (!material.HasProperty(SlotIds[i]))
                        continue;
                    var current = material.GetTexture(SlotIds[i]);
                    if (current == null)
                        continue;
                    if (current is RenderTexture copy && sourceOf.TryGetValue(copy, out var source))
                    {
                        // 自分の複製が入ったスロットを飛ばすだけの形は採らない。適用済みのマテリアルからゲームが作った複製は記録が無く、無効にしても解放済みの複製を指したまま残る
                        Record(material, ref originals, i, source);
                        continue;
                    }
                    // 記録を残す形は採らない。ほかが書き換えたスロットへ、戻すときに古い元を書き戻してしまう
                    if (originals != null)
                        originals[i] = null;
                    if (!isTarget.TryGetValue(current, out var target))
                    {
                        target = targetNames.Contains(current.name);
                        isTarget[current] = target;
                    }
                    if (!target)
                        continue;
                    if (!_adjusted.TryGetValue(current, out var adjusted))
                    {
                        adjusted = CreateCopy(current);
                        // Blit が済んでから登録する形は採らない。Blit が例外を出すと、複製がどこにも記録されず解放できない
                        _adjusted[current] = adjusted;
                        sourceOf[adjusted] = current;
                        Blit(current, adjusted, saturation);
                    }
                    Record(material, ref originals, i, current);
                    material.SetTexture(SlotIds[i], adjusted);
                }
            }
        }

        private void Record(Material material, ref Texture[] originals, int slot, Texture source)
        {
            if (originals == null)
            {
                originals = new Texture[SlotIds.Length];
                _originals[material] = originals;
            }
            originals[slot] = source;
        }

        private Dictionary<RenderTexture, Texture> SourceByCopy()
        {
            var sourceOf = new Dictionary<RenderTexture, Texture>();
            foreach (var pair in _adjusted)
                sourceOf[pair.Value] = pair.Key;
            return sourceOf;
        }

        private static RenderTexture CreateCopy(Texture source)
        {
            var colorSpace = GraphicsFormatUtility.IsSRGBFormat(source.graphicsFormat)
                ? RenderTextureReadWrite.sRGB
                : RenderTextureReadWrite.Linear;
            var copy = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32, colorSpace)
            {
                name = source.name + CopyNameSuffix,
                hideFlags = HideFlags.HideAndDontSave,
                useMipMap = true,
                autoGenerateMips = true,
                wrapMode = source.wrapMode,
                filterMode = source.filterMode,
                anisoLevel = source.anisoLevel,
            };
            if (!copy.Create())
            {
                ReleaseCopy(copy);
                throw new InvalidOperationException($"ライトマップの複製を作れませんでした: {source.name} ({source.width}x{source.height})");
            }
            return copy;
        }

        private void Blit(Texture source, RenderTexture dest, float saturation)
        {
            _blit.SetFloat(SaturationId, saturation);
            var active = RenderTexture.active;
            try
            {
                Graphics.Blit(source, dest, _blit);
            }
            finally
            {
                RenderTexture.active = active;
            }
        }

        private void RecreateLost(float saturation)
        {
            foreach (var pair in _adjusted)
            {
                if (pair.Key == null || pair.Value == null || pair.Value.IsCreated())
                    continue;
                // 新しい RenderTexture に作り替える形は採らない。マテリアルが指す古いインスタンスが空のまま残る
                // 作り直せなくても続ける形は採らない。毎フレーム作り直しを試み、スロットは空の複製を指したままになる
                if (!pair.Value.Create())
                    throw new InvalidOperationException($"ライトマップの複製を作り直せませんでした: {pair.Value.name}");
                Blit(pair.Key, pair.Value, saturation);
            }
        }

        private void RemoveDestroyedAndReleaseUnusedCopies()
        {
            var destroyedMaterials = new List<Material>();
            var referenced = new HashSet<RenderTexture>();
            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                {
                    destroyedMaterials.Add(pair.Key);
                    continue;
                }
                for (var i = 0; i < SlotIds.Length; i++)
                {
                    if (pair.Value[i] != null && pair.Key.GetTexture(SlotIds[i]) is RenderTexture copy)
                        referenced.Add(copy);
                }
            }
            // マテリアルの破棄に合わせて複製を解放する形は採らない。同じ複製を別のマテリアルとスロットが共有していて、残りが解放済みの複製を指す
            foreach (var material in destroyedMaterials)
                _originals.Remove(material);

            var released = new List<Texture>();
            foreach (var pair in _adjusted)
            {
                if (pair.Key == null || !referenced.Contains(pair.Value))
                    released.Add(pair.Key);
            }
            foreach (var source in released)
            {
                ReleaseCopy(_adjusted[source]);
                _adjusted.Remove(source);
            }
        }

        private void Restore()
        {
            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                    continue;
                for (var i = 0; i < SlotIds.Length; i++)
                {
                    // 破棄された元を書き戻す形は採らない。スロットが破棄済みのテクスチャを指し、元の見た目にも戻らない
                    var original = pair.Value[i];
                    if (original == null)
                        continue;
                    // 記録があれば無条件に書き戻す形は採らない。走査のあとでほかが書き換えたスロットを、古い元で上書きする
                    if (_adjusted.TryGetValue(original, out var copy) && ReferenceEquals(pair.Key.GetTexture(SlotIds[i]), copy))
                        pair.Key.SetTexture(SlotIds[i], original);
                }
            }
            _originals.Clear();
            foreach (var copy in _adjusted.Values)
                ReleaseCopy(copy);
            _adjusted.Clear();
            _blitSaturation = null;
            // 次の定期確認を待つ形は採らない。有効へ戻してから差し替わるまで、最長で ScanInterval 秒かかる
            _schedule.RequestScan();
        }

        private static void ReleaseCopy(RenderTexture copy)
        {
            if (copy == null)
                return;
            copy.Release();
            UnityEngine.Object.Destroy(copy);
        }
    }
}
