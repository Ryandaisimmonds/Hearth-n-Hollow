// Fog & Lantern prototype — a tiny autopilot for automated feel-tests (driven from the editor through MCP).
// Not part of the design: it walks to points, swings at anything close, and presses E when told.
using System.Collections.Generic;
using UnityEngine;

namespace FogProto
{
    public class FogBot : MonoBehaviour
    {
        public static FogBot I;
        public readonly Queue<(Vector2 at, bool use)> route = new();
        public bool fight = true, followArrow;
        public static void FollowHome(bool on) { Ensure().followArrow = on; }
        public string log = "";
        FogPlayer _p;
        Vector2 _lastPos; float _stuckT, _sidestepUntil; Vector2 _side;

        public static FogBot Ensure()
        {
            var g = FogProtoGame.I;
            if (I == null) I = g.player.gameObject.AddComponent<FogBot>();
            return I;
        }

        public static void Go(float x, float y, bool use = false) { Ensure().route.Enqueue((new Vector2(x, y), use)); }
        public static void Stop() { if (I != null) { I.route.Clear(); I._p.botMove = null; Destroy(I); I = null; } }

        /// One line of state for the test log.
        public static string Report()
        {
            var g = FogProtoGame.I; var p = g.player; var z = g.ZoneAt(p.Pos);
            int lit = 0; foreach (var w in g.waystones) if (w.lit) lit++;
            return $"t={Time.time:0} pos=({p.Pos.x:0},{p.Pos.y:0}) zone={z.name} hp={p.hp:0} oil={p.fuel:0} out={p.LanternOut} light={p.LightRadius:0.0} " +
                   $"threat={g.Threat(z):0.0} bag={p.bag.Count}/{p.BagWeight}w/{p.BagValue}v stash={g.stash} hearth={g.hearthLevel} lit={lit} enemies={g.enemies.Count} trips={g.runs} falls={g.deaths} route={(I != null ? I.route.Count : 0)}";
        }

        /// Waystones nearest to a straight line from a to b, in order (to light a road).
        public static void LightRoad(float ax, float ay, float bx, float by)
        {
            var a = new Vector2(ax, ay); var b = new Vector2(bx, by);
            var list = new List<FogThing>(FogProtoGame.I.waystones);
            list.RemoveAll(w => DistToSeg(w.transform.position, a, b) > 4f);
            list.Sort((u, v) => ((Vector2)u.transform.position - a).sqrMagnitude.CompareTo(((Vector2)v.transform.position - a).sqrMagnitude));
            foreach (var w in list) { Go(w.transform.position.x, w.transform.position.y - 0.9f, true); }
        }

        static float DistToSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        // crude unsticking: if we barely moved for a moment, sidestep
        Vector2 Unstick(Vector2 dir)
        {
            if (Time.time > _stuckT + 0.6f)
            {
                if ((_p.Pos - _lastPos).magnitude < 0.4f) { _side = Vector2.Perpendicular(dir) * (Random.value < 0.5f ? 1 : -1); _sidestepUntil = Time.time + 0.5f; }
                _lastPos = _p.Pos; _stuckT = Time.time;
            }
            return Time.time < _sidestepUntil ? (dir * 0.3f + _side).normalized : dir;
        }

        void Awake() { _p = GetComponent<FogPlayer>(); }

        void Update()
        {
            var g = FogProtoGame.I;
            // fight anything close
            FogEnemy near = null; float nd = 2.6f;
            if (fight) foreach (var e in g.enemies) { if (e == null) continue; float d = ((Vector2)e.transform.position - _p.Pos).magnitude - e.Radius; if (d < nd) { nd = d; near = e; } }
            _p.botAttack = near != null;
            if (near != null) _p.botAim = ((Vector2)near.transform.position - _p.Pos).normalized;

            if (route.Count == 0)
            {
                _p.botMove = Vector2.zero;
                if (!followArrow) return;
                // lost-path test: follow the way-home arrow; with none, walk toward the nearest lit waystone glow in view
                var arrow = transform.Find("Way home");
                Vector2? dir = null;
                if (arrow != null && arrow.GetComponent<SpriteRenderer>().enabled) dir = ((Vector2)arrow.position - _p.Pos).normalized;
                else
                {
                    float best = 12f;
                    foreach (var w in g.waystones) { if (!w.lit) continue; float d = ((Vector2)w.transform.position - _p.Pos).magnitude; if (d < best && d > 1.2f) { best = d; dir = ((Vector2)w.transform.position - _p.Pos).normalized; } }
                }
                if (dir.HasValue) _p.botMove = Unstick(dir.Value);
                return;
            }
            var (target, use) = route.Peek();
            var to = target - _p.Pos;
            if (to.magnitude < 0.6f)
            {
                route.Dequeue();
                if (use) _p.botUse = true;
                return;
            }
            var mv = Unstick(to.normalized);
            _p.botMove = mv;
            if (near == null) _p.botAim = mv;
        }
    }
}
