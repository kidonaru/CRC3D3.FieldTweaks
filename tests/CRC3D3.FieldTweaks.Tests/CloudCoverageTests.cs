using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class CloudCoverageTests
    {
        [Theory]
        [InlineData(0f)]
        [InlineData(0.8f)]
        [InlineData(1f)]
        public void 晴れなら設定のまま(float coverage)
            => Assert.Equal(coverage, CloudCoverage.Resolve(coverage, 0f), 5);

        [Fact]
        public void 曇りきると曇りの量まで増える()
            => Assert.Equal(CloudCoverage.OvercastCoverage, CloudCoverage.Resolve(0f, 1f), 5);

        [Fact]
        public void 曇りが半分なら設定と曇りの量の中間()
            => Assert.Equal(0.4f, CloudCoverage.Resolve(0f, 0.5f), 5);

        [Theory]
        [InlineData(0.8f)]
        [InlineData(1f)]
        public void 設定が曇りの量以上なら曇っても減らない(float coverage)
            => Assert.Equal(coverage, CloudCoverage.Resolve(coverage, 1f), 5);

        [Fact]
        public void 曇りの重みが1を超えると1と同じ()
            => Assert.Equal(CloudCoverage.Resolve(0.2f, 1f), CloudCoverage.Resolve(0.2f, 1.5f), 5);

        [Fact]
        public void 曇りの重みが負なら晴れと同じ()
            => Assert.Equal(0.2f, CloudCoverage.Resolve(0.2f, -0.5f), 5);
    }
}
