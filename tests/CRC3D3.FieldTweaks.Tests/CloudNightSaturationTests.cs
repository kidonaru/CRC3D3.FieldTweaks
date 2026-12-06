using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class CloudNightSaturationTests
    {
        [Theory]
        [InlineData(1f)]
        [InlineData(0f)]
        [InlineData(CloudLight.SunFullHeight)]
        public void 太陽の光が強さ1ならゲームの色のまま(float sunHeight)
            => Assert.Equal(1f, CloudNightSaturation.Resolve(0.4f, CloudLight.Resolve(sunHeight)), 5);

        [Fact]
        public void 太陽の光が弱まる途中は1と設定の値の間になる()
        {
            var middle = (CloudLight.SunFullHeight + CloudLight.SwitchHeight) * 0.5f;
            Assert.Equal(0.7f, CloudNightSaturation.Resolve(0.4f, CloudLight.Resolve(middle)), 5);
        }

        [Theory]
        [InlineData(CloudLight.SwitchHeight)]
        [InlineData(CloudLight.MoonFullHeight)]
        [InlineData(-1f)]
        public void 太陽の光が消えた後は設定の値になる(float sunHeight)
            => Assert.Equal(0.4f, CloudNightSaturation.Resolve(0.4f, CloudLight.Resolve(sunHeight)), 5);

        [Fact]
        public void 設定が1なら夜もゲームの色のまま()
            => Assert.Equal(1f, CloudNightSaturation.Resolve(1f, CloudLight.Resolve(-1f)), 5);
    }
}
