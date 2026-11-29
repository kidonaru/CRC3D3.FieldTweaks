using System.Collections.Generic;
using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class DisabledMaterialListTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void null_と空文字は空の一覧になる(string text)
        {
            Assert.Empty(DisabledMaterialList.Parse(text));
        }

        [Fact]
        public void 区切り文字で分けて読む()
        {
            Assert.Equal(new HashSet<string> { "a", "b" }, DisabledMaterialList.Parse("a|b"));
        }

        [Fact]
        public void 空の要素は捨てる()
        {
            Assert.Equal(new HashSet<string> { "a", "b" }, DisabledMaterialList.Parse("a||b|"));
        }

        [Fact]
        public void 大文字と小文字を区別する()
        {
            var names = DisabledMaterialList.Parse("A");

            Assert.Contains("A", names);
            Assert.DoesNotContain("a", names);
        }

        [Fact]
        public void 名前の順に並べて書き出す()
        {
            Assert.Equal("a|b", DisabledMaterialList.Format(new[] { "b", "a" }));
        }

        [Fact]
        public void 同じ名前は_1_つにまとめて書き出す()
        {
            Assert.Equal("a|b", DisabledMaterialList.Format(new[] { "b", "a", "b" }));
        }

        [Fact]
        public void 書き出したものを読むと元に戻る()
        {
            var names = new HashSet<string> { "crc_SquarePark_001", "crc AmusementArea Pathway", "B" };

            Assert.Equal(names, DisabledMaterialList.Parse(DisabledMaterialList.Format(names)));
        }
    }
}
