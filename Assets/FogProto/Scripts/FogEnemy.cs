// Fog & Lantern prototype — monsters. Their strength is read live from the zone's threat
// (tier × fog density × wick × hearth), so turning the wick up makes every monster tougher at once.
// They're drawn to your light; with the lantern out they hunt from far away, faster and harder.
using UnityEngine;

namespace FogProto
{
    public class FogEnemy : MonoBehaviour
    {
        [System.NonSerialized] public FogZone zone;
        public bool isBoss;
        float _hpFrac = 1f, _nextBite, _flash, _stunUntil;
        Vector2 _home, _wander;
        float _nextWander;
        Rigidbody2D _rb;
        SpriteRenderer _sr, _hpBar;
        FogProtoGame _g;

        public float Radius => isBoss ? 1.1f : 0.45f;
        float Threat => _g.Threat(zone);
        float MaxHp => _g.enemyHp * Threat * (isBoss ? _g.bossHpMult : 1f);
        float Bite => _g.enemyDamage * Threat * (isBoss ? _g.bossDamageMult : 1f) * (_g.player.LanternOut ? _g.outDamageMult : 1f);

        public void Init(FogProtoGame g, FogZone z, bool boss)
        {
            _g = g; zone = z; isBoss = boss;
            _home = transform.position; _wander = _home;
            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.gravityScale = 0f; _rb.freezeRotation = true; _rb.mass = boss ? 6f : 1f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = Radius;
            _sr = FogArt.Sprite(transform, "Body", FogArt.Circle, Color.white, transform.position, Radius * 2f, 2);
            _hpBar = FogArt.Sprite(transform, "HP", FogArt.Square, new Color(1f, 0.3f, 0.3f, 0.8f), (Vector2)transform.position + Vector2.up * (Radius + 0.3f), 1f, 12, unlit: true);
            _hpBar.enabled = false;
        }

        public void Hit(float dmg, Vector2 push)
        {
            _hpFrac -= dmg / MaxHp;
            _flash = 1f;
            _stunUntil = Time.time + (isBoss ? 0.05f : 0.2f);
            _rb.AddForce(push * (isBoss ? 4f : 7f), ForceMode2D.Impulse);
            if (_hpFrac <= 0f) { _g.OnEnemyDied(this); Destroy(gameObject); }
        }

        void Update()
        {
            // colour shows how strong it is right now: dull red → hot magenta
            float t = Mathf.InverseLerp(1f, 6f, Threat);
            var baseC = Color.Lerp(new Color(0.75f, 0.25f, 0.2f), new Color(0.95f, 0.15f, 0.8f), t);
            if (isBoss) baseC = Color.Lerp(baseC, Color.black, 0.25f);
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 6f);
            _sr.color = Color.Lerp(baseC, Color.white, _flash);
            float s = (Radius * 2f) * (0.85f + 0.1f * Mathf.Min(Threat, 5f) / 5f * 2f);
            _sr.transform.localScale = Vector3.one * s;
            _hpBar.enabled = _hpFrac < 1f;
            _hpBar.transform.localScale = new Vector3(Radius * 2f * _hpFrac, 0.12f, 1f);
        }

        void FixedUpdate()
        {
            var p = _g.player;
            Vector2 me = transform.position, pp = p.Pos;
            float dist = (pp - me).magnitude;
            if (Time.time < _stunUntil) return;

            bool playerSafe = _g.InCamp(pp) || _g.NearCampfire(pp);
            float aggro = p.LanternOut ? _g.aggroLanternOut : _g.aggroBase + _g.aggroPerLightRadius * p.LightRadius;
            if (isBoss) aggro = Mathf.Max(aggro, 7f);
            float leash = isBoss ? 14f : 22f;
            bool chase = !playerSafe && p.hp > 0f && dist < aggro && (me - _home).magnitude < leash;

            float speed = _g.enemySpeed * (isBoss ? 0.8f : 1f) * (p.LanternOut ? _g.outSpeedMult : 1f);
            Vector2 target;
            if (chase) target = pp;
            else
            {
                if (Time.time > _nextWander || (_wander - me).magnitude < 0.5f)
                {
                    _wander = _home + Random.insideUnitCircle * (isBoss ? 3f : 6f);
                    _nextWander = Time.time + Random.Range(2f, 5f);
                }
                target = (me - _home).magnitude > leash ? _home : _wander;
                speed *= 0.4f;
            }

            // campfires and the camp are a breather: monsters keep out
            Vector2 desired = (target - me).normalized * speed;
            if (_g.InCamp(me + desired * 0.3f) || _g.NearCampfire(me + desired * 0.3f)) desired = -(target - me).normalized * speed * 0.5f;
            _rb.linearVelocity = Vector2.Lerp(_rb.linearVelocity, desired, 0.25f);

            if (chase && dist < Radius + 0.4f + 0.35f && Time.time >= _nextBite)
            {
                _nextBite = Time.time + (isBoss ? 1.2f : 0.9f);
                p.Damage(Bite);
            }
        }
    }
}
