using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>島の海のレンダラーへ、共有の波のマテリアルと、水平線のかすみのマテリアルを重ねる。</summary>
    internal sealed class SeaOverlayFeature : IDisposable
    {
        internal const string ShaderName = "CRC3D3/FieldTweaks/Sea";
        internal const string HazeShaderName = "CRC3D3/FieldTweaks/SeaHaze";
        private const string SeaMaterialName = "crc_Island_Sea";
        private static readonly int SeaSkyId = Shader.PropertyToID("_FieldTweaksSeaSky");
        private static readonly int SeaSkyTopId = Shader.PropertyToID("_FieldTweaksSeaSkyTop");
        private static readonly int EquatorColorId = Shader.PropertyToID("_EquatorColor");
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int CausticId = Shader.PropertyToID("_SeaCaustic");
        private static readonly int CausticFarId = Shader.PropertyToID("_SeaCausticFar");
        private static readonly int NightGlowId = Shader.PropertyToID("_SeaNightGlow");
        private static readonly int CausticScaleId = Shader.PropertyToID("_SeaCausticScale");
        private static readonly int CausticFocusId = Shader.PropertyToID("_SeaCausticFocus");
        private static readonly int HazeId = Shader.PropertyToID("_SeaHaze");
        private static readonly int HazeBandId = Shader.PropertyToID("_SeaHazeBand");
        private static readonly int HazeBoundsId = Shader.PropertyToID("_SeaHazeBounds");

        private readonly Settings _settings;
        private readonly ScanSchedule _schedule = new ScanSchedule();
        private readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
        private Material _overlay;
        private Material _haze;
        private bool _hazeWanted;

        /// <summary>
        /// shader が null なら何もせず、ログも出さない。hazeShader が null なら水平線のかすみだけを出さない。
        /// シェーダーの所有権は呼び出し元に残る。
        /// </summary>
        public SeaOverlayFeature(Settings settings, Shader shader, Shader hazeShader)
        {
            _settings = settings;
            if (shader == null)
                return;
            _overlay = new Material(shader)
            {
                name = "FieldTweaksSeaOverlay",
                hideFlags = HideFlags.HideAndDontSave,
            };
            if (hazeShader == null)
                return;
            _haze = new Material(hazeShader)
            {
                name = "FieldTweaksSeaHaze",
                hideFlags = HideFlags.HideAndDontSave,
            };
        }

        /// <summary>追跡中で破棄されていないレンダラーの数。実機確認用。</summary>
        public int AppliedCount
        {
            get
            {
                var count = 0;
                foreach (var renderer in _renderers)
                {
                    if (renderer != null)
                        count++;
                }
                return count;
            }
        }

        /// <summary>毎フレーム呼び出す。now は起点を共通にした経過秒。</summary>
        public void Tick(float now)
        {
            if (_overlay == null)
                return;
            if (!_settings.SeaEnabled.Value)
            {
                RemoveAll();
                return;
            }
            var hazeStrength = CurrentHazeStrength();
            // 濃さが 0 でも重ねたままにする形は採らない。何も変えない描画が、海の画素の数だけ走る
            var hazeWanted = _haze != null && hazeStrength > 0f;
            if (hazeWanted != _hazeWanted)
            {
                _hazeWanted = hazeWanted;
                _schedule.RequestScan();
            }
            if (_schedule.TryBeginCheck(now, _settings.ScanInterval.Value))
                CheckRenderers();
            if (AppliedCount == 0)
                return;

            if (_hazeWanted)
            {
                _haze.SetFloat(HazeId, hazeStrength);
                _haze.SetFloat(HazeBandId, Mathf.Sin(_settings.SeaHazeAngle.Value * Mathf.Deg2Rad));
            }

            _overlay.SetFloat(CausticId, _settings.SeaCausticStrength.Value);
            _overlay.SetFloat(CausticFarId, _settings.SeaCausticDistance.Value);
            _overlay.SetFloat(NightGlowId, _settings.SeaNightGlow.Value);
            _overlay.SetFloat(CausticScaleId, _settings.SeaCausticScale.Value);
            _overlay.SetFloat(CausticFocusId, _settings.SeaCausticFocus.Value);

            var skybox = RenderSettings.skybox;
            var horizon = SkyColor(skybox, EquatorColorId, RenderSettings.fogColor);
            // 天頂の色が取れないときに黒を配る形は採らない。波の映り込みが黒く沈む
            var zenith = SkyColor(skybox, TopColorId, horizon);
            Shader.SetGlobalVector(SeaSkyId, new Vector4(horizon.r, horizon.g, horizon.b, RenderSettings.fog ? 1f : 0f));
            Shader.SetGlobalVector(SeaSkyTopId, new Vector4(zenith.r, zenith.g, zenith.b, 1f));
        }

        private float CurrentHazeStrength()
        {
            var gameManager = GameMain.GameManager;
            var cycle = gameManager != null ? gameManager.dayNightCycle : null;
            var day = _settings.SeaHazeDay.Value;
            if (cycle == null)
                return day;
            // 空のグラデーションの時刻から時間帯を決める形は採らない。ライトマップと同じ重みに揃えないと、陸と海で朝夕の始まりがずれる
            return SeaHazeStrength.Resolve(
                cycle.blendWeightDay, cycle.blendWeightSunrise, cycle.blendWeightSunset,
                cycle.blendWeightNight, cycle.blendWeightMidnight,
                day, _settings.SeaHazeTwilight.Value, _settings.SeaHazeNight.Value);
        }

        private static Color SkyColor(Material skybox, int propertyId, Color fallback)
        {
            return skybox != null && skybox.HasProperty(propertyId) ? skybox.GetColor(propertyId) : fallback;
        }

        /// <summary>次の Tick で、確認の間隔を待たずに再確認する。</summary>
        public void RequestScan()
        {
            _schedule.RequestScan();
        }

        /// <summary>自分の重ねだけを外し、所有するマテリアルを破棄する。複数回呼び出してよい。</summary>
        public void Dispose()
        {
            RemoveAll();
            if (_overlay != null)
            {
                UnityEngine.Object.Destroy(_overlay);
                _overlay = null;
            }
            if (_haze != null)
            {
                UnityEngine.Object.Destroy(_haze);
                _haze = null;
            }
        }

        private void CheckRenderers()
        {
            for (var i = _renderers.Count - 1; i >= 0; i--)
            {
                var renderer = _renderers[i];
                if (renderer == null)
                {
                    _renderers.RemoveAt(i);
                    continue;
                }
                var slots = renderer.sharedMaterials;
                if (slots.Length == 0 || slots[0] == null || slots[0].name != SeaMaterialName)
                {
                    SetSlots(renderer, slots, WithoutLayers(slots));
                    _renderers.RemoveAt(i);
                    continue;
                }
                SetSlots(renderer, slots, WithLayers(slots));
            }
            if (_renderers.Count == 0)
                FindRenderers();
            UpdateHazeBounds();
        }

        private Material[] WithLayers(Material[] slots)
        {
            var result = MaterialSlots.Append(slots, _overlay);
            if (_haze == null)
                return result;
            return _hazeWanted ? MaterialSlots.Append(result, _haze) : MaterialSlots.Remove(result, _haze);
        }

        private Material[] WithoutLayers(Material[] slots)
        {
            var result = MaterialSlots.Remove(slots, _overlay);
            return _haze == null ? result : MaterialSlots.Remove(result, _haze);
        }

        private void UpdateHazeBounds()
        {
            if (_haze == null)
                return;
            var found = false;
            var bounds = default(Bounds);
            foreach (var renderer in _renderers)
            {
                if (renderer == null)
                    continue;
                if (found)
                    bounds.Encapsulate(renderer.bounds);
                else
                    bounds = renderer.bounds;
                found = true;
            }
            if (found)
                _haze.SetVector(HazeBoundsId, new Vector4(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
        }

        private void FindRenderers()
        {
            var materials = new List<Material>();
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material != null && material.name == SeaMaterialName)
                    materials.Add(material);
            }
            if (materials.Count == 0)
                return;
            var seaMaterials = materials.ToArray();
            // レンダラーごとの名前比較は採らない。海以外も含めた数万個ぶんの文字列を確保してしまう
            foreach (var renderer in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (!MaterialSlots.Contains(seaMaterials, renderer.sharedMaterial))
                    continue;
                _renderers.Add(renderer);
                var slots = renderer.sharedMaterials;
                SetSlots(renderer, slots, WithLayers(slots));
            }
        }

        private void RemoveAll()
        {
            foreach (var renderer in _renderers)
            {
                if (renderer == null)
                    continue;
                var slots = renderer.sharedMaterials;
                SetSlots(renderer, slots, WithoutLayers(slots));
            }
            _renderers.Clear();
        }

        private static void SetSlots(MeshRenderer renderer, Material[] current, Material[] updated)
        {
            if (!ReferenceEquals(current, updated))
                renderer.sharedMaterials = updated;
        }
    }
}
