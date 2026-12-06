using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class CloudLightTests
    {
        [Theory]
        [InlineData(-0.02f)]
        [InlineData(0.5f)]
        public void 日が昇りきると太陽で強さ1(float sunHeight)
        {
            var light = CloudLight.Resolve(sunHeight);

            Assert.True(light.IsSun);
            Assert.Equal(1f, light.Strength, 5);
        }

        [Fact]
        public void 日没の途中は太陽で弱まる()
        {
            var light = CloudLight.Resolve(-0.07f);

            Assert.True(light.IsSun);
            Assert.Equal(0.5f, light.Strength, 3);
        }

        [Fact]
        public void 切り替わる高さのすぐ上は太陽でほぼ0()
        {
            var light = CloudLight.Resolve(-0.11f);

            Assert.True(light.IsSun);
            Assert.InRange(light.Strength, 0f, 0.05f);
        }

        [Fact]
        public void 切り替わる高さでは月で0()
        {
            var light = CloudLight.Resolve(-0.12f);

            Assert.False(light.IsSun);
            Assert.Equal(0f, light.Strength);
        }

        [Fact]
        public void 切り替わる高さのすぐ下は月でほぼ0()
        {
            var light = CloudLight.Resolve(-0.13f);

            Assert.False(light.IsSun);
            Assert.InRange(light.Strength, 0f, 0.05f);
        }

        [Fact]
        public void 夜の入りは月で強まる()
        {
            var light = CloudLight.Resolve(-0.17f);

            Assert.False(light.IsSun);
            Assert.Equal(0.5f, light.Strength, 3);
        }

        [Theory]
        [InlineData(-0.22f)]
        [InlineData(-0.8f)]
        public void 日が沈みきると月で強さ1(float sunHeight)
        {
            var light = CloudLight.Resolve(sunHeight);

            Assert.False(light.IsSun);
            Assert.Equal(1f, light.Strength, 5);
        }
    }
}
