using UnityEngine;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 空へ重ねる全画面パスの深度を決める
    /// </summary>
    internal static class SkyDepth
    {
        // 実機で測ったスカイボックスの深度は、リバース Z で 5e-7 + 1.2e-3 * near / far。空へ重ねるものはその数倍だけ手前に描く
        private const float SkyDepthFloor = 2e-6f;
        private const float SkyDepthNearFarScale = 0.01f;

        /// <summary>
        /// スカイボックスが書いた深度よりわずかに手前のクリップ座標の z を返す。ZTest LEqual で空の画素にだけ描ける
        /// </summary>
        public static float ClipZ(Camera camera)
        {
            // 遠方面ちょうどの深度は採らない。ゲームのスカイボックスは深度を書き、Unity はそれを遠方面よりわずかに手前へ描くので、重ねたものがすべて深度テストで落ちる
            var bias = SkyDepthFloor + SkyDepthNearFarScale * camera.nearClipPlane / Mathf.Max(camera.farClipPlane, camera.nearClipPlane);
            return SystemInfo.usesReversedZBuffer ? bias : 1f - bias;
        }
    }
}
