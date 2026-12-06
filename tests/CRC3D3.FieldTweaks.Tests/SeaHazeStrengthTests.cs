using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class SeaHazeStrengthTests
    {
        private const float Day = 0.4f;
        private const float Twilight = 0.3f;
        private const float Night = 0.9f;

        [Fact]
        public void 昼の重みだけなら昼の濃さ()
            => Assert.Equal(Day, SeaHazeStrength.Resolve(1f, 0f, 0f, 0f, 0f, Day, Twilight, Night), 5);

        [Theory]
        [InlineData(1f, 0f)]
        [InlineData(0f, 1f)]
        public void 朝焼けと夕焼けは朝夕の濃さ(float sunrise, float sunset)
            => Assert.Equal(Twilight, SeaHazeStrength.Resolve(0f, sunrise, sunset, 0f, 0f, Day, Twilight, Night), 5);

        [Theory]
        [InlineData(1f, 0f)]
        [InlineData(0f, 1f)]
        public void 夜と深夜は夜の濃さ(float night, float midnight)
            => Assert.Equal(Night, SeaHazeStrength.Resolve(0f, 0f, 0f, night, midnight, Day, Twilight, Night), 5);

        [Fact]
        public void 移り変わりの途中は重みで混ぜる()
            => Assert.Equal(0.3f * Twilight + 0.7f * Night, SeaHazeStrength.Resolve(0f, 0f, 0.3f, 0.7f, 0f, Day, Twilight, Night), 5);

        [Theory]
        [InlineData(1f)]
        [InlineData(0.2f)]
        public void 重みの合計が1でなければ合計で割る(float weight)
            => Assert.Equal(0.5f * Day + 0.5f * Night, SeaHazeStrength.Resolve(weight, 0f, 0f, weight, 0f, Day, Twilight, Night), 5);

        [Fact]
        public void 重みがすべて0なら昼の濃さ()
            => Assert.Equal(Day, SeaHazeStrength.Resolve(0f, 0f, 0f, 0f, 0f, Day, Twilight, Night), 5);
    }
}
