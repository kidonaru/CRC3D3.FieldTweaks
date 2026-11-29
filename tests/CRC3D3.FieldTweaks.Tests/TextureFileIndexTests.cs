using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class TextureFileIndexTests
    {
        [Fact]
        public void 拡張子を除いたファイル名がマテリアル名になる()
        {
            var index = TextureFileIndex.Build(new[] { @"C:\tex\crc_SquarePark_001.png" });

            Assert.Equal(@"C:\tex\crc_SquarePark_001.png", index["crc_SquarePark_001"]);
        }

        [Fact]
        public void PNG以外のファイルは無視する()
        {
            var index = TextureFileIndex.Build(new[] { @"C:\tex\a.png", @"C:\tex\b.txt", @"C:\tex\c" });

            Assert.Equal(new[] { "a" }, index.Keys);
        }

        [Fact]
        public void 拡張子の大文字と小文字は区別しない()
        {
            var index = TextureFileIndex.Build(new[] { @"C:\tex\a.PNG" });

            Assert.True(index.ContainsKey("a"));
        }

        [Fact]
        public void マテリアル名の大文字と小文字は区別する()
        {
            var index = TextureFileIndex.Build(new[] { @"C:\tex\Grass.png" });

            Assert.False(index.ContainsKey("grass"));
        }

        [Fact]
        public void 名前に含まれるドットはマテリアル名に残る()
        {
            var index = TextureFileIndex.Build(new[] { @"C:\tex\wall.v2.png" });

            Assert.True(index.ContainsKey("wall.v2"));
        }
    }
}
