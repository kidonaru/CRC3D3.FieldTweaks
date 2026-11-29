namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// かすめ角の影を弱めるパスを、そのフレームで積むか・描くかの判定
    /// </summary>
    public static class GrazingFadeGate
    {
        /// <summary>
        /// カメラの描画の前（カリングの前）に、パスを積むかを返す
        /// </summary>
        public static bool ShouldEnqueue(bool enabled, bool shaderReady, bool isMainCamera, bool sunCastsShadows)
            => enabled && shaderReady && isMainCamera && sunCastsShadows;

        /// <summary>
        /// パスの実行時に、URP が選んだメインライトの影を補正するかを返す
        /// </summary>
        public static bool ShouldDraw(int mainLightIndex, bool supportsMainLightShadows, bool lightCastsShadows, float shadowStrength)
            => mainLightIndex >= 0 && supportsMainLightShadows && lightCastsShadows && shadowStrength > 0f;
    }
}
