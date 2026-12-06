using System;
using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class NightSkyPresetsTests
    {
        [Fact]
        public void プリセットの色そのままなら自分の位置を返す()
        {
            for (var i = 0; i < NightSkyPresets.All.Count; i++)
                Assert.Equal(i, NightSkyPresets.IndexOf(NightSkyPresets.All[i].Top, NightSkyPresets.All[i].Horizon));
        }

        [Fact]
        public void 設定ファイルの8ビットに丸めた色でも自分の位置を返す()
        {
            for (var i = 0; i < NightSkyPresets.All.Count; i++)
            {
                var preset = NightSkyPresets.All[i];
                Assert.Equal(i, NightSkyPresets.IndexOf(Quantize(preset.Top), Quantize(preset.Horizon)));
            }
        }

        [Fact]
        public void どのプリセットとも違う色なら見つからない()
        {
            var preset = NightSkyPresets.Default;
            var edited = new SkyKey(0f, preset.Top.R + 0.02f, preset.Top.G, preset.Top.B);

            Assert.Equal(-1, NightSkyPresets.IndexOf(edited, preset.Horizon));
        }

        [Fact]
        public void 真上と地平が別々のプリセットの色なら見つからない()
        {
            Assert.Equal(-1, NightSkyPresets.IndexOf(NightSkyPresets.All[0].Top, NightSkyPresets.All[1].Horizon));
        }

        private static SkyKey Quantize(SkyKey key)
        {
            return new SkyKey(key.Time, Quantize(key.R), Quantize(key.G), Quantize(key.B));
        }

        private static float Quantize(float value)
        {
            return (float)Math.Round(value * 255f) / 255f;
        }
    }
}
