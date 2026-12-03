// Fog & Lantern prototype — the visible fog: soft grey banks drifting over each zone, thicker the deeper the zone.
// Your lantern pushes them back around you; a cleared zone has none. There's no fog meter: only the light.
using System.Collections.Generic;
using UnityEngine;

namespace FogProto
{
    public class FogMist : MonoBehaviour
    {
        struct Blob { public SpriteRenderer sr; public Vector2 home; public FogZone zone; public float phase, size; }
        readonly List<Blob> _blobs = new();
        FogProtoGame _g;
        public float maxAlpha = 0.6f;

        public void Build(FogProtoGame g)
        {
            _g = g;
            for (int i = 0; i < 650; i++)
            {
                var p = new Vector2(Random.Range(-89f, 89f), Random.Range(-89f, 89f));
                if (p.magnitude < 11f) continue;
                float size = Random.Range(7f, 13f);
                var sr = FogArt.Sprite(transform, "Fog", FogArt.Soft, new Color(0.6f, 0.64f, 0.72f, 0f), p, size, 10, unlit: true);
                _blobs.Add(new Blob { sr = sr, home = p, zone = g.ZoneAt(p), phase = Random.value * 100f, size = size });
            }
        }

        void Update()
        {
            if (_g == null || _g.player == null) return;
            Vector2 pp = _g.player.Pos;
            float r = _g.player.LightRadius;
            float t = Time.time;
            for (int i = 0; i < _blobs.Count; i++)
            {
                var b = _blobs[i];
                var pos = b.home + new Vector2(Mathf.Sin(t * 0.05f + b.phase) * 3f, Mathf.Cos(t * 0.04f + b.phase * 1.3f) * 2f);
                float d = (pos - pp).magnitude;
                if (d > 30f) { if (b.sr.enabled) b.sr.enabled = false; continue; }   // only fog near you matters
                b.sr.enabled = true;
                b.sr.transform.position = pos;
                float density = _g.Density(b.zone);
                if (_g.InCamp(pos)) density = 0f;
                // the lantern clears a bubble: blobs inside ~the light radius fade out
                float clear = Mathf.InverseLerp(r * 0.6f, r * 1.4f + b.size * 0.25f, d);
                var c = b.sr.color;
                c.a = Mathf.MoveTowards(c.a, maxAlpha * density * clear, Time.deltaTime * 1.5f);
                b.sr.color = c;
            }
        }
    }
}
