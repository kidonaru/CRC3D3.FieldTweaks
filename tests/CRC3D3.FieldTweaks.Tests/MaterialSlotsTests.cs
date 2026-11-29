using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class MaterialSlotsTests
    {
        private static readonly object Sea = new object();
        private static readonly object Overlay = new object();

        [Fact] public void 含まなければ末尾に足す()
            => Assert.Equal(new[] { Sea, Overlay }, MaterialSlots.Append(new[] { Sea }, Overlay));

        [Fact] public void すでに含むなら同じ配列を返す()
        {
            var slots = new[] { Sea, Overlay };
            Assert.Same(slots, MaterialSlots.Append(slots, Overlay));
        }

        [Fact] public void nullへ足すと1件の配列になる()
            => Assert.Equal(new[] { Overlay }, MaterialSlots.Append(null, Overlay));

        [Fact] public void 外すと残りの順序を保つ()
            => Assert.Equal(new[] { Sea }, MaterialSlots.Remove(new[] { Sea, Overlay }, Overlay));

        [Fact] public void 重複していてもすべて外す()
            => Assert.Equal(new[] { Sea }, MaterialSlots.Remove(new[] { Overlay, Sea, Overlay }, Overlay));

        [Fact] public void 含まなければ同じ配列を返す()
        {
            var slots = new[] { Sea };
            Assert.Same(slots, MaterialSlots.Remove(slots, Overlay));
        }

        [Fact] public void nullから外すと空の配列になる()
            => Assert.Empty(MaterialSlots.Remove<object>(null, Overlay));

        [Fact] public void 等価でも別インスタンスなら含まない()
            => Assert.False(MaterialSlots.Contains(new[] { new string('a', 3) }, new string('a', 3)));

        [Fact] public void nullの配列は何も含まない()
            => Assert.False(MaterialSlots.Contains<object>(null, Overlay));
    }
}
