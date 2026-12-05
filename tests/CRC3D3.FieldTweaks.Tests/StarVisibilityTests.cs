using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class StarVisibilityTests
    {
        [Fact]
        public void 昼は0()
            => Assert.Equal(0f, StarVisibility.Resolve(0f, 0f, 1f));

        [Theory]
        [InlineData(0.1f)]
        [InlineData(0.3f)]
        public void 薄明の前半は0(float nightWeight)
            => Assert.Equal(0f, StarVisibility.Resolve(nightWeight, 0f, 1f));

        [Fact]
        public void 薄明の後半は夜へ向けて明るくなる()
        {
            var early = StarVisibility.Resolve(0.5f, 0f, 1f);
            var late = StarVisibility.Resolve(0.8f, 0f, 1f);

            Assert.InRange(early, 0.01f, 0.99f);
            Assert.InRange(late, early + 0.01f, 0.99f);
        }

        [Theory]
        [InlineData(1f)]
        [InlineData(1.5f)]
        public void 夜は明るさそのまま(float brightness)
            => Assert.Equal(brightness, StarVisibility.Resolve(1f, 0f, brightness), 5);

        [Fact]
        public void 曇りが半分なら明るさも半分()
            => Assert.Equal(0.75f, StarVisibility.Resolve(1f, 0.5f, 1.5f), 5);

        [Theory]
        [InlineData(1f)]
        [InlineData(1.5f)]
        public void 曇りきると0(float cloudyWeight)
            => Assert.Equal(0f, StarVisibility.Resolve(1f, cloudyWeight, 1f));

        [Theory]
        [InlineData(0f)]
        [InlineData(-1f)]
        public void 明るさ0以下で0(float brightness)
            => Assert.Equal(0f, StarVisibility.Resolve(1f, 0f, brightness));
    }
}
