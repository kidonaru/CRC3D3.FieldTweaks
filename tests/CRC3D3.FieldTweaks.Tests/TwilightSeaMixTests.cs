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
        [InlineData(0.5f, 0f)]
        [InlineData(0f, 0.5f)]
        public void テクスチャの色は昼と朝夕が半々のとき一番寄せる(float sunrise, float sunset)
            => Assert.Equal(1f, TwilightSeaMix.Albedo(0.5f, sunrise, sunset), 5);

        [Theory]
        [InlineData(1f, 0f, 0f)]
        [InlineData(0f, 0f, 1f)]
        [InlineData(0f, 0.55f, 0f)]
        public void テクスチャの色は昼か朝夕のどちらかだけなら寄せない(float day, float sunrise, float sunset)
            => Assert.Equal(0f, TwilightSeaMix.Albedo(day, sunrise, sunset), 5);

        [Fact]
        public void 夕方17時の重みではテクスチャの色をほぼ寄せきる()
            => Assert.InRange(TwilightSeaMix.Albedo(0.36f, 0f, 0.64f), 0.9f, 1f);
    }
}
