using System.Collections.Generic;
using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class TwilightSkyKeysTests
    {
        // ゲームの晴れの空の、地平の色（夜・夕焼け・昼）
        private static readonly SkyKey Night = new SkyKey(0.425f, 0.07f, 0.07f, 0.10f);
        private static readonly SkyKey Sunset = new SkyKey(0.5f, 1f, 0.53f, 0.16f);
        private static readonly SkyKey Day = new SkyKey(0.575f, 0.04f, 0.9f, 0.95f);
        private static readonly SkyKey Mid = new SkyKey(0f, 0.95f, 0.8f, 0.7f);

        [Fact]
        public void 夕焼けと昼の間にだけ中間のキーを足す()
        {
            var result = TwilightSkyKeys.InsertMidKeys(new[] { Night, Sunset, Day }, Mid);

            Assert.NotNull(result);
            Assert.Equal(4, result.Count);
            Assert.Equal(0.5375f, result[2].Time, 4);
            Assert.Equal(Mid.R, result[2].R);
            Assert.Equal(Mid.G, result[2].G);
            Assert.Equal(Mid.B, result[2].B);
            Assert.Equal(Day.Time, result[3].Time);
        }

        [Fact]
        public void 曇りの地平の無彩色区間には中間キーを足さない()
        {
            var cloudyHorizonKeys = new[] { Night, new SkyKey(0.5f, 0.426f, 0.376f, 0.338f), new SkyKey(0.575f, 0.29f, 0.363f, 0.367f) };

            Assert.Null(TwilightSkyKeys.InsertMidKeys(cloudyHorizonKeys, Mid));
        }

        [Fact]
        public void 足すとキーの上限を超えるならそのままにする()
        {
            var keys = new List<SkyKey>();
            for (var i = 0; i < TwilightSkyKeys.MaxKeys / 2; i++)
            {
                keys.Add(new SkyKey(i * 0.1f, Sunset.R, Sunset.G, Sunset.B));
                keys.Add(new SkyKey(i * 0.1f + 0.05f, Day.R, Day.G, Day.B));
            }

            Assert.Null(TwilightSkyKeys.InsertMidKeys(keys, Mid));
        }

        [Fact]
        public void キーが1つ以下なら何もしない()
        {
            Assert.Null(TwilightSkyKeys.InsertMidKeys(new[] { Sunset }, Mid));
            Assert.Null(TwilightSkyKeys.InsertMidKeys(new SkyKey[0], Mid));
        }

        [Theory]
        [InlineData(0f, 1f, 0f, true)]
        [InlineData(0.52f, 0.715f, 0.555f, true)]
        [InlineData(0.5f, 0.705f, 0.59f, true)]
        [InlineData(1f, 0.53f, 0.16f, false)]
        [InlineData(0.04f, 0.9f, 0.95f, false)]
        [InlineData(1f, 1f, 0f, false)]
        [InlineData(0.36f, 0.37f, 0.35f, false)]
        public void 緑の判定(float r, float g, float b, bool expected)
        {
            Assert.Equal(expected, TwilightSkyKeys.IsGreenish(r, g, b));
        }
    }
}
