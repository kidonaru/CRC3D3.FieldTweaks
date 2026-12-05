using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 背景のマテリアルが持つ夜のライトマップの掛け色について、彩度と明るさを設定の値へ変え、夜と深夜の青みを抑える。彩度を変えるのは青みがかった掛け色だけ
    /// </summary>
    internal sealed class NightLightmapColorFeature : IDisposable
    {
        private const string LightMapKeyword = "_USE_LIGHT_MAP_TEX";
        // _LightMapMidnightColor も書く形は採らない。背景のシェーダーは深夜（22〜5 時）の重みのときも _LightMapNightColor を掛けていて、深夜側の色は読まない
        private static readonly int ColorId = Shader.PropertyToID("_LightMapNightColor");

        private readonly Settings _settings;
        private readonly ScanSchedule _schedule = new ScanSchedule();
        private readonly Dictionary<Material, Color> _originals = new Dictionary<Material, Color>();
        private readonly List<Material> _destroyed = new List<Material>();
        private (float Saturation, float Brightness)? _applied;

        /// <summary>対象のマテリアルは Tick の中で探す</summary>
        public NightLightmapColorFeature(Settings settings)
        {
            _settings = settings;
        }

        /// <summary>毎フレーム呼び出す。now は起点を共通にした経過秒</summary>
        public void Tick(float now)
        {
            if (!_settings.LightmapNightEnabled.Value)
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
            var saturation = _settings.LightmapNightSaturation.Value;
            var brightness = _settings.LightmapNightBrightness.Value;
            // 毎フレーム書く形は採らない。対象は 2,000 個近くあり、書き直すだけで 1 フレームに数 ms かかる
            if (found || _applied != (saturation, brightness))
                Apply(saturation, brightness);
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
                _originals[material] = material.GetColor(ColorId);
                found = true;
            }
            return found;
        }

        private static bool IsTarget(Material material)
        {
            // 掛け色を持つことだけで選ぶ形は採らない。キーワードが無効なキャラ用のマテリアルも夜の掛け色を持ち、ライトマップを使わないのに色が変わる
            return material.IsKeywordEnabled(LightMapKeyword) && material.HasProperty(ColorId);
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

        private void Apply(float saturation, float brightness)
        {
            foreach (var pair in _originals)
            {
                if (pair.Key == null)
                    continue;
                // 今のマテリアルの値から求める形は採らない。設定を変えるたびに調整が重なり、元の色へ戻せなくなる
                var original = pair.Value;
                // 暖色の掛け色まで彩度を変える形は採らない。夜に灯る窓の橙や黄が白っぽくなる
                var colorSaturation = LightmapColorAdjust.IsBluish(original.r, original.b) ? saturation : 1f;
                var (r, g, b) = LightmapColorAdjust.Adjust(original.r, original.g, original.b, colorSaturation, brightness);
                pair.Key.SetColor(ColorId, new Color(r, g, b, original.a));
            }
            _applied = (saturation, brightness);
        }

        private void Restore()
        {
            foreach (var pair in _originals)
            {
                if (pair.Key != null)
                    pair.Key.SetColor(ColorId, pair.Value);
            }
            _originals.Clear();
            _applied = null;
            // 次の定期確認を待つ形は採らない。有効へ戻してから色が変わるまで、最長で ScanInterval 秒かかる
            _schedule.RequestScan();
        }
    }
}
