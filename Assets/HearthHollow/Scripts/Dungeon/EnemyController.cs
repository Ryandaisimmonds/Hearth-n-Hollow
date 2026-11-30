// Hearth & Hollow — a monster in the dungeon. HP and damage come from GameSession (difficulty-scaled);
// how it moves and attacks comes from its EnemyProfile (Dungeon Settings asset).
using System.Collections.Generic;
using HearthHollow.Core;
using UnityEngine;

namespace HearthHollow.Dungeon
{
    public class EnemyController : MonoBehaviour
    {
        enum St { Spawning, Moving, Windup, Striking, Charging, Recover, Stagger }

        DungeonController _dc;
        RoomInstance _room;
        public EnemyStats Stats { get; private set; }
        public EnemyProfile Profile { get; private set; }   // how it looks (Dungeon Settings asset)
        public MonsterData Data { get; private set; }       // how it moves and fights (the content; refactor 04)
        public int Hp { get; private set; }
        public bool Dead { get; private set; }
        public bool Boss { get { return Stats != null && Stats.boss; } }
        public string DisplayName { get; private set; }
        /// The Effects Lab's training dummy: it never moves, attacks or dies (its HP refills when it runs out).
        public bool Dummy { get; private set; }
        /// Every hit any monster takes (after weakness, marks and shadow): the Effects Lab's damage meter listens.
        public static event System.Action<EnemyController, int, bool> AnyHit;
        TrainingDummy _dummy;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay() { AnyHit = null; LabFrozen = false; }   // domain reload is off
        /// Effects Lab: every monster stands still and holds its attacks (hits, statuses and deaths still play).
        public static bool LabFrozen;

        Rigidbody2D _rb;
        CharacterAnimator _anim;
        SpriteRenderer _hpBg, _hpFill;
        St _st = St.Spawning;
        float _stT;            // time left in the current state
        float _cd;             // attack cooldown
        float _ultChargeAt;    // when this enemy can next charge the player's ultimate
        float _staggerGuardUntil;   // ticket 01: no new stagger before this time
        public const float StaggerGuard = 0.9f;
        float _speedMult = 1f;
        Vector2 _lockDir;      // charge / dart direction
        int _hitsLeft;
        bool _chargeHit;
        float _wobble;
        float _healCd = 6f;
        EnemyBehaviour _how;
        float _flashT;
        Facing _facing = Facing.Down;
        // statuses from player moves
        float _stunT, _rootT, _slowT, _slowMult = 1f, _markT, _markBonus;
        float _burnT, _frostT, _burnFxT;   // element marks left by hits (fire: a burn flicker; frost: a blue chill)
        public const float BurnTime = 1.2f, ChillTime = 1.5f, ChillSlow = 0.85f;   // frost slows 15% for 1.5 s (the one gameplay number here)
        public bool Stunned { get { return _stunT > 0f; } }
        public bool Spawning { get { return _st == St.Spawning; } }
        // light plan step 6
        public bool Shadow { get; private set; }   // a shadow creature: near-invisible and tough in the dark, weak and flinching once lit
        public float Lit01 { get; private set; }   // 0 = in the dark … 1 = well lit (DungeonLight)
        bool _wasLit; float _wispT;
        float _nerveT, _nerveNeed = -1f, _orbit = 1f; bool _inSrc;   // light-shy: circle round a light, then push through
        bool Brave { get { return _nerveNeed > 0f && _nerveT >= _nerveNeed; } }
        /// Bosses shrug off most of a stun, elites some of it.
        float StatusResist { get { return Stats.boss ? 0.3f : Stats.elite ? 0.6f : 1f; } }

        TuningData T { get { return _dc.Session.Content.tuning; } }
        PlayerController Player { get { return _dc.Player; } }
        public Vector2 Body { get { return (Vector2)transform.position + new Vector2(0, _anim != null ? _anim.FigureHeight * 0.45f : 0.4f); } }

        public void Setup(DungeonController dc, RoomInstance room, EnemyStats stats, EnemyProfile profile, HearthHollow.Data.ArtLibrary.Anim art, float speedMult)
        {
            _dc = dc; _room = room; Stats = stats; Profile = profile; _speedMult = speedMult;
            Data = dc.Session.Content.Monster(stats.monsterId) ?? new MonsterData { id = stats.monsterId };
            _how = EnemyBehaviour.For(this);   // how it fights (EnemyBehaviour.cs)
            Hp = stats.maxHp;
            var md = dc.Session.Content.Monster(stats.monsterId);
            DisplayName = md != null ? md.name : stats.monsterId;
            float size = profile.scale * (stats.boss ? 1.7f : stats.elite ? 1.3f : 1f) * (stats.sizeMult > 0f ? stats.sizeMult : 1f);
            if (stats.split) { DisplayName = "Little " + DisplayName; _stT0 = 0.25f; }   // a split-off pops in quick

            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.gravityScale = 0f; _rb.freezeRotation = true;
            _rb.mass = stats.boss ? 20f : stats.elite ? 4f : 2f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.3f * size; col.offset = new Vector2(0, 0.22f * size);
            // enemies never body-push the player (stops them shoving you through door bars); hits are range checks
            if (dc.Player != null) foreach (var pc in dc.Player.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, pc);

            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            body.AddComponent<SpriteRenderer>();
            _anim = body.AddComponent<CharacterAnimator>();
            _anim.Setup(art, dc.Settings.characterPixelsPerUnit, size);
            // a little hit-box on the body too, so swings at the sprite (not just the feet) connect
            var hurt = body.AddComponent<CircleCollider2D>();
            hurt.isTrigger = true;
            hurt.radius = Mathf.Max(0.3f, _anim.FigureHeight * 0.4f) / Mathf.Max(0.01f, body.transform.lossyScale.x);
            hurt.offset = (Vector2)body.transform.InverseTransformPoint(Body);

            if (stats.elite && !stats.boss) _anim.Renderer.color = new Color(1f, 0.88f, 0.6f);
            gameObject.AddComponent<EnemyGlow>().Setup(this, _anim, profile, stats, size, dc.Settings);   // silhouette, rim, eyes, carried lights
            MakeHpBar();
            SetupElements(Data);
            _stT = _stT0 > 0f ? _stT0 : 0.7f;   // spawn telegraph
            _cd = Random.Range(0.5f, 1.2f);
            _wobble = Random.value * 10f;
            _orbitDir = Random.value < 0.5f ? 1f : -1f;   // pack members circle both ways
            if (Data.circles) _cd += Random.Range(0.4f, 1.6f);   // …and take turns to dart in
            SetAlpha(0f);
        }

        void MakeHpBar()
        {
            if (Stats.boss) return;   // the HUD shows a boss bar
            var bg = new GameObject("HpBg"); bg.transform.SetParent(transform, false);
            _hpBg = bg.AddComponent<SpriteRenderer>(); _hpBg.sprite = DungeonFx.BarPixel; _hpBg.color = new Color(0, 0, 0, 0.6f);
            var fill = new GameObject("HpFill"); fill.transform.SetParent(transform, false);
            _hpFill = fill.AddComponent<SpriteRenderer>(); _hpFill.sprite = DungeonFx.BarPixel;
            _hpFill.color = Stats.elite ? new Color(1f, 0.8f, 0.25f) : new Color(0.9f, 0.3f, 0.25f);
            float y = _anim.FigureHeight + 0.15f;
            bg.transform.localPosition = new Vector3(-0.4f, y, 0);
            bg.transform.localScale = new Vector3(0.8f * DungeonFx.PPU, 0.1f * DungeonFx.PPU, 1);
            fill.transform.localPosition = new Vector3(-0.4f, y, 0); fill.transform.localScale = new Vector3(0.8f * DungeonFx.PPU, 0.1f * DungeonFx.PPU, 1);
            _hpBg.enabled = _hpFill.enabled = false;
        }

        void SetAlpha(float a)
        {
            if (_anim == null || _anim.Renderer == null) return;
            var c = _anim.Renderer.color; c.a = a; _anim.Renderer.color = c;
        }

        // ───────────────────────── AI ─────────────────────────
        void Update()
        {
            if (Dead || _dc == null || !_dc.GameplayActive) return;
            float dt = Time.deltaTime;
            _cd -= dt; _stT -= dt; _flashT -= dt; _wobble += dt;

            if (_st == St.Spawning)
            {
                SetAlpha(Mathf.Clamp01(1f - _stT / 0.7f));
                if (_stT <= 0f) { _st = St.Moving; SetAlpha(1f); }
                return;
            }
            if (Player == null) return;
            UpdateLight(dt);
            if (_slowT > 0f) { _slowT -= dt; if (_slowT <= 0f) _slowMult = 1f; }
            if (_frostT > 0f) _frostT -= dt;
            if (_burnT > 0f)   // a burning monster sheds little flames
            {
                _burnT -= dt; _burnFxT -= dt;
                if (_burnFxT <= 0f)
                {
                    _burnFxT = 0.1f;
                    var fx = DungeonFx.Spawn(DungeonFx.Flame, (Vector3)Body + (Vector3)(Random.insideUnitCircle * 0.25f), new Color(1f, Random.Range(0.45f, 0.75f), 0.2f, 0.9f), Random.Range(0.35f, 0.55f), Random.Range(0.25f, 0.4f), 0.05f, 0f, DungeonController.SortOrder(transform.position.y) + 3, true);
                    fx.velocity = new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 1.4f));
                }
            }
            if (_rootT > 0f) _rootT -= dt;
            if (_markT > 0f) _markT -= dt;
            if (_stunT > 0f)
            {
                _stunT -= dt;
                if (_st == St.Windup || _st == St.Charging || _st == St.Striking) { _st = St.Recover; _stT = 0.1f; }
                _anim.SetMoving(false);
                UpdateTint(); UpdateHpBar();
                return;
            }
            if (LabFrozen && !Dummy)
            {
                if (_tele != null) { _tele.Stop(); _tele = null; }
                if (_st != St.Stagger) _st = St.Moving;   // whatever it was winding up, it lets go
                _anim.SetMoving(false);
                UpdateTint(); UpdateHpBar();
                return;
            }

            Vector2 to = Player.Feet - (Vector2)transform.position;
            float dist = to.magnitude;
            Vector2 dir = dist > 0.001f ? to / dist : Vector2.down;

            switch (_st)
            {
                case St.Moving: if (!Dummy) Think(dist, dir); break;
                case St.Windup:
                    if (_stT <= 0f) Release(dist, dir);
                    break;
                case St.Striking:
                    if (_stT <= 0f) { _st = St.Recover; _stT = 0.35f; }
                    break;
                case St.Charging:
                    if (!_chargeHit && Player.CanBeHit && Vector2.Distance(Player.Body, Body) < 0.75f * Mathf.Max(1f, Profile.scale))
                    { _chargeHit = true; Player.TakeHit(Stats.damage, transform.position, OwnElement, HitName); }
                    if (_stT <= 0f) { _st = St.Recover; _stT = 0.5f; }
                    break;
                case St.Recover:
                case St.Stagger:
                    if (_stT <= 0f) _st = St.Moving;
                    break;
            }

            if (Data.healsAllies && _st == St.Moving && !Dummy)
            {
                _healCd -= dt;
                if (_healCd <= 0f) { _healCd = 6f; _room.HealWeakestAlly(this, T.shamanHealPct); }
            }

            // facing + anim
            Vector2 look = (_st == St.Charging || _st == St.Striking) ? _lockDir : dir;
            _facing = CharacterAnimator.FacingFrom(look, _facing);
            _anim.Dir = _facing;
            _anim.SetMoving(_st == St.Moving || _st == St.Charging);
            if (_tele != null && _st != St.Windup) { _tele.Stop(); _tele = null; }   // interrupted — the marker goes
            UpdateTint();
            UpdateHpBar();
        }

        void Think(float dist, Vector2 dir)
        {
            if (Data.lightReaction == LightReaction.Shy)
            {
                Vector2 src; float s;
                if (!Brave && DungeonLight.StrongestSource(Body, 0.8f, out src, out s)) return;   // too bright to strike from here (until it loses patience)
            }
            if (_cd <= 0f && _how.WantsToStrike(dist)) BeginWindup(dir, Data.windup);
        }

        void BeginWindup(Vector2 dir, float seconds)
        {
            if (Stats.boss) seconds = Mathf.Max(seconds, BossTelegraphMin);   // a boss's markers stay up long enough to read
            _st = St.Windup; _stT = seconds; _lockDir = dir;
            _hitsLeft = Mathf.Max(1, Data.hits);
            _anim.PlayAttack(seconds + 0.2f);
            _how.OnWindup();   // a brute picks breath or charge now, so the marker shows the right attack
            if (Stats.boss) ShowTelegraph(dir, seconds);
        }

        /// A boss always telegraphs at least this long (seconds), so its markers can be read.
        public const float BossTelegraphMin = 0.6f;
        Telegraph _tele;
        float _stT0;            // a shorter spawn-in (split slimes)
        float _orbitDir = 1f;   // which way a wolf circles

        /// How far a charge carries (speed × time), for the lane marker.
        internal float ChargeReach() { return _how.ChargeSpeed * Mathf.Max(0.8f, _speedMult) * _how.ChargeTime; }

        // ── what the behaviours (EnemyBehaviour.cs) drive ──
        internal float Cooldown { get { return _cd; } }
        internal Vector2 LockDir { get { return _lockDir; } }
        internal float Wobble { get { return _wobble; } }
        internal void StartCharge(Vector2 dir, float seconds) { _lockDir = dir; _chargeHit = false; _st = St.Charging; _stT = seconds; }
        internal void Strike(float seconds) { _st = St.Striking; _stT = seconds; }
        /// A chaser's lunge and bite (and a second bite for monsters that hit twice).
        internal void Lunge(Vector2 dir)
        {
            _lockDir = dir; _st = St.Striking; _stT = 0.18f;
            Bite();
            if (Data.hits > 1) Invoke("Bite", T.hurtInvulnSeconds + 0.05f);   // ticket 07: after the player's hurt i-frames, so the second bite can land (at 0.2 s it never did)
        }
        /// A wolf circles while it waits its turn, each pack member at its own spot round you.
        internal Vector2 CircleVelocity(Vector2 to, float speed)
        {
            float ang = Mathf.Atan2(-to.y, -to.x) + _orbitDir * 1.6f * Time.fixedDeltaTime;
            Vector2 spot = Player.Feet + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 2.6f;
            Vector2 go = spot - (Vector2)transform.position;
            return go.sqrMagnitude > 0.0004f ? go.normalized * speed * Mathf.Clamp01(go.magnitude * 2f) : Vector2.zero;
        }

        void ShowTelegraph(Vector2 dir, float seconds)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0, 0.22f);
            float w = 0.9f * Mathf.Max(1f, Profile.scale);
            _tele = _how.Telegraph(from, dir, seconds, w);
        }

        void Release(float dist, Vector2 dir)
        {
            if (Stats.boss) dir = _lockDir;   // a boss does what its marker showed (aimed when it wound up)
            _cd = T.monsterAttackCooldown * Data.cooldownMult * Random.Range(0.85f, 1.2f) * (_enraged ? EnrageCooldown : 1f);
            if (Data.lightReaction == LightReaction.Shy && Lit01 < 0.15f) _cd /= Mathf.Max(1f, _dc.Settings.shyBoldness);   // bolder in the dark
            _how.Release(dir);
        }

        /// How this monster shows up in the death recap ("👑 Bramble Sow", "⭐ Fog Wolf", "🐺 Fog Wolf").
        public string HitName
        {
            get
            {
                var md = _dc != null ? _dc.Session.Content.Monster(Stats.monsterId) : null;
                string em = Stats.boss ? "👑" : Stats.elite ? "⭐" : md != null && !string.IsNullOrEmpty(md.emoji) ? md.emoji : "👾";
                return em + " " + (Stats.elite && !Stats.boss ? "Elite " : "") + DisplayName;
            }
        }

        void Bite()
        {
            if (Dead || Player == null || _dc == null || !_dc.GameplayActive || _stunT > 0f) return;
            float reach = Data.attackRange + 0.35f;
            if (Vector2.Distance(Player.Body, Body + _lockDir * 0.3f) <= reach) Player.TakeHit(Stats.damage, transform.position, OwnElement, HitName);
            DungeonFx.SlashAt(Body + _lockDir * 0.3f, _lockDir, new Color(1f, 0.5f, 0.45f, 0.75f), 0.8f);
        }

        internal void Shoot(Vector2 dir, float angle)
        {
            Vector2 d = Quaternion.Euler(0, 0, angle) * dir;
            Color c = _how.ShotColour;
            // hip height (same plane as player arrows), so a tall monster's level shots don't sail over the player
            var shot = Projectile.Spawn(_dc, false, (Vector2)transform.position + new Vector2(0, 0.5f) + d * 0.5f, d, Data.projectileSpeed, 0f, Stats.damage, DungeonFx.Orb, c, false, Stats.boss ? 1.6f : 1.1f);
            if (shot != null) { shot.SetHit(OwnElement); shot.Source = HitName; }   // the monster's element (a guard meal halves it) and its name for the death recap
        }

        void FixedUpdate()
        {
            if (_rb == null) return;
            if (Dummy) { _rb.linearVelocity = Vector2.zero; return; }   // planted on its post
            if (LabFrozen && _st != St.Stagger) { _rb.linearVelocity = Vector2.zero; return; }   // the lab's freeze (it still flinches)
            if (Dead || _dc == null || !_dc.GameplayActive || Player == null || _st == St.Spawning) { _rb.linearVelocity = Vector2.zero; return; }
            if (_stunT > 0f || (_rootT > 0f && _st != St.Stagger)) { _rb.linearVelocity = _st == St.Stagger ? _rb.linearVelocity * 0.85f : Vector2.zero; return; }
            float speed = Data.moveSpeed * _speedMult * _slowMult;
            Vector2 to = Player.Feet - (Vector2)transform.position;
            float dist = to.magnitude;
            Vector2 dir = dist > 0.001f ? to / dist : Vector2.zero;
            Vector2 v = Vector2.zero;
            switch (_st)
            {
                case St.Moving:
                    v = _how.Move(dist, dir, to, speed);
                    var steer = LightSteer(v, speed, dist);
                    if (steer.HasValue) v = steer.Value;
                    v = Avoid(v);
                    break;
                case St.Windup: v = Vector2.zero; break;
                case St.Striking: v = _how.StrikeVelocity(); break;
                case St.Charging:
                    v = _how.ChargeVelocity(_lockDir, Mathf.Max(0.8f, _speedMult), _stT);
                    if (HitsWall(_lockDir, 0.45f)) { _st = St.Stagger; _stT = 0.5f; v = Vector2.zero; _dc.Shake(0.08f, 0.08f); }
                    break;
                case St.Stagger: v = _rb.linearVelocity * 0.85f; break;
            }
            _rb.linearVelocity = v;
        }

        void LateUpdate() { if (_anim != null && _anim.Renderer != null) _anim.Renderer.sortingOrder = DungeonController.SortOrder(transform.position.y); }

        static readonly System.Collections.Generic.List<RaycastHit2D> _hits = new System.Collections.Generic.List<RaycastHit2D>(8);

        bool HitsWall(Vector2 dir, float dist)
        {
            if (dir.sqrMagnitude < 0.0001f) return false;
            var filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };   // same hits as the old CircleCastNonAlloc
            int n = Physics2D.CircleCast((Vector2)transform.position + new Vector2(0, 0.22f), 0.25f, dir, filter, _hits, dist);
            for (int i = 0; i < n; i++)
            {
                var c = _hits[i].collider;
                if (c != null && !c.isTrigger && c.attachedRigidbody == null) return true;
            }
            return false;
        }

        /// Simple steering: if the way ahead is blocked, try slipping round at ±50° / ±90°.
        /// Ticket 21 (playtest 30 Nov): once it picks a side it keeps it for a while, and when the way round is shut
        /// it follows the wall that way (it used to flip sides every frame and sit behind a long hedge).
        float _avoidSide, _avoidUntil;
        Vector2 Avoid(Vector2 v)
        {
            if (v.sqrMagnitude < 0.0001f) return v;
            Vector2 d = v.normalized; float m = v.magnitude;
            if (!HitsWall(d, 0.6f)) return v;
            if (Time.time >= _avoidUntil || _avoidSide == 0f) _avoidSide = Random.value < 0.5f ? 1f : -1f;
            float[] tries = { 50f, 90f, 130f };
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (float a in tries)
                {
                    Vector2 t = Quaternion.Euler(0, 0, a * _avoidSide) * d;
                    if (!HitsWall(t, 0.6f)) { _avoidUntil = Time.time + 1.2f; return t * m; }
                }
                _avoidSide = -_avoidSide;   // that side's shut too: try the other
            }
            return Vector2.zero;
        }

        // ───────────────────────── damage ─────────────────────────
        public void TakeHit(float dmg, bool crit, Vector2 knockDir, float knock = 6f, Element element = Element.None)
        {
            if (Dead || _st == St.Spawning) return;
            // an attack carrying the meals' infusion carries every infused element (weakness ×1.5, resistance
            // ×0.5, a weakness and a resistance cancel out)
            var infused = _dc != null && _dc.Session != null ? _dc.Session.RunInfusions : null;
            bool multi = element != Element.None && infused != null && infused.Count > 1 && infused.Contains(element);
            bool cancelled = false;
            float em = multi ? Elements.Multiplier(infused, _weak, _resist, out cancelled) : Elements.Multiplier(element, _weak, _resist);
            dmg *= em;
            if (_dc != null && _dc.Player != null && Time.time >= _ultChargeAt) { _ultChargeAt = Time.time + 0.15f; _dc.Player.ChargeUltimate(); }   // hits charge the ultimate
            if (_markT > 0f) dmg *= 1f + _markBonus;   // Hunter's Mark
            // light: shadow creatures shrug off hits in the dark (the old "lit = weak spot" bonus was cut in Design v2)
            var set = _dc.Settings;
            if (Shadow) dmg *= Mathf.Lerp(set.shadowDarkDamage, 1f + set.shadowLitBonus, Lit01);
            int d = Mathf.Max(1, Mathf.RoundToInt(dmg));
            Hp -= d;
            _flashT = 0.12f;
            if (AnyHit != null) AnyHit(this, d, crit);
            if (_dummy != null) _dummy.Hit(knockDir, crit, d);
            DungeonHud.Number(Body + Vector2.up * (_anim.FigureHeight * 0.6f), (crit ? d + "!" : d.ToString()), crit ? "dnum--crit" : "dnum--dmg");
            DungeonFx.Spark(Body, crit ? new Color(1f, 0.85f, 0.3f) : Color.white);
            HearthHollow.Runtime.GameAudio.Play(crit ? "crit" : "hit");
            bool learned = false;   // a first discovery shows its own "found" message instead
            if (multi) { int n = 0; foreach (var e in infused) if (ElementContact(e, n)) { learned = true; n++; } }   // each carried element teaches you its result, one line each
            else learned = ElementContact(element);
            string emo = multi ? Elements.List(infused) : Elements.Emoji(element);
            Vector2 popAt = Body + Vector2.up * (_anim.FigureHeight * 0.9f);
            if (!learned && cancelled) DungeonHud.Number(popAt, emo + " Cancelled", "dnum--info");
            else if (!learned && em > 1f) DungeonHud.Number(popAt, emo + " Weak!", "dnum--crit");
            else if (!learned && em < 1f) DungeonHud.Number(popAt, emo + " Resists", "dnum--info");
            // impact: sparks + a flash of light, a white flash on the body, a few frames' freeze (more for crits)
            Color hitCol = crit ? new Color(1f, 0.9f, 0.45f) : new Color(1f, 0.62f, 0.25f);
            DungeonFx.Sparks(Body, knockDir, hitCol, crit ? 18 : 10);
            DungeonFx.Throw(Body, knockDir, hitCol, crit ? 12 : 6, 2f, 6f);
            DungeonFx.FloorEmbers(transform.position, hitCol, crit ? 7 : 4);   // fire left burning on the floor (light only)
            DungeonFx.Flash(Body, hitCol, crit ? 4.5f : 3f, crit ? 2.4f : 1.7f, crit ? 0.35f : 0.22f);
            DungeonFx.Ghost(_anim.Renderer, new Color(1f, 1f, 1f, 0.8f), 0.1f, true, true);
            GameFeel.HitStop(crit ? 0.075f : 0.035f);
            if (crit) { if (_dc != null) _dc.Shake(0.08f, 0.07f); GameLook.Punch(0.35f); }
            if (multi) foreach (var e in infused) ElementMark(e, knockDir); else ElementMark(element, knockDir);
            if (Hp <= 0 && Dummy) { Hp = Stats.maxHp; DungeonHud.Number(Body + Vector2.up * 0.9f, "Refilled", "dnum--info"); return; }
            if (Hp <= 0) { Die(); return; }
            if (Stats.boss && !_enraged && !string.IsNullOrEmpty(Data.enrageAdd) && Hp * 2 <= Stats.maxHp) Enrage();   // ticket 02: the second phase
            if (Dummy) return;   // it rocks on its post instead of staggering
            // ticket 01 (playtest 30 Nov): a monster that is winding up or striking takes the hit and finishes its attack, and
            // after a stagger it shrugs off the next for StaggerGuard seconds, so holding attack can't stun-lock a room
            if (!Stats.boss && !Stats.elite && _st != St.Charging && _st != St.Windup && _st != St.Striking && Time.time >= _staggerGuardUntil)
            {
                _staggerGuardUntil = Time.time + StaggerGuard;
                _st = St.Stagger; _stT = 0.16f;
                if (_rb != null && knock > 0f) _rb.linearVelocity = knockDir.normalized * knock;
            }
        }

        /// What an element leaves on a monster it hits. Fire: a short burn (a flicker and little flames; looks
        /// only). Frost: a blue chill and a slight slow. Nature: a burst of leaves. Water: a splash.
        void ElementMark(Element e, Vector2 dir)
        {
            if (e != Element.None) HearthHollow.Runtime.GameAudio.Play(e == Element.Fire ? "fire" : e == Element.Frost ? "frost" : e == Element.Nature ? "nature" : e == Element.Water ? "water" : "hit", 0.8f, 0.1f);
            switch (e)
            {
                case Element.Fire:
                    _burnT = BurnTime; _burnFxT = 0f;
                    DungeonFx.Embers(Body, new Color(1f, 0.55f, 0.15f), 6, 0.3f);
                    break;
                case Element.Frost:
                    _frostT = ChillTime;
                    Slow(ChillSlow, ChillTime);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 o = Quaternion.Euler(0, 0, Random.Range(-60f, 60f)) * (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.up);
                        var fx = DungeonFx.Spawn(DungeonFx.Shard, (Vector3)Body, new Color(0.8f, 0.95f, 1f), Random.Range(0.4f, 0.6f), 1.4f, 0.8f, Random.Range(0f, 360f), 20600, false);
                        fx.velocity = o * Random.Range(2.5f, 4.5f); fx.drag = 3f; fx.accel = new Vector2(0f, -6f); fx.spin = Random.Range(-500f, 500f);
                    }
                    break;
                case Element.Nature:
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 o = Random.insideUnitCircle.normalized;
                        var fx = DungeonFx.Spawn(DungeonFx.Leaf, (Vector3)Body, Color.Lerp(new Color(0.35f, 0.85f, 0.3f), new Color(0.8f, 0.8f, 0.3f), Random.value * 0.4f), Random.Range(0.8f, 1.2f), 1.6f, 1.2f, Random.Range(0f, 360f), 20600, false);
                        fx.velocity = o * Random.Range(1.5f, 3f) + Vector2.up * 1.5f; fx.drag = 3.5f; fx.accel = new Vector2(0f, -1.5f);
                        fx.spin = Random.Range(-220f, 220f); fx.sway = Random.Range(0.6f, 1f) * (Random.value < 0.5f ? -1f : 1f);
                    }
                    break;
                case Element.Water:
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 o = Quaternion.Euler(0, 0, Random.Range(-60f, 60f)) * Vector2.up;
                        var fx = DungeonFx.Spawn(DungeonFx.Drop, (Vector3)Body, new Color(0.55f, 0.75f, 1f), Random.Range(0.5f, 0.7f), 1.3f, 0.8f, 0f, 20600, false);
                        fx.velocity = o * Random.Range(2.5f, 4.5f); fx.drag = 1.5f; fx.accel = new Vector2(0f, -11f);
                    }
                    break;
            }
        }

        /// The tint a burning / chilled monster wears this frame (null = none).
        public Color? ElementTint
        {
            get
            {
                if (_frostT > 0f) return new Color(0.62f, 0.85f, 1f);
                if (_burnT > 0f) return Mathf.FloorToInt(Time.time * 14f) % 2 == 0 ? new Color(1f, 0.62f, 0.4f) : new Color(1f, 0.85f, 0.6f);
                return null;
            }
        }

        /// Effects Lab: turn this monster into a straw training dummy (call right after DungeonController.SpawnEnemy).
        public void MakeDummy()
        {
            Dummy = true;
            DisplayName = "Training dummy";
            name = "Training dummy";
            var glow = GetComponent<EnemyGlow>();   // no rim, eyes or carried light on a sack of straw
            if (glow != null) Destroy(glow);
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t != transform && (t.name == "Rim" || t.name.StartsWith("Eye") || t.name == "Lantern")) Destroy(t.gameObject);
            _anim.ShowStill(TrainingDummy.Sprite);
            _dummy = _anim.gameObject.AddComponent<TrainingDummy>();
            // the hit-box and HP bar follow the dummy's own height
            var hurt = _anim.GetComponent<CircleCollider2D>();
            if (hurt != null) { hurt.radius = _anim.FigureHeight * 0.4f; hurt.offset = new Vector2(0, _anim.FigureHeight * 0.45f); }
            float y = _anim.FigureHeight + 0.15f;
            if (_hpBg != null) _hpBg.transform.localPosition = new Vector3(-0.4f, y, 0);
            if (_hpFill != null) _hpFill.transform.localPosition = new Vector3(-0.4f, y, 0);
        }

        // ───────────────────────── light (step 6) ─────────────────────────
        /// Turns this monster into a shadow creature (DungeonController picks them by floor depth).
        public void MakeShadow()
        {
            Shadow = true;
            DisplayName = "Shadow " + DisplayName;
            if (!_weak.Contains(Element.Light)) _weak.Add(Element.Light);   // shadows are always weak to Light
            _elShown = -1;   // redraw the icons with the Light sparkle
            name = "Shadow " + name;
        }

        void UpdateLight(float dt)
        {
            var set = _dc.Settings;
            Lit01 = Mathf.Clamp01(Mathf.InverseLerp(set.silhouetteBelow, set.silhouetteAbove, DungeonLight.At(Body)));
            if (!Shadow) return;
            // caught in the light: a shadow creature recoils
            if (!_wasLit && Lit01 > 0.6f)
            {
                _wasLit = true;
                if (_st == St.Moving || _st == St.Windup) { _st = St.Stagger; _stT = 0.35f; }
                DungeonFx.Puff(Body, new Color(0.25f, 0.1f, 0.4f, 0.8f), 8, 0.8f);
                DungeonHud.Number(Body + Vector2.up * (_anim.FigureHeight * 0.7f), "Revealed!", "dnum--info");
            }
            else if (_wasLit && Lit01 < 0.3f) _wasLit = false;
            // a wispy trail of shadow while it moves
            _wispT -= dt;
            if (_wispT <= 0f)
            {
                _wispT = 0.07f;
                var fx = DungeonFx.Spawn(DungeonFx.Circle, (Vector3)Body + (Vector3)(Random.insideUnitCircle * 0.2f), new Color(0.12f, 0.04f, 0.2f, 0.55f * (1f - Lit01 * 0.6f)), 0.7f, 0.5f, 0.15f, 0f, DungeonController.SortOrder(transform.position.y) - 1);
                fx.velocity = new Vector2(Random.Range(-0.2f, 0.2f), 0.5f); fx.drag = 1f;
            }
        }

        /// Light-shy / drawn-to-light steering on top of the normal chase (null = no change).
        Vector2? LightSteer(Vector2 v, float speed, float distToPlayer)
        {
            var reaction = Data.lightReaction;
            if (reaction == LightReaction.None) return null;
            Vector2 src; float strength;
            bool has = DungeonLight.StrongestSource(Body, 0.5f, out src, out strength);
            if (reaction == LightReaction.Shy)
            {
                var set = _dc.Settings; float fdt = Time.fixedDeltaTime;
                if (_nerveNeed < 0f) _nerveNeed = set.shyNerveSeconds * Random.Range(0.7f, 1.3f);
                if (has)
                {
                    Vector2 away = (Body - src); away = away.sqrMagnitude > 0.001f ? away.normalized : Random.insideUnitCircle.normalized;
                    Vector2 toP = Player.Feet - (Vector2)transform.position;
                    Vector2 tan = new Vector2(-away.y, away.x);
                    // pick which way to circle when it first meets the light (towards your side), and stick with it
                    if (!_inSrc) { _inSrc = true; float d = Vector2.Dot(tan, toP); _orbit = Mathf.Abs(d) > 0.1f ? Mathf.Sign(d) : (Random.value < 0.5f ? -1f : 1f); }
                    _nerveT += fdt;
                    if (Brave) return v.sqrMagnitude > 0.0001f ? v.normalized * speed * set.shyBraveSpeed : Vector2.zero;   // lost patience: comes through, slowly
                    // circle round the edge of the light (goes round a torch in the way, or orbits you if you stand on one)
                    float outW = Mathf.Clamp01((strength - 0.5f) * 1.2f) * 0.7f + 0.15f;
                    return (tan * _orbit + away * outW).normalized * speed * 0.9f;
                }
                _inSrc = false;
                if (_nerveT > 0f) _nerveT = Mathf.Max(0f, _nerveT - fdt * 0.35f);   // calms down slowly once out of the light
                if (_nerveT <= 0f) _nerveNeed = -1f;
                if (Lit01 < 0.15f) return v * set.shyBoldness;   // bolder in the dark
                return null;
            }
            // Drawn: off to the light unless you're right in its face
            if (has && distToPlayer > 2.5f && Vector2.Distance(Body, src) > 1.1f) return (src - Body).normalized * speed;
            return null;
        }

        // ───────────────────────── elements (Design v2) ─────────────────────────
        readonly List<Element> _weak = new List<Element>(), _resist = new List<Element>();
        public IList<Element> WeakTo { get { return _weak; } }
        /// The monster's own element (its attacks carry it).
        public Element OwnElement { get { return Profile != null ? Data.element : Element.None; } }
        public IList<Element> Resists { get { return _resist; } }

        void SetupElements(MonsterData p)
        {
            _weak.Clear(); _resist.Clear();
            if (p == null) return;
            if (p.weakTo != null) foreach (var e in p.weakTo) if (e != Element.None && !_weak.Contains(e)) _weak.Add(e);
            if (p.resists != null) foreach (var e in p.resists) if (e != Element.None && !_resist.Contains(e)) _resist.Add(e);
            if (_weak.Count == 0 && _resist.Count == 0) Elements.Defaults(p.element, _weak, _resist);
        }

        /// This monster was touched by an element (a hit, Flare's Light, a brazier's fire), damage or not.
        /// Discovery: you now know how that element works on every monster of this kind.
        /// Returns true when this taught you something new.
        public bool ElementContact(Element element) { return ElementContact(element, 0); }

        /// <paramref name="stack"/>: the nth discovery from one hit, shown that many lines higher.
        public bool ElementContact(Element element, int stack)
        {
            if (element == Element.None || Dead || _dc == null || Stats == null) return false;
            if (Shadow && element == Element.Light) return false;   // shadows are always weak to Light: a rule, not a fact about this kind
            if (!_dc.Session.DiscoverElement(Stats.monsterId, element)) return false;
            DiscoveryVersion++;   // every monster of this kind redraws its icons
            bool weak = _weak.Contains(element), res = _resist.Contains(element);
            DungeonHud.Number(Body + Vector2.up * (_anim.FigureHeight * 1.1f + stack * 0.38f),
                Elements.Emoji(element) + (weak ? " Weakness found!" : res ? " Resistance found" : " No effect"), weak ? "dnum--crit" : "dnum--info");
            var md = _dc.Session.Content.Monster(Stats.monsterId);
            _dc.Session.Log(Elements.Emoji(element) + " " + (md != null ? md.name : Stats.monsterId) + (weak ? " is weak to " : res ? " resists " : " shrugs off ") + Elements.Name(element));   // run log
            return true;
        }

        // ───── element icons over the head (what you've learned about this kind of monster) ─────
        //   the element's own icon (flame, snowflake, leaf, droplet, sparkle)
        //   weakness: big and bright · resistance: faded with a slash through it · no effect: small and greyed
        public static int DiscoveryVersion;
        readonly List<SpriteRenderer> _elIcons = new List<SpriteRenderer>();
        readonly List<float> _elAlpha = new List<float>();
        readonly List<int> _elOrder = new List<int>();
        int _elShown = -1;
        const float IconWeak = 0.32f, IconResist = 0.24f, IconNeutral = 0.21f, IconGap = 0.05f;

        public static Color ElementColour(Element e)
        {
            switch (e)
            {
                case Element.Fire: return new Color(1f, 0.45f, 0.12f);
                case Element.Frost: return new Color(0.6f, 0.9f, 1f);
                case Element.Nature: return new Color(0.35f, 0.9f, 0.3f);
                case Element.Water: return new Color(0.25f, 0.5f, 1f);
                case Element.Light: return new Color(1f, 0.95f, 0.55f);
                default: return Color.white;
            }
        }

        void BuildElementIcons()
        {
            foreach (var sr in _elIcons) if (sr != null) Destroy(sr.gameObject);
            _elIcons.Clear(); _elAlpha.Clear(); _elOrder.Clear();
            _elShown = DiscoveryVersion;
            if (_anim == null) return;
            var p = _dc.Session.Profile;
            var weak = Discovery.KnownOf(p, Stats.monsterId, _weak);
            if (Shadow && !weak.Contains(Element.Light)) weak.Add(Element.Light);
            var res = Discovery.KnownOf(p, Stats.monsterId, _resist);
            var none = new List<Element>();
            foreach (Element e in System.Enum.GetValues(typeof(Element)))
                if (e != Element.None && !weak.Contains(e) && !res.Contains(e) && Discovery.Knows(p, Stats.monsterId, e)) none.Add(e);
            int n = weak.Count + res.Count + none.Count;
            if (n == 0) return;
            float w = weak.Count * IconWeak + res.Count * IconResist + none.Count * IconNeutral + (n - 1) * IconGap;
            float x = -w * 0.5f, y = _anim.FigureHeight + 0.42f;
            var dark = new Color(0.08f, 0.07f, 0.06f);   // a dark backing so the icons read on bright floors and in firelight
            foreach (var e in weak)
            {
                Icon(x + IconWeak * 0.5f, y, IconWeak, 0f, Color.white, 1f, 1, DungeonFx.ElementIcon(e));
                x += IconWeak + IconGap;
            }
            foreach (var e in res)
            {
                Icon(x + IconResist * 0.5f, y, IconResist, 0f, Color.white, 0.5f, 1, DungeonFx.ElementIcon(e));
                Icon(x + IconResist * 0.5f, y, IconResist * 1.05f, -45f, dark, 0.95f, 2, null, 0.045f);   // a slash through it
                x += IconResist + IconGap;
            }
            foreach (var e in none)
            {
                Icon(x + IconNeutral * 0.5f, y, IconNeutral, 0f, new Color(0.6f, 0.6f, 0.6f), 0.85f, 1, DungeonFx.ElementIcon(e));
                x += IconNeutral + IconGap;
            }
        }

        void Icon(float x, float y, float size, float rot, Color c, float alpha, int orderOffset = 0, Sprite sprite = null, float height = -1f)
        {
            var g = new GameObject("Element"); g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(x, y, 0f); g.transform.localRotation = Quaternion.Euler(0, 0, rot);
            if (sprite == null) sprite = DungeonFx.Pixel;
            var b = sprite.bounds.size;
            g.transform.localScale = new Vector3(size / b.x, (height > 0f ? height : size) / b.y, 1f);
            var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = sprite; c.a = alpha; sr.color = c;
            _elIcons.Add(sr); _elAlpha.Add(alpha); _elOrder.Add(orderOffset);
        }

        void UpdateElementIcons()
        {
            if (_elShown != DiscoveryVersion) BuildElementIcons();
            if (_elIcons.Count == 0) return;
            float a = Shadow ? Mathf.Lerp(0.15f, 1f, Lit01) : 1f;
            int order = DungeonController.SortOrder(transform.position.y) + 3;
            for (int i = 0; i < _elIcons.Count; i++)
            {
                var sr = _elIcons[i]; if (sr == null) continue;
                var c = sr.color; c.a = _elAlpha[i] * a; sr.color = c; sr.sortingOrder = order + _elOrder[i];
            }
        }

        // ───────────────────────── statuses (player moves) ─────────────────────────
        public void Stun(float seconds)
        {
            if (Dead || _st == St.Spawning || seconds <= 0f) return;
            _stunT = Mathf.Max(_stunT, seconds * StatusResist);
            CancelInvoke("Bite");
            DungeonHud.Number(Body + Vector2.up * (_anim.FigureHeight * 0.7f), "Stunned", "dnum--info");
        }
        public void Root(float seconds)
        {
            if (Dead || _st == St.Spawning || seconds <= 0f) return;
            _rootT = Mathf.Max(_rootT, seconds * StatusResist);
        }
        /// Moves at <paramref name="speedMult"/> of normal speed (0.5 = half) for a while.
        public void Slow(float speedMult, float seconds)
        {
            if (Dead || seconds <= 0f) return;
            _slowMult = Mathf.Min(_slowMult, Mathf.Lerp(1f, Mathf.Clamp01(speedMult), StatusResist));
            _slowT = Mathf.Max(_slowT, seconds);
        }
        /// Takes +<paramref name="bonus"/> damage (0.5 = +50%) for a while.
        public void Mark(float bonus, float seconds)
        {
            if (Dead) return;
            _markBonus = Mathf.Max(_markBonus, bonus); _markT = Mathf.Max(_markT, seconds);
            DungeonFx.RingAt(Body, new Color(1f, 0.35f, 0.3f, 0.9f), 0.9f, 0.5f);
        }

        public void Heal(int amount)
        {
            if (Dead) return;
            Hp = Mathf.Min(Stats.maxHp, Hp + amount);
            DungeonHud.Number(Body + Vector2.up * 0.5f, "+" + amount, "dnum--heal");
            DungeonFx.RingAt(Body, new Color(0.5f, 1f, 0.6f, 0.7f), 0.8f);
        }

        // ── a boss's second phase (playtest ticket 02, Ryan's option A) ──
        bool _enraged;
        public bool Enraged { get { return _enraged; } }
        public const float EnrageSpeed = 1.35f, EnrageCooldown = 0.7f;

        /// At half HP: faster, attacks sooner, glows angry red, and calls in Data.enrageAdd ×enrageAddCount.
        void Enrage()
        {
            _enraged = true;
            _speedMult *= EnrageSpeed;
            _dc.Shake(0.35f, 0.25f); GameLook.Punch(0.7f);
            DungeonFx.RingAt(Body, new Color(1f, 0.25f, 0.15f, 0.9f), 3.5f, 0.6f);
            DungeonFx.Flash(Body, new Color(1f, 0.3f, 0.2f), 7f, 2.5f, 0.6f);
            DungeonHud.Number(Body + Vector2.up * (_anim.FigureHeight * 1.1f), "😡 " + DisplayName + " is enraged!", "dnum--crit");
            HearthHollow.Runtime.GameAudio.Play("boss_kill", 0.6f, 0.1f);
            if (_room == null) return;
            for (int i = 0; i < Mathf.Max(0, Data.enrageAddCount); i++)
            {
                Vector2 at = _room.RandomFloorPoint(Player != null ? Player.Feet : Body, 3f);
                var add = _dc.SpawnEnemy(_room, Data.enrageAdd, false, false, at);
                if (add != null) _room.Adopt(add);
            }
        }

        void Die()
        {
            Dead = true;
            if (_tele != null) { _tele.Stop(); _tele = null; }
            CancelInvoke();
            if (Stats.boss) _dc.Shake(0.3f, 0.25f);
            HearthHollow.Runtime.GameAudio.Play(Stats.boss ? "boss_kill" : "kill");
            // it bursts in its own colour and element (fire embers, frost shards, nature leaves…)
            Element el = Profile != null ? Data.element : Element.None;
            Color bodyCol = DungeonFx.AverageColour(_anim != null && _anim.Renderer != null ? _anim.Renderer.sprite : null, new Color(0.85f, 0.85f, 0.85f));
            Color deathCol = el != Element.None ? Color.Lerp(ElementColour(el), bodyCol, 0.35f) : Color.Lerp(bodyCol, new Color(1f, 0.88f, 0.7f), 0.4f);
            if (Stats.boss) deathCol = Color.Lerp(deathCol, new Color(1f, 0.6f, 0.3f), 0.4f);
            DungeonFx.DeathBurst(Body, el, bodyCol, Stats.boss, Stats.elite);
            // and a burst of light; a boss going down slows time for a moment
            DungeonFx.Flash(Body, deathCol, Stats.boss ? 10f : 4.5f, Stats.boss ? 3f : 2f, Stats.boss ? 1.4f : 0.5f);
            DungeonFx.Sparks(Body, Vector2.up, deathCol, Stats.boss ? 30 : 10);
            if (Stats.boss) for (int i = 0; i < 30; i++) { Vector2 o = Random.insideUnitCircle.normalized; DungeonFx.Throw(Body, o, deathCol, 1, 3f, 10f); }
            if (Stats.boss) { GameFeel.SlowMo(0.25f, 1f); GameLook.Punch(1f); }
            else GameFeel.HitStop(Stats.elite ? 0.09f : 0.06f);
            if (MonsterHabits.Splits(Data, Stats) && _dc != null && _room != null)   // a slime splits in two little ones
            {
                for (int i = 0; i < MonsterHabits.SplitCount; i++)
                {
                    Vector2 off = new Vector2(i == 0 ? -0.45f : 0.45f, Random.Range(-0.2f, 0.2f));
                    Vector2 at = _room.NearestWalkable((Vector2)transform.position + off);
                    var kid = _dc.SpawnEnemy(_room, Stats.monsterId, false, false, at, MonsterHabits.Split(Stats));
                    if (kid != null) _room.Adopt(kid);
                }
            }
            var room = _room; var dc = _dc; var stats = Stats; Vector2 dropAt = room != null ? room.NearestWalkable(transform.position) : (Vector2)transform.position;
            Destroy(gameObject);
            if (dc != null) { dc.Session.SetLootSpot(dropAt.x, dropAt.y); dc.Session.DungeonEnemyKilled(stats); dc.Session.ClearLootSpot(); dc.OnEnemyKilled(); }   // overflow lands where it fell   // rewards, loot (refreshes the HUD); trinkets
            if (room != null) room.OnEnemyDied(this);
        }

        void UpdateTint()
        {
            var sr = _anim.Renderer;
            if (sr == null) return;
            Color c = Stats.elite && !Stats.boss ? new Color(1f, 0.88f, 0.6f) : _enraged ? new Color(1f, 0.6f, 0.55f) : Color.white;
            if (_flashT > 0f) c = new Color(1f, 0.45f, 0.45f);
            else if (_stunT > 0f) c = new Color(0.75f, 0.8f, 1f);
            else if (_rootT > 0f) c = new Color(0.7f, 1f, 0.7f);
            else if (_markT > 0f && Mathf.FloorToInt(Time.time * 6f) % 2 == 0) c = new Color(1f, 0.6f, 0.55f);
            else if (ElementTint.HasValue) c = ElementTint.Value;   // burning / chilled
            else if (_slowT > 0f) c = new Color(0.85f, 0.85f, 0.7f);
            else if (_st == St.Windup && Mathf.FloorToInt(Time.time * 16f) % 2 == 0) c = new Color(1f, 0.75f, 0.55f);
            sr.color = c;
        }

        void UpdateHpBar()
        {
            UpdateElementIcons();
            if (_hpFill == null) return;
            bool show = Hp < Stats.maxHp;
            _hpBg.enabled = _hpFill.enabled = show;
            if (!show) return;
            float k = Mathf.Clamp01(Hp / (float)Stats.maxHp);
            _hpFill.transform.localScale = new Vector3(0.8f * DungeonFx.PPU * k, 0.1f * DungeonFx.PPU, 1);
            int order = DungeonController.SortOrder(transform.position.y) + 1;
            _hpBg.sortingOrder = order; _hpFill.sortingOrder = order + 1;
        }
    }
}
