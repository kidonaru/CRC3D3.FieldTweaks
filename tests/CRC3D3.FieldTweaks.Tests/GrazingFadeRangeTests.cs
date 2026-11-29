using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class GrazingFadeRangeTests
    {
        [Fact]
        public void 既定値はそのまま通る()
        {
            var r = GrazingFadeRange.Resolve(0f, 0.15f);

            Assert.Equal(0f, r.Start);
            Assert.Equal(0.15f, r.End);
        }

        [Fact]
        public void 終了が開始以下なら最小幅だけ離す()
        {
            var r = GrazingFadeRange.Resolve(0.3f, 0.1f);

            Assert.Equal(0.3f, r.Start);
            Assert.Equal(0.31f, r.End, 4);
        }

        [Fact]
        public void 開始と終了が同じでも幅を持つ()
        {
            var r = GrazingFadeRange.Resolve(0f, 0f);

            Assert.True(r.End - r.Start >= GrazingFadeRange.MinWidth - 1e-6f);
        }

        [Fact]
        public void 範囲外の値は内積の範囲へ丸める()
        {
            var r = GrazingFadeRange.Resolve(-5f, 5f);

            Assert.Equal(-1f, r.Start);
            Assert.Equal(1f, r.End);
        }

        [Fact]
        public void NaNは既定の範囲にする()
        {
            var r = GrazingFadeRange.Resolve(float.NaN, float.NaN);

            Assert.Equal(0f, r.Start);
            Assert.Equal(0.15f, r.End);
        }

        [Fact]
        public void 片方だけNaNならその側だけ既定値にする()
        {
            var r = GrazingFadeRange.Resolve(float.NaN, 0.3f);

            Assert.Equal(0f, r.Start);
            Assert.Equal(0.3f, r.End);
        }

        [Theory]
        [InlineData(float.PositiveInfinity, float.NegativeInfinity)]
        [InlineData(float.NegativeInfinity, float.PositiveInfinity)]
        [InlineData(0.4f, 0.02f)]
        [InlineData(1f, 1f)]
        [InlineData(-1f, -1f)]
        public void どんな値でも有限で開始が終了より小さい(float start, float end)
        {
            var r = GrazingFadeRange.Resolve(start, end);

            Assert.True(float.IsFinite(r.Start) && float.IsFinite(r.End));
            Assert.True(r.End - r.Start >= GrazingFadeRange.MinWidth - 1e-6f);
            Assert.InRange(r.Start, -1f, 1f);
            Assert.InRange(r.End, -1f, 1f);
        }
    }
}
