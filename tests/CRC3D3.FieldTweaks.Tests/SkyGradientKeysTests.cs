using System.Collections.Generic;
using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class SkyGradientKeysTests
    {
        // ゲームの晴れの空の、地平の色（夜・夕焼け・昼）
        private static readonly SkyKey Night = new SkyKey(0.425f, 0.07f, 0.07f, 0.10f);
        private static readonly SkyKey Sunset = new SkyKey(0.5f, 1f, 0.53f, 0.16f);
        private static readonly SkyKey Day = new SkyKey(0.575f, 0.04f, 0.9f, 0.95f);

        // ゲームの晴れの空の、真上の色（夜・夕焼け・昼）
        private static readonly SkyKey NightTop = new SkyKey(0.425f, 0.01f, 0.01f, 0.04f);
        private static readonly SkyKey SunsetTop = new SkyKey(0.5f, 1f, 0.83f, 0.43f);
        private static readonly SkyKey DayTop = new SkyKey(0.575f, 0f, 0.58f, 0.75f);
        private static readonly SkyKey DayTopLate = new SkyKey(0.842f, 0.01f, 0.55f, 0.81f);

        // 設定する色の例
        private static readonly SkyKey NightSkyTop = new SkyKey(0f, 0.08f, 0.14f, 0.21f);
        private static readonly SkyKey NightSkyHorizon = new SkyKey(0f, 0.33f, 0.32f, 0.38f);
        private static readonly SkyKey TwilightTop = new SkyKey(0f, 0.55f, 0.62f, 0.85f);
        private static readonly SkyKey TwilightHorizon = new SkyKey(0f, 0.95f, 0.80f, 0.70f);
        private static readonly SkyKey Dusk = new SkyKey(0f, 0.30f, 0.22f, 0.45f);

        private static readonly SkyBandColors NoBands = default;

        private static SkyBandColors NightOnly(SkyKey night) => new SkyBandColors(null, null, night);

        private static SkyKey[] TopKeys() => new[] { NightTop, SunsetTop, DayTop, DayTopLate };
        private static SkyKey[] HorizonKeys() => new[] { Night, Sunset, Day };

        [Fact]
        public void 夜も朝夕も無効なら何も変えない()
        {
            Assert.Null(SkyGradientKeys.Compose(TopKeys(), NoBands, 1f, null, null));
        }

        [Fact]
        public void 夜だけ有効なら先頭のキーだけが変わる()
        {
            var result = SkyGradientKeys.Compose(TopKeys(), NightOnly(NightSkyTop), 0.5f, null, null);

            Assert.NotNull(result);
            Assert.Equal(TopKeys().Length, result.Count);
            AssertColor(0.045f, 0.075f, 0.125f, result[0]);
            Assert.Equal(NightTop.Time, result[0].Time);
            AssertKeysEqual(new[] { SunsetTop, DayTop, DayTopLate }, new[] { result[1], result[2], result[3] });
        }

        [Fact]
        public void 夜だけ有効でも強さ0なら何も変えない()
        {
            Assert.Null(SkyGradientKeys.Compose(TopKeys(), NightOnly(NightSkyTop), 0f, null, null));
        }

        [Fact]
        public void 朝夕だけ有効なら中間キーを足した結果と一致する()
        {
            AssertKeysEqual(TwilightSkyKeys.InsertMidKeys(TopKeys(), TwilightTop, Dusk),
                SkyGradientKeys.Compose(TopKeys(), NoBands, 1f, TwilightTop, Dusk));
            AssertKeysEqual(TwilightSkyKeys.InsertMidKeys(HorizonKeys(), TwilightHorizon, Dusk),
                SkyGradientKeys.Compose(HorizonKeys(), NoBands, 1f, TwilightHorizon, Dusk));
        }

        [Fact]
        public void 両方有効でも強さ0なら朝夕だけ有効のときと一致する()
        {
            AssertKeysEqual(SkyGradientKeys.Compose(TopKeys(), NoBands, 0f, TwilightTop, Dusk),
                SkyGradientKeys.Compose(TopKeys(), NightOnly(NightSkyTop), 0f, TwilightTop, Dusk));
            AssertKeysEqual(SkyGradientKeys.Compose(HorizonKeys(), NoBands, 0f, TwilightHorizon, Dusk),
                SkyGradientKeys.Compose(HorizonKeys(), NightOnly(NightSkyHorizon), 0f, TwilightHorizon, Dusk));
        }

        [Theory]
        [InlineData(0.5f)]
        [InlineData(1f)]
        public void 両方有効なら真上は先頭が夜の色になり夜と夕焼けの間に夕暮れのキーが入る(float strength)
        {
            var result = SkyGradientKeys.Compose(TopKeys(), NightOnly(NightSkyTop), strength, TwilightTop, Dusk);

            Assert.NotNull(result);
            AssertKeysEqual(new[] { SkyBandKeys.Tint(TopKeys(), NightOnly(NightSkyTop), strength)[0] }, new[] { result[0] });
            Assert.Equal(0.4625f, result[1].Time, 4);
            AssertColor(Dusk.R, Dusk.G, Dusk.B, result[1]);
            Assert.Equal(SunsetTop.Time, result[2].Time);
        }

        [Theory]
        [InlineData(0.5f)]
        [InlineData(1f)]
        public void 両方有効なら地平は先頭が夜の色になり夕焼けと昼の間の中間キーが残る(float strength)
        {
            var result = SkyGradientKeys.Compose(HorizonKeys(), NightOnly(NightSkyHorizon), strength, TwilightHorizon, Dusk);

            Assert.NotNull(result);
            AssertKeysEqual(new[] { SkyBandKeys.Tint(HorizonKeys(), NightOnly(NightSkyHorizon), strength)[0] }, new[] { result[0] });
            var mid = FindKeyAt(result, 0.5375f);
            AssertColor(TwilightHorizon.R, TwilightHorizon.G, TwilightHorizon.B, mid);
        }

        [Fact]
        public void 中間キーを足す区間が無くても夜の色は残る()
        {
            var keys = new[] { Night, Sunset };
            Assert.Null(TwilightSkyKeys.InsertMidKeys(SkyBandKeys.Tint(keys, NightOnly(NightSkyHorizon), 1f), TwilightHorizon, Dusk));

            var result = SkyGradientKeys.Compose(keys, NightOnly(NightSkyHorizon), 1f, TwilightHorizon, Dusk);

            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            AssertColor(NightSkyHorizon.R, NightSkyHorizon.G, NightSkyHorizon.B, result[0]);
            AssertKeysEqual(new[] { Sunset }, new[] { result[1] });
        }

        [Fact]
        public void 夕方を青へ変えると夕方と昼の間に中間キーを足さない()
        {
            var blueSunset = new SkyKey(0f, 0.2f, 0.5f, 1f);
            var bands = new SkyBandColors(null, blueSunset, null);

            var result = SkyGradientKeys.Compose(HorizonKeys(), bands, 1f, TwilightHorizon, Dusk);

            AssertKeysEqual(SkyBandKeys.Tint(HorizonKeys(), bands, 1f), result);
        }

        private static SkyKey FindKeyAt(IReadOnlyList<SkyKey> keys, float time)
        {
            foreach (var key in keys)
            {
                if (System.Math.Abs(key.Time - time) < 1e-4f)
                    return key;
            }
            Assert.Fail($"時刻 {time} のキーがありません");
            return default;
        }

        private static void AssertColor(float r, float g, float b, SkyKey actual)
        {
            Assert.Equal(r, actual.R, 4);
            Assert.Equal(g, actual.G, 4);
            Assert.Equal(b, actual.B, 4);
        }

        private static void AssertKeysEqual(IReadOnlyList<SkyKey> expected, IReadOnlyList<SkyKey> actual)
        {
            Assert.NotNull(expected);
            Assert.NotNull(actual);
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
