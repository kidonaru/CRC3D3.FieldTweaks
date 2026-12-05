using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class LightmapColorAdjustTests
    {
        // ゲームの夜の掛け色で、もっとも多い青
        private const float NightR = 0.22f;
        private const float NightG = 0.31f;
        private const float NightB = 0.52f;

        [Fact]
        public void 彩度1と明るさ1なら元の色のまま()
        {
            var (r, g, b) = LightmapColorAdjust.Adjust(NightR, NightG, NightB, 1f, 1f);

            Assert.Equal(NightR, r, 5);
            Assert.Equal(NightG, g, 5);
            Assert.Equal(NightB, b, 5);
        }

        [Fact]
        public void 彩度0なら輝度の無彩色になる()
        {
            var luminance = LightmapColorAdjust.LuminanceR * NightR + LightmapColorAdjust.LuminanceG * NightG + LightmapColorAdjust.LuminanceB * NightB;

            var (r, g, b) = LightmapColorAdjust.Adjust(NightR, NightG, NightB, 0f, 1f);

            Assert.Equal(luminance, r, 5);
            Assert.Equal(luminance, g, 5);
            Assert.Equal(luminance, b, 5);
        }

        [Fact]
        public void 彩度を下げると青みが弱まり輝度は変わらない()
        {
            var (r, g, b) = LightmapColorAdjust.Adjust(NightR, NightG, NightB, 0.5f, 1f);

            Assert.True(b - r < NightB - NightR);
            Assert.Equal(
                LightmapColorAdjust.LuminanceR * NightR + LightmapColorAdjust.LuminanceG * NightG + LightmapColorAdjust.LuminanceB * NightB,
                LightmapColorAdjust.LuminanceR * r + LightmapColorAdjust.LuminanceG * g + LightmapColorAdjust.LuminanceB * b,
                5);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.5f)]
        [InlineData(2f)]
        public void 明るさは全チャンネルに等しく掛かる(float brightness)
        {
            var (baseR, baseG, baseB) = LightmapColorAdjust.Adjust(NightR, NightG, NightB, 0.5f, 1f);

            var (r, g, b) = LightmapColorAdjust.Adjust(NightR, NightG, NightB, 0.5f, brightness);

            Assert.Equal(baseR * brightness, r, 5);
            Assert.Equal(baseG * brightness, g, 5);
            Assert.Equal(baseB * brightness, b, 5);
        }

        [Fact]
        public void 彩度が1を超えても負にならない()
        {
            var (r, g, b) = LightmapColorAdjust.Adjust(0f, 0.1f, 1f, 2f, 1f);

            Assert.True(r >= 0f);
            Assert.True(g >= 0f);
            Assert.True(b >= 0f);
        }

        [Fact]
        public void 青が赤より強い色だけを青みがかっていると判定する()
        {
            Assert.True(LightmapColorAdjust.IsBluish(NightR, NightB));
            // 夜に灯る窓の橙
            Assert.False(LightmapColorAdjust.IsBluish(1f, 0.32f));
            // 白
            Assert.False(LightmapColorAdjust.IsBluish(1f, 1f));
        }
    }
}
