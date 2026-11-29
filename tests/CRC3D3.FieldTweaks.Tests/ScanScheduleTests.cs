using Xunit;

namespace CRC3D3.FieldTweaks.Tests
{
    public class ScanScheduleTests
    {
        private const float CheckInterval = 3f;
        private const float RescanInterval = 30f;

        [Fact]
        public void 最初の確認はすぐに始まる()
        {
            var schedule = new ScanSchedule();

            Assert.True(schedule.TryBeginCheck(0f, CheckInterval));
        }

        [Fact]
        public void 確認の間隔がたつまで次の確認は始まらない()
        {
            var schedule = new ScanSchedule();
            schedule.TryBeginCheck(0f, CheckInterval);

            Assert.False(schedule.TryBeginCheck(2.9f, CheckInterval));
            Assert.True(schedule.TryBeginCheck(3f, CheckInterval));
        }

        [Fact]
        public void 差し替えていない対象が残っていれば走査する()
        {
            var schedule = new ScanSchedule();
            schedule.ShouldScan(0f, true, RescanInterval);

            Assert.True(schedule.ShouldScan(3f, true, RescanInterval));
        }

        [Fact]
        public void 全対象を差し替え済みなら定期走査の間隔がたつまで走査しない()
        {
            var schedule = new ScanSchedule();
            schedule.ShouldScan(0f, true, RescanInterval);

            Assert.False(schedule.ShouldScan(29.9f, false, RescanInterval));
        }

        [Fact]
        public void 全対象を差し替え済みでも定期走査の間隔がたてば走査する()
        {
            var schedule = new ScanSchedule();
            schedule.ShouldScan(0f, true, RescanInterval);

            Assert.True(schedule.ShouldScan(30f, false, RescanInterval));
        }

        [Fact]
        public void 走査を頼まれたら間隔を待たずに確認と走査を行う()
        {
            var schedule = new ScanSchedule();
            schedule.TryBeginCheck(0f, CheckInterval);
            schedule.ShouldScan(0f, true, RescanInterval);

            schedule.RequestScan();

            Assert.True(schedule.TryBeginCheck(1f, CheckInterval));
            Assert.True(schedule.ShouldScan(1f, false, RescanInterval));
        }

        [Fact]
        public void 頼まれた走査は一度だけ行う()
        {
            var schedule = new ScanSchedule();
            schedule.RequestScan();
            schedule.ShouldScan(1f, false, RescanInterval);

            Assert.False(schedule.ShouldScan(2f, false, RescanInterval));
        }
    }
}
