using System;
using System.Collections.Generic;
using CRC;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// ゲームの昼夜の空のグラデーションを、夜の色と朝夕の中間キーで書き換え、設定が変わったら元へ戻して掛け直す。
    /// フォグの夜の色も、夜の地平の色へ合わせる
    /// </summary>
    internal sealed class SkyGradientFeature : IDisposable
    {
        private readonly Settings _settings;
        private readonly Dictionary<Gradient, GradientColorKey[]> _originals = new Dictionary<Gradient, GradientColorKey[]>();
        private DayNightCycle _cycle;
        private bool _dirty = true;

        /// <summary>設定の変更を購読する。グラデーションは Tick で書き換える</summary>
        public SkyGradientFeature(Settings settings)
        {
            _settings = settings;
            _settings.TwilightEnabled.SettingChanged += OnSettingChanged;
            _settings.TwilightSkyTopColor.SettingChanged += OnSettingChanged;
            _settings.TwilightSkyHorizonColor.SettingChanged += OnSettingChanged;
            _settings.TwilightDuskSkyColor.SettingChanged += OnSettingChanged;
            _settings.NightSkyEnabled.SettingChanged += OnSettingChanged;
            _settings.NightSkyStrength.SettingChanged += OnSettingChanged;
            _settings.NightSkyTopColor.SettingChanged += OnSettingChanged;
            _settings.NightSkyHorizonColor.SettingChanged += OnSettingChanged;
        }

        /// <summary>昼夜の切り替えが入れ替わったか、設定が変わったときだけグラデーションを書き直す。毎フレーム呼んでよい</summary>
        public void Tick()
        {
            var gameManager = GameMain.GameManager;
            var cycle = gameManager != null ? gameManager.dayNightCycle : null;
            if (!ReferenceEquals(cycle, _cycle))
            {
                _cycle = cycle;
                _dirty = true;
            }
            if (!_dirty)
                return;
            _dirty = false;

            Restore();
            var nightEnabled = _settings.NightSkyEnabled.Value;
            var twilightEnabled = _settings.TwilightEnabled.Value;
            if (cycle == null || (!nightEnabled && !twilightEnabled))
                return;

            var nightTop = nightEnabled ? SkyKeyColor.ToKey(_settings.NightSkyTopColor.Value) : (SkyKey?)null;
            var nightHorizon = nightEnabled ? SkyKeyColor.ToKey(_settings.NightSkyHorizonColor.Value) : (SkyKey?)null;
            var nightStrength = _settings.NightSkyStrength.Value;
            var dayTop = twilightEnabled ? SkyKeyColor.ToKey(_settings.TwilightSkyTopColor.Value) : (SkyKey?)null;
            var dayHorizon = twilightEnabled ? SkyKeyColor.ToKey(_settings.TwilightSkyHorizonColor.Value) : (SkyKey?)null;
            var dusk = twilightEnabled ? SkyKeyColor.ToKey(_settings.TwilightDuskSkyColor.Value) : (SkyKey?)null;
            foreach (var data in new[] { cycle._SkyVisualDataSunny, cycle._SkyVisualDataCloudy })
            {
                if (data == null)
                    continue;
                Patch(data._SkyboxTopColor, nightTop, nightStrength, dayTop, dusk);
                Patch(data._SkyboxEquatorColor, nightHorizon, nightStrength, dayHorizon, dusk);
                Patch(data._SkyboxGroundColor, nightHorizon, nightStrength, dayHorizon, dusk);
                // フォグの夜の色を元のままにする形は採らない。ほぼ黒へ沈む遠景と、書き換えた地平の空の色との間に硬い境目が出る
                Patch(data._FogColor, nightHorizon, nightStrength, null, null);
            }
        }

        /// <summary>購読を外し、書き換えたグラデーションを元に戻す。複数回呼び出してよい</summary>
        public void Dispose()
        {
            _settings.TwilightEnabled.SettingChanged -= OnSettingChanged;
            _settings.TwilightSkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.TwilightSkyHorizonColor.SettingChanged -= OnSettingChanged;
            _settings.TwilightDuskSkyColor.SettingChanged -= OnSettingChanged;
            _settings.NightSkyEnabled.SettingChanged -= OnSettingChanged;
            _settings.NightSkyStrength.SettingChanged -= OnSettingChanged;
            _settings.NightSkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.NightSkyHorizonColor.SettingChanged -= OnSettingChanged;
            Restore();
            _cycle = null;
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private void Patch(Gradient gradient, SkyKey? night, float nightStrength, SkyKey? dayMid, SkyKey? duskMid)
        {
            // 共有 Gradient の再適用は採らない。中間キーが二重に増える
            if (gradient == null || _originals.ContainsKey(gradient))
                return;

            var original = gradient.colorKeys;
            var keys = new SkyKey[original.Length];
            for (var i = 0; i < original.Length; i++)
                keys[i] = new SkyKey(original[i].time, original[i].color.r, original[i].color.g, original[i].color.b);

            var composed = SkyGradientKeys.Compose(keys, night, nightStrength, dayMid, duskMid);
            if (composed == null)
                return;

            var result = new GradientColorKey[composed.Count];
            for (var i = 0; i < composed.Count; i++)
                result[i] = new GradientColorKey(new Color(composed[i].R, composed[i].G, composed[i].B), composed[i].Time);
            _originals[gradient] = original;
            gradient.colorKeys = result;
        }

        private void Restore()
        {
            foreach (var pair in _originals)
                pair.Key.colorKeys = pair.Value;
            _originals.Clear();
        }
    }
}
