using System.Collections.Generic;
using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class NightSkyKeysTests
    {
        // ゲームの晴れの空の、真上の色（夜・夕焼け・昼）
        private static readonly SkyKey NightTop = new SkyKey(0.425f, 0.01f, 0.01f, 0.04f);
        private static readonly SkyKey SunsetTop = new SkyKey(0.5f, 1f, 0.83f, 0.43f);
        private static readonly SkyKey DayTop = new SkyKey(0.575f, 0f, 0.58f, 0.75f);

        // 設定する夜空の真上の色の例
        private static readonly SkyKey Night = new SkyKey(0f, 0.08f, 0.14f, 0.21f);

        private static SkyKey[] TopKeys() => new[] { NightTop, SunsetTop, DayTop };

        [Fact]
        public void 強さ0なら元の色のまま()
        {
            var result = NightSkyKeys.Tint(TopKeys(), Night, 0f);

            AssertKeysEqual(TopKeys(), result);
        }

        [Fact]
        public void 強さ1なら先頭のキーが指定の色になる()
        {
            var result = NightSkyKeys.Tint(TopKeys(), Night, 1f);

            AssertColor(Night.R, Night.G, Night.B, result[0]);
        }

        [Fact]
        public void 強さ0_5なら先頭のキーが元の色と指定の色の中間になる()
        {
            var result = NightSkyKeys.Tint(TopKeys(), Night, 0.5f);

            AssertColor(0.045f, 0.075f, 0.125f, result[0]);
        }

        [Theory]
        [InlineData(-0.5f, 0f)]
        [InlineData(1.5f, 1f)]
        public void 範囲外の強さは0から1に丸める(float strength, float clamped)
        {
            var result = NightSkyKeys.Tint(TopKeys(), Night, strength);
            var expected = NightSkyKeys.Tint(TopKeys(), Night, clamped);

            AssertKeysEqual(expected, result);
        }

        [Fact]
        public void 先頭のキーの時刻と2番目以降のキーは変わらない()
        {
            var result = NightSkyKeys.Tint(TopKeys(), Night, 1f);

            Assert.Equal(3, result.Count);
            Assert.Equal(NightTop.Time, result[0].Time);
            AssertKeysEqual(new[] { SunsetTop, DayTop }, new[] { result[1], result[2] });
        }

        [Fact]
        public void 入力の列は書き換えない()
        {
            var keys = TopKeys();

            NightSkyKeys.Tint(keys, Night, 1f);

            AssertKeysEqual(TopKeys(), keys);
        }

        [Fact]
        public void nullと空の列はそのまま返す()
        {
            var empty = new SkyKey[0];

            Assert.Null(NightSkyKeys.Tint(null, Night, 1f));
            Assert.Same(empty, NightSkyKeys.Tint(empty, Night, 1f));
        }

        private static void AssertColor(float r, float g, float b, SkyKey actual)
        {
            Assert.Equal(r, actual.R, 4);
            Assert.Equal(g, actual.G, 4);
            Assert.Equal(b, actual.B, 4);
        }

        private static void AssertKeysEqual(IReadOnlyList<SkyKey> expected, IReadOnlyList<SkyKey> actual)
        {
            Assert.Equal(expected.Count, actual.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.Equal(expected[i].Time, actual[i].Time);
                Assert.Equal(expected[i].R, actual[i].R);
                Assert.Equal(expected[i].G, actual[i].G);
                Assert.Equal(expected[i].B, actual[i].B);
            }
        }
    }
}
