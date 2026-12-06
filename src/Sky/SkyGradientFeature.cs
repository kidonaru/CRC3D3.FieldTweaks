using System;
using System.Collections.Generic;
using CRC;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// ゲームの昼夜の空のグラデーションを、昼・夕方・夜の色と朝夕の中間キーで書き換え、設定が変わったら元へ戻して掛け直す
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
            _settings.SkyColorEnabled.SettingChanged += OnSettingChanged;
            _settings.SkyColorStrength.SettingChanged += OnSettingChanged;
            _settings.DaySkyTopColor.SettingChanged += OnSettingChanged;
            _settings.DaySkyHorizonColor.SettingChanged += OnSettingChanged;
            _settings.SunsetSkyTopColor.SettingChanged += OnSettingChanged;
            _settings.SunsetSkyHorizonColor.SettingChanged += OnSettingChanged;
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
            var colorEnabled = _settings.SkyColorEnabled.Value;
            var twilightEnabled = _settings.TwilightEnabled.Value;
            if (cycle == null || (!colorEnabled && !twilightEnabled))
                return;

            var top = colorEnabled
                ? new SkyBandColors(
                    SkyKeyColor.ToKey(_settings.DaySkyTopColor.Value),
                    SkyKeyColor.ToKey(_settings.SunsetSkyTopColor.Value),
                    SkyKeyColor.ToKey(_settings.NightSkyTopColor.Value))
                : default;
            var horizon = colorEnabled
                ? new SkyBandColors(
                    SkyKeyColor.ToKey(_settings.DaySkyHorizonColor.Value),
                    SkyKeyColor.ToKey(_settings.SunsetSkyHorizonColor.Value),
                    SkyKeyColor.ToKey(_settings.NightSkyHorizonColor.Value))
                : default;
            var strength = _settings.SkyColorStrength.Value;
            var twilightTop = twilightEnabled ? SkyKeyColor.ToKey(_settings.TwilightSkyTopColor.Value) : (SkyKey?)null;
            var twilightHorizon = twilightEnabled ? SkyKeyColor.ToKey(_settings.TwilightSkyHorizonColor.Value) : (SkyKey?)null;
            var dusk = twilightEnabled ? SkyKeyColor.ToKey(_settings.TwilightDuskSkyColor.Value) : (SkyKey?)null;
            var sunny = cycle._SkyVisualDataSunny;
            var cloudy = cycle._SkyVisualDataCloudy;
            PatchWeathers(sunny?._SkyboxTopColor, cloudy?._SkyboxTopColor, top, strength, twilightTop, dusk);
            PatchWeathers(sunny?._SkyboxEquatorColor, cloudy?._SkyboxEquatorColor, horizon, strength, twilightHorizon, dusk);
            PatchWeathers(sunny?._SkyboxGroundColor, cloudy?._SkyboxGroundColor, horizon, strength, twilightHorizon, dusk);
        }

        /// <summary>購読を外し、書き換えたグラデーションを元に戻す。複数回呼び出してよい</summary>
        public void Dispose()
        {
            _settings.TwilightEnabled.SettingChanged -= OnSettingChanged;
            _settings.TwilightSkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.TwilightSkyHorizonColor.SettingChanged -= OnSettingChanged;
            _settings.TwilightDuskSkyColor.SettingChanged -= OnSettingChanged;
            _settings.SkyColorEnabled.SettingChanged -= OnSettingChanged;
            _settings.SkyColorStrength.SettingChanged -= OnSettingChanged;
            _settings.DaySkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.DaySkyHorizonColor.SettingChanged -= OnSettingChanged;
            _settings.SunsetSkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.SunsetSkyHorizonColor.SettingChanged -= OnSettingChanged;
            _settings.NightSkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.NightSkyHorizonColor.SettingChanged -= OnSettingChanged;
            Restore();
            _cycle = null;
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private void PatchWeathers(Gradient sunny, Gradient cloudy, SkyBandColors bands, float strength, SkyKey? dayMid, SkyKey? duskMid)
        {
            var sunnyOriginal = sunny != null ? OriginalKeys(sunny) : null;
            Patch(sunny, bands, strength, dayMid, duskMid);
            if (cloudy == null)
                return;
            // 曇りへも昼と夕方の色をそのまま掛ける形は採らない。曇りの地平は灰色で、ゲームの晴れの色のままの既定でも曇りの日の地平が晴れの色になる
            var cloudyBands = SameKeys(OriginalKeys(cloudy), sunnyOriginal) ? bands : new SkyBandColors(null, null, bands.Night);
            Patch(cloudy, cloudyBands, strength, dayMid, duskMid);
        }

        private void Patch(Gradient gradient, SkyBandColors bands, float strength, SkyKey? dayMid, SkyKey? duskMid)
        {
            // 共有 Gradient の再適用は採らない。中間キーが二重に増える
            if (gradient == null || _originals.ContainsKey(gradient))
                return;

            var original = gradient.colorKeys;
            var keys = new SkyKey[original.Length];
            for (var i = 0; i < original.Length; i++)
                keys[i] = new SkyKey(original[i].time, original[i].color.r, original[i].color.g, original[i].color.b);

            var composed = SkyGradientKeys.Compose(keys, bands, strength, dayMid, duskMid);
            if (composed == null)
                return;

            var result = new GradientColorKey[composed.Count];
            for (var i = 0; i < composed.Count; i++)
                result[i] = new GradientColorKey(new Color(composed[i].R, composed[i].G, composed[i].B), composed[i].Time);
            _originals[gradient] = original;
            gradient.colorKeys = result;
        }

        private GradientColorKey[] OriginalKeys(Gradient gradient)
        {
            return _originals.TryGetValue(gradient, out var keys) ? keys : gradient.colorKeys;
        }

        private static bool SameKeys(GradientColorKey[] a, GradientColorKey[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            for (var i = 0; i < a.Length; i++)
            {
                // Color の != は採らない。近似比較なので、わずかに違う曇りのキーまで晴れと同じとみなす
                var ca = a[i].color;
                var cb = b[i].color;
                if (a[i].time != b[i].time || ca.r != cb.r || ca.g != cb.g || ca.b != cb.b)
                    return false;
            }
            return true;
        }

        private void Restore()
        {
            foreach (var pair in _originals)
                pair.Key.colorKeys = pair.Value;
            _originals.Clear();
        }
    }
}
