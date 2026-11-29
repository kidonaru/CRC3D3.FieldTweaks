using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class GrazingFadeGateTests
    {
        [Fact]
        public void 有効でシェーダーがありメインカメラで太陽に影があれば積む()
            => Assert.True(GrazingFadeGate.ShouldEnqueue(true, true, true, true));

        [Theory]
        [InlineData(false, true, true, true)]
        [InlineData(true, false, true, true)]
        [InlineData(true, true, false, true)]
        [InlineData(true, true, true, false)]
        public void どれかが欠けたら積まない(bool enabled, bool shaderReady, bool isMainCamera, bool sunCastsShadows)
            => Assert.False(GrazingFadeGate.ShouldEnqueue(enabled, shaderReady, isMainCamera, sunCastsShadows));

        [Fact]
        public void 影のあるメインライトなら描く()
            => Assert.True(GrazingFadeGate.ShouldDraw(0, true, true, 0.2f));

        [Theory]
        [InlineData(-1, true, true, 0.2f)]
        [InlineData(0, false, true, 0.2f)]
        [InlineData(0, true, false, 0.2f)]
        [InlineData(0, true, true, 0f)]
        public void メインライトの影が無ければ描かない(int index, bool supports, bool casts, float strength)
            => Assert.False(GrazingFadeGate.ShouldDraw(index, supports, casts, strength));
    }
}
