using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 読み込み済みのマテリアルを名前で探し、メインテクスチャを差し替え用の画像に置き換える。
    /// ワールドは起動後に非同期で読み込まれ、解放と再読み込みもあるので、Tick を呼び続けて追従させる。
    /// 設定の変更（全体の有効・無効、マテリアルごとの有効・無効）は次の Tick で反映する
    /// </summary>
    internal sealed class TextureReplacer
    {
        private const string MainTexProperty = "_MainTex";
        private const string ReplacementNameSuffix = "_replaced";

        private struct Applied
        {
            public string materialName;
            public Material material;
            public Texture original;
            public Texture2D replacement;
        }

        private readonly struct ReplacementKey : IEquatable<ReplacementKey>
        {
            public readonly string materialName;
            public readonly TextureWrapMode wrapU;
            public readonly TextureWrapMode wrapV;

            public ReplacementKey(string materialName, Texture original)
            {
                this.materialName = materialName;
                wrapU = original != null ? original.wrapModeU : TextureWrapMode.Repeat;
                wrapV = original != null ? original.wrapModeV : TextureWrapMode.Repeat;
            }

            public bool Equals(ReplacementKey other)
            {
                return materialName == other.materialName && wrapU == other.wrapU && wrapV == other.wrapV;
            }

            public override bool Equals(object obj)
            {
                return obj is ReplacementKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return (materialName.GetHashCode() * 397 ^ (int)wrapU) * 397 ^ (int)wrapV;
            }
        }

        private readonly Settings _settings;
        private readonly Dictionary<string, string> _files;
        private readonly List<string> _materialNames;
        private readonly Dictionary<ReplacementKey, Texture2D> _loaded = new Dictionary<ReplacementKey, Texture2D>();
        private readonly List<Applied> _applied = new List<Applied>();
        private readonly ScanSchedule _schedule = new ScanSchedule();
        private HashSet<string> _disabled;
        private volatile bool _settingsChanged;

        public TextureReplacer(Settings settings, Dictionary<string, string> files)
        {
            _settings = settings;
            _files = files;
            _materialNames = new List<string>(files.Keys);
            _materialNames.Sort(StringComparer.Ordinal);
            _disabled = DisabledMaterialList.Parse(settings.DisabledMaterials.Value);
            _settings.Enabled.SettingChanged += OnSettingChanged;
            _settings.DisabledMaterials.SettingChanged += OnSettingChanged;
        }

        /// <summary>
        /// 差し替え用の画像があるマテリアル名。名前の順に並ぶ。
        /// いつも同じインスタンスを返し、中身が変わるのは Tick の中だけ
        /// </summary>
        public IReadOnlyList<string> MaterialNames => _materialNames;

        /// <summary>
        /// now は経過秒。設定の変更を反映し、設定の間隔ごとに、差し替えの要るマテリアルを探して置き換える
        /// </summary>
        public void Tick(float now)
        {
            if (_settingsChanged)
            {
                _settingsChanged = false;
                ApplySettings();
            }

            if (!_settings.Enabled.Value || !HasEnabledFile())
                return;
            if (!_schedule.TryBeginCheck(now, _settings.ScanInterval.Value))
                return;

            // 確認のたびに全マテリアルを走査する形は採らない。数千個の名前の文字列を数秒おきに確保し続けることになる
            var targetsMissing = ForgetDestroyed() || !AllFilesApplied();
            if (_schedule.ShouldScan(now, targetsMissing, _settings.RescanInterval.Value))
                Scan();
        }

        /// <summary>
        /// 次の Tick で、間隔を待たずに全マテリアルを走査させる
        /// </summary>
        public void RequestScan()
        {
            _schedule.RequestScan();
        }

        public bool IsMaterialEnabled(string materialName)
        {
            return !_disabled.Contains(materialName);
        }

        /// <summary>
        /// マテリアル 1 件の差し替えを有効・無効にして設定へ保存する。テクスチャへの反映は次の Tick
        /// </summary>
        public void SetMaterialEnabled(string materialName, bool enabled)
        {
            var changed = enabled ? _disabled.Remove(materialName) : _disabled.Add(materialName);
            if (changed)
                SaveDisabled();
        }

        /// <summary>
        /// 一覧にあるマテリアルすべての差し替えを有効・無効にして設定へ保存する。テクスチャへの反映は次の Tick
        /// </summary>
        public void SetAllMaterialsEnabled(bool enabled)
        {
            // 集合を空にする・入れ替える形は採らない。今は画像が無いマテリアルの無効の指定まで消えて、画像を戻したときに勝手に差し替わる
            foreach (var materialName in _materialNames)
            {
                if (enabled)
                    _disabled.Remove(materialName);
                else
                    _disabled.Add(materialName);
            }
            SaveDisabled();
        }

        public int GetAppliedCount(string materialName)
        {
            var count = 0;
            foreach (var applied in _applied)
            {
                if (applied.material != null && applied.materialName == materialName)
                    count++;
            }
            return count;
        }

        /// <summary>
        /// 差し替えたマテリアルを元のテクスチャへ戻し、読み込んだ画像を破棄する
        /// </summary>
        public void RestoreAll()
        {
            Restore(materialName => true);
        }

        /// <summary>
        /// 全体とマテリアルごとの有効・無効の設定の、変更通知の購読を解除する
        /// </summary>
        public void StopWatchingSettings()
        {
            _settings.Enabled.SettingChanged -= OnSettingChanged;
            _settings.DisabledMaterials.SettingChanged -= OnSettingChanged;
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            // ここでテクスチャを戻す形は採らない。設定はメインスレッド以外から書き換えられることがあり、Unity のオブジェクトに触ると例外になる
            _settingsChanged = true;
        }

        private void SaveDisabled()
        {
            _settings.DisabledMaterials.Value = DisabledMaterialList.Format(_disabled);
        }

        private void ApplySettings()
        {
            _disabled = DisabledMaterialList.Parse(_settings.DisabledMaterials.Value);
            if (_settings.Enabled.Value)
                Restore(materialName => _disabled.Contains(materialName));
            else
                RestoreAll();
        }

        private void Restore(Predicate<string> isTarget)
        {
            _applied.RemoveAll(applied =>
            {
                if (!isTarget(applied.materialName))
                    return false;
                // 無条件に戻す形は採らない。差し替えた後にゲームや他のプラグインが貼ったテクスチャを潰してしまう
                if (applied.material != null && applied.material.GetTexture(MainTexProperty) == applied.replacement)
                    applied.material.SetTexture(MainTexProperty, applied.original);
                return true;
            });

            var unloadKeys = new List<ReplacementKey>();
            foreach (var key in _loaded.Keys)
            {
                if (isTarget(key.materialName))
                    unloadKeys.Add(key);
            }
            foreach (var key in unloadKeys)
            {
                var texture = _loaded[key];
                if (texture != null)
                    UnityEngine.Object.Destroy(texture);
                _loaded.Remove(key);
            }
            _schedule.RequestScan();
        }

        private bool HasEnabledFile()
        {
            foreach (var materialName in _materialNames)
            {
                if (!_disabled.Contains(materialName))
                    return true;
            }
            return false;
        }

        private bool ForgetDestroyed()
        {
            return _applied.RemoveAll(applied => applied.material == null) > 0;
        }

        private bool AllFilesApplied()
        {
            var appliedNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var applied in _applied)
                appliedNames.Add(applied.materialName);
            foreach (var materialName in _materialNames)
            {
                if (!_disabled.Contains(materialName) && !appliedNames.Contains(materialName))
                    return false;
            }
            return true;
        }

        private void Scan()
        {
            var alreadyApplied = new HashSet<Material>();
            foreach (var applied in _applied)
                alreadyApplied.Add(applied.material);

            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (alreadyApplied.Contains(material) || !material.HasProperty(MainTexProperty))
                    continue;
                var materialName = material.name;
                if (!_files.ContainsKey(materialName) || _disabled.Contains(materialName))
                    continue;

                var original = material.GetTexture(MainTexProperty);
                var replacement = GetOrLoad(materialName, original);
                if (replacement == null)
                    continue;

                material.SetTexture(MainTexProperty, replacement);
                _applied.Add(new Applied
                {
                    materialName = materialName,
                    material = material,
                    original = original,
                    replacement = replacement,
                });
                Plugin.Log.LogInfo($"テクスチャを差し替えました: {materialName}");
            }
        }

        private Texture2D GetOrLoad(string materialName, Texture original)
        {
            // マテリアル名だけで引く形は採らない。繰り返し方は画像の側の設定なので、元の設定が違う同名のマテリアルに同じ画像を貼ると端の見え方が変わる
            var key = new ReplacementKey(materialName, original);
            if (_loaded.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var path = _files[materialName];
            Texture2D texture = null;
            try
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, false);
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
                    throw new InvalidDataException("PNG として読めませんでした");

                texture.name = materialName + ReplacementNameSuffix;
                texture.wrapModeU = key.wrapU;
                texture.wrapModeV = key.wrapV;
                texture.filterMode = FilterMode.Trilinear;
                texture.anisoLevel = _settings.AnisoLevel.Value;
                // 寸法を問わず圧縮する形は採らない。ブロック圧縮は縦横が 4 の倍数でないと失敗する
                if (_settings.Compress.Value && texture.width % 4 == 0 && texture.height % 4 == 0)
                    texture.Compress(true);
                texture.Apply(false, true);
            }
            catch (Exception e)
            {
                if (texture != null)
                    UnityEngine.Object.Destroy(texture);
                // 対象に残す形は採らない。走査のたびに同じファイルを読み直して同じエラーを出し続ける
                _files.Remove(materialName);
                _materialNames.Remove(materialName);
                Plugin.Log.LogError($"差し替え用のテクスチャを読み込めなかったため、このマテリアルは差し替えません: {path} ({e.Message})");
                return null;
            }

            _loaded[key] = texture;
            return texture;
        }
    }
}
