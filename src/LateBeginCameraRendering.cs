using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// beginCameraRendering を購読し、毎フレーム購読者の最後へ回す。
    /// 先に呼ばれたゲームの鏡 (Mirror_2DandOculus) が同じレンダラーを入れ子で描き、積んだパスを消費するのを避ける
    /// </summary>
    internal sealed class LateBeginCameraRendering : IDisposable
    {
        private Action<ScriptableRenderContext, Camera> _handler;

        public LateBeginCameraRendering(Action<ScriptableRenderContext, Camera> handler)
        {
            _handler = handler;
            RenderPipelineManager.beginContextRendering += MoveToEnd;
            RenderPipelineManager.beginCameraRendering += _handler;
        }

        public void Dispose()
        {
            if (_handler == null)
                return;
            RenderPipelineManager.beginContextRendering -= MoveToEnd;
            RenderPipelineManager.beginCameraRendering -= _handler;
            _handler = null;
        }

        private void MoveToEnd(ScriptableRenderContext context, List<Camera> cameras)
        {
            RenderPipelineManager.beginCameraRendering -= _handler;
            RenderPipelineManager.beginCameraRendering += _handler;
        }
    }
}
