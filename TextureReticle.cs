using System;
using System.Collections.Generic;
using System.Text;
using EFT.CameraControl;
using UnityEngine;

namespace ScopeReticleRescaler
{
    /// <summary>
    /// Texture-reticle scopes (ACOGs etc.) draw the reticle from the lens shader's _MarkTex.
    /// We swap in a scaled copy of that texture through a MaterialPropertyBlock, so the black lens mask is untouched.
    /// </summary>
    internal static class TextureReticle
    {
        private static Renderer _lens;
        private static int _materialIndex = -1;
        private static MaterialPropertyBlock _originalBlock;

        private static readonly Dictionary<int, RenderTexture> MarkCache = new Dictionary<int, RenderTexture>();

        /// <summary>Applies the scope's reticle scale to its lens texture (no-op at 1x).</summary>
        public static void Apply(OpticSight os)
        {
            try
            {
                if (os == null) return;
                Renderer lens = os.LensRenderer;
                int idx;
                Material mat = FindOpticMaterial(lens, out idx);
                if (mat == null) { ScopeReticleRescalerPlugin.Debug("'" + os.name + "': no lens material."); return; }

                LogLensProperties(os, mat);

                float scale = ScopeReticleRescalerPlugin.EffectiveMultiplier(os);
                if (Mathf.Approximately(scale, 1f) || !mat.HasProperty("_MarkTex")) return;

                Texture source = mat.GetTexture("_MarkTex");
                if (source == null) return;
                Texture scaled = GetScaledMark(source, scale);

                var original = new MaterialPropertyBlock();
                lens.GetPropertyBlock(original, idx);
                var block = new MaterialPropertyBlock();
                lens.GetPropertyBlock(block, idx);
                block.SetTexture("_MarkTex", scaled);
                lens.SetPropertyBlock(block, idx);

                _lens = lens;
                _materialIndex = idx;
                _originalBlock = original;
                ScopeReticleRescalerPlugin.Debug("'" + os.name + "': reticle x" + scale.ToString("F3") + ", scaled _MarkTex " + scaled.width + "x" + scaled.height);
            }
            catch (Exception ex) { ScopeReticleRescalerPlugin.Debug("texture apply failed: " + ex.Message); }
        }

        /// <summary>Puts the lens back to its original property block.</summary>
        public static void Restore()
        {
            try
            {
                if (_lens != null && _originalBlock != null)
                    _lens.SetPropertyBlock(_originalBlock, _materialIndex);
            }
            catch (Exception ex) { ScopeReticleRescalerPlugin.Debug("restore failed: " + ex.Message); }
            _lens = null;
            _originalBlock = null;
            _materialIndex = -1;
        }

        public static void ReleaseCache()
        {
            foreach (var kv in MarkCache)
            {
                if (kv.Value == null) continue;
                kv.Value.Release();
                UnityEngine.Object.Destroy(kv.Value);
            }
            MarkCache.Clear();
        }

        private static Material FindOpticMaterial(Renderer lens, out int index)
        {
            index = -1;
            if (lens == null) return null;
            var mats = lens.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].shader != null && mats[i].shader.name.Contains("OpticSight"))
                {
                    index = i;
                    return mats[i];
                }
            }
            if (mats.Length > 0 && mats[0] != null) { index = 0; return mats[0]; }
            return null;
        }

        /// <summary>
        /// Copy of the reticle texture scaled by s about its centre (s &gt; 1 = bigger reticle):
        /// new(t) = orig((t - 0.5) / s + 0.5). The area outside the source is transparent.
        /// </summary>
        private static Texture GetScaledMark(Texture src, float s)
        {
            s = Mathf.Clamp(s, 0.05f, 8f);
            int w = Mathf.Clamp(Mathf.RoundToInt(src.width * Mathf.Max(1f, s)), 16, 4096);
            int h = Mathf.Clamp(Mathf.RoundToInt(src.height * Mathf.Max(1f, s)), 16, 4096);

            RenderTexture rt;
            int id = src.GetInstanceID();
            if (!MarkCache.TryGetValue(id, out rt) || rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); }
                rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
                rt.useMipMap = true;
                rt.autoGenerateMips = true;
                rt.filterMode = FilterMode.Trilinear;
                rt.anisoLevel = 16;
                rt.wrapMode = TextureWrapMode.Clamp;
                rt.Create();
                MarkCache[id] = rt;
            }

            TextureWrapMode prevWrap = src.wrapMode;
            RenderTexture prevActive = RenderTexture.active;
            try
            {
                src.wrapMode = TextureWrapMode.Clamp;
                RenderTexture.active = rt;
                GL.Clear(false, true, Color.clear);
                RenderTexture.active = prevActive;
                float inv = 1f / s;
                Graphics.Blit(src, rt, new Vector2(inv, inv), new Vector2(0.5f - 0.5f * inv, 0.5f - 0.5f * inv));
            }
            finally
            {
                src.wrapMode = prevWrap;
                RenderTexture.active = prevActive;
            }
            return rt;
        }

        private static void LogLensProperties(OpticSight os, Material mat)
        {
            if (!ScopeReticleRescalerPlugin.DebugLogging.Value) return;

            var sb = new StringBuilder();
            sb.Append("'" + os.name + "' texture reticle, shader=" + mat.shader.name + " values:");
            foreach (var p in new[] { "_Scales", "_Shifts", "_ShiftDirection" })
                if (mat.HasProperty(p)) sb.Append(" " + p + "=" + mat.GetVector(p).ToString("F4"));
            if (mat.HasProperty("_MarkLightness")) sb.Append(" _MarkLightness=" + mat.GetFloat("_MarkLightness").ToString("F3"));
            if (mat.HasProperty("_MarkTex"))
                sb.Append(" _MarkTex scale=" + mat.GetTextureScale("_MarkTex") + " offset=" + mat.GetTextureOffset("_MarkTex"));
            ScopeReticleRescalerPlugin.Debug(sb.ToString());
        }
    }
}
