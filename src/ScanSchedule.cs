namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 全マテリアルの走査をいつ行うかを決める。時刻はどれも同じ起点からの経過秒
    /// </summary>
    public sealed class ScanSchedule
    {
        private float _nextCheckTime;
        private float _nextRescanTime;
        private bool _requested;

        /// <summary>
        /// 次の確認の時刻が来ていれば true を返し、次の確認を checkInterval 秒後へ送る
        /// </summary>
        public bool TryBeginCheck(float now, float checkInterval)
        {
            if (now < _nextCheckTime)
                return false;
            _nextCheckTime = now + checkInterval;
            return true;
        }

        /// <summary>
        /// 走査すべきなら true を返す。差し替えていない対象が残っている・走査を頼まれている・前の走査から rescanInterval 秒たった、のどれかで走査する。
        /// true を返したときは走査したものとして扱い、頼まれた印を下ろして次の定期走査を rescanInterval 秒後へ送る
        /// </summary>
        public bool ShouldScan(float now, bool targetsMissing, float rescanInterval)
        {
            if (!targetsMissing && !_requested && now < _nextRescanTime)
                return false;
            _requested = false;
            _nextRescanTime = now + rescanInterval;
            return true;
        }

        /// <summary>
        /// 次の Tick で、間隔を待たずに走査させる
        /// </summary>
        public void RequestScan()
        {
            _requested = true;
            _nextCheckTime = 0f;
        }
    }
}
