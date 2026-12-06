using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class TwilightSeaMixTests
    {
        [Theory]
        [InlineData(0.64f, 0f)]
        [InlineData(0f, 0.64f)]
        public void 昼の色味は朝夕の重みだけ寄せる(float sunrise, float sunset)
            => Assert.Equal(0.64f, TwilightSeaMix.DayTint(sunrise, sunset), 5);

        [Theory]
        [InlineData(0.64f)]
        [InlineData(1f)]
        public void テクスチャの色は夕焼けの重みだけ寄せる(float sunset)
            => Assert.Equal(sunset, TwilightSeaMix.Albedo(0f, sunset), 5);

        [Fact]
        public void テクスチャの色は朝焼けでは半分だけ寄せる()
            => Assert.Equal(0.5f, TwilightSeaMix.Albedo(1f, 0f), 5);

        [Fact]
        public void 朝夕の重みが無ければテクスチャの色を寄せない()
            => Assert.Equal(0f, TwilightSeaMix.Albedo(0f, 0f), 5);

        [Fact]
        public void 重みの和が1を超えても寄せる強さは1まで()
            => Assert.Equal(1f, TwilightSeaMix.Albedo(1f, 1f), 5);
    }
}
