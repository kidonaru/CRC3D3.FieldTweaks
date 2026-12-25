using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3.FieldTweaks
{
    /// <summary>
    /// 雲のシェーダーが読むノイズの 3D テクスチャ 2 枚を焼いて持つ
    /// </summary>
    internal sealed class CloudNoiseTextures : IDisposable
    {
        private const int ShapeBakePass = 2;
        private const int DetailBakePass = 3;
        private const int ShapeWidth = 256;
        private const int ShapeHeight = 256;
        private const int ShapeDepth = 32;
        private const int DetailSize = 128;

        private static readonly int ShapeTexId = Shader.PropertyToID("_FieldTweaksCloudsShapeTex");
        private static readonly int DetailTexId = Shader.PropertyToID("_FieldTweaksCloudsDetailTex");
        private static readonly int BakeWId = Shader.PropertyToID("_FieldTweaksCloudsBakeW");

        private RenderTexture _shape;
        private RenderTexture _detail;
        private Shader _bakedShader;

        /// <summary>2 枚とも焼き終えていて、まだ GPU 上にある</summary>
        public bool IsReady => _shape != null && _shape.IsCreated() && _detail != null && _detail.IsCreated();

        /// <summary>
        /// 使えるテクスチャが無いか、焼いたときと material のシェーダーが違えば焼き直し、material へ設定する。使えるなら真を返す。
        /// この環境で 3D の RenderTexture を作れなければ偽を返す。描画中ではなく Update から呼ぶこと。
        /// 焼く途中の例外はそのまま外へ出し、作りかけは破棄する
        /// </summary>
        public bool Ensure(Material material)
        {
            var shader = material.shader;
            if (IsReady && _bakedShader == shader)
                return true;
            Release();

            if (!SystemInfo.supports3DRenderTextures)
                return false;
            RenderTextureFormat format;
            if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R16))
                format = RenderTextureFormat.R16;
            else if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8))
                format = RenderTextureFormat.R8;
            else
                return false;

            var previous = RenderTexture.active;
            RenderTexture shape = null;
            RenderTexture detail = null;
            try
            {
                shape = Create(ShapeWidth, ShapeHeight, ShapeDepth, format, "FieldTweaks.CloudShape");
                detail = Create(DetailSize, DetailSize, DetailSize, format, "FieldTweaks.CloudDetail");
                if (shape == null || detail == null)
                {
                    Destroy(shape);
                    Destroy(detail);
                    return false;
                }
                Bake(shape, material, ShapeBakePass);
                Bake(detail, material, DetailBakePass);
            }
            catch
            {
                Destroy(shape);
                Destroy(detail);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
            }

            _shape = shape;
            _detail = detail;
            _bakedShader = shader;
            material.SetTexture(ShapeTexId, _shape);
            material.SetTexture(DetailTexId, _detail);
            return true;
        }

        /// <summary>テクスチャを破棄する。複数回呼び出してよい</summary>
        public void Dispose()
        {
            Release();
        }

        private void Release()
        {
            Destroy(_shape);
            Destroy(_detail);
            _shape = null;
            _detail = null;
        }

        private static RenderTexture Create(int width, int height, int depth, RenderTextureFormat format, string name)
        {
            var texture = new RenderTexture(width, height, 0, format, RenderTextureReadWrite.Linear)
            {
                name = name,
                hideFlags = HideFlags.HideAndDontSave,
                dimension = TextureDimension.Tex3D,
                volumeDepth = depth,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                useMipMap = false,
            };
            if (texture.Create())
                return texture;
            Destroy(texture);
            return null;
        }

        private static void Bake(RenderTexture texture, Material material, int pass)
        {
            var depth = texture.volumeDepth;
            for (var z = 0; z < depth; z++)
            {
                Graphics.SetRenderTarget(texture, 0, CubemapFace.Unknown, z);
                material.SetFloat(BakeWId, (z + 0.5f) / depth);
                material.SetPass(pass);
                Graphics.DrawProceduralNow(MeshTopology.Triangles, 3);
            }
        }

        private static void Destroy(RenderTexture texture)
        {
            if (texture == null)
                return;
            texture.Release();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
