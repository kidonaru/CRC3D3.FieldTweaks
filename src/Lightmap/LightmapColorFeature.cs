using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 背景のマテリアルが持つ昼・夕方・夜のライトマップの掛け色について、彩度と明るさを時間帯ごとの設定の値へ変える。夜は青みがかった掛け色だけ彩度を変える
    /// </summary>
    internal sealed class LightmapColorFeature : IDisposable
    {
        private const string LightMapKeyword = "_USE_LIGHT_MAP_TEX";

        private sealed class Slot
        {
            public readonly int ColorId;
            public readonly ConfigEntry<float> Saturation;
            public readonly ConfigEntry<float> Brightness;
            public readonly bool BluishOnly;
            public (float Saturation, float Brightness)? Applied;

            public Slot(string colorName, ConfigEntry<float> saturation, ConfigEntry<float> brightness, bool bluishOnly)
            {
                ColorId = Shader.PropertyToID(colorName);
                Saturation = saturation;
                Brightness = brightness;
                BluishOnly = bluishOnly;
            }
        }

        private readonly Settings _settings;
        private readonly Slot[] _slots;
        private readonly ScanSchedule _schedule = new ScanSchedule();
        private readonly Dictionary<Material, Color[]> _originals = new Dictionary<Material, Color[]>();
        private readonly List<Material> _destroyed = new List<Material>();

        /// <summary>対象のマテリアルは Tick の中で探す</summary>
        public LightmapColorFeature(Settings settings)
        {
            _settings = settings;
            _slots = new[]
            {
                // 昼と夕方も青みがかった色だけに絞る形は採らない。夕方の掛け色は橙だけで、昼もほぼ白なので、彩度がほとんど効かない
                new Slot("_LightMapDayColor", settings.LightmapDaySaturation, settings.LightmapDayBrightness, false),
                new Slot("_LightMapSunsetColor", settings.LightmapSunsetSaturation, settings.LightmapSunsetBrightness, false),
                // 暖色の掛け色まで彩度を変える形は採らない。夜に灯る窓の橙や黄が白っぽくなる
                // _LightMapMidnightColor も書く形は採らない。背景のシェーダーは深夜（22〜5 時）の重みのときも _LightMapNightColor を掛けていて、深夜側の色は読まない
                new Slot("_LightMapNightColor", settings.LightmapNightSaturation, settings.LightmapNightBrightness, true),
            };
        }

        /// <summary>毎フレーム呼び出す。now は起点を共通にした経過秒</summary>
        public void Tick(float now)
        {
            if (!_settings.LightmapEnabled.Value)
            {
                Restore();
                return;
            }

            var found = false;
            if (_schedule.TryBeginCheck(now, _settings.ScanInterval.Value))
            {
                // 破棄されたマテリアルを適用のときに外す形は採らない。設定も対象も変わらない間は残り続け、全部が破棄されても「対象なし」と数えられない
                RemoveDestroyed();
                if (_schedule.ShouldScan(now, _originals.Count == 0, _settings.RescanInterval.Value))
                    found = FindMaterials();
            }
            for (var i = 0; i < _slots.Length; i++)
            {
                var tone = (_slots[i].Saturation.Value, _slots[i].Brightness.Value);
                // 毎フレーム書く形は採らない。対象は 2,000 個近くあり、書き直すだけで 1 フレームに数 ms かかる
                if (found || _slots[i].Applied != tone)
                    Apply(i, tone.Item1, tone.Item2);
            }
        }

        /// <summary>次の Tick で、間隔を待たずに対象のマテリアルを探し直す</summary>
        public void RequestScan()
        {
            _schedule.RequestScan();
        }

        /// <summary>書き換えた掛け色を元に戻す。複数回呼び出してよい</summary>
        public void Dispose()
        {
            Restore();
        }

        private bool FindMaterials()
        {
            var found = false;
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material == null || _originals.ContainsKey(material) || !IsTarget(material))
                    continue;
                var originals = new Color[_slots.Length];
                for (var i = 0; i < _slots.Length; i++)
                    originals[i] = material.GetColor(_slots[i].ColorId);
                _originals[material] = originals;
                found = true;
            }
            return found;
        }

        private bool IsTarget(Material material)
        {
            // 掛け色を持つことだけで選ぶ形は採らない。キーワードが無効なキャラ用のマテリアルも掛け色を持ち、ライトマップを使わないのに色が変わる
            if (!material.IsKeywordEnabled(LightMapKeyword))
                return false;
            foreach (var slot in _slots)
            {
                if (!material.HasProperty(slot.ColorId))
                    return false;
            }
            return true;
        }

        private void RemoveDestroyed()
        {
            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                    _destroyed.Add(pair.Key);
            }
            foreach (var material in _destroyed)
                _originals.Remove(material);
            _destroyed.Clear();
        }

        private void Apply(int index, float saturation, float brightness)
        {
            var slot = _slots[index];
            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                    continue;
                // 今のマテリアルの値から求める形は採らない。設定を変えるたびに調整が重なり、元の色へ戻せなくなる
                var original = pair.Value[index];
                var colorSaturation = !slot.BluishOnly || LightmapColorAdjust.IsBluish(original.r, original.b) ? saturation : 1f;
                var (r, g, b) = LightmapColorAdjust.Adjust(original.r, original.g, original.b, colorSaturation, brightness);
                pair.Key.SetColor(slot.ColorId, new Color(r, g, b, original.a));
            }
            slot.Applied = (saturation, brightness);
        }

        private void Restore()
        {
            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                    continue;
                for (var i = 0; i < _slots.Length; i++)
                    pair.Key.SetColor(_slots[i].ColorId, pair.Value[i]);
            }
            _originals.Clear();
            foreach (var slot in _slots)
                slot.Applied = null;
            // 次の定期確認を待つ形は採らない。有効へ戻してから色が変わるまで、最長で ScanInterval 秒かかる
            _schedule.RequestScan();
        }
    }
}
