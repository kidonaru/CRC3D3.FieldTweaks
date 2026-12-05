using System;
using System.Collections.Generic;
using CRC;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// ゲームの昼夜の空のグラデーションへ朝夕の間の色を足し、夜の紺から夕焼けを経て昼の水色へ移る途中で緑に濁るのを防ぐ
    /// </summary>
    internal sealed class TwilightSkyFixFeature : IDisposable
    {
        private readonly Settings _settings;
        private readonly Dictionary<Gradient, GradientColorKey[]> _originals = new Dictionary<Gradient, GradientColorKey[]>();
        private DayNightCycle _cycle;
        private bool _dirty = true;

        /// <summary>設定の変更を購読する。グラデーションは Tick で書き換える</summary>
        public TwilightSkyFixFeature(Settings settings)
        {
            _settings = settings;
            _settings.TwilightEnabled.SettingChanged += OnSettingChanged;
            _settings.TwilightSkyTopColor.SettingChanged += OnSettingChanged;
            _settings.TwilightSkyHorizonColor.SettingChanged += OnSettingChanged;
            _settings.TwilightDuskSkyColor.SettingChanged += OnSettingChanged;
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
            if (cycle == null || !_settings.TwilightEnabled.Value)
                return;

            var top = _settings.TwilightSkyTopColor.Value;
            var horizon = _settings.TwilightSkyHorizonColor.Value;
            var dusk = _settings.TwilightDuskSkyColor.Value;
            foreach (var data in new[] { cycle._SkyVisualDataSunny, cycle._SkyVisualDataCloudy })
            {
                if (data == null)
                    continue;
                Patch(data._SkyboxTopColor, top, dusk);
                Patch(data._SkyboxEquatorColor, horizon, dusk);
                Patch(data._SkyboxGroundColor, horizon, dusk);
            }
        }

        /// <summary>購読を外し、書き換えたグラデーションを元に戻す。複数回呼び出してよい</summary>
        public void Dispose()
        {
            _settings.TwilightEnabled.SettingChanged -= OnSettingChanged;
            _settings.TwilightSkyTopColor.SettingChanged -= OnSettingChanged;
            _settings.TwilightSkyHorizonColor.SettingChanged -= OnSettingChanged;
            _settings.TwilightDuskSkyColor.SettingChanged -= OnSettingChanged;
            Restore();
            _cycle = null;
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private void Patch(Gradient gradient, Color dayMid, Color duskMid)
        {
            // 共有 Gradient の再適用は採らない。中間キーが二重に増える
            if (gradient == null || _originals.ContainsKey(gradient))
                return;

            var original = gradient.colorKeys;
            var keys = new SkyKey[original.Length];
            for (var i = 0; i < original.Length; i++)
                keys[i] = new SkyKey(original[i].time, original[i].color.r, original[i].color.g, original[i].color.b);

            var patched = TwilightSkyKeys.InsertMidKeys(keys,
                new SkyKey(0f, dayMid.r, dayMid.g, dayMid.b), new SkyKey(0f, duskMid.r, duskMid.g, duskMid.b));
            if (patched == null)
                return;

            var result = new GradientColorKey[patched.Count];
            for (var i = 0; i < patched.Count; i++)
                result[i] = new GradientColorKey(new Color(patched[i].R, patched[i].G, patched[i].B), patched[i].Time);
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
