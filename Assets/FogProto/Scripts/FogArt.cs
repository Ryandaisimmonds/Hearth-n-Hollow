// Fog & Lantern prototype — greybox art made in code: plain sprites, soft blobs and 2D lights.
// Nothing here touches the main game's art or lighting helpers; the prototype stands alone.
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FogProto
{
    public static class FogArt
    {
        static Sprite _square, _circle, _soft, _ring, _arrow;
        static Material _unlit;

        public static Sprite Square => _square ??= Make(Gen(32, (x, y) => 1f), 32);
        public static Sprite Circle => _circle ??= Make(Gen(64, (x, y) => Mathf.Clamp01((1f - R(x, y)) * 24f)), 64);
        public static Sprite Soft => _soft ??= Make(Gen(64, (x, y) => { float r = R(x, y); return Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r); }), 64);
        public static Sprite Ring => _ring ??= Make(Gen(64, (x, y) => { float r = R(x, y); return Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) * 14f); }), 64);
        public static Sprite Arrow => _arrow ??= Make(Gen(32, (x, y) =>
        {
            float u = x / 31f, v = Mathf.Abs(y / 31f - 0.5f) * 2f;   // points along +x
            return v < (1f - u) ? 1f : 0f;
        }), 32);

        /// Sprites that ignore lighting (fog, markers, swings): visible in the dark.
        public static Material Unlit
        {
            get
            {
                if (_unlit == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    _unlit = sh != null ? new Material(sh) : null;
                }
                return _unlit;
            }
        }

        static float R(int x, int y)
        {
            float cx = x / 63f * 2f - 1f, cy = y / 63f * 2f - 1f;
            return Mathf.Sqrt(cx * cx + cy * cy);
        }

        static Texture2D Gen(int size, System.Func<int, int, float> alpha)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color(1, 1, 1, alpha(x, y));
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Sprite Make(Texture2D t, int ppu) => UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), ppu);

        public static SpriteRenderer Sprite(Transform parent, string name, Sprite s, Color c, Vector2 pos, float size, int order, bool unlit = false)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = Vector3.one * size;
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.color = c;
            sr.sortingOrder = order;
            if (unlit && Unlit != null) sr.sharedMaterial = Unlit;
            return sr;
        }

        public static Light2D PointLight(Transform parent, Color c, float radius, float intensity, Vector2 localPos = default)
        {
            var g = new GameObject("Light");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            var l = g.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.shadowsEnabled = false;
            l.color = c;
            l.intensity = intensity;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.25f;
            l.falloffIntensity = 0.6f;
            AllLayers(l);
            return l;
        }

        public static Light2D GlobalLight(Transform parent, Color c, float intensity)
        {
            var g = new GameObject("Global Light (the dark)");
            g.transform.SetParent(parent, false);
            var l = g.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Global;
            l.shadowsEnabled = false;
            l.color = c;
            l.intensity = intensity;
            AllLayers(l);
            return l;
        }

        /// Runtime-made Light2Ds only reach the Default sorting layer; URP keeps the list private.
        static void AllLayers(Light2D l)
        {
            var f = typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.NonPublic | BindingFlags.Instance);
            if (f == null) return;
            var layers = SortingLayer.layers;
            var ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++) ids[i] = layers[i].id;
            f.SetValue(l, ids);
        }
    }
}
