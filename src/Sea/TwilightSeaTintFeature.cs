using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 昼と朝夕が混ざる間だけ、島の海の昼の色味を設定の色へ寄せ、水色と夕焼けの色が混ざって緑に濁るのを防ぐ
    /// </summary>
    internal sealed class TwilightSeaTintFeature : IDisposable
    {
        private const string SeaMaterialName = "crc_Island_Sea";
        private static readonly int DayColorId = Shader.PropertyToID("_LightMapDayColor");

        private readonly Settings _settings;
        private readonly ScanSchedule _schedule = new ScanSchedule();
        private readonly Dictionary<Material, Color> _originals = new Dictionary<Material, Color>();
        private readonly List<Material> _destroyed = new List<Material>();

        /// <summary>海のマテリアルは Tick の中で探す</summary>
        public TwilightSeaTintFeature(Settings settings)
        {
            _settings = settings;
        }

        /// <summary>毎フレーム呼び出す。now は起点を共通にした経過秒</summary>
        public void Tick(float now)
        {
            if (!_settings.TwilightEnabled.Value)
            {
                Restore();
                return;
            }

            if (_schedule.TryBeginCheck(now, _settings.ScanInterval.Value)
                && _schedule.ShouldScan(now, _originals.Count == 0, _settings.RescanInterval.Value))
                FindMaterials();
            if (_originals.Count == 0)
                return;

            var gameManager = GameMain.GameManager;
            var cycle = gameManager != null ? gameManager.dayNightCycle : null;
            var twilight = cycle != null ? cycle.blendWeightSunrise + cycle.blendWeightSunset : 0f;
            var tint = _settings.TwilightSeaColor.Value;

            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                {
                    _destroyed.Add(pair.Key);
                    continue;
                }
                pair.Key.SetColor(DayColorId, Color.Lerp(pair.Value, tint, twilight));
            }
            foreach (var material in _destroyed)
                _originals.Remove(material);
            _destroyed.Clear();
        }

        /// <summary>次の Tick で、間隔を待たずに海のマテリアルを探し直す</summary>
        public void RequestScan()
        {
            _schedule.RequestScan();
        }

        /// <summary>書き換えた色味を元に戻す。複数回呼び出してよい</summary>
        public void Dispose()
        {
            Restore();
        }

        private void FindMaterials()
        {
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material == null || material.name != SeaMaterialName || _originals.ContainsKey(material))
                    continue;
                if (!material.HasProperty(DayColorId))
                    continue;
                _originals[material] = material.GetColor(DayColorId);
            }
        }

        private void Restore()
        {
            foreach (var pair in _originals)
            {
                if (pair.Key != null)
                    pair.Key.SetColor(DayColorId, pair.Value);
            }
            _originals.Clear();
        }
    }
}
