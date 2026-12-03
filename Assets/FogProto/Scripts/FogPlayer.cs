// Fog & Lantern prototype — the player: walking, a swing, a dash, the lantern, the bag and the way home.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace FogProto
{
    public class FogPlayer : MonoBehaviour
    {
        public float hp, fuel;
        public readonly List<int> bag = new();   // rarities

        /// For automated feel-tests: when set, these replace the keyboard and mouse.
        [System.NonSerialized] public Vector2? botMove;
        public Vector2 botAim = Vector2.right;
        public bool botAttack, botUse, botDash;

        FogProtoGame _g;
        Rigidbody2D _rb;
        SpriteRenderer _body, _arrow, _swing;
        Light2D _lantern;
        float _radius, _attackReady, _dashReady, _dashUntil, _hurtFlash, _swingUntil;
        Vector2 _dashDir, _lastMove = Vector2.up;
        bool _wasInCamp = true, _warnedOut;

        public Vector2 Pos => transform.position;
        public bool LanternOut => fuel <= 0f;
        public float LightRadius => _radius;
        public bool Dashing => Time.time < _dashUntil;

        public int BagWeight { get { int w = 0; foreach (var r in bag) w += FogThing.RarityWeight[r]; return w; } }
        public int BagValue { get { int v = 0; foreach (var r in bag) v += FogThing.RarityValue[r]; return v; } }

        public void Init(FogProtoGame g)
        {
            _g = g;
            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.mass = 2f;
            _rb.linearDamping = 0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.4f;
            _body = FogArt.Sprite(transform, "Body", FogArt.Circle, new Color(1f, 0.85f, 0.55f), transform.position, 0.85f, 3, unlit: true);
            _arrow = FogArt.Sprite(transform, "Way home", FogArt.Arrow, new Color(1f, 0.8f, 0.4f, 0.8f), transform.position, 0.45f, 20, unlit: true);
            _swing = FogArt.Sprite(transform, "Swing", FogArt.Soft, new Color(1f, 0.95f, 0.7f, 0f), transform.position, 2.2f, 15, unlit: true);
            _lantern = FogArt.PointLight(transform, new Color(1f, 0.82f, 0.55f), g.baseRadius, 1.1f);
            _radius = g.baseRadius;
            Respawn(Vector2.down * 2f);
        }

        public void Respawn(Vector2 at)
        {
            hp = _g.maxHp;
            fuel = _g.MaxFuel;
            Teleport(at);
            _wasInCamp = true;
            _warnedOut = false;
        }

        public void Teleport(Vector2 at)
        {
            transform.position = at;
            if (_rb != null) { _rb.position = at; _rb.linearVelocity = Vector2.zero; }
            _wasInCamp = _g.InCamp(at);
        }

        // ---------------- input ----------------
        Vector2 MoveInput()
        {
            if (botMove.HasValue) return Vector2.ClampMagnitude(botMove.Value, 1f);
            var kb = Keyboard.current; if (kb == null) return Vector2.zero;
            var v = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            return v.normalized;
        }

        Vector2 AimDir()
        {
            if (botMove.HasValue) return botAim.sqrMagnitude > 0 ? botAim.normalized : _lastMove;
            var m = Mouse.current; var cam = Camera.main;
            if (m == null || cam == null) return _lastMove;
            Vector2 w = cam.ScreenToWorldPoint(m.position.ReadValue());
            var d = w - Pos;
            return d.sqrMagnitude > 0.01f ? d.normalized : _lastMove;
        }

        bool AttackPressed()
        {
            if (botMove.HasValue) { bool b = botAttack; return b; }
            var kb = Keyboard.current; var m = Mouse.current;
            return (kb != null && kb.jKey.isPressed) || (m != null && m.leftButton.isPressed);
        }

        bool UsePressed()
        {
            if (botUse) { botUse = false; return true; }
            var kb = Keyboard.current; return kb != null && kb.eKey.wasPressedThisFrame;
        }

        bool DashPressed()
        {
            if (botDash) { botDash = false; return true; }
            var kb = Keyboard.current; return kb != null && kb.spaceKey.wasPressedThisFrame;
        }

        // ---------------- frame ----------------
        void Update()
        {
            var zone = _g.ZoneAt(Pos);
            bool inCamp = _g.InCamp(Pos);

            // oil: refills at camp, doesn't burn in cleared zones, otherwise burns by wick
            if (inCamp) fuel = _g.MaxFuel;
            else if (!zone.cleared && fuel > 0f)
            {
                fuel = Mathf.Max(0f, fuel - _g.wickBurn[_g.wick] * Time.deltaTime);
                if (fuel <= 0f && !_warnedOut) { _warnedOut = true; _g.Say("Your lantern gutters out. The fog closes in, and the monsters can smell you."); }
            }
            if (fuel > 0f) _warnedOut = false;

            // cash out on reaching camp, but only after a real trip out (not stepping back and forth over the edge)
            if (Pos.magnitude > _g.CampRadius + 5f) _wasInCamp = false;
            if (inCamp && !_wasInCamp) { _wasInCamp = true; _g.OnReachedCamp(); }

            // lantern light
            float target = LanternOut ? _g.outRadius
                : _g.baseRadius * (1f + _g.radiusPerHearthLevel * _g.hearthLevel) * _g.wickRadius[_g.wick] / (1f + _g.fogShrink * _g.Density(zone));
            _radius = Mathf.Lerp(_radius, target, Time.deltaTime * 4f);
            float flicker = 1f + 0.04f * Mathf.Sin(Time.time * 13f) + 0.03f * Mathf.Sin(Time.time * 31f);
            if (LanternOut) flicker = 0.6f + 0.3f * Mathf.PerlinNoise(Time.time * 3f, 0f);
            _lantern.pointLightOuterRadius = _radius * flicker;
            _lantern.pointLightInnerRadius = _radius * 0.3f;
            _lantern.color = LanternOut ? new Color(0.9f, 0.35f, 0.2f) : new Color(1f, 0.82f, 0.55f);
            _lantern.intensity = LanternOut ? 0.6f : 1.1f;

            // actions
            var aim = AimDir();
            if (AttackPressed() && Time.time >= _attackReady) Swing(aim);
            if (DashPressed() && Time.time >= _dashReady)
            {
                var mv = MoveInput();
                _dashDir = mv.sqrMagnitude > 0.01f ? mv : _lastMove;
                _dashUntil = Time.time + _g.dashTime;
                _dashReady = Time.time + _g.dashCooldown;
            }
            if (UsePressed()) { var t = NearestUsable(); if (t != null) t.Use(_g, this); }

            UpdateArrow();

            // feedback
            _hurtFlash = Mathf.MoveTowards(_hurtFlash, 0f, Time.deltaTime * 4f);
            _body.color = Color.Lerp(new Color(1f, 0.85f, 0.55f), Color.red, _hurtFlash);
            var sc = _swing.color; sc.a = Time.time < _swingUntil ? 0.55f : Mathf.MoveTowards(sc.a, 0f, Time.deltaTime * 6f); _swing.color = sc;
        }

        void FixedUpdate()
        {
            if (Dashing) { _rb.linearVelocity = _dashDir * _g.dashSpeed; return; }
            var mv = MoveInput();
            if (mv.sqrMagnitude > 0.01f) _lastMove = mv;
            float speed = _g.moveSpeed;
            if (BagWeight > _g.bagCapacity) speed *= _g.overweightSpeed;   // over-weight: slower, that's all
            if (NearLitWaystone(4.5f) != null) speed *= _g.roadSpeed;      // the lit road home is quicker
            _rb.linearVelocity = mv * speed;
        }

        void Swing(Vector2 dir)
        {
            _attackReady = Time.time + _g.attackCooldown;
            _swing.transform.position = Pos + dir * 1f;
            _swingUntil = Time.time + 0.08f;
            foreach (var e in _g.enemies.ToArray())
            {
                if (e == null) continue;
                Vector2 to = (Vector2)e.transform.position - Pos;
                float reach = _g.attackRange + e.Radius;
                if (to.magnitude > reach) continue;
                if (to.magnitude > 0.6f && Vector2.Angle(dir, to) > 70f) continue;
                e.Hit(_g.PlayerDamage, to.normalized);
            }
        }

        public void Damage(float amount)
        {
            if (Dashing || hp <= 0f) return;
            hp -= amount;
            _hurtFlash = 1f;
            if (hp <= 0f) { hp = 0f; _g.OnPlayerDied(); }
        }

        public FogThing NearestUsable()
        {
            FogThing best = null; float bd = float.MaxValue;
            foreach (var t in FindObjectsByType<FogThing>())
            {
                float d = ((Vector2)t.transform.position - Pos).magnitude;
                if (d < t.Range && d < bd && t.Usable(_g)) { bd = d; best = t; }
            }
            return best;
        }

        public FogThing NearLitWaystone(float within)
        {
            foreach (var w in _g.waystones) if (w.lit && ((Vector2)w.transform.position - Pos).magnitude < within) return w;
            return null;
        }

        /// The way home. A lit lantern always knows where the hearth is. Out in the dark you're lost,
        /// until you reach a lit waystone: from then on the arrow leads stone to stone towards camp.
        FogThing _guide;          // the lit stone we're heading for (lantern out)
        bool _guideToCamp;

        void UpdateArrow()
        {
            bool show = false; Vector2 target = Vector2.zero; Color c = new Color(1f, 0.8f, 0.4f, 0.85f);
            if (_g.InCamp(Pos)) { _guide = null; _guideToCamp = false; }
            else if (!LanternOut) { show = true; _guide = null; _guideToCamp = false; }
            else
            {
                var here = NearLitWaystone(3f);
                if (here != null && (_guide == null || _guide == here)) { _guide = NextStoneHome(here, out _guideToCamp); if (_guide == null && !_guideToCamp) _guide = here; }
                if (_guide != null || _guideToCamp)
                {
                    show = true;
                    target = _guideToCamp && _guide == null ? Vector2.zero : (Vector2)_guide.transform.position;
                    c = new Color(0.6f, 0.85f, 1f, 0.9f);
                }
            }
            _arrow.enabled = show;
            if (!show) return;
            var dir = (target - Pos).normalized;
            _arrow.transform.position = Pos + dir * 1.3f;
            _arrow.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            _arrow.color = c;
        }

        FogThing NextStoneHome(FogThing here, out bool toCamp)
        {
            Vector2 hp = here.transform.position;
            FogThing next = null; float best = float.MaxValue;
            foreach (var w in _g.waystones)
            {
                if (!w.lit || w == here) continue;
                Vector2 wp = w.transform.position;
                if (wp.magnitude >= hp.magnitude - 1f) continue;   // must be nearer camp
                float d = (wp - hp).magnitude;
                if (d < 24f && d < best) { best = d; next = w; }
            }
            toCamp = next == null && hp.magnitude < 24f;
            return next;
        }
    }
}
