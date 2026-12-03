// Fog & Lantern prototype — an open-world feel test, separate from the main game.
// Camp in the middle; zones around it get denser fog, tougher monsters and rarer finds the further out they are.
// The lantern's oil is the only fog mechanic: lit, it pushes the fog back; out, the monsters hunt you.
// Every tuning number is on this component, so it can be changed in the Inspector during Play.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace FogProto
{
    public class FogZone
    {
        public string name;
        public int tier;              // 0 = camp, 1..3 = further out
        public Vector2 center;
        public Color ground;
        public bool cleared, bossDead;
        public Light2D clearLight;
        public FogThing heart;
    }

    public class FogProtoGame : MonoBehaviour
    {
        public static FogProtoGame I;

        [Header("Lantern (the only fog mechanic)")]
        public float baseFuel = 100f;                 // seconds of oil at wick 2
        public float fuelPerHearthLevel = 20f;
        public float baseRadius = 5.5f;
        public float radiusPerHearthLevel = 0.15f;     // +15% light per hearth level
        public float[] wickRadius = { 0.75f, 1f, 1.35f };
        public float[] wickBurn = { 0.7f, 1f, 1.6f };   // oil per second
        public float[] wickEnemy = { 0.85f, 1f, 1.3f }; // a brighter lantern draws out stronger monsters
        public float outRadius = 1.6f;
        public float fogShrink = 0.5f;                 // light radius / (1 + fogShrink × density)
        public float waystoneCost = 4f;
        public float campfireOil = 20f;

        [Header("Player")]
        public float maxHp = 100f;
        public float moveSpeed = 6f;
        public float overweightSpeed = 0.6f;           // speed multiplier when the bag is over capacity — that's all
        public int bagCapacity = 14;
        public float attackDamage = 12f;
        public float damagePerHearthLevel = 0.2f;
        public float attackCooldown = 0.35f;
        public float attackRange = 1.8f;
        public float dashSpeed = 18f, dashTime = 0.15f, dashCooldown = 1.1f;
        public float roadSpeed = 1.5f;                 // near a lit waystone: the road home is quicker

        [Header("Monsters")]
        public float enemyHp = 18f;
        public float enemyDamage = 5f;
        public float enemySpeed = 3f;
        public float aggroBase = 3.5f, aggroPerLightRadius = 0.8f, aggroLanternOut = 10f;
        public float outSpeedMult = 1.5f, outDamageMult = 1.3f;
        public float[] tierThreat = { 1f, 1.6f, 2.4f };
        public float[] fogDensity = { 0.35f, 0.65f, 1f };
        public float enemyPerHearthLevel = 0.08f;
        public float bossHpMult = 8f, bossDamageMult = 2f;
        public int[] enemiesPerZone = { 7, 9, 10 };
        public int[] nodesPerZone = { 14, 16, 18 };

        [Header("Camp & campfires")]
        public float campRadius = 8f, campRadiusPerHearthLevel = 2.5f;
        public float campfireHeal = 0.4f;              // of max HP …
        public float campfireHealCap = 0.8f;           // … but never above this share: a breather, not a full rest
        public float campfireSafeRadius = 4.5f;
        public int[] hearthCosts = { 15, 40, 80, 140 };
        public int seed = 7;
        public float darkness = 0.015f;               // global light in the wilds (0 = pitch black)

        // ---- state ----
        public int stash, hearthLevel, wick = 1, runs, deaths;
        public readonly List<FogZone> zones = new();
        public readonly List<FogThing> campfires = new(), waystones = new();
        public readonly List<FogEnemy> enemies = new();
        public FogPlayer player;
        public FogThing hearth;
        public int outpost = -1;   // index into campfires (kindled only) the next run starts from
        public bool showHelp = true, revealMap;

        Transform _root, _runRoot;
        Light2D _global, _campLight;
        SpriteRenderer _campRing;
        FogMist _mist;
        readonly List<(string text, float until)> _msgs = new();
        Camera _cam;

        public float CampRadius => campRadius + campRadiusPerHearthLevel * hearthLevel;
        public float MaxFuel => baseFuel + fuelPerHearthLevel * hearthLevel;
        public float PlayerDamage => attackDamage * (1f + damagePerHearthLevel * hearthLevel);
        public bool InCamp(Vector2 p) => p.magnitude < CampRadius;

        void Awake()
        {
            I = this;
            _cam = Camera.main;
            // no project post-processing here: it lifts the dark, and the dark is the point
            var cd = _cam != null ? _cam.GetComponent<UniversalAdditionalCameraData>() : null;
            if (cd != null) cd.renderPostProcessing = false;
            BuildWorld();
            NewRun(fromDeath: false);
        }

        // ================= zones =================
        public FogZone ZoneAt(Vector2 p)
        {
            if (InCamp(p)) return zones[0];
            FogZone best = null; float bd = float.MaxValue;
            for (int i = 1; i < zones.Count; i++)
            {
                float d = (zones[i].center - p).sqrMagnitude;
                if (d < bd) { bd = d; best = zones[i]; }
            }
            return best;
        }

        public float Density(FogZone z) => z == null || z.tier == 0 || z.cleared ? 0f : fogDensity[z.tier - 1];

        /// How strong monsters in this zone are right now: deeper, denser fog and a brighter lantern all raise it.
        public float Threat(FogZone z)
        {
            if (z == null || z.tier == 0) return 1f;
            return tierThreat[z.tier - 1] * (1f + Density(z)) * wickEnemy[wick] * (1f + enemyPerHearthLevel * hearthLevel);
        }

        public bool NearCampfire(Vector2 p, float extra = 0f)
        {
            foreach (var f in campfires) if (((Vector2)f.transform.position - p).magnitude < campfireSafeRadius + extra) return true;
            return false;
        }

        // ================= world =================
        void BuildWorld()
        {
            Random.InitState(seed);
            _root = new GameObject("World").transform;
            _global = FogArt.GlobalLight(_root, new Color(0.55f, 0.6f, 0.85f), darkness);

            zones.Add(new FogZone { name = "Camp", tier = 0, center = Vector2.zero, ground = new Color(0.45f, 0.36f, 0.25f) });
            zones.Add(new FogZone { name = "Bramble Thicket", tier = 1, center = new Vector2(0, 30), ground = new Color(0.3f, 0.5f, 0.25f) });
            zones.Add(new FogZone { name = "Meadow Edge", tier = 1, center = new Vector2(27, -18), ground = new Color(0.5f, 0.55f, 0.25f) });
            zones.Add(new FogZone { name = "Old Orchard", tier = 1, center = new Vector2(-26, -16), ground = new Color(0.4f, 0.46f, 0.22f) });
            zones.Add(new FogZone { name = "Reed Marsh", tier = 2, center = new Vector2(54, 22), ground = new Color(0.22f, 0.42f, 0.4f) });
            zones.Add(new FogZone { name = "Ash Ridge", tier = 2, center = new Vector2(-52, 16), ground = new Color(0.45f, 0.4f, 0.35f) });
            zones.Add(new FogZone { name = "Deepwood", tier = 3, center = new Vector2(30, 68), ground = new Color(0.3f, 0.24f, 0.42f) });
            zones.Add(new FogZone { name = "Sunken Grove", tier = 3, center = new Vector2(-40, -64), ground = new Color(0.22f, 0.3f, 0.33f) });

            // waystones along the roads from camp to each zone's heart
            var roads = new List<(Vector2 a, Vector2 b)>();
            for (int i = 1; i < zones.Count; i++)
            {
                var c = zones[i].center;
                // deep zones' roads go through a nearer zone, so they share stones
                Vector2 from = Vector2.zero;
                if (zones[i].tier == 3) from = zones[i].center.y > 0 ? zones[1].center : zones[3].center;
                if (zones[i].tier == 2) from = zones[i].center.x > 0 ? zones[2].center : zones[3].center;
                if (zones[i].name == "Ash Ridge") from = zones[1].center;
                if (zones[i].tier >= 2) roads.Add((Vector2.zero, from));
                roads.Add((from, c));
            }
            foreach (var (a, b) in roads)
            {
                float len = (b - a).magnitude;
                for (float t = (a == Vector2.zero ? 13f : 9f); t < len - 6f; t += 9f)
                {
                    var p = Vector2.Lerp(a, b, t / len) + Random.insideUnitCircle * 1.2f;
                    bool near = false;
                    foreach (var w in waystones) if (((Vector2)w.transform.position - p).magnitude < 6f) near = true;
                    if (!near) waystones.Add(FogThing.Make(FogThing.Kind.Waystone, _root, p));
                }
            }

            // campfires: one along each road into a zone, one more inside deeper zones
            for (int i = 1; i < zones.Count; i++)
            {
                var z = zones[i];
                Vector2 dir = z.center.normalized, side = new Vector2(-dir.y, dir.x);
                campfires.Add(FogThing.Make(FogThing.Kind.Campfire, _root, z.center - dir * 12f + side * 5f));
                if (z.tier >= 2) campfires.Add(FogThing.Make(FogThing.Kind.Campfire, _root, z.center + side * -10f + dir * 4f));
            }

            // the hearth, and each zone's heart of fog
            hearth = FogThing.Make(FogThing.Kind.Hearth, _root, Vector2.zero);
            _campLight = FogArt.PointLight(hearth.transform, new Color(1f, 0.7f, 0.4f), CampRadius + 3f, 1.1f);
            _campRing = FogArt.Sprite(_root, "Camp edge", FogArt.Ring, new Color(1f, 0.75f, 0.4f, 0.25f), Vector2.zero, CampRadius * 2f, -50, unlit: true);
            for (int i = 1; i < zones.Count; i++)
            {
                zones[i].heart = FogThing.Make(FogThing.Kind.Heart, _root, zones[i].center);
                zones[i].heart.zone = zones[i];
            }

            BuildGround(roads);
            BuildTrees(roads);
            BuildBounds();
            _mist = new GameObject("Fog").AddComponent<FogMist>();
            _mist.transform.SetParent(_root, false);
            _mist.Build(this);

            var pg = new GameObject("Player");
            player = pg.AddComponent<FogPlayer>();
            player.Init(this);
        }

        const float Half = 90f;

        void BuildGround(List<(Vector2 a, Vector2 b)> roads)
        {
            int ppu = 2, n = (int)(Half * 2 * ppu);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x / (float)ppu - Half, y / (float)ppu - Half);
                    FogZone z = p.magnitude < 12f ? zones[0] : NearestOuter(p);
                    float noise = 0.8f + 0.35f * Mathf.PerlinNoise(p.x * 0.15f + 100f, p.y * 0.15f + 100f);
                    var c = z.ground * noise;
                    float road = float.MaxValue;
                    foreach (var (a, b) in roads) road = Mathf.Min(road, SegDist(p, a, b));
                    if (road < 1.4f) c = Color.Lerp(c, new Color(0.55f, 0.45f, 0.32f), 0.6f);
                    c.a = 1f;
                    px[y * n + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            var g = new GameObject("Ground");
            g.transform.SetParent(_root, false);
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), ppu);
            sr.sortingOrder = -100;
        }

        FogZone NearestOuter(Vector2 p)
        {
            FogZone best = null; float bd = float.MaxValue;
            for (int i = 1; i < zones.Count; i++) { float d = (zones[i].center - p).sqrMagnitude; if (d < bd) { bd = d; best = zones[i]; } }
            return best;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        void BuildTrees(List<(Vector2 a, Vector2 b)> roads)
        {
            var parent = new GameObject("Trees").transform;
            parent.SetParent(_root, false);
            int placed = 0;
            for (int tries = 0; placed < 420 && tries < 4000; tries++)
            {
                var p = new Vector2(Random.Range(-Half + 2, Half - 2), Random.Range(-Half + 2, Half - 2));
                if (p.magnitude < 16f) continue;
                bool bad = false;
                foreach (var (a, b) in roads) if (SegDist(p, a, b) < 2.5f) { bad = true; break; }
                foreach (var z in zones) if ((z.center - p).magnitude < 7f) bad = true;
                foreach (var f in campfires) if (((Vector2)f.transform.position - p).magnitude < campfireSafeRadius + 1f) bad = true;
                if (bad) continue;
                float r = Random.Range(0.5f, 1.3f);
                var z2 = NearestOuter(p);
                var sr = FogArt.Sprite(parent, "Tree", FogArt.Circle, Color.Lerp(z2.ground, Color.black, 0.45f), p, r * 2f, 0);
                var col = sr.gameObject.AddComponent<CircleCollider2D>();
                col.radius = 0.5f;   // in sprite units (scaled)
                placed++;
            }
        }

        void BuildBounds()
        {
            for (int i = 0; i < 4; i++)
            {
                var g = new GameObject("Edge");
                g.transform.SetParent(_root, false);
                var b = g.AddComponent<BoxCollider2D>();
                bool vert = i < 2;
                float s = i % 2 == 0 ? 1 : -1;
                g.transform.position = vert ? new Vector2(s * (Half + 1), 0) : new Vector2(0, s * (Half + 1));
                b.size = vert ? new Vector2(2, Half * 2 + 4) : new Vector2(Half * 2 + 4, 2);
            }
        }

        // ================= runs =================
        /// Back at camp (or after a fall): monsters and forage come back, campfires can be used again.
        public void NewRun(bool fromDeath)
        {
            runs++;
            Physics2D.SyncTransforms();
            if (_runRoot != null) Destroy(_runRoot.gameObject);
            enemies.Clear();
            _runRoot = new GameObject("Run " + runs).transform;
            foreach (var f in campfires) f.usedThisRun = false;

            for (int i = 1; i < zones.Count; i++)
            {
                var z = zones[i];
                int t = z.tier - 1;
                for (int k = 0; k < nodesPerZone[t]; k++)
                {
                    var p = RandomPointIn(z);
                    var node = FogThing.Make(FogThing.Kind.Node, _runRoot, p);
                    node.SetRarity(RollRarity(z.tier));
                }
                if (z.cleared) continue;   // a cleared zone stays safe
                for (int k = 0; k < enemiesPerZone[t]; k++) SpawnEnemy(z, RandomPointIn(z), false);
                if (!z.bossDead) SpawnEnemy(z, z.center + Random.insideUnitCircle.normalized * 3f, true);
            }
        }

        void SpawnEnemy(FogZone z, Vector2 p, bool boss)
        {
            var g = new GameObject(boss ? "Boss · " + z.name : "Monster");
            g.transform.SetParent(_runRoot, false);
            g.transform.position = p;
            var e = g.AddComponent<FogEnemy>();
            e.Init(this, z, boss);
            enemies.Add(e);
        }

        Vector2 RandomPointIn(FogZone z)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                var p = z.center + Random.insideUnitCircle * 22f;
                if (Mathf.Abs(p.x) > Half - 3 || Mathf.Abs(p.y) > Half - 3) continue;
                if (ZoneAt(p) != z || NearCampfire(p, 1f) || (p - z.center).magnitude < 4f || p.magnitude < CampRadius + 7f) continue;
                if (Physics2D.OverlapCircle(p, 0.8f) != null) continue;
                return p;
            }
            return z.center + Random.insideUnitCircle.normalized * 6f;
        }

        public int RollRarity(int tier)
        {
            int[][] w = { new[] { 70, 25, 5, 0 }, new[] { 45, 35, 17, 3 }, new[] { 25, 35, 28, 12 }, new[] { 0, 20, 45, 35 } };
            var row = w[Mathf.Clamp(tier - 1, 0, 3)];
            int r = Random.Range(0, 100), acc = 0;
            for (int i = 0; i < 4; i++) { acc += row[i]; if (r < acc) return i; }
            return 0;
        }

        public void DropLoot(Vector2 at, int tier, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var n = FogThing.Make(FogThing.Kind.Node, _runRoot, at + Random.insideUnitCircle * 1.2f);
                n.SetRarity(RollRarity(tier));
            }
        }

        public void OnEnemyDied(FogEnemy e)
        {
            enemies.Remove(e);
            if (e.isBoss)
            {
                e.zone.bossDead = true;
                Say($"The guardian of {e.zone.name} falls. Its heart of fog is open: press E on it.");
                DropLoot(e.transform.position, e.zone.tier + 1, 3);
            }
            else if (Random.value < 0.4f) DropLoot(e.transform.position, e.zone.tier, 1);
        }

        public void ClearZone(FogZone z)
        {
            z.cleared = true;
            z.clearLight = FogArt.PointLight(_root, new Color(1f, 0.9f, 0.7f), 30f, 0.5f, z.center);
            foreach (var e in enemies.ToArray()) if (e.zone == z) { enemies.Remove(e); Destroy(e.gameObject); }
            stash += 10 * z.tier;
            Say($"{z.name} is cleared! The fog lifts for good: no oil burns here and nothing hunts you. (+{10 * z.tier} embers)");
        }

        public void OnReachedCamp()
        {
            int value = player.BagValue;
            if (value > 0) Say($"Cashed out {player.bag.Count} finds for {value} embers.");
            stash += value;
            player.bag.Clear();
            NewRun(false);
        }

        public void OnPlayerDied()
        {
            deaths++;
            Say($"You fell in the fog and dropped your bag ({player.bag.Count} finds lost).");
            player.bag.Clear();
            player.Respawn(Vector2.down * 2f);
            NewRun(true);
        }

        public bool TryUpgradeHearth()
        {
            if (hearthLevel >= hearthCosts.Length) { Say("The hearth burns as bright as it can."); return false; }
            int cost = hearthCosts[hearthLevel];
            if (stash < cost) { Say($"The hearth needs {cost} embers (you have {stash})."); return false; }
            stash -= cost;
            hearthLevel++;
            Say($"Hearth level {hearthLevel}: more oil, a brighter lantern, a bigger camp, but the fog's monsters rise to meet it.");
            return true;
        }

        public List<FogThing> Outposts()
        {
            var l = new List<FogThing>();
            foreach (var f in campfires) if (f.kindled) l.Add(f);
            return l;
        }

        // ================= frame =================
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SetWick(0);
                if (kb.digit2Key.wasPressedThisFrame) SetWick(1);
                if (kb.digit3Key.wasPressedThisFrame) SetWick(2);
                if (kb.f1Key.wasPressedThisFrame) showHelp = !showHelp;
                if (kb.f2Key.wasPressedThisFrame) { player.fuel = MaxFuel; Say("[debug] Lantern refilled."); }
                if (kb.f3Key.wasPressedThisFrame) { stash += 50; Say("[debug] +50 embers."); }
                if (kb.f4Key.wasPressedThisFrame) revealMap = !revealMap;
                if (kb.tabKey.wasPressedThisFrame && InCamp(player.Pos)) CycleOutpost();
                if (kb.gKey.wasPressedThisFrame && InCamp(player.Pos)) TravelToOutpost();
            }
            _global.intensity = Mathf.MoveTowards(_global.intensity, revealMap ? 0.7f : darkness, Time.deltaTime * 2f);
            _campLight.pointLightOuterRadius = CampRadius + 3f;
            _campRing.transform.localScale = Vector3.one * CampRadius * 2f;
        }

        void LateUpdate()
        {
            if (_cam == null || player == null) return;
            var p = player.transform.position;
            _cam.transform.position = new Vector3(p.x, p.y, -10f);
            float size = player.LanternOut ? 7f : 8.5f;
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, revealMap ? 22f : size, Time.deltaTime * 3f);
        }

        public void SetWick(int w)
        {
            wick = Mathf.Clamp(w, 0, 2);
            string[] names = { "low (dim, thrifty, calmer monsters)", "normal", "high (bright, thirsty, angrier monsters)" };
            Say($"Wick turned {names[wick]}.");
        }

        void CycleOutpost()
        {
            var o = Outposts();
            if (o.Count == 0) { outpost = -1; Say("No outposts yet: rest at a campfire out in the wilds to make one."); return; }
            outpost = outpost + 1 >= o.Count ? -1 : outpost + 1;
            Say(outpost < 0 ? "Next trip starts from camp." : $"Next trip starts from the campfire in {ZoneAt(o[outpost].transform.position).name}. Press G to go.");
        }

        void TravelToOutpost()
        {
            var o = Outposts();
            if (outpost < 0 || outpost >= o.Count) { Say("Pick an outpost with Tab first."); return; }
            player.fuel = MaxFuel;
            player.Teleport((Vector2)o[outpost].transform.position + Vector2.down * 1.5f);
            Say("You set out from the outpost with a full lantern.");
        }

        public void Say(string s)
        {
            _msgs.Add((s, Time.time + 5f));
            if (_msgs.Count > 5) _msgs.RemoveAt(0);
            Debug.Log("[FogProto] " + s);
        }

        // ================= HUD (greybox IMGUI) =================
        GUIStyle _label, _big, _center;
        Texture2D _white;

        void OnGUI()
        {
            if (player == null) return;
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
                _label.normal.textColor = Color.white;
                _big = new GUIStyle(_label) { fontSize = 22, fontStyle = FontStyle.Bold };
                _center = new GUIStyle(_label) { alignment = TextAnchor.UpperCenter, fontSize = 16 };
                _white = Texture2D.whiteTexture;
            }
            float x = 14, y = 12, w = 260;
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(6, 6, w + 16, 222), _white); GUI.color = Color.white;
            Bar(x, y, w, player.hp / maxHp, new Color(0.85f, 0.25f, 0.25f), $"HP {player.hp:0}/{maxHp:0}"); y += 26;
            Bar(x, y, w, player.fuel / MaxFuel, player.LanternOut ? Color.gray : new Color(1f, 0.75f, 0.3f),
                player.LanternOut ? "LANTERN OUT" : $"Oil {player.fuel:0}s  (wick {(new[] { "low", "normal", "high" })[wick]})"); y += 30;
            var z = ZoneAt(player.Pos);
            string zl = z.tier == 0 ? "<b>Camp</b> (safe)" : $"<b>{z.name}</b>  tier {z.tier}" + (z.cleared ? "  <color=#9f9>cleared</color>" : $"  threat ×{Threat(z):0.0}");
            GUI.Label(new Rect(x, y, w + 40, 22), zl, _label); y += 22;
            bool heavy = player.BagWeight > bagCapacity;
            GUI.Label(new Rect(x, y, w + 40, 22), $"Bag {player.BagWeight}/{bagCapacity}" + (heavy ? " <color=#f88>heavy: slow!</color>" : "") + $"   worth {player.BagValue}", _label); y += 22;
            GUI.Label(new Rect(x, y, w + 40, 22), $"Embers {stash}   Hearth Lv {hearthLevel}" + (hearthLevel < hearthCosts.Length ? $" (next {hearthCosts[hearthLevel]})" : " (max)"), _label); y += 22;
            int lit = 0; foreach (var s in waystones) if (s.lit) lit++;
            int cleared = 0; foreach (var zz in zones) if (zz.cleared) cleared++;
            GUI.Label(new Rect(x, y, w + 40, 22), $"Waystones {lit}/{waystones.Count}   Outposts {Outposts().Count}   Zones cleared {cleared}/{zones.Count - 1}", _label); y += 22;
            GUI.Label(new Rect(x, y, w + 40, 22), $"Trip {runs}   Falls {deaths}", _label); y += 22;
            if (InCamp(player.Pos))
            {
                var o = Outposts();
                GUI.Label(new Rect(x, y, w + 60, 22), "Start from: " + (outpost < 0 || outpost >= o.Count ? "camp" : ZoneAt(o[outpost].transform.position).name + " campfire") + "  (Tab / G)", _label);
            }

            // prompt
            var near = player.NearestUsable();
            if (near != null) GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 30), near.Prompt(this), _center);
            if (player.LanternOut && z.tier > 0 && !z.cleared)
                GUI.Label(new Rect(0, Screen.height * 0.2f, Screen.width, 34), "<color=#ff8866><b>Your lantern is out. RUN.</b></color>", new GUIStyle(_center) { fontSize = 24 });

            // messages
            float my = 14;
            for (int i = _msgs.Count - 1; i >= 0; i--)
            {
                if (Time.time > _msgs[i].until) { _msgs.RemoveAt(i); continue; }
            }
            foreach (var m in _msgs) { GUI.Label(new Rect(Screen.width * 0.25f, my, Screen.width * 0.5f, 40), m.text, new GUIStyle(_center) { wordWrap = true }); my += 40; }

            if (showHelp)
            {
                string help = "WASD move · Mouse/J attack · Space dash · E use · 1/2/3 wick (low/normal/high)\n" +
                              "At camp: E hearth upgrade, Tab pick outpost, G go · F1 help · F2 refill oil · F3 +50 embers · F4 reveal map";
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(0, Screen.height - 50, Screen.width, 50), _white); GUI.color = Color.white;
                GUI.Label(new Rect(0, Screen.height - 46, Screen.width, 46), help, _center);
            }
        }

        void Bar(float x, float y, float w, float f, Color c, string text)
        {
            GUI.color = new Color(0.15f, 0.15f, 0.15f, 1f); GUI.DrawTexture(new Rect(x, y, w, 20), _white);
            GUI.color = c; GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(f), 20), _white);
            GUI.color = Color.white; GUI.Label(new Rect(x + 6, y, w, 20), text, _label);
        }
    }
}
