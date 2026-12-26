using System;
using System.Collections.Generic;
using System.Text;
using EFT.CameraControl;
using UnityEngine;

namespace ScopeReticleRescaler
{
    /// <summary>
    /// Non-adjustable scopes: the game draws OpticSight.Mesh with OpticSight.Material at the reticle
    /// renderer's transform.
    ///   - Texture reticles (material has _MarkTex, e.g. ACOGs): we give the sight a copy of the material with a
    ///     scaled texture, so the black lens mask is untouched.
    ///   - Mesh reticles (no _MarkTex): we scale the reticle renderer's transform.
    /// </summary>
    internal static class StaticReticle
    {
        private const string MarkTex = "_MarkTex";

        private static OpticSight _sight;
        private static Material _originalMaterial;
        private static Material _clonedMaterial;
        private static Transform _scaledTransform;
        private static Vector3 _originalScale;

        private struct SourcePixels { public Color32[] Pixels; public int Width, Height; }
        private struct ScaledMark { public Texture2D Texture; public float Scale; }

        // keyed by the source texture's instance id
        private static readonly Dictionary<int, SourcePixels> SourceCache = new Dictionary<int, SourcePixels>();
        private static readonly Dictionary<int, ScaledMark> MarkCache = new Dictionary<int, ScaledMark>();

        /// <summary>Applies the scope's reticle scale (no-op at 1x).</summary>
        public static void Apply(OpticSight os)
        {
            Restore();
            try
            {
                if (os == null) return;
                Material mat = os.Material;
                if (mat == null) { ScopeReticleRescalerPlugin.Debug("'" + os.name + "': no reticle material."); return; }

                LogMaterial(os, mat);

                float scale = ScopeReticleRescalerPlugin.EffectiveMultiplier(os);
                if (Mathf.Approximately(scale, 1f)) return;

                Texture source = mat.HasProperty(MarkTex) ? mat.GetTexture(MarkTex) : null;
                if (source != null) ScaleTexture(os, mat, source, scale);
                else ScaleTransform(os, scale);
            }
            catch (Exception ex) { ScopeReticleRescalerPlugin.Log.LogWarning("Could not scale reticle: " + ex.Message); }
        }

        private static void ScaleTexture(OpticSight os, Material mat, Texture source, float scale)
        {
            Texture scaled = GetScaledMark(source, scale);
            var clone = new Material(mat);
            clone.hideFlags = HideFlags.HideAndDontSave;
            clone.SetTexture(MarkTex, scaled);

            _sight = os;
            _originalMaterial = mat;
            _clonedMaterial = clone;
            os.Material = clone;
            ScopeReticleRescalerPlugin.Debug("'" + os.name + "': texture reticle x" + scale.ToString("F3") + ", scaled _MarkTex " + scaled.width + "x" + scaled.height);
        }

        private static void ScaleTransform(OpticSight os, float scale)
        {
            Renderer renderer = os.Renderer;
            if (renderer == null) return;

            _scaledTransform = renderer.transform;
            _originalScale = _scaledTransform.localScale;
            _scaledTransform.localScale = _originalScale * scale;
            ScopeReticleRescalerPlugin.Debug("'" + os.name + "': mesh reticle x" + scale.ToString("F3"));
        }

        /// <summary>Puts the sight back to vanilla.</summary>
        public static void Restore()
        {
            try
            {
                if (_sight != null && _originalMaterial != null) _sight.Material = _originalMaterial;
                if (_clonedMaterial != null) UnityEngine.Object.Destroy(_clonedMaterial);
                if (_scaledTransform != null) _scaledTransform.localScale = _originalScale;
            }
            catch (Exception ex) { ScopeReticleRescalerPlugin.Debug("restore failed: " + ex.Message); }
            _sight = null;
            _originalMaterial = null;
            _clonedMaterial = null;
            _scaledTransform = null;
        }

        /// <summary>
        /// Copy of the reticle texture scaled by s about its centre (s &gt; 1 = bigger reticle):
        /// new(t) = orig((t - 0.5) / s + 0.5).
        /// Resampled on the CPU: SPT 5.0's game build does not contain Graphics.Blit with scale and offset.
        /// </summary>
        private static Texture GetScaledMark(Texture src, float s)
        {
            int id = src.GetInstanceID();
            ScaledMark cached;
            if (MarkCache.TryGetValue(id, out cached) && cached.Texture != null && cached.Scale == s)
                return cached.Texture;

            SourcePixels source = ReadSource(src);

            // one sample per pixel skips thin lines when shrinking a lot, so average the source down first
            SourcePixels sampled = source;
            for (float f = s; f <= 0.5f && sampled.Width > 1 && sampled.Height > 1; f *= 2f)
                sampled = Halve(sampled);

            // bigger than the source when enlarging, so thin lines stay sharp; capped to keep the CPU work short
            float grow = Mathf.Max(1f, s);
            int w = Mathf.Clamp(Mathf.RoundToInt(source.Width * grow), 16, Math.Max(source.Width, 2048));
            int h = Mathf.Clamp(Mathf.RoundToInt(source.Height * grow), 16, Math.Max(source.Height, 2048));

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = ((y + 0.5f) / h - 0.5f) / s + 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float u = ((x + 0.5f) / w - 0.5f) / s + 0.5f;
                    pixels[y * w + x] = Sample(sampled, u, v);
                }
            }

            if (cached.Texture != null) UnityEngine.Object.Destroy(cached.Texture);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
            texture.hideFlags = HideFlags.HideAndDontSave;   // survive the game's unused-asset unloading
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 16;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(true, true);   // build mipmaps, then free the CPU copy
            MarkCache[id] = new ScaledMark { Texture = texture, Scale = s };
            return texture;
        }

        /// <summary>The source pixels. Game textures are not CPU-readable, so they are copied through the GPU once.</summary>
        private static SourcePixels ReadSource(Texture src)
        {
            int id = src.GetInstanceID();
            SourcePixels result;
            if (SourceCache.TryGetValue(id, out result)) return result;

            int w = src.width, h = src.height;
            RenderTexture previous = RenderTexture.active;
            RenderTexture temp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Texture2D readable = null;
            try
            {
                Graphics.Blit(src, temp);
                RenderTexture.active = temp;
                readable = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                readable.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
                result = new SourcePixels { Pixels = readable.GetPixels32(), Width = w, Height = h };
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temp);
                if (readable != null) UnityEngine.Object.Destroy(readable);
            }
            SourceCache[id] = result;
            return result;
        }

        /// <summary>Half-size copy, each pixel the average of a 2x2 block.</summary>
        private static SourcePixels Halve(SourcePixels src)
        {
            int w = src.Width / 2, h = src.Height / 2;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = Sample(src, (2f * x + 1f) / src.Width, (2f * y + 1f) / src.Height);
            return new SourcePixels { Pixels = pixels, Width = w, Height = h };
        }

        /// <summary>Bilinear sample at (u, v), clamped to the edges.</summary>
        private static Color32 Sample(SourcePixels src, float u, float v)
        {
            float x = Mathf.Clamp(u * src.Width - 0.5f, 0f, src.Width - 1);
            float y = Mathf.Clamp(v * src.Height - 0.5f, 0f, src.Height - 1);
            int x0 = (int)x, y0 = (int)y;
            int x1 = Math.Min(x0 + 1, src.Width - 1), y1 = Math.Min(y0 + 1, src.Height - 1);
            float fx = x - x0, fy = y - y0;

            Color32 a = src.Pixels[y0 * src.Width + x0], b = src.Pixels[y0 * src.Width + x1];
            Color32 c = src.Pixels[y1 * src.Width + x0], d = src.Pixels[y1 * src.Width + x1];
            float wa = (1f - fx) * (1f - fy), wb = fx * (1f - fy), wc = (1f - fx) * fy, wd = fx * fy;

            return new Color32(
                (byte)(a.r * wa + b.r * wb + c.r * wc + d.r * wd + 0.5f),
                (byte)(a.g * wa + b.g * wb + c.g * wc + d.g * wd + 0.5f),
                (byte)(a.b * wa + b.b * wb + c.b * wc + d.b * wd + 0.5f),
                (byte)(a.a * wa + b.a * wb + c.a * wc + d.a * wd + 0.5f));
        }

        private static void LogMaterial(OpticSight os, Material mat)
        {
            if (!ScopeReticleRescalerPlugin.DebugLogging.Value) return;

            var sb = new StringBuilder();
            sb.Append("'" + os.name + "' static reticle, shader=" + mat.shader.name);
            foreach (var p in new[] { "_Scales", "_Shifts", "_ShiftDirection" })
                if (mat.HasProperty(p)) sb.Append(" " + p + "=" + mat.GetVector(p).ToString());
            if (mat.HasProperty("_MarkLightness")) sb.Append(" _MarkLightness=" + mat.GetFloat("_MarkLightness").ToString("F3"));
            sb.Append(" _MarkTex=" + (mat.HasProperty(MarkTex) && mat.GetTexture(MarkTex) != null));
            ScopeReticleRescalerPlugin.Debug(sb.ToString());
        }
    }
}
