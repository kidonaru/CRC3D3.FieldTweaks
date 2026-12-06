using System.Collections.Generic;
using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class SkyBandKeysTests
    {
        // ゲームの晴れの空の、真上の色（夜・夕焼け・昼・日が高い昼）
        private static readonly SkyKey NightTop = new SkyKey(0.425f, 0.01f, 0.01f, 0.04f);
        private static readonly SkyKey SunsetTop = new SkyKey(0.5f, 1f, 0.83f, 0.43f);
        private static readonly SkyKey DayTop = new SkyKey(0.575f, 0f, 0.58f, 0.75f);
        private static readonly SkyKey DayTopLate = new SkyKey(0.842f, 0.01f, 0.55f, 0.81f);

        private static readonly SkyKey Night = new SkyKey(0f, 0.08f, 0.14f, 0.21f);
        private static readonly SkyKey Sunset = new SkyKey(0f, 0.9f, 0.4f, 0.5f);
        private static readonly SkyKey Day = new SkyKey(0f, 0.2f, 0.5f, 0.9f);

        private static readonly SkyBandColors All = new SkyBandColors(Day, Sunset, Night);

        private static SkyKey[] TopKeys() => new[] { NightTop, SunsetTop, DayTop, DayTopLate };

        [Fact]
        public void 強さ0なら元の色のまま()
        {
            var result = SkyBandKeys.Tint(TopKeys(), All, 0f);

            AssertKeysEqual(TopKeys(), result);
        }

        [Fact]
        public void 強さ1なら先頭が夜_時刻0_5のキーが夕方_その次が昼の色になる()
        {
            var result = SkyBandKeys.Tint(TopKeys(), All, 1f);

            AssertColor(Night.R, Night.G, Night.B, result[0]);
            AssertColor(Sunset.R, Sunset.G, Sunset.B, result[1]);
            AssertColor(Day.R, Day.G, Day.B, result[2]);
        }

        [Fact]
        public void 強さ0_5なら元の色と指定の色の中間になる()
        {
            var result = SkyBandKeys.Tint(TopKeys(), All, 0.5f);

            AssertColor(0.045f, 0.075f, 0.125f, result[0]);
            AssertColor(0.95f, 0.615f, 0.465f, result[1]);
            AssertColor(0.1f, 0.54f, 0.825f, result[2]);
        }

        [Fact]
        public void 日が高い昼のキーは日が低い昼のキーと同じだけ動く()
        {
            var result = SkyBandKeys.Tint(TopKeys(), All, 1f);

            AssertColor(
                DayTopLate.R + (Day.R - DayTop.R),
                DayTopLate.G + (Day.G - DayTop.G),
                DayTopLate.B + (Day.B - DayTop.B),
                result[3]);
        }

        [Fact]
        public void 昼のキーをずらした色は0から1に丸める()
        {
            var white = new SkyKey(0f, 1f, 1f, 1f);
            var result = SkyBandKeys.Tint(TopKeys(), new SkyBandColors(white, null, null), 1f);

            AssertColor(1f, 0.97f, 1f, result[3]);
        }

        [Fact]
        public void 日が低い昼のキーへ指定の色を置けば日が高い昼のキーも元のまま()
        {
            var result = SkyBandKeys.Tint(TopKeys(), new SkyBandColors(DayTop, SunsetTop, NightTop), 1f);

            AssertKeysEqual(TopKeys(), result);
        }

        [Fact]
        public void 色の無い時間帯のキーは変わらない()
        {
            var result = SkyBandKeys.Tint(TopKeys(), new SkyBandColors(null, Sunset, null), 1f);

            AssertKeysEqual(new[] { NightTop, DayTop, DayTopLate }, new[] { result[0], result[2], result[3] });
            AssertColor(Sunset.R, Sunset.G, Sunset.B, result[1]);
        }

        [Fact]
        public void 夕方のキーは時刻が0_5に一番近いキーを選ぶ()
        {
            var keys = new[] { NightTop, new SkyKey(0.46f, 0.3f, 0.2f, 0.4f), SunsetTop, DayTop };

            var result = SkyBandKeys.Tint(keys, new SkyBandColors(null, Sunset, null), 1f);

            AssertKeysEqual(new[] { keys[1] }, new[] { result[1] });
            AssertColor(Sunset.R, Sunset.G, Sunset.B, result[2]);
        }

        [Theory]
        [InlineData(-0.5f, 0f)]
        [InlineData(1.5f, 1f)]
        public void 範囲外の強さは0から1に丸める(float strength, float clamped)
        {
            var result = SkyBandKeys.Tint(TopKeys(), All, strength);
            var expected = SkyBandKeys.Tint(TopKeys(), All, clamped);

            AssertKeysEqual(expected, result);
        }

        [Fact]
        public void キーの時刻と数は変わらない()
        {
            var result = SkyBandKeys.Tint(TopKeys(), All, 1f);

            Assert.Equal(4, result.Count);
            for (var i = 0; i < result.Count; i++)
                Assert.Equal(TopKeys()[i].Time, result[i].Time);
        }

        [Fact]
        public void キーが1つなら夜の色だけを掛ける()
        {
            var result = SkyBandKeys.Tint(new[] { NightTop }, All, 1f);

            AssertColor(Night.R, Night.G, Night.B, Assert.Single(result));
        }

        [Fact]
        public void 入力の列は書き換えない()
        {
            var keys = TopKeys();

            SkyBandKeys.Tint(keys, All, 1f);

            AssertKeysEqual(TopKeys(), keys);
        }

        [Fact]
        public void nullと空の列はそのまま返す()
        {
            var empty = new SkyKey[0];

            Assert.Null(SkyBandKeys.Tint(null, All, 1f));
            Assert.Same(empty, SkyBandKeys.Tint(empty, All, 1f));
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
